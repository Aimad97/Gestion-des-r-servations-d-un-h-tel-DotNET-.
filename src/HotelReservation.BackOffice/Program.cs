using System.Globalization;
using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.Data;
using HotelReservation.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHotelData(builder.Configuration);
builder.Services.AddHotelServices(builder.Configuration);

// Connexion du personnel par cookie (8 h, prolongée tant que l'employé est actif).
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Compte/Connexion";
        options.LogoutPath = "/Compte/Deconnexion";
        options.AccessDeniedPath = "/Compte/AccesRefuse";
        options.Cookie.Name = "HotelBackOffice";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = Securite.ValiderCookieAsync;
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Securite.Administrateur, p => p.RequireRole(Securite.Administrateur));

builder.Services.AddControllersWithViews(options =>
{
    // Tout le back office demande d'être connecté, sauf les actions marquées [AllowAnonymous].
    options.Filters.Add(new AuthorizeFilter(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<ErreursMetierFilter>();
    options.ModelBinderProviders.Insert(0, new DecimalModelBinderProvider());

    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    messages.SetMissingBindRequiredValueAccessor(champ => $"Le champ « {champ} » est obligatoire.");
    messages.SetAttemptedValueIsInvalidAccessor((valeur, champ) => $"La valeur « {valeur} » n'est pas valide pour « {champ} ».");
    messages.SetUnknownValueIsInvalidAccessor(champ => $"La valeur saisie pour « {champ} » n'est pas valide.");
    messages.SetValueIsInvalidAccessor(valeur => $"La valeur « {valeur} » n'est pas valide.");
    messages.SetValueMustBeANumberAccessor(champ => $"Le champ « {champ} » doit être un nombre.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "La valeur doit être un nombre.");
});

var app = builder.Build();

await InitialisationBase.InitialiserAsync(app.Services, app.Configuration, app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Affichage à la française : dates jj/mm/aaaa, montants en dirhams (voir Monnaie).
var francais = new CultureInfo("fr-FR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(francais),
    SupportedCultures = [francais],
    SupportedUICultures = [francais],
});

app.UseStatusCodePagesWithReExecute("/Home/Statut/{0}");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

/// <summary>Rend la classe Program visible pour d'éventuels tests d'intégration.</summary>
public partial class Program;
