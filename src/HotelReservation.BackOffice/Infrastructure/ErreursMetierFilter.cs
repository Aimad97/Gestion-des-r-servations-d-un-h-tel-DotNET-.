using HotelReservation.Services.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace HotelReservation.BackOffice.Infrastructure;

/// <summary>
/// Filet de sécurité pour les exceptions de la couche métier qui ne sont pas traitées dans le contrôleur :
/// élément introuvable → page 404 ; règle métier violée → message d'erreur et retour à la page précédente.
/// </summary>
public class ErreursMetierFilter(ITempDataDictionaryFactory tempDataFactory) : IExceptionFilter
{
    public void OnException(ExceptionContext contexte)
    {
        switch (contexte.Exception)
        {
            case EntiteIntrouvableException introuvable:
                contexte.Result = new ViewResult
                {
                    ViewName = "Introuvable",
                    StatusCode = StatusCodes.Status404NotFound,
                    ViewData = new ViewDataDictionary(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), contexte.ModelState)
                    {
                        ["Message"] = introuvable.Message,
                    },
                };
                contexte.ExceptionHandled = true;
                break;

            case RegleMetierException regle:
                tempDataFactory.GetTempData(contexte.HttpContext)[Messages.Erreur] = regle.Message;
                var precedente = contexte.HttpContext.Request.Headers.Referer.ToString();
                contexte.Result = Uri.TryCreate(precedente, UriKind.Absolute, out var uri) && uri.Host == contexte.HttpContext.Request.Host.Host
                    ? new RedirectResult(uri.PathAndQuery)
                    : new RedirectToActionResult("Index", "Home", null);
                contexte.ExceptionHandled = true;
                break;
        }
    }
}

/// <summary>Clés TempData des messages affichés en haut de page.</summary>
public static class Messages
{
    public const string Succes = "MessageSucces";
    public const string Erreur = "MessageErreur";
}
