using System.Globalization;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Models;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelReservation.WebClient.Infrastructure;

/// <summary>Petits outils d'affichage pour les vues du site (montants, dates, badges de statut).</summary>
public static class Affichage
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static string Prix(decimal montant) => Monnaie.Formater(montant);

    /// <summary>Prix sans centimes quand ils sont nuls (« 90 DH » plutôt que « 90,00 DH »).</summary>
    public static string PrixCourt(decimal montant)
        => Monnaie.FormaterCourt(montant);

    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy", Francais);

    /// <summary>« lundi 14 décembre 2026 ».</summary>
    public static string DateLongue(DateTime date) => date.ToString("dddd d MMMM yyyy", Francais);

    /// <summary>« lun. 14 déc. ».</summary>
    public static string DateCourte(DateTime date) => date.ToString("ddd d MMM", Francais);

    /// <summary>Date enregistrée en UTC (création, paiement) affichée à l'heure locale du serveur.</summary>
    public static string DateHeure(DateTime utc)
        => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy à HH:mm", Francais);

    /// <summary>Valeur d'un champ &lt;input type="date"&gt;.</summary>
    public static string PourChampDate(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    public static string Nuits(int nombre) => nombre > 1 ? $"{nombre} nuits" : $"{nombre} nuit";

    public static string Personnes(int nombre) => nombre > 1 ? $"{nombre} personnes" : $"{nombre} personne";

    /// <summary>Numéro affiché au client et imprimé sur le bon (« RES-000042 »).</summary>
    public static string Numero(Reservation reservation) => $"RES-{reservation.Id:D6}";

    public static IHtmlContent Badge(StatutReservation statut) => CreerBadge(Libelles.De(statut), statut switch
    {
        StatutReservation.EnAttente => "text-bg-warning",
        StatutReservation.Confirmee => "text-bg-success",
        StatutReservation.Terminee => "text-bg-secondary",
        _ => "text-bg-danger",
    });

    public static IHtmlContent Badge(StatutPaiement statut) => CreerBadge(Libelles.De(statut), statut switch
    {
        StatutPaiement.Paye => "text-bg-success",
        StatutPaiement.EnAttente => "text-bg-warning",
        StatutPaiement.Rembourse => "text-bg-info",
        _ => "text-bg-danger",
    });

    /// <summary>Teinte de la vignette d'un type de chambre sans photo (toujours la même pour un même nom).</summary>
    public static int Teinte(string nom)
    {
        var somme = 0;
        foreach (var c in nom)
            somme = (somme * 31 + c) % 360;
        return somme;
    }

    private static IHtmlContent CreerBadge(string texte, string classe)
    {
        var badge = new TagBuilder("span");
        badge.AddCssClass("badge rounded-pill " + classe);
        badge.InnerHtml.Append(texte);
        return badge;
    }
}
