namespace HotelReservation.Services.Interfaces;

public interface IEmailService
{
    Task EnvoyerAsync(string destinataireEmail, string destinataireNom, string sujet, string corpsHtml);
}
