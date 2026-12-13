namespace HotelReservation.Services.Exceptions;

/// <summary>Levée quand l'élément demandé (client, chambre, réservation...) n'existe pas.</summary>
public class EntiteIntrouvableException(string entite, int id)
    : Exception($"{entite} n°{id} introuvable.")
{
    public string Entite { get; } = entite;
    public int Id { get; } = id;
}
