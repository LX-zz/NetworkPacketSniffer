using System;

namespace NetworkPacketSniffer.Models
{
    public class PacketInfo
    {
        public int Number { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Protocol { get; set; } = "";
        public string SourceIP { get; set; } = "";
        public int SourcePort { get; set; }
        public string DestinationIP { get; set; } = "";
        public int DestinationPort { get; set; }
        public int Length { get; set; }
        public string Info { get; set; } = "";
        public string HexDump { get; set; } = "";
    }
}