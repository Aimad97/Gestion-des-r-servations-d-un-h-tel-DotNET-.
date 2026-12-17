using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HotelReservation.BackOffice.Wpf.Views;

public partial class TableauReservations : UserControl
{
    public static readonly DependencyProperty ReservationsProperty =
        DependencyProperty.Register(nameof(Reservations), typeof(IEnumerable), typeof(TableauReservations));

    public static readonly DependencyProperty CommandeOuvrirProperty =
        DependencyProperty.Register(nameof(CommandeOuvrir), typeof(ICommand), typeof(TableauReservations));

    public TableauReservations() => InitializeComponent();

    public IEnumerable? Reservations
    {
        get => (IEnumerable?)GetValue(ReservationsProperty);
        set => SetValue(ReservationsProperty, value);
    }

    public ICommand? CommandeOuvrir
    {
        get => (ICommand?)GetValue(CommandeOuvrirProperty);
        set => SetValue(CommandeOuvrirProperty, value);
    }
}
