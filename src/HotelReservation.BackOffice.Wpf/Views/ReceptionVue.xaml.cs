using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HotelReservation.BackOffice.Wpf.ViewModels;

namespace HotelReservation.BackOffice.Wpf.Views;

public partial class ReceptionVue : UserControl
{
    public ReceptionVue()
    {
        InitializeComponent();
        // Le curseur est placé dans le champ pour que le lecteur de QR code puisse « taper » directement.
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is ReceptionViewModel ancien)
                ancien.FocusDemande -= Focaliser;
            if (e.NewValue is ReceptionViewModel nouveau)
                nouveau.FocusDemande += Focaliser;
        };
        Loaded += (_, _) => Focaliser();
    }

    private void Focaliser() => Dispatcher.BeginInvoke(() =>
    {
        ChampCode.Focus();
        Keyboard.Focus(ChampCode);
        ChampCode.SelectAll();
    }, System.Windows.Threading.DispatcherPriority.Input);
}
