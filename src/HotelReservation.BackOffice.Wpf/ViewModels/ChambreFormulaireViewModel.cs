using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Création ou modification d'une chambre (administrateurs).</summary>
public partial class ChambreFormulaireViewModel : FormulaireBase
{
    private readonly Chambre? _chambre;

    public ChambreFormulaireViewModel(Metier metier, Chambre? chambre = null) : base(metier)
    {
        _chambre = chambre;
        if (chambre is not null)
        {
            _numero = chambre.Numero;
            _etage = chambre.Etage;
            _typeChambreId = chambre.TypeChambreId;
            _estDisponible = chambre.EstDisponible;
        }
    }

    public override string Titre => _chambre is null ? "Nouvelle chambre" : $"Modifier la chambre {_chambre.Numero}";

    public List<Option<int?>> Types { get; private set; } = [];

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Le numéro est obligatoire.")]
    [StringLength(10, ErrorMessage = "10 caractères maximum.")]
    private string _numero = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "L'étage est obligatoire.")]
    [Range(-5, 200, ErrorMessage = "Étage invalide.")]
    private int? _etage = 1;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Choisissez un type de chambre.")]
    private int? _typeChambreId;

    [ObservableProperty]
    private bool _estDisponible = true;

    public async Task PreparerAsync()
    {
        var types = await Metier.ExecuterAsync(s => s.TypesChambre.ConsulterTypesAsync());
        Types = types.Select(t => new Option<int?>($"{t.Nom} — {Affichage.Prix(t.PrixParNuit)} / nuit, {t.Capacite} pers.", t.Id)).ToList();
        OnPropertyChanged(nameof(Types));
    }

    protected override async Task EnregistrerAsync()
    {
        var chambre = new Chambre
        {
            Id = _chambre?.Id ?? 0, Numero = Numero, Etage = Etage ?? 0, TypeChambreId = TypeChambreId ?? 0, EstDisponible = EstDisponible,
        };
        if (_chambre is null)
        {
            await Metier.ExecuterAsync(s => s.Chambres.AjouterChambreAsync(chambre));
            MessageSucces = $"La chambre {Numero.Trim()} a été créée.";
        }
        else
        {
            var sejours = await Metier.ExecuterAsync(async s =>
            {
                await s.Chambres.ModifierChambreAsync(chambre);
                return EstDisponible ? 0 : await s.Chambres.CompterSejoursPrevusAsync(chambre.Id);
            });
            MessageSucces = $"La chambre {Numero.Trim()} a été modifiée."
                            + (sejours > 0 ? $" Attention : {sejours} réservation(s) en cours ou à venir dans cette chambre. Pensez à changer ces clients de chambre." : string.Empty);
        }
    }
}
