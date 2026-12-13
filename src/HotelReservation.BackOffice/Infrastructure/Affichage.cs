using System.Globalization;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Models;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelReservation.BackOffice.Infrastructure;

/// <summary>Petits outils d'affichage pour les vues (badges de statut, montants, dates, listes déroulantes).</summary>
public static class Affichage
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static string Prix(decimal montant) => Monnaie.Formater(montant);

    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy", Francais);

    /// <summary>Date enregistrée en UTC (création, paiement, alerte) affichée à l'heure locale du serveur.</summary>
    public static string DateHeure(DateTime utc)
        => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy HH:mm", Francais);

    /// <summary>Valeur d'un champ &lt;input type="date"&gt;.</summary>
    public static string PourChampDate(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    public static IHtmlContent Badge(StatutReservation statut) => CreerBadge(Libelles.De(statut), statut switch
    {
        StatutReservation.EnAttente => "statut-attente",
        StatutReservation.Confirmee => "statut-ok",
        StatutReservation.Terminee => "statut-neutre",
        _ => "statut-erreur",
    });

    public static IHtmlContent Badge(StatutPaiement statut) => CreerBadge(Libelles.De(statut), statut switch
    {
        StatutPaiement.Paye => "statut-ok",
        StatutPaiement.EnAttente => "statut-attente",
        StatutPaiement.Rembourse => "statut-neutre",
        _ => "statut-erreur",
    });

    public static IHtmlContent Badge(RoleUtilisateur role)
        => CreerBadge(Libelles.De(role), role == RoleUtilisateur.Administrateur ? "statut-fort" : "statut-neutre");

    /// <summary>« Yassine Ait El Gazzar » donne « YA ».</summary>
    public static string Initiales(string? nomComplet)
        => string.Concat((nomComplet ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(m => char.ToUpper(m[0], Francais)));

    /// <summary>Icône d'une alerte, en rouge quand elle signale un problème.</summary>
    public static IHtmlContent IconeAlerte(string type)
    {
        var cadre = new TagBuilder("span");
        cadre.AddCssClass("alerte-icone");
        if (type is TypesAlerte.ReservationAnnulee or TypesAlerte.PaiementEchoue or TypesAlerte.EchecEmail)
            cadre.AddCssClass("probleme");
        cadre.InnerHtml.AppendHtml(Icone.Svg(NomIconeAlerte(type)));
        return cadre;
    }

    private static string NomIconeAlerte(string type) => type switch
    {
        TypesAlerte.NouvelleReservation => "calendrier",
        TypesAlerte.ReservationAnnulee => "annulation",
        TypesAlerte.PaiementRecu => "paiement",
        TypesAlerte.Remboursement => "remboursement",
        TypesAlerte.PaiementEchoue => "attention",
        TypesAlerte.EchecEmail => "email",
        TypesAlerte.ArriveeClient => "arrivee",
        TypesAlerte.DepartClient => "depart",
        _ => "cloche",
    };

    /// <summary>Liste déroulante des valeurs d'une énumération avec leur libellé français.</summary>
    public static IEnumerable<SelectListItem> Options<TEnum>(Func<TEnum, string> libelle, TEnum? selection = null) where TEnum : struct, Enum
        => Enum.GetValues<TEnum>().Select(v => new SelectListItem(libelle(v), v.ToString(), selection.HasValue && selection.Value.Equals(v)));

    private static IHtmlContent CreerBadge(string texte, string classe)
    {
        var badge = new TagBuilder("span");
        badge.AddCssClass("statut " + classe);
        badge.InnerHtml.Append(texte);
        return badge;
    }
}
