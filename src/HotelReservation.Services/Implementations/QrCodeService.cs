using HotelReservation.Services.Interfaces;
using QRCoder;

namespace HotelReservation.Services.Implementations;

public class QrCodeService : IQrCodeService
{
    public byte[] GenererPng(string contenu, int pixelsParModule = 10)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contenu);
        using var generateur = new QRCodeGenerator();
        using var donnees = generateur.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(donnees).GetGraphic(pixelsParModule);
    }
}
