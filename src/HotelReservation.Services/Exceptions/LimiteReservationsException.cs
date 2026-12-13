namespace HotelReservation.Services.Exceptions;

/// <summary>Le client a déjà trop de réservations en ligne non réglées.</summary>
public class LimiteReservationsException(string message) : RegleMetierException(message);
