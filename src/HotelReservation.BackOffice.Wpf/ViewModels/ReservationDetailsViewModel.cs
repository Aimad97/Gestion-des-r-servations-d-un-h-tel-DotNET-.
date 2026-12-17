using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Models;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>
/// Détail d'une réservation : séjour, QR code, paiements, et les actions de la réception
/// (modifier, confirmer, annuler, arrivée, départ, encaisser, bon PDF, reçus PDF).
/// </summary>
public partial class ReservationDetailsViewModel(Contexte contexte) : PageBase(contexte)
{
    public int Id { get; set; }

    public override string Titre => $"Réservation n°{Id}";
    public override Type Rubrique => typeof(ReservationsViewModel);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutEtreModifiee), nameof(PeutEtreConfirmee), nameof(PeutEtreAnnulee), nameof(PeutEnregistrerArrivee),
        nameof(PeutEnregistrerDepart), nameof(PeutRecevoirPaiement), nameof(PeutTelechargerBon), nameof(NombreNuits), nameof(DetailPrix),
        nameof(NomClient), nameof(DescriptionChambre), nameof(Paiements))]
    private Reservation? _reservation;

    [ObservableProperty] private decimal _prixTotal;
    [ObservableProperty] private decimal _paye;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutRecevoirPaiement))]
    private decimal _reste;

    [ObservableProperty] private byte[]? _qrCode;

    // ----- Nouveau paiement -----
    [ObservableProperty] private string? _montantSaisi;
    [ObservableProperty] private ModePaiement _modePaiement = ModePaiement.CarteBancaire;
    [ObservableProperty] private bool _paiementRecu = true;

    public IReadOnlyList<Option<ModePaiement>> ModesPaiement { get; } =
        Enum.GetValues<ModePaiement>().Select(m => new Option<ModePaiement>(Libelles.De(m), m)).ToList();

    public int NombreNuits => Reservation is null ? 0 : CalculSejour.NombreNuits(Reservation.DateDebut, Reservation.DateFin);
    public string DetailPrix => Reservation is null ? string.Empty : $"{NombreNuits} nuit(s) × {Affichage.Prix(Reservation.PrixParNuit)}";
    public string NomClient => Reservation is null ? string.Empty : $"{Reservation.Client.Prenom} {Reservation.Client.Nom}";
    public string DescriptionChambre => Reservation is null ? string.Empty : $"{Reservation.Chambre.Numero} — {Reservation.Chambre.TypeChambre.Nom} (étage {Reservation.Chambre.Etage})";
    public IReadOnlyList<Paiement> Paiements => Reservation?.Paiements.OrderByDescending(p => p.DatePaiement).ToList() ?? [];

    // Mêmes règles que la version web.
    public bool PeutEtreModifiee => Reservation?.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee;
    public bool PeutEtreConfirmee => Reservation?.Statut == StatutReservation.EnAttente;
    public bool PeutEtreAnnulee => Reservation is { Statut: StatutReservation.EnAttente or StatutReservation.Confirmee, DateArrivee: null };
    public bool PeutEnregistrerArrivee => Reservation is { Statut: StatutReservation.Confirmee, DateArrivee: null }
                                          && Reservation.DateDebut <= Aujourdhui && Aujourdhui < Reservation.DateFin;
    public bool PeutEnregistrerDepart => Reservation?.Statut == StatutReservation.Confirmee && Reservation.DateDebut <= Aujourdhui;
    public bool PeutRecevoirPaiement => Reservation is not null && Reservation.Statut != StatutReservation.Annulee && Reste > 0;
    public bool PeutTelechargerBon => Reservation?.Statut is StatutReservation.Confirmee or StatutReservation.Terminee;

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var (reservation, qr) = await Metier.ExecuterAsync(async s =>
        {
            var r = await s.Reservations.ConsulterReservationAsync(Id) ?? throw new EntiteIntrouvableException("Réservation", Id);
            return (r, string.IsNullOrEmpty(r.QrCodeData) ? null : s.QrCodes.GenererPng(r.QrCodeData, 8));
        });
        var ligne = LigneReservation.Depuis(reservation);
        PrixTotal = ligne.PrixTotal;
        Paye = ligne.Paye;
        Reste = ligne.Reste;
        QrCode = qr;
        Reservation = reservation;
        MontantSaisi = Reste > 0 ? Affichage.EcrireMontant(Reste) : null;
    });

    [RelayCommand]
    private async Task Modifier()
    {
        if (Reservation is null)
            return;
        var formulaire = new ModifierReservationViewModel(Metier, Reservation);
        if (await formulaire.PreparerAsync() && Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a modifié la réservation {Id}.", Session.Email, Id);
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Confirmer()
    {
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Reservations.ConfirmerReservationAsync(Id, Session.Id)),
                $"Réservation n°{Id} confirmée. Le QR code a été généré et l'e-mail de confirmation envoyé au client."))
        {
            Logger.LogInformation("{Utilisateur} a confirmé la réservation {Id}.", Session.Email, Id);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Annuler()
    {
        if (!Dialogues.Confirmer($"Annuler la réservation n°{Id} ? Les paiements reçus seront marqués comme remboursés.", "Annuler la réservation"))
            return;
        decimal rembourse = 0;
        if (await ExecuterAsync(async () =>
            {
                var dejaRembourse = CalculSejour.TotalRembourse(Reservation!);
                var annulee = await Metier.ExecuterAsync(s => s.Reservations.AnnulerReservationAsync(Id));
                rembourse = CalculSejour.TotalRembourse(annulee) - dejaRembourse;
            }))
        {
            Logger.LogInformation("{Utilisateur} a annulé la réservation {Id}.", Session.Email, Id);
            Notifications.Succes(rembourse > 0
                ? $"Réservation n°{Id} annulée. Montant à rembourser au client : {Affichage.Prix(rembourse)}."
                : $"Réservation n°{Id} annulée.");
            await ChargerAsync();
        }
    }

    /// <summary>Check-in : enregistre l'arrivée du client.</summary>
    [RelayCommand]
    private async Task Arrivee()
    {
        string message = string.Empty;
        if (await ExecuterAsync(async () =>
            {
                var (reservation, reste) = await Metier.ExecuterAsync(async s =>
                    (await s.Reservations.EnregistrerArriveeAsync(Id, Session.Id), await s.Paiements.CalculerSoldeRestantAsync(Id)));
                message = $"Arrivée enregistrée : {reservation.Client.Prenom} {reservation.Client.Nom}, chambre {reservation.Chambre.Numero}."
                          + (reste > 0 ? $" Attention : il reste {Affichage.Prix(reste)} à encaisser." : string.Empty);
            }))
        {
            Logger.LogInformation("{Utilisateur} a enregistré l'arrivée de la réservation {Id}.", Session.Email, Id);
            Notifications.Succes(message);
            await ChargerAsync();
        }
    }

    /// <summary>Check-out : le solde doit être réglé avant de clôturer le séjour.</summary>
    [RelayCommand]
    private async Task Depart()
    {
        var termine = false;
        await ExecuterAsync(async () =>
        {
            var reste = await Metier.ExecuterAsync(s => s.Paiements.CalculerSoldeRestantAsync(Id));
            if (reste > 0)
            {
                Notifications.Erreur($"Le client doit encore {Affichage.Prix(reste)} : enregistrez le paiement avant de clôturer le séjour.");
                return;
            }
            await Metier.ExecuterAsync(s => s.Reservations.TerminerReservationAsync(Id));
            termine = true;
        });
        if (termine)
        {
            Logger.LogInformation("{Utilisateur} a enregistré le départ de la réservation {Id}.", Session.Email, Id);
            Notifications.Succes($"Départ enregistré : le séjour n°{Id} est terminé.");
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Payer()
    {
        var montant = Affichage.LireMontant(MontantSaisi);
        if (montant is null or <= 0 or > 1_000_000)
        {
            Notifications.Erreur("Indiquez un montant valide, supérieur à zéro.");
            return;
        }
        var statut = PaiementRecu ? StatutPaiement.Paye : StatutPaiement.EnAttente;
        Paiement? enregistre = null;
        Reservation? apres = null;
        if (await ExecuterAsync(async () => (enregistre, apres) = await Metier.ExecuterAsync(async s =>
                (await s.Paiements.EnregistrerPaiementAsync(Id, montant.Value, ModePaiement, statut), await s.Reservations.ConsulterReservationAsync(Id)))))
        {
            Logger.LogInformation("{Utilisateur} a enregistré un paiement de {Montant} pour la réservation {Id}.", Session.Email, montant, Id);
            Notifications.Succes($"Paiement de {Affichage.Prix(enregistre!.Montant)} enregistré ({Libelles.De(enregistre.Statut).ToLowerInvariant()})."
                                 + (apres?.Statut == StatutReservation.Confirmee && PaiementRecu && Reservation?.Statut == StatutReservation.EnAttente
                                     ? " La réservation est confirmée." : string.Empty));
            await ChargerAsync();
        }
    }

    /// <summary>Virement reçu : le paiement en attente passe à « Payé ».</summary>
    [RelayCommand]
    private async Task ValiderPaiement(Paiement? paiement)
    {
        if (paiement is null)
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Paiements.ValiderPaiementAsync(paiement.Id)),
                $"Paiement de {Affichage.Prix(paiement.Montant)} validé."))
            await ChargerAsync();
    }

    [RelayCommand]
    private async Task PaiementEchoue(Paiement? paiement)
    {
        if (paiement is null || !Dialogues.Confirmer($"Marquer le paiement de {Affichage.Prix(paiement.Montant)} comme échoué ?"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Paiements.MarquerPaiementEchoueAsync(paiement.Id))))
        {
            Notifications.Erreur($"Paiement de {Affichage.Prix(paiement.Montant)} marqué comme échoué.");
            await ChargerAsync();
        }
    }

    /// <summary>Bon de réservation PDF avec le QR code.</summary>
    [RelayCommand]
    private Task TelechargerBon() => ExporterAsync($"bon-reservation-{Id:D6}.pdf", s => s.Documents.GenererBonReservationAsync(Id));

    /// <summary>Reçu PDF d'un paiement réussi ou remboursé.</summary>
    [RelayCommand]
    private Task TelechargerRecu(Paiement? paiement)
        => paiement is null ? Task.CompletedTask : ExporterAsync($"recu-paiement-{paiement.Id:D6}.pdf", s => s.Documents.GenererRecuPaiementAsync(paiement.Id));

    [RelayCommand]
    private Task OuvrirClient() => Reservation is null ? Task.CompletedTask : Navigation.AllerAsync<ClientDetailsViewModel>(p => p.Id = Reservation.ClientId);

    [RelayCommand]
    private Task OuvrirChambre() => Reservation is null ? Task.CompletedTask : Navigation.AllerAsync<ChambreDetailsViewModel>(p => p.Id = Reservation.ChambreId);
}
