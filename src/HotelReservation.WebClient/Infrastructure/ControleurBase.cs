using HotelReservation.Services.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.WebClient.Infrastructure;

/// <summary>Outils communs aux contrôleurs du site client.</summary>
public abstract class ControleurBase : Controller
{
    /// <summary>Identifiant du client connecté.</summary>
    protected int IdClient => User.IdClient() ?? throw new InvalidOperationException("Aucun client connecté.");

    protected void Succes(string message) => TempData[Messages.Succes] = message;

    protected void Erreur(string message) => TempData[Messages.Erreur] = message;

    /// <summary>
    /// Exécute une action métier ; si une règle est violée, son message est ajouté au formulaire
    /// pour être affiché au-dessus des champs. Renvoie vrai si l'action a réussi.
    /// </summary>
    protected async Task<bool> EssayerAsync(Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (RegleMetierException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return false;
        }
    }
}
