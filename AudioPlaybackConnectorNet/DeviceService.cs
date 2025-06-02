using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices; // For CallerMemberName, though AudioDevice handles its own
using System.Threading.Tasks;
// using Windows.Devices.Enumeration; // For DeviceWatcher, DeviceInformation, DeviceInformationUpdate. Will be resolved by C#/WinRT on Windows.
// using Windows.Media.Audio; // For AudioPlaybackConnection. Will be resolved by C#/WinRT on Windows.
// using Windows.UI.Core; // For Dispatcher, if needed for UI thread marshalling

namespace AudioPlaybackConnectorNet
{
    #region Placeholder WinRT Types
    // These placeholders allow the C# code to be structured correctly.
    // They will be replaced by actual WinRT types when building on Windows with C#/WinRT.

    public enum DevicePairingResultStatus // Unused for now, but defined for completeness
    {
        Paired, Failed, NotPaired, AlreadyPaired, ConnectionRejected, TooManyConnections, HardwareFailure, AuthenticationTimeout, AuthenticationNotAllowed, AuthenticationFailure, NoSupportedProfiles, ProtectionLevelCouldNotBeMet, AccessDenied, InvalidCeremonyData
    }

    public class DeviceInformation
    {
        public string Id { get; set; }
        public string Name { get; set; }
        // Add other properties as needed, e.g., Properties
        public IReadOnlyDictionary<string, object> Properties { get; set; } = new Dictionary<string, object>();

        // Placeholder for DeviceInformation.CreateWatcher(aqsFilter)
        public static DeviceWatcher CreateWatcher() => new DeviceWatcher();
        public static DeviceWatcher CreateWatcher(string aqsFilter) => new DeviceWatcher(aqsFilter);
    }

    public class DeviceInformationUpdate
    {
        public string Id { get; set; }
        // Add other properties as needed, e.g., Properties
        public IReadOnlyDictionary<string, object> Properties { get; set; } = new Dictionary<string, object>();
    }

    public class DeviceWatcher
    {
        public event EventHandler<DeviceInformation> Added;
        public event EventHandler<DeviceInformationUpdate> Removed;
        public event EventHandler<DeviceInformationUpdate> Updated;
        public event EventHandler<object> EnumerationCompleted;
        public event EventHandler<object> Stopped;

        public string Selector { get; set; }

        public DeviceWatcher() { }
        public DeviceWatcher(string selector) { Selector = selector; }

        public void Start() { Console.WriteLine($"Placeholder DeviceWatcher: Started with selector '{Selector}'"); }
        public void Stop() { Console.WriteLine("Placeholder DeviceWatcher: Stopped"); Stopped?.Invoke(this, null); }

        // Simulate some watcher behavior for testing if needed (advanced placeholder)
        public void SimulateDeviceAdded(DeviceInformation di) => Added?.Invoke(this, di);
    }

    public enum AudioPlaybackConnectionState
    {
        Closed,
        Opened
    }

    public enum AudioPlaybackConnectionOpenResultStatus
    {
        Success,
        RequestTimedOut,
        DeniedBySystem,
        UnknownFailure
    }

    public class AudioPlaybackConnectionOpenResult
    {
        public AudioPlaybackConnectionOpenResultStatus Status { get; set; }
        // public ExtendedError ExtendedError { get; } // HRESULT
    }

    public class AudioPlaybackConnection // Simulates Windows.Media.Audio.AudioPlaybackConnection
    {
        public string DeviceId { get; private set; }
        public AudioPlaybackConnectionState State { get; private set; } = AudioPlaybackConnectionState.Closed;

        public event EventHandler<object> StateChanged; // Argument is 'this' connection, not specific state object

        private AudioPlaybackConnection(string deviceId)
        {
            DeviceId = deviceId;
        }

        public static string GetDeviceSelector() => "System.Devices.InterfaceClassGuid:=\"{E6327CAF-0E07-4CF5-8A4B-FB461E13DAEC}\" AND System.Devices.InterfaceEnabled:=System.StructuredQueryType.Boolean#True"; // AQS for Audio Output

        public static AudioPlaybackConnection TryCreateFromId(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return null;
            // In real WinRT, this might check if device supports AudioPlaybackConnection
            return new AudioPlaybackConnection(deviceId);
        }

        public Task StartAsync() // Real one is IAsyncAction
        {
            Console.WriteLine($"Placeholder AudioPlaybackConnection ({DeviceId}): StartAsync called.");
            // Does not change state itself, OpenAsync does
            return Task.CompletedTask;
        }

