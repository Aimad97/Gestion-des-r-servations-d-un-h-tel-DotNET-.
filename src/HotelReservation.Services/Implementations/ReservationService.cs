using System.Data;
using System.Globalization;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelReservation.Services.Implementations;

public class ReservationService(
    HotelDbContext db,
    IAlerteService alertes,
    IEmailService email,
    TimeProvider horloge,
    ILogger<ReservationService> logger) : IReservationService
{
    /// <summary>Temps laissé au client pour choisir son règlement en ligne.</summary>
    public static readonly TimeSpan DelaiReglementEnLigne = TimeSpan.FromHours(1);

    /// <summary>Nombre maximal de réservations en ligne en attente et sans paiement par client.</summary>
    public const int ReservationsImpayeesMax = 3;

    private DateTime Aujourdhui => horloge.GetLocalNow().Date;

    private DateTime MaintenantUtc => horloge.GetUtcNow().UtcDateTime;

    public async Task<Reservation> CreerReservationAsync(DemandeReservation demande)
    {
        var (debut, fin) = CalculSejour.ValiderPeriode(demande.DateDebut, demande.DateFin, Aujourdhui);

        var client = await db.Clients.FindAsync(demande.ClientId)
            ?? throw new EntiteIntrouvableException("Client", demande.ClientId);
        var chambre = await ChargerChambreReservableAsync(demande.ChambreId);
        if (demande.EmployeId is int employeId && !await db.Utilisateurs.AnyAsync(u => u.Id == employeId))
            throw new EntiteIntrouvableException("Utilisateur", employeId);

        await RequetesReservation.AnnulerExpireesAsync(db, MaintenantUtc);

        // La chambre est verrouillée : la vérification du chevauchement et l'insertion forment un tout,
        // deux personnes ne peuvent donc pas réserver la même chambre aux mêmes dates en même temps.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await RequetesReservation.VerrouillerClientAsync(db, client.Id);
        if (demande.EnLigne)
            await VerifierLimiteImpayeesAsync(client.Id);
        await RequetesReservation.VerrouillerChambreAsync(db, chambre.Id);

        if (await VerifierChevauchementAsync(chambre.Id, debut, fin))
            throw new RegleMetierException(
                $"La chambre {chambre.Numero} est déjà réservée sur tout ou partie de la période du {Formats.Date(debut)} au {Formats.Date(fin)}.");

        var reservation = new Reservation
        {
            ClientId = client.Id,
            ChambreId = chambre.Id,
            EmployeId = demande.EmployeId,
            DateDebut = debut,
            DateFin = fin,
            DateCreation = MaintenantUtc,
            Statut = StatutReservation.EnAttente,
            PrixParNuit = chambre.TypeChambre.PrixParNuit,
            ExpireLe = demande.EnLigne ? MaintenantUtc + DelaiReglementEnLigne : null,
        };
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();

        await alertes.CreerAlerteAsync(
            TypesAlerte.NouvelleReservation,
            $"Nouvelle réservation n°{reservation.Id} : {client.Prenom} {client.Nom}, chambre {chambre.Numero} du {Formats.Date(debut)} au {Formats.Date(fin)}.");

        await transaction.CommitAsync();
        return reservation;
    }

    public async Task<Reservation> ModifierReservationAsync(
        int reservationId, DateTime nouvelleDateDebut, DateTime nouvelleDateFin, int? nouvelleChambreId = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);

        if (reservation.Statut is not (StatutReservation.EnAttente or StatutReservation.Confirmee))
            throw new RegleMetierException("Seule une réservation en attente ou confirmée peut être modifiée.");

        // Un séjour déjà commencé peut être prolongé sans que sa date d'arrivée soit refusée comme « passée ».
        var dateMin = reservation.DateDebut < Aujourdhui ? reservation.DateDebut : Aujourdhui;
        var (debut, fin) = CalculSejour.ValiderPeriode(nouvelleDateDebut, nouvelleDateFin, dateMin);

        if (reservation.DateArrivee is not null && debut != reservation.DateDebut)
            throw new RegleMetierException("Le client est déjà arrivé : la date d'arrivée ne peut plus être modifiée.");

        var chambre = nouvelleChambreId is int chambreId && chambreId != reservation.ChambreId
            ? await ChargerChambreReservableAsync(chambreId)
            : reservation.Chambre;

        await RequetesReservation.VerrouillerChambreAsync(db, chambre.Id);
        if (await VerifierChevauchementAsync(chambre.Id, debut, fin, reservation.Id))
            throw new RegleMetierException(
                $"La chambre {chambre.Numero} est déjà réservée sur tout ou partie de la période du {Formats.Date(debut)} au {Formats.Date(fin)}.");

        // Le prix convenu est conservé, sauf si le client change de type de chambre.
        if (chambre.TypeChambreId != reservation.Chambre.TypeChambreId)
            reservation.PrixParNuit = chambre.TypeChambre.PrixParNuit;

        reservation.Chambre = chambre;
        reservation.ChambreId = chambre.Id;
        reservation.DateDebut = debut;
        reservation.DateFin = fin;
        if (reservation.Statut == StatutReservation.Confirmee)
            reservation.QrCodeData = GenererDonneesQrCode(reservation);

        var tropPercu = RembourserTropPercu(reservation);
        await db.SaveChangesAsync();
        if (tropPercu > 0)
            await alertes.CreerAlerteAsync(
                TypesAlerte.Remboursement,
                $"Réservation n°{reservation.Id} modifiée : {Formats.Prix(tropPercu)} à rembourser à {reservation.Client.Prenom} {reservation.Client.Nom}.");
        await transaction.CommitAsync();
        return reservation;
    }

    public async Task<Reservation> AnnulerReservationAsync(int reservationId, int? clientId = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);

        if (clientId is int idClient)
        {
            if (reservation.ClientId != idClient)
                throw new RegleMetierException("Cette réservation n'appartient pas à votre compte.");
            if (reservation.DateDebut <= Aujourdhui)
                throw new RegleMetierException(
                    "Une réservation ne peut plus être annulée en ligne à partir du jour d'arrivée. Contactez la réception.");
        }

        switch (reservation.Statut)
        {
            case StatutReservation.Annulee:
                throw new RegleMetierException("Cette réservation est déjà annulée.");
            case StatutReservation.Terminee:
                throw new RegleMetierException("Un séjour terminé ne peut pas être annulé.");
        }
        if (reservation.DateArrivee is not null)
            throw new RegleMetierException("Le client est déjà arrivé : raccourcissez le séjour ou enregistrez son départ au lieu d'annuler.");

        reservation.Statut = StatutReservation.Annulee;

        var montantRembourse = 0m;
        foreach (var paiement in reservation.Paiements.Where(p => p.Statut == StatutPaiement.Paye))
        {
            paiement.Statut = StatutPaiement.Rembourse;
            montantRembourse += paiement.Montant;
        }

        // Un virement attendu ne sera plus encaissé : il ne doit pas rester « en attente » pour toujours.
        var montantAttendu = 0m;
        foreach (var paiement in reservation.Paiements.Where(p => p.Statut == StatutPaiement.EnAttente))
        {
            paiement.Statut = StatutPaiement.Echoue;
            montantAttendu += paiement.Montant;
        }

        await db.SaveChangesAsync();

        var detailRemboursement = (montantRembourse > 0 ? $" Montant à rembourser : {Formats.Prix(montantRembourse)}." : string.Empty)
            + (montantAttendu > 0 ? $" Paiement en attente de {Formats.Prix(montantAttendu)} abandonné : à rembourser s'il arrive quand même." : string.Empty);
        await alertes.CreerAlerteAsync(
            TypesAlerte.ReservationAnnulee,
            $"Réservation n°{reservation.Id} annulée ({reservation.Client.Prenom} {reservation.Client.Nom}, chambre {reservation.Chambre.Numero}).{detailRemboursement}");
        await transaction.CommitAsync();

        var (sujet, corps) = ModelesEmail.Annulation(reservation, montantRembourse);
        await EnvoyerEmailSansBloquerAsync(reservation, sujet, corps);

        return reservation;
    }

    public async Task<Reservation> ChoisirReglementSurPlaceAsync(int reservationId, int clientId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);
        if (reservation.ClientId != clientId)
            throw new RegleMetierException("Cette réservation n'appartient pas à votre compte.");
        if (reservation.Statut is not (StatutReservation.EnAttente or StatutReservation.Confirmee))
            throw new RegleMetierException("Cette réservation n'est plus active.");

        reservation.ExpireLe = null;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return reservation;
    }

    public async Task<Reservation> ConfirmerReservationAsync(int reservationId, int? employeId = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);

        if (reservation.Statut == StatutReservation.Confirmee)
            return reservation;
        if (reservation.Statut != StatutReservation.EnAttente)
            throw new RegleMetierException("Seule une réservation en attente peut être confirmée.");

        if (employeId is int idEmploye)
        {
            if (!await db.Utilisateurs.AnyAsync(u => u.Id == idEmploye))
                throw new EntiteIntrouvableException("Utilisateur", idEmploye);
            reservation.EmployeId ??= idEmploye;
        }

        reservation.Statut = StatutReservation.Confirmee;
        reservation.ExpireLe = null;
        reservation.QrCodeData = GenererDonneesQrCode(reservation);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        var prixTotal = CalculSejour.CalculerPrixTotal(reservation);
        var (sujet, corps) = ModelesEmail.Confirmation(reservation, prixTotal);
        await EnvoyerEmailSansBloquerAsync(reservation, sujet, corps);

        return reservation;
    }

    public async Task<Reservation> TerminerReservationAsync(int reservationId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);

        if (reservation.Statut != StatutReservation.Confirmee)
            throw new RegleMetierException("Seule une réservation confirmée peut être clôturée.");
        if (Aujourdhui < reservation.DateDebut)
            throw new RegleMetierException($"Le séjour commence le {Formats.Date(reservation.DateDebut)} : il ne peut pas être clôturé avant.");

        reservation.Statut = StatutReservation.Terminee;
        await db.SaveChangesAsync();

        await alertes.CreerAlerteAsync(
            TypesAlerte.DepartClient,
            $"Départ : réservation n°{reservation.Id} clôturée ({reservation.Client.Prenom} {reservation.Client.Nom}, chambre {reservation.Chambre.Numero}).");
        await transaction.CommitAsync();
        return reservation;
    }

    public async Task<Reservation> EnregistrerArriveeAsync(int reservationId, int? employeId = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);

        if (reservation.Statut != StatutReservation.Confirmee)
            throw new RegleMetierException("Seule une réservation confirmée permet d'enregistrer l'arrivée du client.");
        if (reservation.DateArrivee is not null)
            throw new RegleMetierException("L'arrivée de ce client est déjà enregistrée.");
        if (Aujourdhui < reservation.DateDebut)
            throw new RegleMetierException($"Le séjour commence le {Formats.Date(reservation.DateDebut)} : l'arrivée ne peut pas être enregistrée avant.");
        if (Aujourdhui >= reservation.DateFin)
            throw new RegleMetierException($"Le séjour s'est terminé le {Formats.Date(reservation.DateFin)}.");

        if (employeId is int idEmploye)
        {
            if (!await db.Utilisateurs.AnyAsync(u => u.Id == idEmploye))
                throw new EntiteIntrouvableException("Utilisateur", idEmploye);
            reservation.EmployeId ??= idEmploye;
        }
        reservation.DateArrivee = MaintenantUtc;
        await db.SaveChangesAsync();

        await alertes.CreerAlerteAsync(
            TypesAlerte.ArriveeClient,
            $"Arrivée : {reservation.Client.Prenom} {reservation.Client.Nom}, chambre {reservation.Chambre.Numero} (réservation n°{reservation.Id}, départ le {Formats.Date(reservation.DateFin)}).");
        await transaction.CommitAsync();
        return reservation;
    }

    public Task<bool> VerifierChevauchementAsync(int chambreId, DateTime dateDebut, DateTime dateFin, int? reservationIdExclue = null)
        => db.Reservations
            .Where(r => r.ChambreId == chambreId && (reservationIdExclue == null || r.Id != reservationIdExclue))
            .AnyAsync(RequetesReservation.Chevauche(dateDebut.Date, dateFin.Date));

    public async Task<decimal> CalculerPrixTotalAsync(int reservationId)
    {
        var reservation = await db.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new EntiteIntrouvableException("Réservation", reservationId);
        return CalculSejour.CalculerPrixTotal(reservation);
    }

    public async Task<Reservation?> ConsulterReservationAsync(int reservationId)
    {
        await RequetesReservation.AnnulerExpireesAsync(db, MaintenantUtc);
        return await ChargerReservationCompleteAsync(reservationId);
    }

    public Task<List<Reservation>> ListerReservationsAsync(StatutReservation? statut = null)
    {
        var requete = db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .AsQueryable();
        if (statut is not null)
            requete = requete.Where(r => r.Statut == statut);
        return requete.OrderByDescending(r => r.DateDebut).ThenByDescending(r => r.Id).ToListAsync();
    }

    public async Task<List<Reservation>> RechercherReservationsAsync(FiltreReservations filtre)
    {
        await RequetesReservation.AnnulerExpireesAsync(db, MaintenantUtc);
        var requete = db.Reservations.AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .Include(r => r.Paiements)
            .AsQueryable();

        if (filtre.Statut is StatutReservation statut)
            requete = requete.Where(r => r.Statut == statut);
        if (filtre.ClientId is int clientId)
            requete = requete.Where(r => r.ClientId == clientId);
        if (filtre.ChambreId is int chambreId)
            requete = requete.Where(r => r.ChambreId == chambreId);
        if (filtre.Du is DateTime du)
            requete = requete.Where(r => r.DateFin >= du.Date);
        if (filtre.Au is DateTime au)
            requete = requete.Where(r => r.DateDebut <= au.Date);

        if (!string.IsNullOrWhiteSpace(filtre.Recherche))
        {
            var terme = filtre.Recherche.Trim().ToLower();
            var numero = ExtraireNumero(terme);
            // Chaque mot doit être trouvé : « Yassine Ait El Gazzar » et « Ait El Gazzar Yassine » donnent le même résultat.
            foreach (var mot in terme.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                requete = requete.Where(r =>
                    (numero != null && r.Id == numero)
                    || r.Client.Nom.ToLower().Contains(mot)
                    || r.Client.Prenom.ToLower().Contains(mot)
                    || r.Client.Email.Contains(mot)
                    || r.Chambre.Numero.ToLower() == mot);
        }

        return await requete.OrderByDescending(r => r.DateDebut).ThenByDescending(r => r.Id).ToListAsync();
    }

    public async Task<Reservation?> TrouverParCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;
        var texte = code.Trim();

        // Contenu complet d'un QR code : il doit correspondre exactement à celui enregistré (jeton compris).
        if (texte.Contains('|'))
        {
            var reservation = await db.Reservations.Where(r => r.QrCodeData == texte).Select(r => (int?)r.Id).FirstOrDefaultAsync();
            return reservation is int id ? await ChargerReservationCompleteAsync(id) : null;
        }

        return ExtraireNumero(texte.ToLower()) is int numero ? await ChargerReservationCompleteAsync(numero) : null;
    }

    /// <summary>« 42 », « n°42 » ou « RES-000042 » → 42.</summary>
    private static int? ExtraireNumero(string terme)
    {
        var chiffres = terme.StartsWith("res-") ? terme[4..] : terme.TrimStart('n', '°', '#', ' ');
        return int.TryParse(chiffres, NumberStyles.None, CultureInfo.InvariantCulture, out var numero) && numero > 0 ? numero : null;
    }

    /// <summary>
    /// Contenu du QR code de la réservation (« GenererQRCode » du diagramme). L'image du QR code et le bon PDF
    /// sont produits à partir de ce texte. Le jeton aléatoire empêche de fabriquer un QR code valide en devinant un numéro.
    /// </summary>
    internal static string GenererDonneesQrCode(Reservation reservation)
    {
        var jeton = Guid.NewGuid().ToString("N")[..12];
        return string.Create(CultureInfo.InvariantCulture,
            $"RES-{reservation.Id:D6}|CH-{reservation.Chambre.Numero}|{reservation.DateDebut:yyyy-MM-dd}|{reservation.DateFin:yyyy-MM-dd}|{jeton}");
    }

    /// <summary>
    /// Quand le séjour coûte moins cher que ce qui est déjà payé, marque la différence comme remboursée, en commençant
    /// par le dernier paiement. Un paiement remboursé en partie est coupé en deux lignes (part gardée, part remboursée).
    /// </summary>
    private static decimal RembourserTropPercu(Reservation reservation)
    {
        var payes = reservation.Paiements.Where(p => p.Statut == StatutPaiement.Paye).OrderByDescending(p => p.Id).ToList();
        var tropPercu = payes.Sum(p => p.Montant) - CalculSejour.CalculerPrixTotal(reservation);
        if (tropPercu <= 0)
            return 0;

        var aRembourser = tropPercu;
        foreach (var paiement in payes)
        {
            if (paiement.Montant <= aRembourser)
            {
                paiement.Statut = StatutPaiement.Rembourse;
                aRembourser -= paiement.Montant;
            }
            else
            {
                paiement.Montant -= aRembourser;
                reservation.Paiements.Add(new Paiement
                {
                    ReservationId = reservation.Id,
                    Montant = aRembourser,
                    ModePaiement = paiement.ModePaiement,
                    DatePaiement = paiement.DatePaiement,
                    Statut = StatutPaiement.Rembourse,
                });
                aRembourser = 0;
            }
            if (aRembourser == 0)
                break;
        }
        return tropPercu;
    }

    private async Task VerifierLimiteImpayeesAsync(int clientId)
    {
        var impayees = await db.Reservations.CountAsync(r =>
            r.ClientId == clientId && r.EmployeId == null && r.Statut == StatutReservation.EnAttente
            && !r.Paiements.Any(p => p.Statut == StatutPaiement.Paye || p.Statut == StatutPaiement.EnAttente));
        if (impayees >= ReservationsImpayeesMax)
            throw new LimiteReservationsException(
                $"Vous avez déjà {ReservationsImpayeesMax} réservations en attente de règlement : réglez-en une ou annulez-la avant d'en créer une autre.");
    }

    private async Task<Chambre> ChargerChambreReservableAsync(int chambreId)
    {
        var chambre = await db.Chambres.Include(c => c.TypeChambre).FirstOrDefaultAsync(c => c.Id == chambreId)
            ?? throw new EntiteIntrouvableException("Chambre", chambreId);
        if (!chambre.EstDisponible)
            throw new RegleMetierException($"La chambre {chambre.Numero} est actuellement hors service.");
        return chambre;
    }

    /// <summary>
    /// À appeler dans une transaction : verrouille la réservation puis la relit. Les données déjà en mémoire sont rafraîchies,
    /// sinon EF Core garderait les valeurs lues avant l'attente du verrou.
    /// </summary>
    private async Task<Reservation> ChargerReservationVerrouilleeAsync(int reservationId)
    {
        await RequetesReservation.VerrouillerReservationAsync(db, reservationId);
        await RequetesReservation.RafraichirAsync(db, reservationId);
        return await ChargerReservationCompleteAsync(reservationId)
            ?? throw new EntiteIntrouvableException("Réservation", reservationId);
    }

    private Task<Reservation?> ChargerReservationCompleteAsync(int reservationId)
        => db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .Include(r => r.Paiements)
            .Include(r => r.Employe)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

    /// <summary>Un serveur SMTP en panne ne doit pas faire échouer la réservation : on journalise et on crée une alerte.</summary>
    private async Task EnvoyerEmailSansBloquerAsync(Reservation reservation, string sujet, string corpsHtml)
    {
        var client = reservation.Client;
        try
        {
            await email.EnvoyerAsync(client.Email, $"{client.Prenom} {client.Nom}", sujet, corpsHtml);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Échec de l'envoi de l'e-mail « {Sujet} » à {Email}.", sujet, client.Email);
            await alertes.CreerAlerteAsync(
                TypesAlerte.EchecEmail,
                $"L'e-mail « {sujet} » n'a pas pu être envoyé à {client.Email} (réservation n°{reservation.Id}) : {ex.Message}");
        }
    }
}
