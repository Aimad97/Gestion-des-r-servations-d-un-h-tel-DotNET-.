using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using HotelReservation.Data;
using HotelReservation.Services;
using HotelReservation.WebClient.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Garde les accents tels quels dans le HTML (« é » plutôt que « &#xE9; »), le texte reste encodé contre les injections.
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(
    options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// Fichiers logs : un fichier par jour dans le dossier « logs » du site (la console continue d'afficher les messages).
builder.Services.AddSerilog((_, journal) => journal
    .ReadFrom.Configuration(builder.Configuration)
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.File(
        Path.Combine(builder.Environment.ContentRootPath, "logs", "site-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 31,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}"),
    writeToProviders: true);

builder.Services.AddHotelData(builder.Configuration);
builder.Services.AddHotelServices(builder.Configuration);

// Connexion des clients par cookie (distinct de celui du back office).
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Compte/Connexion";
        options.LogoutPath = "/Compte/Deconnexion";
        options.AccessDeniedPath = "/Compte/Connexion";
        options.Cookie.Name = "HotelClient";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = SecuriteClient.ValiderCookieAsync;
    });
builder.Services.AddAuthorization();

builder.Services.AddControllersWithViews(options =>
{
    // Le site est public : seules les pages marquées [Authorize] (réservations, compte) demandent d'être connecté.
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

/// <summary>Rend la classe Program visible pour les tests d'intégration (WebApplicationFactory).</summary>
public partial class Program;
