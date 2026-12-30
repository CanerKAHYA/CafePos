using System.Windows;
using System.Windows.Threading;

namespace CafePos.Desktop.Views;

public partial class KitchenWindow : Window
{
    private readonly DispatcherTimer _clockTimer;

    public KitchenWindow()
    {
        InitializeComponent();
        TxtClock.Text = DateTime.Now.ToString("dd MMMM yyyy · HH:mm:ss");
        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => TxtClock.Text = DateTime.Now.ToString("dd MMMM yyyy · HH:mm:ss");
        _clockTimer.Start();
        Closed += (_, _) => _clockTimer.Stop();
    }
}
