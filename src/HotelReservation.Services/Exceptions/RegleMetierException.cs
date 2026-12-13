namespace HotelReservation.Services.Exceptions;

/// <summary>
/// Levée quand une règle métier est violée (chevauchement de dates, mot de passe trop faible...).
/// Le message est en français et peut être affiché tel quel à l'utilisateur.
/// </summary>
public class RegleMetierException(string message) : Exception(message);
