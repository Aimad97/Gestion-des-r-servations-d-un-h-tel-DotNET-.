namespace HotelReservation.Services.Options;

/// <summary>Paramètres SMTP, lus depuis la section « Email » de appsettings.json.</summary>
public class EmailOptions
{
    public const string Section = "Email";

    /// <summary>Faux : les e-mails ne sont pas envoyés, seulement écrits dans les logs (pratique en développement).</summary>
    public bool Actif { get; set; }

    public string ServeurSmtp { get; set; } = string.Empty;
    public int Port { get; set; } = 587;

    /// <summary>Vrai : connexion chiffrée STARTTLS (port 587) ou SSL (port 465).</summary>
    public bool UtiliserSsl { get; set; } = true;

    public string? NomUtilisateur { get; set; }
    public string? MotDePasse { get; set; }

    public string ExpediteurNom { get; set; } = "Hôtel - Réservations";
    public string ExpediteurEmail { get; set; } = string.Empty;
}
