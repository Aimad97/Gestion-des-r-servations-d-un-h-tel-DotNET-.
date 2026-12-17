using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>
/// Tri par clic sur l'en-tête d'une colonne de DataGrid : le tri est fait sur toute la liste (pas seulement
/// la page affichée) par <see cref="ListePaginee{T}"/>. La clé de tri est le SortMemberPath de la colonne.
/// </summary>
public static class TriGrille
{
    public static readonly DependencyProperty ListeProperty = DependencyProperty.RegisterAttached(
        "Liste", typeof(ITriable), typeof(TriGrille), new PropertyMetadata(null, ListeChangee));

    public static ITriable? GetListe(DependencyObject element) => (ITriable?)element.GetValue(ListeProperty);
    public static void SetListe(DependencyObject element, ITriable? valeur) => element.SetValue(ListeProperty, valeur);

    private static void ListeChangee(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grille)
            return;
        grille.Sorting -= Trier;
        grille.Loaded -= Charge;
        if (e.NewValue is not null)
        {
            grille.Sorting += Trier;
            grille.Loaded += Charge;
            AfficherSens(grille);
        }
    }

    private static void Charge(object sender, RoutedEventArgs e) => AfficherSens((DataGrid)sender);

    private static void Trier(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        var grille = (DataGrid)sender;
        if (GetListe(grille) is not { } liste || string.IsNullOrEmpty(e.Column.SortMemberPath))
            return;
        liste.Trier(e.Column.SortMemberPath);
        AfficherSens(grille);
    }

    private static void AfficherSens(DataGrid grille)
    {
        var liste = GetListe(grille);
        foreach (var colonne in grille.Columns)
        {
            colonne.SortDirection = liste is not null && colonne.SortMemberPath == liste.CleTri
                ? (liste.Croissant ? ListSortDirection.Ascending : ListSortDirection.Descending)
                : null;
        }
    }
}

/// <summary>Double-clic sur une ligne de DataGrid = exécuter une commande avec l'élément de la ligne.</summary>
public static class DoubleClic
{
    public static readonly DependencyProperty CommandeProperty = DependencyProperty.RegisterAttached(
        "Commande", typeof(ICommand), typeof(DoubleClic), new PropertyMetadata(null, CommandeChangee));

    public static ICommand? GetCommande(DependencyObject element) => (ICommand?)element.GetValue(CommandeProperty);
    public static void SetCommande(DependencyObject element, ICommand? valeur) => element.SetValue(CommandeProperty, valeur);

    private static void CommandeChangee(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grille)
            return;
        grille.MouseDoubleClick -= Clic;
        grille.KeyDown -= Touche;
        if (e.NewValue is not null)
        {
            grille.MouseDoubleClick += Clic;
            grille.KeyDown += Touche;
        }
    }

    private static void Clic(object sender, MouseButtonEventArgs e)
    {
        var grille = (DataGrid)sender;
        // Ignore les doubles-clics sur l'en-tête ou la zone vide.
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(grille, source) is DataGridRow ligne)
            Executer(grille, ligne.Item);
    }

    private static void Touche(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        var grille = (DataGrid)sender;
        if (grille.SelectedItem is not null)
        {
            Executer(grille, grille.SelectedItem);
            e.Handled = true;
        }
    }

    private static void Executer(DataGrid grille, object element)
    {
        var commande = GetCommande(grille);
        if (commande?.CanExecute(element) == true)
            commande.Execute(element);
    }
}

/// <summary>
/// PasswordBox.Password n'est pas une propriété liable (par sécurité) : cette propriété attachée
/// recopie le mot de passe saisi dans le ViewModel.
/// </summary>
public static class AideMotDePasse
{
    public static readonly DependencyProperty MotDePasseProperty = DependencyProperty.RegisterAttached(
        "MotDePasse", typeof(string), typeof(AideMotDePasse),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, MotDePasseChange));

    private static readonly DependencyProperty EnCoursProperty = DependencyProperty.RegisterAttached(
        "EnCours", typeof(bool), typeof(AideMotDePasse));

    public static string? GetMotDePasse(DependencyObject element) => (string?)element.GetValue(MotDePasseProperty);
    public static void SetMotDePasse(DependencyObject element, string? valeur) => element.SetValue(MotDePasseProperty, valeur);

    private static void MotDePasseChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not PasswordBox boite)
            return;
        boite.PasswordChanged -= Saisie;
        if (!(bool)boite.GetValue(EnCoursProperty) && boite.Password != (string?)e.NewValue)
            boite.Password = (string?)e.NewValue ?? string.Empty;
        boite.PasswordChanged += Saisie;
    }

    private static void Saisie(object sender, RoutedEventArgs e)
    {
        var boite = (PasswordBox)sender;
        boite.SetValue(EnCoursProperty, true);
        SetMotDePasse(boite, boite.Password);
        boite.SetValue(EnCoursProperty, false);
    }
}

/// <summary>
/// Liste déroulante avec une option « Tous » (valeur null) : quand la valeur liée vaut null, WPF n'affiche
/// aucune sélection ; ce comportement resélectionne alors l'option « Tous ».
/// </summary>
public static class ChoixNul
{
    public static readonly DependencyProperty ActifProperty = DependencyProperty.RegisterAttached(
        "Actif", typeof(bool), typeof(ChoixNul), new PropertyMetadata(false, ActifChange));

    public static bool GetActif(DependencyObject element) => (bool)element.GetValue(ActifProperty);
    public static void SetActif(DependencyObject element, bool valeur) => element.SetValue(ActifProperty, valeur);

    private static void ActifChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBox liste)
            return;
        liste.SelectionChanged -= Corriger;
        liste.Loaded -= Corriger;
        if ((bool)e.NewValue)
        {
            liste.SelectionChanged += Corriger;
            liste.Loaded += Corriger;
        }
    }

    private static void Corriger(object sender, RoutedEventArgs e)
    {
        var liste = (ComboBox)sender;
        if (liste.SelectedItem is not null)
            return;
        var index = liste.Items.Cast<object>().ToList().FindIndex(o => o is IOption { ValeurObjet: null });
        if (index >= 0)
            liste.Dispatcher.BeginInvoke(() => { if (liste.SelectedItem is null) liste.SelectedIndex = index; });
    }
}
