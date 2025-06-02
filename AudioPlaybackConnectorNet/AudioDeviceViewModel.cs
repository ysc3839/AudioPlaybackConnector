using System;
using System.ComponentModel;
using System.Windows; // For Visibility
using System.Windows.Input; // For ICommand
using AudioPlaybackConnectorNet.Commands; // For RelayCommand

namespace AudioPlaybackConnectorNet.ViewModels
{
    public class AudioDeviceViewModel : ViewModelBase
    {
        private readonly AudioDevice _model;
        private readonly DeviceService _deviceService; // To execute connect/disconnect

        public string Id => _model.Id;
        public string Name => _model.Name; // Assuming Name doesn't change after creation for simplicity here

        private string _status;
        public string Status
        {
            get => _status;
            private set => SetField(ref _status, value);
        }

        private bool _isConnected;
        public bool IsConnected
        {
            get => _isConnected;
            private set => SetField(ref _isConnected, value);
        }

        // UI State Properties
        public Visibility ConnectButtonVisibility => !IsConnected && !Status.Contains("Connecting", StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility DisconnectButtonVisibility => IsConnected ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ConnectingIndicatorVisibility => Status.Contains("Connecting", StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Collapsed;

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }

        public AudioDeviceViewModel(AudioDevice model, DeviceService deviceService)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));

            // Initialize properties from model
            _status = _model.Status;
            _isConnected = _model.IsConnected;

            // Subscribe to model's PropertyChanged event
            _model.PropertyChanged += Model_PropertyChanged;

            ConnectCommand = new RelayCommand(
                async _ => await _deviceService.ConnectDeviceAsync(_model),
                _ => !IsConnected && !Status.Contains("Connecting", StringComparison.OrdinalIgnoreCase) && !Status.Contains("Error", StringComparison.OrdinalIgnoreCase)
            );

            DisconnectCommand = new RelayCommand(
                _ => _deviceService.DisconnectDevice(_model),
                _ => IsConnected
            );
        }

        private void Model_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AudioDevice.Status))
            {
                Status = _model.Status; // Update ViewModel's Status
                // These OnPropertyChanged calls trigger UI updates for dependent visibility properties
                OnPropertyChanged(nameof(ConnectButtonVisibility));
                OnPropertyChanged(nameof(DisconnectButtonVisibility));
                OnPropertyChanged(nameof(ConnectingIndicatorVisibility));
                // Also update CanExecute for commands
                ((RelayCommand)ConnectCommand).RaiseCanExecuteChanged();
                ((RelayCommand)DisconnectCommand).RaiseCanExecuteChanged();
            }
            else if (e.PropertyName == nameof(AudioDevice.IsConnected))
            {
                IsConnected = _model.IsConnected; // Update ViewModel's IsConnected
                OnPropertyChanged(nameof(ConnectButtonVisibility));
                OnPropertyChanged(nameof(DisconnectButtonVisibility));
                // Also update CanExecute for commands
                ((RelayCommand)ConnectCommand).RaiseCanExecuteChanged();
                ((RelayCommand)DisconnectCommand).RaiseCanExecuteChanged();
            }
            else if (e.PropertyName == nameof(AudioDevice.Name)) // If name could change and is bound
            {
                OnPropertyChanged(nameof(Name));
            }
        }

        // It's good practice to unsubscribe from model events when ViewModel is no longer needed,
        // e.g., in a Dispose method or if the ViewModel is explicitly cleared.
        // For this subtask, we'll omit explicit Dispose for brevity unless issues arise.
        public void Cleanup()
        {
            _model.PropertyChanged -= Model_PropertyChanged;
        }
    }
}