        public async Task<AudioPlaybackConnectionOpenResult> OpenAsync() // Real one is IAsyncOperation
        {
            Console.WriteLine($"Placeholder AudioPlaybackConnection ({DeviceId}): OpenAsync called.");
            // Simulate some delay and success
            await Task.Delay(100);
            State = AudioPlaybackConnectionState.Opened;
            StateChanged?.Invoke(this, this); // Notify state change
            return new AudioPlaybackConnectionOpenResult { Status = AudioPlaybackConnectionOpenResultStatus.Success };
        }

        public void Close() // This is Dispose in real C#/WinRT projected types
        {
            Console.WriteLine($"Placeholder AudioPlaybackConnection ({DeviceId}): Close (Dispose) called.");
            if (State == AudioPlaybackConnectionState.Opened)
            {
                State = AudioPlaybackConnectionState.Closed;
                StateChanged?.Invoke(this, this); // Notify state change
            }
        }
    }

    #endregion

    public class DeviceService
    {
        private DeviceWatcher _deviceWatcher;
        public ObservableCollection<AudioDevice> AvailableDevices { get; } = new ObservableCollection<AudioDevice>();
        private readonly Dictionary<string, AudioPlaybackConnection> _activeConnections = new Dictionary<string, AudioPlaybackConnection>();

        public event EventHandler<string> DeviceConnectionError;

        public DeviceService()
        {
            // Using placeholder DeviceInformation.CreateWatcher()
            _deviceWatcher = DeviceInformation.CreateWatcher();
            _deviceWatcher.Added += DeviceWatcher_Added;
            _deviceWatcher.Removed += DeviceWatcher_Removed;
            _deviceWatcher.Updated += DeviceWatcher_Updated;
            _deviceWatcher.EnumerationCompleted += DeviceWatcher_EnumerationCompleted;
            _deviceWatcher.Stopped += DeviceWatcher_Stopped;
        }

        public void StartDeviceWatcher()
        {
            _deviceWatcher.Selector = AudioPlaybackConnection.GetDeviceSelector();
            AvailableDevices.Clear();
            _deviceWatcher.Start();
            Console.WriteLine("Device watcher start requested.");
        }

        public void StopDeviceWatcher()
        {
            _deviceWatcher.Stop();
            Console.WriteLine("Device watcher stop requested.");
        }

        private void DeviceWatcher_Added(object sender, DeviceInformation args)
        {
            // TODO: Consider Dispatcher.Invoke for UI thread safety if needed
            if (AvailableDevices.All(d => d.Id != args.Id))
            {
                var newDevice = new AudioDevice(args.Id, args.Name, args) // Store full DeviceInformation
                {
                    Status = "Disconnected"
                };
                AvailableDevices.Add(newDevice);
                Console.WriteLine($"Device added to collection: {args.Name} ({args.Id})");
            }
        }

        private void DeviceWatcher_Removed(object sender, DeviceInformationUpdate args)
        {
            // TODO: Consider Dispatcher.Invoke for UI thread safety
            var existingDevice = AvailableDevices.FirstOrDefault(d => d.Id == args.Id);
            if (existingDevice != null)
            {
                if (_activeConnections.ContainsKey(args.Id))
                {
                    DisconnectAndCleanup(args.Id); // Ensure connection is closed and removed
                }
                AvailableDevices.Remove(existingDevice);
                Console.WriteLine($"Device removed from collection: {args.Id}");
            }
        }

        private void DeviceWatcher_Updated(object sender, DeviceInformationUpdate args)
        {
            // TODO: Consider Dispatcher.Invoke for UI thread safety
            var existingDevice = AvailableDevices.FirstOrDefault(d => d.Id == args.Id);
            if (existingDevice != null)
            {
                // Real DeviceInformationUpdate might need to query properties.
                // For placeholder, we assume Name could be in args.Properties if it were populated.
                // existingDevice.Name = updatedInfo.Name; // If name changes
                // existingDevice.DeviceInfo = updatedInfo; // Or update the DeviceInfo object
                Console.WriteLine($"Device updated: {args.Id}. Properties may need manual update based on DeviceInformationUpdate.Properties.");
                // For this placeholder, we don't have a mechanism to get new DeviceInformation from DeviceInformationUpdate directly.
                // A full implementation might re-query DeviceInformation.FindByIdAsync(args.Id) if properties are needed.
            }
        }

        private void DeviceWatcher_EnumerationCompleted(object sender, object args)
        {
            Console.WriteLine("Device enumeration completed.");
            // UI can be updated here if needed
        }

        private void DeviceWatcher_Stopped(object sender, object args)
        {
            Console.WriteLine("Device watcher stopped.");
            // Decide on behavior: clear devices, mark them as stale, etc.
            // For now, just logging. Some apps might clear AvailableDevices.
            // AvailableDevices.Clear();
        }

