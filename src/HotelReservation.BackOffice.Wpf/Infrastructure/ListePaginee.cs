using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>Liste triable (clic sur un en-tête de colonne).</summary>
public interface ITriable
{
    string? CleTri { get; }
    bool Croissant { get; }
    void Trier(string cle);
}

/// <summary>
/// Liste affichée dans une grille avec filtrage, tri et pagination (exigence du cahier des charges).
/// Les filtres « lourds » (statut, dates, texte) sont appliqués par la couche Services ;
/// cette classe applique le filtre local éventuel, trie puis découpe en pages.
/// </summary>
public partial class ListePaginee<T> : ObservableObject, ITriable
{
    private readonly Dictionary<string, Func<T, object?>> _clesTri;
    private List<T> _tous = [];
    private List<T> _filtres = [];

    public ListePaginee(Dictionary<string, Func<T, object?>> clesTri, string? triParDefaut = null, bool croissant = true, int taillePage = 15)
    {
        _clesTri = clesTri;
        CleTri = triParDefaut;
        Croissant = croissant;
        _taillePage = taillePage;
    }

    public ObservableCollection<T> Elements { get; } = [];

    public int[] TaillesPossibles { get; } = [10, 15, 25, 50, 100];

    /// <summary>Filtre local facultatif (en plus des critères envoyés aux Services).</summary>
    public Func<T, bool>? Filtre { get; set; }

    public string? CleTri { get; private set; }
    public bool Croissant { get; private set; }

    private int _page = 1;

    /// <summary>Page affichée (à partir de 1).</summary>
    public int Page
    {
        get => _page;
        set
        {
            var page = Math.Clamp(value, 1, NombrePages);
            if (SetProperty(ref _page, page))
                Afficher();
        }
    }

    [ObservableProperty]
    private int _taillePage;

    public int Total => _filtres.Count;
    public int NombrePages => Math.Max(1, (int)Math.Ceiling(_filtres.Count / (double)TaillePage));
    public bool EstVide => _filtres.Count == 0;
    public IReadOnlyList<T> Tous => _tous;
    public IReadOnlyList<T> Filtres => _filtres;

    public string TextePage => $"Page {Page} / {NombrePages}";

    public string Resume => Total == 0
        ? "Aucun résultat"
        : $"{(Page - 1) * TaillePage + 1}–{Math.Min(Page * TaillePage, Total)} sur {Total}";

    /// <summary>Remplace les données (après un rechargement). La page courante est conservée si elle existe encore.</summary>
    public void Charger(IEnumerable<T> elements, bool garderPage = true)
    {
        _tous = elements.ToList();
        if (!garderPage)
            _page = 1;
        Actualiser();
    }

    /// <summary>Réapplique filtre local et tri (après un changement du filtre local).</summary>
    public void Actualiser()
    {
        IEnumerable<T> resultat = Filtre is null ? _tous : _tous.Where(Filtre);
        if (CleTri is not null && _clesTri.TryGetValue(CleTri, out var cle))
            resultat = Croissant ? resultat.OrderBy(cle, ComparateurAffichage.Instance) : resultat.OrderByDescending(cle, ComparateurAffichage.Instance);
        _filtres = resultat.ToList();

        if (_page > NombrePages)
            _page = NombrePages;
        Afficher();
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(NombrePages));
        OnPropertyChanged(nameof(EstVide));
        OnPropertyChanged(nameof(Page));
    }

    public void Trier(string cle)
    {
        if (!_clesTri.ContainsKey(cle))
            return;
        Croissant = CleTri != cle || !Croissant;
        CleTri = cle;
        _page = 1;
        Actualiser();
    }

    partial void OnTaillePageChanged(int value)
    {
        _page = 1;
        Actualiser();
    }

    private void Afficher()
    {
        Elements.Clear();
        foreach (var element in _filtres.Skip((Page - 1) * TaillePage).Take(TaillePage))
            Elements.Add(element);
        OnPropertyChanged(nameof(Resume));
        OnPropertyChanged(nameof(TextePage));
        PremierePageCommand.NotifyCanExecuteChanged();
        PagePrecedenteCommand.NotifyCanExecuteChanged();
        PageSuivanteCommand.NotifyCanExecuteChanged();
        DernierePageCommand.NotifyCanExecuteChanged();
    }

    private bool PasPremiere() => Page > 1;
    private bool PasDerniere() => Page < NombrePages;

    [RelayCommand(CanExecute = nameof(PasPremiere))]
    private void PremierePage() => Page = 1;

    [RelayCommand(CanExecute = nameof(PasPremiere))]
    private void PagePrecedente() => Page--;

    [RelayCommand(CanExecute = nameof(PasDerniere))]
    private void PageSuivante() => Page++;

    [RelayCommand(CanExecute = nameof(PasDerniere))]
    private void DernierePage() => Page = NombrePages;
}

/// <summary>Compare des valeurs de colonnes : texte sans tenir compte des accents ni de la casse, nulls en premier.</summary>
public sealed class ComparateurAffichage : IComparer<object?>
{
    public static readonly ComparateurAffichage Instance = new();
    private static readonly StringComparer Texte = StringComparer.Create(Affichage.Francais, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);

    public int Compare(object? x, object? y)
    {
        if (x is null) return y is null ? 0 : -1;
        if (y is null) return 1;
        if (x is string a && y is string b) return Texte.Compare(a, b);
        if (x is IComparable c && x.GetType() == y.GetType()) return c.CompareTo(y);
        return Texte.Compare(x.ToString(), y.ToString());
    }
}
