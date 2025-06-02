using System;
using System.Drawing; // Required for Icon
using System.Reflection; // Required for Assembly
using System.Windows;
using System.Windows.Forms; // Required for NotifyIcon, ContextMenuStrip, ToolStripMenuItem

namespace AudioPlaybackConnectorNet
{
    public partial class App : System.Windows.Application
    {
        private NotifyIcon _notifyIcon;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // MainWindow will not be shown for a tray-only application initially
            // MainWindow = new MainWindow(); // Or some other window if needed, but don't call Show()

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Text = "AudioPlaybackConnector .NET";

            // Load the icon from embedded resource
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                // Assuming default namespace is AudioPlaybackConnectorNet and tray.ico is in the root
                string iconResourceName = "AudioPlaybackConnectorNet.tray.ico";
                using (var stream = assembly.GetManifestResourceStream(iconResourceName))
                {
                    if (stream != null)
                    {
                        _notifyIcon.Icon = new Icon(stream);
                    }
                    else
                    {
                        // Log error or use a default system icon if resource not found
                        // For now, we'll let it be null if not found, though NotifyIcon might throw
                        Console.Error.WriteLine($"Error: Embedded resource '{iconResourceName}' not found.");
                        // Attempt to use a system icon as a fallback (example)
                        // _notifyIcon.Icon = SystemIcons.Application;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error loading icon: {ex.Message}");
                // Fallback or error handling
            }


            var contextMenu = new ContextMenuStrip();
            var exitMenuItem = new ToolStripMenuItem("Exit");
            exitMenuItem.Click += ExitMenuItem_Click;
            contextMenu.Items.Add(exitMenuItem);

            _notifyIcon.ContextMenuStrip = contextMenu;
            _notifyIcon.Visible = true;

            // Optional: Prevent a default window from showing if StartupUri was set in App.xaml (it's not in our case)
            // Or if MainWindow is instantiated, ensure it's hidden or its visibility is managed.
            // For a true tray application, you might not have a main window at all, or it's created on demand.
        }

        private void ExitMenuItem_Click(object sender, EventArgs e)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            base.OnExit(e);
        }
    }
}
