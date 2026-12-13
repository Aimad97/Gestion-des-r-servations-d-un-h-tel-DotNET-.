using HotelReservation.Data.Enums;

namespace HotelReservation.Services.Models;

/// <summary>Libellés français des énumérations, pour l'affichage (pages web, PDF, Excel).</summary>
public static class Libelles
{
    public static string De(StatutReservation statut) => statut switch
    {
        StatutReservation.EnAttente => "En attente",
        StatutReservation.Confirmee => "Confirmée",
        StatutReservation.Terminee => "Terminée",
        StatutReservation.Annulee => "Annulée",
        _ => statut.ToString(),
    };

    public static string De(StatutPaiement statut) => statut switch
    {
        StatutPaiement.EnAttente => "En attente",
        StatutPaiement.Paye => "Payé",
        StatutPaiement.Echoue => "Échoué",
        StatutPaiement.Rembourse => "Remboursé",
        _ => statut.ToString(),
    };

    public static string De(ModePaiement mode) => mode switch
    {
        ModePaiement.Especes => "Espèces",
        ModePaiement.CarteBancaire => "Carte bancaire",
        ModePaiement.Virement => "Virement",
        _ => mode.ToString(),
    };

    public static string De(RoleUtilisateur role) => role switch
    {
        RoleUtilisateur.Administrateur => "Administrateur",
        RoleUtilisateur.Employe => "Réceptionniste",
        _ => role.ToString(),
    };

    /// <summary>Libellé d'un type d'alerte (<see cref="TypesAlerte"/>).</summary>
    public static string DeTypeAlerte(string type) => type switch
    {
        TypesAlerte.NouvelleReservation => "Nouvelle réservation",
        TypesAlerte.ReservationAnnulee => "Réservation annulée",
        TypesAlerte.PaiementRecu => "Paiement reçu",
        TypesAlerte.Remboursement => "Remboursement",
        TypesAlerte.PaiementEchoue => "Paiement échoué",
        TypesAlerte.EchecEmail => "E-mail non envoyé",
        TypesAlerte.ArriveeClient => "Arrivée",
        TypesAlerte.DepartClient => "Départ",
        _ => type,
    };
}
