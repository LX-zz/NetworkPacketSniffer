using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using NetworkPacketSniffer.Services;
using NetworkPacketSniffer.Models;
using System.Windows;

namespace NetworkPacketSniffer.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly PacketSnifferService _snifferService;
        private CancellationTokenSource _cancellationTokenSource;
        private DateTime _lastPPSUpdate;
        private int _packetsInLastSecond;

        private ObservableCollection<PacketInfo> _packets = new ObservableCollection<PacketInfo>();
        private ObservableCollection<PacketInfo> _filteredPackets = new ObservableCollection<PacketInfo>();
        private ObservableCollection<CaptureDeviceInfo> _availableDevices = new ObservableCollection<CaptureDeviceInfo>();
        private CaptureDeviceInfo _selectedDevice;
        private string _filter = "";
        private bool _isCapturing;
        private string _status = "✅ Готов к работе";
        private PacketInfo _selectedPacket;
        private PacketStatistics _statistics = new PacketStatistics();
        private string _searchText = "";
        private int _packetsPerSecond;
        private string _currentProtocolFilter = "";
        private string _currentDirectionFilter = "";

        public MainViewModel()
        {
            _snifferService = new PacketSnifferService();
            _lastPPSUpdate = DateTime.Now;

            RefreshDevicesCommand = new RelayCommand(async () => await RefreshDevicesAsync());
            StartCaptureCommand = new RelayCommand(async () => await StartCaptureAsync(), () => !IsCapturing && SelectedDevice != null);
            StopCaptureCommand = new RelayCommand(() => StopCapture(), () => IsCapturing);
            ClearPacketsCommand = new RelayCommand(ClearPackets);

            FilterAllCommand = new RelayCommand(() => SetProtocolFilter(""));
            FilterTCPCommand = new RelayCommand(() => SetProtocolFilter("TCP"));
            FilterUDPCommand = new RelayCommand(() => SetProtocolFilter("UDP"));
            FilterARPCommand = new RelayCommand(() => SetProtocolFilter("ARP"));
            FilterICMPCommand = new RelayCommand(() => SetProtocolFilter("ICMP"));
            FilterOutboundCommand = new RelayCommand(() => SetDirectionFilter("outbound"));
            FilterInboundCommand = new RelayCommand(() => SetDirectionFilter("inbound"));

            Task.Run(async () => await RefreshDevicesAsync());

            var timer = new System.Timers.Timer(1000);
            timer.Elapsed += (s, e) => UpdateTrafficSpeed();
            timer.Start();
        }

        public ObservableCollection<PacketInfo> Packets
        {
            get => _packets;
            set { _packets = value; OnPropertyChanged(); }
        }

        public ObservableCollection<PacketInfo> FilteredPackets
        {
            get => _filteredPackets;
            set { _filteredPackets = value; OnPropertyChanged(); }
        }

        public ObservableCollection<CaptureDeviceInfo> AvailableDevices
        {
            get => _availableDevices;
            set { _availableDevices = value; OnPropertyChanged(); }
        }

        public CaptureDeviceInfo SelectedDevice
        {
            get => _selectedDevice;
            set { _selectedDevice = value; OnPropertyChanged(); ((RelayCommand)StartCaptureCommand).RaiseCanExecuteChanged(); }
        }

        public string Filter
        {
            get => _filter;
            set { _filter = value; OnPropertyChanged(); }
        }

        public bool IsCapturing
        {
            get => _isCapturing;
            set
            {
                _isCapturing = value;
                OnPropertyChanged();
                ((RelayCommand)StartCaptureCommand).RaiseCanExecuteChanged();
                ((RelayCommand)StopCaptureCommand).RaiseCanExecuteChanged();
                Status = value ? "🔴 Идет захват пакетов..." : "✅ Готов к захвату";
            }
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        public PacketInfo SelectedPacket
        {
            get => _selectedPacket;
            set { _selectedPacket = value; OnPropertyChanged(); }
        }

        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilters(); }
        }

        public int PacketsPerSecond
        {
            get => _packetsPerSecond;
            set { _packetsPerSecond = value; OnPropertyChanged(); }
        }

        public int PacketCount => _statistics.TotalPackets;
        public long TotalBytes => _statistics.TotalBytes;
        public string TrafficSpeed => _statistics.Speed;
        public int IpCount => _statistics.UniqueIPs;
        public int ProtocolCount => _statistics.Protocols;

        public ICommand RefreshDevicesCommand { get; }
        public ICommand StartCaptureCommand { get; }
        public ICommand StopCaptureCommand { get; }
        public ICommand ClearPacketsCommand { get; }
        public ICommand FilterAllCommand { get; }
        public ICommand FilterTCPCommand { get; }
        public ICommand FilterUDPCommand { get; }
        public ICommand FilterARPCommand { get; }
        public ICommand FilterICMPCommand { get; }
        public ICommand FilterOutboundCommand { get; }
        public ICommand FilterInboundCommand { get; }

        private void SetProtocolFilter(string protocol)
        {
            _currentProtocolFilter = protocol;
            ApplyFilters();
        }

        private void SetDirectionFilter(string direction)
        {
            _currentDirectionFilter = direction;
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            var filtered = Packets.AsEnumerable();

            if (!string.IsNullOrEmpty(_currentProtocolFilter))
                filtered = filtered.Where(p => p.Protocol != null && p.Protocol.Equals(_currentProtocolFilter, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrEmpty(SearchText))
            {
                filtered = filtered.Where(p =>
                    (p.Info != null && p.Info.Contains(SearchText, StringComparison.OrdinalIgnoreCase)) ||
                    (p.SourceIP != null && p.SourceIP.Contains(SearchText)) ||
                    (p.DestinationIP != null && p.DestinationIP.Contains(SearchText)) ||
                    (p.Protocol != null && p.Protocol.Contains(SearchText, StringComparison.OrdinalIgnoreCase)));
            }

            FilteredPackets = new ObservableCollection<PacketInfo>(filtered);
        }

        private async Task RefreshDevicesAsync()
        {
            try
            {
                Status = "🔄 Обновление списка устройств...";
                var devices = await _snifferService.GetAvailableDevicesAsync();
                AvailableDevices.Clear();
                foreach (var device in devices)
                    AvailableDevices.Add(device);
                Status = $"✅ Найдено {devices.Count} сетевых устройств";
            }
            catch (Exception ex)
            {
                Status = $"❌ Ошибка: {ex.Message}";
            }
        }

        private async Task StartCaptureAsync()
        {
            if (IsCapturing)
            {
                Status = "⚠️ Захват уже выполняется!";
                return;
            }

            if (SelectedDevice == null)
            {
                Status = "⚠️ Выберите сетевой интерфейс!";
                MessageBox.Show("Пожалуйста, выберите сетевой интерфейс для захвата", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsCapturing = true;
                _cancellationTokenSource = new CancellationTokenSource();
                Status = $"🚀 Запуск захвата на {SelectedDevice.DisplayName}...";

                await Task.Run(() => _snifferService.StartCapture(SelectedDevice, Filter, OnPacketCaptured, _cancellationTokenSource.Token));
            }
            catch (Exception ex)
            {
                Status = $"❌ Ошибка: {ex.Message}";
                IsCapturing = false;
            }
        }

        private void StopCapture()
        {
            if (!IsCapturing)
            {
                Status = "⚠️ Захват не активен!";
                return;
            }

            try
            {
                Status = "🛑 Остановка захвата...";
                _cancellationTokenSource?.Cancel();
                _snifferService.StopCapture();
                IsCapturing = false;
                Status = "✅ Захват остановлен";
            }
            catch (Exception ex)
            {
                Status = $"❌ Ошибка: {ex.Message}";
            }
        }

        private void OnPacketCaptured(PacketInfo packet)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                packet.Number = Packets.Count + 1;
                Packets.Add(packet);

                UpdatePacketsPerSecond();
                _statistics.Update(packet);

                OnPropertyChanged(nameof(PacketCount));
                OnPropertyChanged(nameof(TotalBytes));
                OnPropertyChanged(nameof(IpCount));
                OnPropertyChanged(nameof(ProtocolCount));

                ApplyFilters();

                if (Packets.Count > 10000)
                {
                    for (int i = 0; i < 1000; i++)
                        Packets.RemoveAt(0);
                }
            });
        }

        private void UpdatePacketsPerSecond()
        {
            var now = DateTime.Now;
            var diff = (now - _lastPPSUpdate).TotalSeconds;
            _packetsInLastSecond++;

            if (diff >= 1)
            {
                PacketsPerSecond = (int)(_packetsInLastSecond / diff);
                _packetsInLastSecond = 0;
                _lastPPSUpdate = now;
            }
        }

        private void UpdateTrafficSpeed()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                OnPropertyChanged(nameof(TrafficSpeed));
                OnPropertyChanged(nameof(PacketsPerSecond));
            });
        }

        private void ClearPackets()
        {
            Packets.Clear();
            FilteredPackets.Clear();
            _statistics.Reset();
            _packetsInLastSecond = 0;
            PacketsPerSecond = 0;
            OnPropertyChanged(nameof(PacketCount));
            OnPropertyChanged(nameof(TotalBytes));
            OnPropertyChanged(nameof(IpCount));
            OnPropertyChanged(nameof(ProtocolCount));
            OnPropertyChanged(nameof(TrafficSpeed));
            Status = "🧹 Список пакетов очищен";
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute();
        public void Execute(object parameter) => _execute();
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}