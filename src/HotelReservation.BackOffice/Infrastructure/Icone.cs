using Microsoft.AspNetCore.Html;

namespace HotelReservation.BackOffice.Infrastructure;

/// <summary>
/// Icônes du back office (SVG 24×24) : elles prennent la couleur du texte et s'affichent pareil sur tous les postes,
/// contrairement aux emojis. Elles sont décoratives : le bouton ou le lien doit garder un texte ou un aria-label.
/// </summary>
public static class Icone
{
    private static readonly Dictionary<string, string> Traces = new()
    {
        ["accueil"] = "<rect x='3.5' y='3.5' width='7' height='7' rx='1.5'/><rect x='13.5' y='3.5' width='7' height='7' rx='1.5'/><rect x='3.5' y='13.5' width='7' height='7' rx='1.5'/><rect x='13.5' y='13.5' width='7' height='7' rx='1.5'/>",
        ["calendrier"] = "<rect x='3.5' y='5' width='17' height='15.5' rx='2.5'/><path d='M3.5 10h17M8 3v4M16 3v4M8.5 15l2.2 2.2 4.3-4.4'/>",
        ["reception"] = "<path d='M4 8V5.5A1.5 1.5 0 0 1 5.5 4H8M16 4h2.5A1.5 1.5 0 0 1 20 5.5V8M20 16v2.5a1.5 1.5 0 0 1-1.5 1.5H16M8 20H5.5A1.5 1.5 0 0 1 4 18.5V16'/><rect x='8' y='8' width='3' height='3'/><path d='M14 8h2v2M8 14h2v2M14 13v3h2'/>",
        ["clients"] = "<circle cx='9' cy='8' r='3.5'/><path d='M2.5 20c.4-3.8 2.9-6 6.5-6s6.1 2.2 6.5 6M15.5 4.8a3.5 3.5 0 0 1 0 6.4M18 14.6c2 .8 3.2 2.7 3.5 5.4'/>",
        ["paiement"] = "<rect x='3' y='5.5' width='18' height='13' rx='2.5'/><path d='M3 10h18M7 14.5h3.5'/>",
        ["lit"] = "<path d='M3 19V6M3 16h18M21 19v-5a3 3 0 0 0-3-3h-7v5'/><circle cx='7' cy='11.5' r='1.8'/>",
        ["types"] = "<path d='M12 3.5 3.5 8l8.5 4.5L20.5 8 12 3.5ZM3.5 12l8.5 4.5 8.5-4.5M3.5 16l8.5 4.5 8.5-4.5'/>",
        ["personnel"] = "<rect x='4' y='4' width='16' height='16.5' rx='2.5'/><circle cx='12' cy='10.5' r='2.5'/><path d='M7.500 17.500c.6-2 2.200-3 4.500-3s3.900 1 4.500 3'/>",
        ["cloche"] = "<path d='M6 16.5V11a6 6 0 0 1 12 0v5.5l1.500 1.500h-15L6 16.500ZM10 20.500h4'/>",
        ["recherche"] = "<circle cx='11' cy='11' r='6.5'/><path d='m16 16 4.5 4.5'/>",
        ["plus"] = "<path d='M12 5v14M5 12h14'/>",
        ["fermer"] = "<path d='m6 6 12 12M18 6 6 18'/>",
        ["valider"] = "<path d='m5 12.5 4.500 4.500L19 7.500'/>",
        ["arrivee"] = "<path d='M14 4h4a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-4M4 12h11M11 8l4 4-4 4'/>",
        ["depart"] = "<path d='M10 4H6a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h4M9 12h11M16 8l4 4-4 4'/>",
        ["attente"] = "<circle cx='12' cy='12' r='8.5'/><path d='M12 7.5V12l3 2'/>",
        ["telecharger"] = "<path d='M12 4v11M7.500 11l4.500 4.500 4.500-4.500M4 20h16'/>",
        ["document"] = "<path d='M6 3.500h8l4.500 4.500v12.500H6V3.500ZM14 3.500V8h4.500M9 12.500h6M9 16h6'/>",
        ["remboursement"] = "<path d='M8.500 5 4 9.500 8.500 14M4 9.500h10a5 5 0 0 1 0 10h-3'/>",
        ["attention"] = "<path d='M12 4 2.800 19.500h18.400L12 4ZM12 10v4.500M12 17v.1'/>",
        ["email"] = "<rect x='3' y='5' width='18' height='14' rx='2.5'/><path d='m4 7.500 8 6 8-6'/>",
        ["annulation"] = "<circle cx='12' cy='12' r='8.5'/><path d='m9 9 6 6M15 9l-6 6'/>",
        ["cle"] = "<circle cx='8' cy='15.5' r='4'/><path d='m11 12.500 8.500-8.500M16 7.500l2.500 2.500'/>",
        ["menu"] = "<path d='M4 7h16M4 12h16M4 17h16'/>",
        ["hotel"] = "<path d='M5 20.500V5a1.500 1.500 0 0 1 1.500-1.500h11A1.500 1.500 0 0 1 19 5v15.500M3 20.500h18M10 20.500v-4h4v4M9 7.500h1.500M13.500 7.500H15M9 11.500h1.500M13.500 11.500H15'/>",
    };

    public static IHtmlContent Svg(string nom)
        => new HtmlString($"<svg class=\"icone\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">{Traces[nom]}</svg>");
}
