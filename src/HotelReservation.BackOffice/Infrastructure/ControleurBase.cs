using HotelReservation.Services.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Infrastructure;

/// <summary>Outils communs aux contrôleurs du back office.</summary>
public abstract class ControleurBase : Controller
{
    /// <summary>Identifiant de l'employé connecté.</summary>
    protected int IdUtilisateur => User.IdUtilisateur() ?? throw new InvalidOperationException("Aucun utilisateur connecté.");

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
