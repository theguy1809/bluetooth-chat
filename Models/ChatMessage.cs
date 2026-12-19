using System;

namespace BluetoothChat
{
    public enum ChatMessageKind
    {
        Text,
        System,
        File,
        Error,
        History
    }

    /// <summary>A single line destined for one channel view.</summary>
    public sealed class ChatMessage
    {
        /// <summary>"PUBLIC" or the peer id of the private conversation.</summary>
        public string ChannelKey { get; set; }
        public string Sender { get; set; }
        public string Text { get; set; }
        public ChatMessageKind Kind { get; set; }
        public DateTime TimestampLocal { get; set; }
    }

    /// <summary>Progress of an outgoing or incoming file transfer.</summary>
    public sealed class TransferProgress
    {
        public string ChannelKey { get; set; }
        public string PeerId { get; set; }
        public string FileName { get; set; }
        public bool Incoming { get; set; }
        public long BytesDone { get; set; }
        public long BytesTotal { get; set; }
        public bool Completed { get; set; }

        public double Percent
        {
            get
            {
                if (BytesTotal <= 0) return 0;
                double p = (double)BytesDone * 100.0 / BytesTotal;
                return p > 100 ? 100 : p;
            }
        }
    }

    /// <summary>Result row for the device scan list.</summary>
    public sealed class DiscoveredDevice
    {
        public string Name { get; set; }
        public InTheHand.Net.BluetoothAddress Address { get; set; }
        public string AddressText { get; set; }
        public bool Remembered { get; set; }
        public bool Authenticated { get; set; }
    }
}
