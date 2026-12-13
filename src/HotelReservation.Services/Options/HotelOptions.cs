namespace HotelReservation.Services.Options;

/// <summary>Coordonnées de l'hôtel imprimées sur les reçus et bons de réservation (section « Hotel » de appsettings.json).</summary>
public class HotelOptions
{
    public const string Section = "Hotel";

    public string Nom { get; set; } = "Hôtel";
    public string Adresse { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