        public async Task ConnectDeviceAsync(AudioDevice device)
        {
            if (device == null || string.IsNullOrEmpty(device.Id))
            {
                DeviceConnectionError?.Invoke(this, "Device or Device ID is null/empty.");
                return;
            }

            if (_activeConnections.ContainsKey(device.Id))
            {
                // Already connected or connecting
                DeviceConnectionError?.Invoke(this, $"Device {device.Name} is already connected or connection is in progress.");
                return;
            }

            device.Status = "Connecting...";
            AudioPlaybackConnection connection = AudioPlaybackConnection.TryCreateFromId(device.Id);

            if (connection == null)
            {
                device.Status = "Error: Failed to create connection object.";
                DeviceConnectionError?.Invoke(this, $"Failed to create connection object for {device.Name}.");
                return;
            }

            _activeConnections[device.Id] = connection;
            connection.StateChanged += Connection_StateChanged;

            try
            {
                await connection.StartAsync(); // This is IAsyncAction, so just await
                var openResult = await connection.OpenAsync(); // This is IAsyncOperation<AudioPlaybackConnectionOpenResult>

                if (openResult.Status == AudioPlaybackConnectionOpenResultStatus.Success)
                {
                    device.Status = "Connected";
                    device.IsConnected = true;
                    Console.WriteLine($"Successfully connected to {device.Name}.");
                }
                else
                {
                    string errorMsg = $"Error opening connection to {device.Name}: {openResult.Status}";
                    device.Status = errorMsg;
                    DeviceConnectionError?.Invoke(this, errorMsg);
                    DisconnectAndCleanup(device.Id); // Important to clean up
                    Console.WriteLine(errorMsg);
                }
            }
            catch (Exception ex) // Catch exceptions from StartAsync or OpenAsync
            {
                string errorMsg = $"Exception connecting to {device.Name}: {ex.Message}";
                device.Status = errorMsg;
                DeviceConnectionError?.Invoke(this, errorMsg);
                DisconnectAndCleanup(device.Id);
                Console.WriteLine(errorMsg);
            }
        }

        public void DisconnectDevice(AudioDevice device)
        {
            if (device == null || string.IsNullOrEmpty(device.Id))
            {
                DeviceConnectionError?.Invoke(this, "Cannot disconnect null device or device with no ID.");
                return;
            }

            DisconnectAndCleanup(device.Id);

            // Update status on the original device object
            // Find it in the list to ensure we're updating the one in the ObservableCollection
            var deviceInList = AvailableDevices.FirstOrDefault(d => d.Id == device.Id);
            if (deviceInList != null)
            {
                deviceInList.Status = "Disconnected";
                deviceInList.IsConnected = false;
            } else { // If called with a device not from the list, update the passed one directly
                 device.Status = "Disconnected";
                 device.IsConnected = false;
            }
            Console.WriteLine($"Disconnect called for device: {device.Name}");
        }

        private void DisconnectAndCleanup(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return;

            if (_activeConnections.TryGetValue(deviceId, out var connection))
            {
                connection.StateChanged -= Connection_StateChanged;
                connection.Close(); // This is effectively Dispose for AudioPlaybackConnection
                _activeConnections.Remove(deviceId);
                Console.WriteLine($"Cleaned up connection for device: {deviceId}");
            }
        }

        private void Connection_StateChanged(object sender, object args) // sender is AudioPlaybackConnection
        {
            var connection = sender as AudioPlaybackConnection;
            if (connection == null) return;

            var device = AvailableDevices.FirstOrDefault(d => d.Id == connection.DeviceId);
            // It's possible the device was removed from AvailableDevices just before this handler runs

            Console.WriteLine($"Connection state changed for {connection.DeviceId} to {connection.State}.");

            if (connection.State == AudioPlaybackConnectionState.Closed)
            {
                // Connection closed by remote end or due to an error.
                DisconnectAndCleanup(connection.DeviceId); // Ensure resources are freed and removed from active connections.
                if (device != null) // Check if device is still in our list
                {
                    // TODO: Consider Dispatcher.Invoke for UI thread safety
                    device.Status = "Disconnected (State Closed)";
                    device.IsConnected = false;
                }
            }
            else if (connection.State == AudioPlaybackConnectionState.Opened)
            {
                 if (device != null) // Check if device is still in our list
                {
                    // This state is usually set after OpenAsync succeeds, handled in ConnectDeviceAsync.
                    // However, if state could somehow revert to Opened from another state without ConnectDeviceAsync flow, handle here.
                    device.Status = "Connected (State Opened)";
                    device.IsConnected = true;
                }
            }
        }
    }
}
