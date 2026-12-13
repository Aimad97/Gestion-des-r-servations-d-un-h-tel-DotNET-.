using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HotelReservation.BackOffice.Infrastructure;

/// <summary>
/// Accepte « 12,50 » comme « 12.50 » : le navigateur envoie un point pour les champs numériques,
/// alors qu'un utilisateur français tape souvent une virgule.
/// </summary>
public class DecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext contexte)
    {
        var valeur = contexte.ValueProvider.GetValue(contexte.ModelName);
        if (valeur == ValueProviderResult.None)
            return Task.CompletedTask;

        contexte.ModelState.SetModelValue(contexte.ModelName, valeur);
        var texte = valeur.FirstValue?.Trim().Replace(" ", string.Empty).Replace(' '.ToString(), string.Empty).Replace(',', '.');

        if (string.IsNullOrEmpty(texte))
        {
            if (Nullable.GetUnderlyingType(contexte.ModelType) is null)
                contexte.ModelState.TryAddModelError(contexte.ModelName, "Ce montant est obligatoire.");
            else
                contexte.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        if (decimal.TryParse(texte, NumberStyles.Number, CultureInfo.InvariantCulture, out var nombre))
            contexte.Result = ModelBindingResult.Success(nombre);
        else
            contexte.ModelState.TryAddModelError(contexte.ModelName, $"« {valeur.FirstValue} » n'est pas un montant valide.");
        return Task.CompletedTask;
    }
}

public class DecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext contexte)
        => contexte.Metadata.UnderlyingOrModelType == typeof(decimal) ? new DecimalModelBinder() : null;
}
