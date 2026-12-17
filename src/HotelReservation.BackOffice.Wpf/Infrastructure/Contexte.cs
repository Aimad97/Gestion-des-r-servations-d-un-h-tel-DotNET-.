using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>Outils communs à tous les écrans, injectés en une seule fois.</summary>
public record Contexte(
    Metier Metier,
    Navigation Navigation,
    Notifications Notifications,
    IDialogues Dialogues,
    SessionUtilisateur Session,
    TimeProvider Horloge,
    ILoggerFactory Journaux)
{
    public DateTime Aujourdhui => Horloge.GetLocalNow().Date;
}
