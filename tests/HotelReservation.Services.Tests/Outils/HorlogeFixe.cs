namespace HotelReservation.Services.Tests.Outils;

/// <summary>Horloge figée pour que « aujourd'hui » soit le même à chaque exécution des tests.</summary>
public sealed class HorlogeFixe(DateTimeOffset maintenant) : TimeProvider
{
    public DateTimeOffset Maintenant { get; set; } = maintenant;

    public override DateTimeOffset GetUtcNow() => Maintenant;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
