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

        if (!config.Actif)
        {
            logger.LogInformation(
                "Envoi d'e-mails désactivé (Email:Actif = false) : « {Sujet} » non envoyé à {Destinataire}.",
                sujet, destinataireEmail);
            return;
        }

        if (string.IsNullOrWhiteSpace(config.ServeurSmtp) || string.IsNullOrWhiteSpace(config.ExpediteurEmail))
            throw new InvalidOperationException(
                "Configuration e-mail incomplète : renseignez Email:ServeurSmtp et Email:ExpediteurEmail.");

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.ExpediteurNom, config.ExpediteurEmail));
        message.To.Add(new MailboxAddress(destinataireNom, destinataireEmail));
        message.Subject = sujet;
        message.Body = new BodyBuilder { HtmlBody = corpsHtml }.ToMessageBody();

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
