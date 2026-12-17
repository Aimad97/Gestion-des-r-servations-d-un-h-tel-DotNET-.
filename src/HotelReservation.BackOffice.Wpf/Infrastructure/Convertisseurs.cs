using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>Libellé français d'un statut, d'un mode de paiement, d'un rôle ou d'un type d'alerte.</summary>
public class LibelleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        StatutReservation s => Libelles.De(s),
        StatutPaiement s => Libelles.De(s),
        ModePaiement m => Libelles.De(m),
        RoleUtilisateur r => Libelles.De(r),
        string type => Libelles.DeTypeAlerte(type),
        null => string.Empty,
        _ => value.ToString() ?? string.Empty,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Couleurs des badges de statut. ConverterParameter = « texte » pour la couleur du texte, sinon le fond.</summary>
public class TonConverter : IValueConverter
{
    private static readonly Dictionary<string, (Brush Fond, Brush Texte)> Tons = new()
    {
        ["ok"] = (Pinceau("#CDF3E1"), Pinceau("#0D4D36")),
        ["attente"] = (Pinceau("#FDF0CC"), Pinceau("#7D5200")),
        ["neutre"] = (Pinceau("#E9EEEB"), Pinceau("#56655E")),
        ["erreur"] = (Pinceau("#FDE6E3"), Pinceau("#B3312C")),
        ["fort"] = (Pinceau("#DCF36F"), Pinceau("#15231D")),
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var ton = value switch
        {
            StatutReservation.EnAttente => "attente",
            StatutReservation.Confirmee => "ok",
            StatutReservation.Terminee => "neutre",
            StatutReservation => "erreur",
            StatutPaiement.Paye => "ok",
            StatutPaiement.EnAttente => "attente",
            StatutPaiement.Rembourse => "neutre",
            StatutPaiement => "erreur",
            RoleUtilisateur.Administrateur => "fort",
            RoleUtilisateur => "neutre",
            bool b => b ? "ok" : "erreur",
            TypesAlerte.ReservationAnnulee or TypesAlerte.PaiementEchoue or TypesAlerte.EchecEmail => "erreur",
            string => "ok",
            _ => "neutre",
        };
        return "texte".Equals(parameter) ? Tons[ton].Texte : Tons[ton].Fond;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;

    private static SolidColorBrush Pinceau(string couleur)
    {
        var pinceau = (SolidColorBrush)new BrushConverter().ConvertFromString(couleur)!;
        pinceau.Freeze();
        return pinceau;
    }
}

/// <summary>Montant en dirhams.</summary>
public class PrixConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is decimal montant ? Affichage.Prix(montant) : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Date jj/mm/aaaa ; ConverterParameter = « heure » pour une date UTC affichée à l'heure locale.</summary>
public class DateConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        DateTime date when "heure".Equals(parameter) => Affichage.DateHeure(date),
        DateTime date => Affichage.Date(date),
        _ => string.Empty,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>
/// Visibilité : vrai, non nul, nombre différent de zéro ou texte non vide = visible.
/// ConverterParameter = « inverse » pour l'inverse.
/// </summary>
public class VisibiliteConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value switch
        {
            _ when value == DependencyProperty.UnsetValue => false,
            bool b => b,
            int n => n != 0,
            string s => !string.IsNullOrWhiteSpace(s),
            System.Collections.ICollection c => c.Count > 0,
            null => false,
            _ => true,
        };
        if ("inverse".Equals(parameter))
            visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

/// <summary>Image PNG (QR code) en mémoire vers une image WPF.</summary>
public class ImagePngConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not byte[] { Length: > 0 } octets)
            return null;
        var image = new BitmapImage();
        using var flux = new MemoryStream(octets);
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = flux;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Nombre vers largeur proportionnelle (« * ») d'une colonne de grille.</summary>
public class EtoileConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => new GridLength(System.Convert.ToDouble(value ?? 0, CultureInfo.InvariantCulture), GridUnitType.Star);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Taux entre 0 et 1 vers une hauteur en pixels (ConverterParameter = hauteur maximale).</summary>
public class HauteurConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var maximum = double.Parse(parameter?.ToString() ?? "100", CultureInfo.InvariantCulture);
        var taux = System.Convert.ToDouble(value ?? 0, CultureInfo.InvariantCulture);
        return Math.Max(2, Math.Clamp(taux, 0, 1) * maximum);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}
