using HotelReservation.Services.Implementations;
using HotelReservation.Services.Options;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;

namespace HotelReservation.Services.Tests;

/// <summary>Sans serveur SMTP (Email:Actif = false), l'e-mail est enregistré dans un fichier .eml.</summary>
public class EmailSimuleTests
{
    [Fact]
    public async Task EmailDesactive_EstEnregistreEnFichierEml()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "emails-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var service = new MailKitEmailService(
                Microsoft.Extensions.Options.Options.Create(new EmailOptions { Actif = false, DossierSimulation = dossier }),
                NullLogger<MailKitEmailService>.Instance);

            await service.EnvoyerAsync("sara@exemple.ma", "Sara Alaoui", "Votre réservation RES-000001 est confirmée", "<p>Bonjour Sara</p>");

            var fichier = Assert.Single(Directory.GetFiles(dossier, "*.eml"));
            var message = await MimeMessage.LoadAsync(fichier);
            Assert.Equal("Votre réservation RES-000001 est confirmée", message.Subject);
            Assert.Equal("sara@exemple.ma", message.To.Mailboxes.Single().Address);
            Assert.Contains("Bonjour Sara", message.HtmlBody);
        }
        finally
        {
            if (Directory.Exists(dossier))
                Directory.Delete(dossier, recursive: true);
        }
    }
}
