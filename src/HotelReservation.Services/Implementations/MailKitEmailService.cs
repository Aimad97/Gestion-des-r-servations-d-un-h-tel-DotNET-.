using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace HotelReservation.Services.Implementations;

/// <summary>Envoi des e-mails par SMTP avec MailKit (paramètres dans la section « Email » de appsettings.json).</summary>
public class MailKitEmailService(IOptions<EmailOptions> options, ILogger<MailKitEmailService> logger) : IEmailService
{
    public async Task EnvoyerAsync(string destinataireEmail, string destinataireNom, string sujet, string corpsHtml)
    {
        var config = options.Value;

        var message = new MimeMessage();
        var expediteur = string.IsNullOrWhiteSpace(config.ExpediteurEmail) ? "reservations@hotel.local" : config.ExpediteurEmail;
        message.From.Add(new MailboxAddress(config.ExpediteurNom, expediteur));
        message.To.Add(new MailboxAddress(destinataireNom, destinataireEmail));
        message.Subject = sujet;
        message.Body = new BodyBuilder { HtmlBody = corpsHtml }.ToMessageBody();

        if (!config.Actif)
        {
            // Pas de serveur SMTP configuré : l'e-mail est enregistré dans un fichier .eml qu'on peut ouvrir.
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(documents))
                documents = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var dossier = string.IsNullOrWhiteSpace(config.DossierSimulation)
                ? Path.Combine(documents, "Hôtel Les Jardins - e-mails")
                : config.DossierSimulation;
            Directory.CreateDirectory(dossier);
            var nomFichier = $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{string.Concat(destinataireEmail.Split(Path.GetInvalidFileNameChars()))}_{Guid.NewGuid().ToString("N")[..6]}.eml";
            var chemin = Path.Combine(dossier, nomFichier);
            await message.WriteToAsync(chemin);
            logger.LogInformation("E-mail simulé (Email:Actif = false) : « {Sujet} » pour {Destinataire} enregistré dans {Fichier}.",
                sujet, destinataireEmail, chemin);
            return;
        }

        if (string.IsNullOrWhiteSpace(config.ServeurSmtp) || string.IsNullOrWhiteSpace(config.ExpediteurEmail))
            throw new InvalidOperationException(
                "Configuration e-mail incomplète : renseignez Email:ServeurSmtp et Email:ExpediteurEmail.");

        var securite = !config.UtiliserSsl ? SecureSocketOptions.None
            : config.Port == 465 ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(config.ServeurSmtp, config.Port, securite);
        if (!string.IsNullOrEmpty(config.NomUtilisateur))
            await smtp.AuthenticateAsync(config.NomUtilisateur, config.MotDePasse ?? string.Empty);
        // Depuis MailKit 5, le message est passé dans une « requête d'envoi ».
        await smtp.SendAsync(new SmtpSendRequest(message));
        await smtp.DisconnectAsync(true);

        logger.LogInformation("E-mail « {Sujet} » envoyé à {Destinataire}.", sujet, destinataireEmail);
    }
}
