namespace HotelReservation.Services.Options;

/// <summary>Paramètres SMTP, lus depuis la section « Email » de appsettings.json.</summary>
public class EmailOptions
{
    public const string Section = "Email";

    /// <summary>
    /// Faux : les e-mails ne partent pas par SMTP, ils sont enregistrés en fichiers .eml dans <see cref="DossierSimulation"/>
    /// (on peut les ouvrir avec Mail ou Outlook pour montrer la notification sans compte e-mail).
    /// </summary>
    public bool Actif { get; set; }

    /// <summary>Dossier des e-mails simulés ; vide = « Documents/Hôtel Les Jardins - e-mails ».</summary>
    public string? DossierSimulation { get; set; }

    public string ServeurSmtp { get; set; } = string.Empty;
    public int Port { get; set; } = 587;

    /// <summary>Vrai : connexion chiffrée STARTTLS (port 587) ou SSL (port 465).</summary>
    public bool UtiliserSsl { get; set; } = true;

    public string? NomUtilisateur { get; set; }
    public string? MotDePasse { get; set; }

    public string ExpediteurNom { get; set; } = "Hôtel - Réservations";
    public string ExpediteurEmail { get; set; } = string.Empty;
}
