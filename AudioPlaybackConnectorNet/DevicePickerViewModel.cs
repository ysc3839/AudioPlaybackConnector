using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows; // For MessageBox if used for errors, or Dispatcher for UI thread marshalling

namespace AudioPlaybackConnectorNet.ViewModels
{
    public class DevicePickerViewModel : ViewModelBase
    {
        private readonly DeviceService _deviceService;
        private readonly SettingsService _settingsService; // Optional for now

        public ObservableCollection<AudioDeviceViewModel> Devices { get; }

        private AudioDeviceViewModel _selectedDevice;
        public AudioDeviceViewModel SelectedDevice
        {
            get => _selectedDevice;
            set => SetField(ref _selectedDevice, value);
            // If global commands were used, their CanExecute would be updated here.
        }

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            private set => SetField(ref _errorMessage, value);
        }
        public Visibility ErrorMessageVisibility => !string.IsNullOrEmpty(ErrorMessage) ? Visibility.Visible : Visibility.Collapsed;


        public DevicePickerViewModel(DeviceService deviceService, SettingsService settingsService)
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            _settingsService = settingsService; // Can be null if not used yet

            Devices = new ObservableCollection<AudioDeviceViewModel>();

            // Subscribe to DeviceService events
            _deviceService.DeviceConnectionError += DeviceService_DeviceConnectionError;

            // Check if AvailableDevices is already populated (e.g. if watcher started before VM init)
            // Important: DeviceService.AvailableDevices itself is an ObservableCollection.
            // We need to handle its CollectionChanged event.
            if (_deviceService.AvailableDevices != null)
            {
                _deviceService.AvailableDevices.CollectionChanged += DeviceService_AvailableDevices_CollectionChanged;
                // Initial population
                PopulateDevicesFromService();
            }
        }

        private void PopulateDevicesFromService()
        {
            // Assumes being called on UI thread or that Devices collection is thread-safe / marshalled
            Devices.Clear();
            if (_deviceService.AvailableDevices == null) return;

            foreach (var deviceModel in _deviceService.AvailableDevices)
            {
                var existingVM = Devices.FirstOrDefault(vm => vm.Id == deviceModel.Id);
                if (existingVM == null)
                {
                    var newDeviceViewModel = new AudioDeviceViewModel(deviceModel, _deviceService);
                    Devices.Add(newDeviceViewModel);
                }
                // No explicit model PropertyChanged subscription here in DevicePickerViewModel;
                // AudioDeviceViewModel handles its own model's PropertyChanged.
            }
        }

        private void DeviceService_AvailableDevices_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Ensure UI updates happen on the UI thread.
            // Application.Current.Dispatcher.Invoke(() => { ... }); may be needed if DeviceService raises this from a non-UI thread.
            // For this subtask, direct manipulation is shown.

            if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems != null)
            {
                foreach (AudioDevice deviceModel in e.NewItems)
                {
                    if (Devices.All(vm => vm.Id != deviceModel.Id)) // Ensure no duplicates
                    {
                        var newDeviceViewModel = new AudioDeviceViewModel(deviceModel, _deviceService);
                        Devices.Add(newDeviceViewModel);
                    }
                }
            }
            else if (e.Action == NotifyCollectionChangedAction.Remove && e.OldItems != null)
            {
                foreach (AudioDevice deviceModel in e.OldItems)
                {
                    var vmToRemove = Devices.FirstOrDefault(vm => vm.Id == deviceModel.Id);
                    if (vmToRemove != null)
                    {
                        vmToRemove.Cleanup(); // Unsubscribe from model events
                        Devices.Remove(vmToRemove);
                    }
                }
            }
            else if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                // Clear existing ViewModels and re-populate
                foreach(var vm in Devices) { vm.Cleanup(); }
                Devices.Clear();
                PopulateDevicesFromService(); // Repopulate from the current state of DeviceService.AvailableDevices
            }
            // NotifyCollectionChangedAction.Replace and Move could also be handled if necessary
        }

        private void DeviceService_DeviceConnectionError(object sender, string message)
        {
            ErrorMessage = message;
            OnPropertyChanged(nameof(ErrorMessageVisibility)); // To make error UI appear

            // Optionally, clear the error message after some time
            // Task.Delay(5000).ContinueWith(_ => { ErrorMessage = null; OnPropertyChanged(nameof(ErrorMessageVisibility)); });
        }

        // Call this method when the ViewModel is being disposed or is no longer needed
        public void Cleanup()
        {
            if (_deviceService != null)
            {
                _deviceService.DeviceConnectionError -= DeviceService_DeviceConnectionError;
                if (_deviceService.AvailableDevices != null)
                {
                    _deviceService.AvailableDevices.CollectionChanged -= DeviceService_AvailableDevices_CollectionChanged;
                }
            }
            foreach(var vm in Devices)
            {
                vm.Cleanup(); // Ensure each AudioDeviceViewModel unsubscribes from its model
            }
            Devices.Clear();
        }
    }
}
