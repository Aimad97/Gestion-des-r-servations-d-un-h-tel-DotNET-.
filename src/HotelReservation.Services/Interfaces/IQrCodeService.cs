namespace HotelReservation.Services.Interfaces;

/// <summary>« GenererQRCode » : image du QR code d'une réservation.</summary>
public interface IQrCodeService
{
    /// <summary>Image PNG du QR code contenant <paramref name="contenu"/>.</summary>
    byte[] GenererPng(string contenu, int pixelsParModule = 10);
}
