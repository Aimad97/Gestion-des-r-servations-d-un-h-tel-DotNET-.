using HotelReservation.Services.Interfaces;

namespace HotelReservation.Services.Tests.Outils;

/// <summary>Remplace le serveur SMTP : garde les e-mails en mémoire, ou simule une panne.</summary>
public sealed class FauxEmailService : IEmailService
{
    public List<(string Destinataire, string Sujet, string Corps)> Envoyes { get; } = [];

    public bool SimulerPanne { get; set; }

    public Task EnvoyerAsync(string destinataireEmail, string destinataireNom, string sujet, string corpsHtml)
    {
        if (SimulerPanne)
            throw new InvalidOperationException("Serveur SMTP injoignable");
        Envoyes.Add((destinataireEmail, sujet, corpsHtml));
        return Task.CompletedTask;
    }
}
