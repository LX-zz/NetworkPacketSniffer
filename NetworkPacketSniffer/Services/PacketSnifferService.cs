using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using NetworkPacketSniffer.Models;

namespace NetworkPacketSniffer.Services
{
    public class PacketSnifferService
    {
        private bool _isCapturing;
        private Random _random = new Random();

        public async Task<ObservableCollection<CaptureDeviceInfo>> GetAvailableDevicesAsync()
        {
            await Task.Delay(100);
            var devices = new ObservableCollection<CaptureDeviceInfo>();

            devices.Add(new CaptureDeviceInfo
            {
                Name = "eth0",
                Description = "Ethernet",
                DisplayName = "Ethernet (192.168.1.100)",
                IPAddress = "192.168.1.100"
            });

            devices.Add(new CaptureDeviceInfo
            {
                Name = "wlan0",
                Description = "Wi-Fi",
                DisplayName = "Wi-Fi (192.168.0.109)",
                IPAddress = "192.168.0.109"
            });

            devices.Add(new CaptureDeviceInfo
            {
                Name = "lo",
                Description = "Loopback",
                DisplayName = "Loopback (127.0.0.1)",
                IPAddress = "127.0.0.1"
            });

            return devices;
        }

        public async Task StartCapture(CaptureDeviceInfo device, string filter, Action<PacketInfo> onPacketReceived, CancellationToken token)
        {
            _isCapturing = true;
            var protocols = new[] { "TCP", "UDP", "ARP", "ICMP" };
            var ips = new[] { "192.168.0.109", "8.8.8.8", "1.1.1.1", "192.168.1.1", "google.com", "facebook.com", "github.com" };
            var ports = new[] { 80, 443, 53, 8080, 8443, 22, 3306 };

            while (!token.IsCancellationRequested && _isCapturing)
            {
                await Task.Delay(_random.Next(100, 500));

                var protocol = protocols[_random.Next(protocols.Length)];
                var sourceIP = ips[_random.Next(ips.Length)];
                var destIP = ips[_random.Next(ips.Length)];
                var sourcePort = ports[_random.Next(ports.Length)];
                var destPort = ports[_random.Next(ports.Length)];
                var length = _random.Next(54, 1500);

                var packet = new PacketInfo
                {
                    Number = 0,
                    Timestamp = DateTime.Now,
                    Protocol = protocol,
                    SourceIP = sourceIP,
                    SourcePort = sourcePort,
                    DestinationIP = destIP,
                    DestinationPort = destPort,
                    Length = length,
                    Info = $"{protocol} {sourcePort} → {destPort} | Длина: {length} байт",
                    HexDump = GenerateHexDump(_random.Next(50, 200))
                };

                onPacketReceived?.Invoke(packet);
            }
        }

        private string GenerateHexDump(int length)
        {
            var bytes = new byte[length];
            _random.NextBytes(bytes);

            var result = "";
            for (int i = 0; i < bytes.Length; i += 16)
            {
                var hex = "";
                var ascii = "";
                for (int j = 0; j < 16 && i + j < bytes.Length; j++)
                {
                    hex += bytes[i + j].ToString("X2") + " ";
                    var c = (char)bytes[i + j];
                    ascii += (c >= 32 && c <= 126) ? c : '.';
                }
                result += $"{i:X8}  {hex,-48}  {ascii}\n";
            }
            return result;
        }

        public void StopCapture()
        {
            _isCapturing = false;
        }
    }
}