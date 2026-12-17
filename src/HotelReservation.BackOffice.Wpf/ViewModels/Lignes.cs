using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Implementations;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Ligne d'une liste de réservations, avec les montants calculés. Les noms de propriétés servent de clés de tri.</summary>
public record LigneReservation(Reservation Reservation, decimal PrixTotal, decimal Paye)
{
    public static LigneReservation Depuis(Reservation r)
        => new(r, CalculSejour.CalculerPrixTotal(r), r.Paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant));

    public int Id => Reservation.Id;
    public string Client => $"{Reservation.Client.Prenom} {Reservation.Client.Nom}";
    public string EmailClient => Reservation.Client.Email;
    public string Chambre => Reservation.Chambre.Numero;
    public string TypeChambre => Reservation.Chambre.TypeChambre?.Nom ?? string.Empty;
    public DateTime DateDebut => Reservation.DateDebut;
    public DateTime DateFin => Reservation.DateFin;
    public StatutReservation Statut => Reservation.Statut;
    public decimal Reste => Reservation.Statut == StatutReservation.Annulee ? 0 : Math.Max(PrixTotal - Paye, 0);
    public bool Arrive => Reservation.DateArrivee is not null;
}

public record LigneClient(Client Client, int NombreReservations)
{
    public int Id => Client.Id;
    public string Nom => $"{Client.Nom} {Client.Prenom}";
    public string Email => Client.Email;
    public string? Telephone => Client.Telephone;
    public DateTime DateInscription => Client.DateInscription;
}

public record LigneChambre(Chambre Chambre, bool OccupeeCeSoir)
{
    public int Id => Chambre.Id;
    public string Numero => Chambre.Numero;
    public int Etage => Chambre.Etage;
    public string Type => Chambre.TypeChambre?.Nom ?? string.Empty;
    public decimal Prix => Chambre.TypeChambre?.PrixParNuit ?? 0;
    public bool EstDisponible => Chambre.EstDisponible;
    public string Etat => Chambre.EstDisponible ? "En service" : "Hors service";
    public string CeSoir => OccupeeCeSoir ? "Occupée" : Chambre.EstDisponible ? "Libre" : "—";

    /// <summary>Numéro trié comme un nombre (« 101 » avant « 1001 »).</summary>
    public (int, string) NumeroTri => (int.TryParse(Chambre.Numero, out var n) ? n : int.MaxValue, Chambre.Numero);
}

public record LigneTypeChambre(TypeChambre Type, int NombreChambres)
{
    public int Id => Type.Id;
    public string Nom => Type.Nom;
    public string? Description => Type.Description;
    public decimal Prix => Type.PrixParNuit;
    public int Capacite => Type.Capacite;
}
