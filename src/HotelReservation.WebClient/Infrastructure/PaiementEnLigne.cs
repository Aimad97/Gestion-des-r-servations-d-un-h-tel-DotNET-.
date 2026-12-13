using System.Globalization;

namespace HotelReservation.WebClient.Infrastructure;

/// <summary>
/// Contrôles de la carte bancaire saisie sur la page de paiement. Le paiement en ligne est <b>simulé</b>
/// (projet pédagogique, aucun prestataire de paiement) : les données de la carte sont vérifiées puis oubliées,
/// elles ne sont ni enregistrées en base ni écrites dans les journaux.
/// </summary>
public static class PaiementEnLigne
{
    /// <summary>Garde seulement les chiffres (« 4242 4242 4242 4242 » → « 4242424242424242 »).</summary>
    public static string Chiffres(string? texte) => new((texte ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    /// <summary>Numéro de 13 à 19 chiffres dont la clé de Luhn est correcte.</summary>
    public static bool NumeroCarteValide(string? numero)
    {
        var chiffres = Chiffres(numero);
        if (chiffres.Length is < 13 or > 19 || (numero ?? string.Empty).Any(c => !char.IsAsciiDigit(c) && c != ' ' && c != '-'))
            return false;

        var somme = 0;
        for (var i = 0; i < chiffres.Length; i++)
        {
            var chiffre = chiffres[chiffres.Length - 1 - i] - '0';
            if (i % 2 == 1)
            {
                chiffre *= 2;
                if (chiffre > 9)
                    chiffre -= 9;
            }
            somme += chiffre;
        }
        return somme % 10 == 0;
    }

    /// <summary>Date « MM/AA » qui n'est pas encore passée (la carte reste valable jusqu'à la fin du mois indiqué).</summary>
    public static bool ExpirationValide(string? expiration, DateTime aujourdhui)
    {
        var texte = (expiration ?? string.Empty).Replace(" ", string.Empty);
        if (!DateTime.TryParseExact(texte, ["MM/yy", "MM/yyyy", "M/yy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return false;
        var finDuMois = new DateTime(date.Year, date.Month, 1).AddMonths(1);
        return finDuMois > aujourdhui.Date && date.Year <= aujourdhui.Year + 20;
    }

    public static bool CryptogrammeValide(string? cryptogramme)
        => cryptogramme is { Length: 3 or 4 } && cryptogramme.All(char.IsAsciiDigit);

    /// <summary>« •••• 4242 », pour rappeler au client la carte utilisée sans réafficher le numéro.</summary>
    public static string Masquer(string? numero)
    {
        var chiffres = Chiffres(numero);
        return chiffres.Length >= 4 ? $"•••• {chiffres[^4..]}" : "••••";
    }
}
