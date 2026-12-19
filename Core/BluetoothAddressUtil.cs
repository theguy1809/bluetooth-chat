using System;
using System.Text;
using InTheHand.Net;

namespace BluetoothChat
{
    /// <summary>Stable string identity for a Bluetooth device (12 upper-case hex chars).</summary>
    internal static class BluetoothAddressUtil
    {
        public static string Normalize(BluetoothAddress address)
        {
            if (address == null) return null;

            // 32feet's ToByteArray() returns 8 little-endian bytes for addresses that came
            // from a socket endpoint, so the canonical ToString() form is the safe source.
            string canonical = address.ToString();
            var sb = new StringBuilder(12);
            foreach (char c in canonical)
            {
                if (Uri.IsHexDigit(c)) sb.Append(char.ToUpperInvariant(c));
            }

            if (sb.Length == 12) return sb.ToString();

            return ((ulong)address).ToString("X12");
        }

        public static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var sb = new StringBuilder(12);
            foreach (char c in text)
            {
                if (Uri.IsHexDigit(c)) sb.Append(char.ToUpperInvariant(c));
            }
            return sb.Length == 12 ? sb.ToString() : null;
        }

        public static string Format(BluetoothAddress address)
        {
            return Format(Normalize(address));
        }

        public static string Format(string normalizedId)
        {
            if (string.IsNullOrEmpty(normalizedId) || normalizedId.Length != 12) return normalizedId ?? string.Empty;
            var sb = new StringBuilder(17);
            for (int i = 0; i < 12; i += 2)
            {
                if (i > 0) sb.Append(':');
                sb.Append(normalizedId, i, 2);
            }
            return sb.ToString();
        }

        public static string TryGetLocalId()
        {
            BluetoothAddress address;
            if (BtTransport.TryGetLocalAddress(out address)) return Normalize(address);
            return null;
        }
    }
}
