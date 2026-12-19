using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using InTheHand.Net;

namespace BluetoothChat
{
    /// <summary>
    /// One live RFCOMM connection: socket, stream, identity, cancellation and a
    /// per-peer write lock so concurrent sends can never interleave bytes.
    /// </summary>
    public sealed class PeerSession
    {
        private readonly object _nickLock = new object();
        private string _nickname;
        private string _announcedId;
        private int _closed;
        private int _historySent;
        private long _lastSeenTicks;
        private long _lastPingTicks;

        public PeerSession(string peerId, BluetoothAddress address, string nickname,
                           Socket socket, Stream stream, bool inbound)
        {
            PeerId = peerId;
            Address = address;
            _nickname = string.IsNullOrWhiteSpace(nickname) ? peerId : nickname;
            Socket = socket;
            Stream = stream;
            IsInbound = inbound;
        }

        /// <summary>Normalized MAC ("00112233AABB") or a generated id when the address is unknown.</summary>
        public string PeerId { get; }

        public BluetoothAddress Address { get; }
        public bool IsInbound { get; }
        public Socket Socket { get; }
        public Stream Stream { get; }
        public CancellationTokenSource Cts { get; } = new CancellationTokenSource();
        public SemaphoreSlim WriteLock { get; } = new SemaphoreSlim(1, 1);

        public string AddressText
        {
            get
            {
                if (Address != null) return BluetoothAddressUtil.Format(Address);
                return PeerId.StartsWith("UNKNOWN-", StringComparison.OrdinalIgnoreCase) ? PeerId : BluetoothAddressUtil.Format(PeerId);
            }
        }

        public string Nickname
        {
            get { lock (_nickLock) return _nickname; }
        }

        /// <summary>The id this peer announced in HELLO/NICK (its own normalized MAC).</summary>
        public string AnnouncedId
        {
            get { lock (_nickLock) return _announcedId; }
        }

        public void SetAnnouncedId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            lock (_nickLock) { _announcedId = value.Trim(); }
        }

        /// <summary>Returns true when the visible nickname actually changed.</summary>
        public bool SetNickname(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            lock (_nickLock)
            {
                if (string.Equals(_nickname, value, StringComparison.Ordinal)) return false;
                _nickname = value;
                return true;
            }
        }

        public DateTime LastSeenUtc
        {
            get { return new DateTime(Interlocked.Read(ref _lastSeenTicks), DateTimeKind.Utc); }
        }

        public DateTime LastPingSentUtc
        {
            get { return new DateTime(Interlocked.Read(ref _lastPingTicks), DateTimeKind.Utc); }
            set { Interlocked.Exchange(ref _lastPingTicks, value.Ticks); }
        }

        public void Touch()
        {
            Interlocked.Exchange(ref _lastSeenTicks, DateTime.UtcNow.Ticks);
        }

        public bool IsClosed
        {
            get { return Volatile.Read(ref _closed) != 0; }
        }

        /// <summary>True exactly once: the caller that wins should replay room history to this peer.</summary>
        public bool TryMarkHistorySent()
        {
            return Interlocked.Exchange(ref _historySent, 1) == 0;
        }

        /// <summary>Atomically marks the session closed; only the first caller gets true.</summary>
        public bool TryBeginClose()
        {
            return Interlocked.Exchange(ref _closed, 1) == 0;
        }

        /// <summary>Sends one header-only frame under the peer write lock.</summary>
        public async Task SendFrameAsync(Frame frame, CancellationToken ct)
        {
            byte[] bytes = Protocol.Encode(frame);
            await WriteLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                await Stream.WriteAsync(bytes, 0, bytes.Length, ct).ConfigureAwait(false);
                await Stream.FlushAsync(ct).ConfigureAwait(false);
            }
            finally
            {
                WriteLock.Release();
            }
        }
    }
}
