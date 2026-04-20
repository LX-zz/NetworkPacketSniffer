using System;
using System.Collections.Generic;

namespace NetworkPacketSniffer.Models
{
    public class PacketStatistics
    {
        private int _totalPackets;
        private long _totalBytes;
        private long _lastBytes;
        private DateTime _lastUpdate;
        private HashSet<string> _uniqueIPs;
        private HashSet<string> _protocols;

        public PacketStatistics()
        {
            _uniqueIPs = new HashSet<string>();
            _protocols = new HashSet<string>();
            _lastUpdate = DateTime.Now;
        }

        public int TotalPackets => _totalPackets;
        public long TotalBytes => _totalBytes;

        public string Speed
        {
            get
            {
                var now = DateTime.Now;
                var diff = (now - _lastUpdate).TotalSeconds;

                if (diff >= 1)
                {
                    var bytesPerSec = (_totalBytes - _lastBytes) / diff;
                    _lastBytes = _totalBytes;
                    _lastUpdate = now;

                    if (bytesPerSec >= 1024 * 1024)
                        return $"{bytesPerSec / (1024 * 1024):F2} MB/s";
                    if (bytesPerSec >= 1024)
                        return $"{bytesPerSec / 1024:F2} KB/s";
                    return $"{bytesPerSec:F0} B/s";
                }
                return "0 B/s";
            }
        }

        public int UniqueIPs => _uniqueIPs.Count;
        public int Protocols => _protocols.Count;

        public void Update(PacketInfo packet)
        {
            _totalPackets++;
            _totalBytes += packet.Length;

            if (!string.IsNullOrEmpty(packet.SourceIP))
                _uniqueIPs.Add(packet.SourceIP);
            if (!string.IsNullOrEmpty(packet.DestinationIP))
                _uniqueIPs.Add(packet.DestinationIP);

            if (!string.IsNullOrEmpty(packet.Protocol))
                _protocols.Add(packet.Protocol);
        }

        public void Reset()
        {
            _totalPackets = 0;
            _totalBytes = 0;
            _lastBytes = 0;
            _uniqueIPs.Clear();
            _protocols.Clear();
            _lastUpdate = DateTime.Now;
        }
    }
}