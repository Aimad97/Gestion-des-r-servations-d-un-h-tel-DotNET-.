using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HotelReservation.BackOffice.Wpf.ViewModels;

namespace HotelReservation.BackOffice.Wpf.Views;

public partial class FenetrePrincipale : Window
{
    public FenetrePrincipale() => InitializeComponent();

    /// <summary>
    /// Un clic sur une rubrique déjà sélectionnée ne change pas la sélection de la liste :
    /// on rouvre quand même l'écran (par exemple pour revenir de la fiche d'un client à la liste des clients).
    /// </summary>
    private void Menu_ClicRubrique(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement((ListBox)sender, source) is ListBoxItem { IsSelected: true, DataContext: ElementMenu element }
            && DataContext is PrincipalViewModel principal)
        {
            principal.RouvrirRubrique(element);
            e.Handled = true;
        }
    }
}
