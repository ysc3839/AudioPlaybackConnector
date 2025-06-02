using System.Windows;

namespace AudioPlaybackConnectorNet
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // The window's visibility will be managed by App.xaml.cs logic
            // or not shown at all if it's purely a tray application.
            // For example, one might hide it immediately:
            // this.Visibility = Visibility.Hidden;
            // or this.Hide();
        }
    }
}
