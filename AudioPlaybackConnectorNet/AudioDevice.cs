using System.ComponentModel;
using System.Runtime.CompilerServices;
// using Windows.Devices.Enumeration; // This will be resolved by C#/WinRT on Windows

namespace AudioPlaybackConnectorNet
{
    public class AudioDevice : INotifyPropertyChanged
    {
        private string _id;
        public string Id
        {
            get => _id;
            set => SetField(ref _id, value);
        }

        private string _name;
        public string Name
        {
            get => _name;
            set => SetField(ref _name, value);
        }

        // Placeholder for actual DeviceInformation type.
        // On Windows, this would be Windows.Devices.Enumeration.DeviceInformation.
        // For now, we can use 'object' or a placeholder class if needed for compilation,
        // but the intent is to use the real WinRT type.
        private object _deviceInfo;
        public object DeviceInfo // Type will be Windows.Devices.Enumeration.DeviceInformation
        {
            get => _deviceInfo;
            set => SetField(ref _deviceInfo, value);
        }

        private string _status;
        public string Status // e.g., "Disconnected", "Connecting", "Connected", "Error: ..."
        {
            get => _status;
            set => SetField(ref _status, value);
        }

        private bool _isConnected;
        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                if (SetField(ref _isConnected, value))
                {
                    // Optionally, update Status based on IsConnected state if not handled elsewhere
                    // For example: Status = value ? "Connected" : "Disconnected";
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        // Constructor
        public AudioDevice(string id, string name, object deviceInfoPlaceholder)
        {
            Id = id;
            Name = name;
            DeviceInfo = deviceInfoPlaceholder; // Store the placeholder
            Status = "Disconnected"; // Initial status
            IsConnected = false;
        }
    }
}
