using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace BluetoothChat
{
    /// <summary>
    /// One endpoint of an in-memory, bidirectional byte pipe. Writes to one side are
    /// readable from the other. Used only by the local demo peer.
    /// </summary>
    internal sealed class LoopbackStream : Stream
    {
        private readonly BlockingCollection<byte[]> _inbox = new BlockingCollection<byte[]>();
        private readonly object _sync = new object();
        private LoopbackStream _peer;
        private byte[] _current;
        private int _currentOffset;
        private volatile bool _disposed;

        public static void CreatePair(out LoopbackStream appSide, out LoopbackStream peerSide)
        {
            appSide = new LoopbackStream();
            peerSide = new LoopbackStream();
            appSide._peer = peerSide;
            peerSide._peer = appSide;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (count <= 0) return 0;

            while (true)
            {
                if (_disposed) return 0;

                lock (_sync)
                {
                    if (_current != null && _currentOffset < _current.Length)
                    {
                        int n = Math.Min(count, _current.Length - _currentOffset);
                        Buffer.BlockCopy(_current, _currentOffset, buffer, offset, n);
                        _currentOffset += n;
                        if (_currentOffset >= _current.Length)
                        {
                            _current = null;
                            _currentOffset = 0;
                        }
                        return n;
                    }
                }

                byte[] chunk;
                try
                {
                    chunk = _inbox.Take();
                }
                catch (InvalidOperationException)
                {
                    return 0; // completed and empty => EOF
                }

                lock (_sync)
                {
                    _current = chunk;
                    _currentOffset = 0;
                }
            }
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        {
            // The blocking Take is released by disposing either end of the pair.
            return Task.Run(() => Read(buffer, offset, count), ct);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(LoopbackStream));
            if (_peer == null) throw new InvalidOperationException("Loopback stream is not paired.");

            var copy = new byte[count];
            Buffer.BlockCopy(buffer, offset, copy, 0, count);
            _peer.Enqueue(copy);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Write(buffer, offset, count);
            return Task.CompletedTask;
        }

        private void Enqueue(byte[] data)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(LoopbackStream));
            try
            {
                _inbox.Add(data);
            }
            catch (InvalidOperationException)
            {
                throw new ObjectDisposedException(nameof(LoopbackStream));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                try { _inbox.CompleteAdding(); } catch { }

                LoopbackStream peer = _peer;
                if (peer != null) peer.CloseFromPeer();
            }

            base.Dispose(disposing);
        }

        private void CloseFromPeer()
        {
            if (_disposed) return;
            _disposed = true;
            try { _inbox.CompleteAdding(); } catch { }
        }

        public override void Flush() { }

        public override bool CanRead { get { return true; } }
        public override bool CanWrite { get { return true; } }
        public override bool CanSeek { get { return false; } }

        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

        public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
        public override void SetLength(long value) { throw new NotSupportedException(); }
    }

    /// <summary>
    /// Scripted peer that speaks the real wire protocol over an in-memory pipe.
    /// It answers PING, echoes PUBLIC text, replies to PRIVATE text and acknowledges
    /// received files. No Bluetooth adapter is involved.
    /// </summary>
    internal static class DemoPeer
    {
        public static async Task RunBotAsync(Stream botStream, string botId, string botNickname,
                                             string appId, Func<bool> isClosed)
        {
            var writeLock = new SemaphoreSlim(1, 1);

            Func<Frame, Task> send = async frame =>
            {
                byte[] bytes = Protocol.Encode(frame);
                await writeLock.WaitAsync().ConfigureAwait(false);
                try
                {
                    await botStream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                    await botStream.FlushAsync().ConfigureAwait(false);
                }
                finally
                {
                    writeLock.Release();
                }
            };

            try
            {
                await send(Protocol.Hello(botId, botNickname)).ConfigureAwait(false);

                while (!isClosed())
                {
                    string header = await FrameReader.ReadHeaderLineAsync(botStream, 8192, CancellationToken.None)
                        .ConfigureAwait(false);
                    if (header == null) break;

                    Frame frame;
                    try
                    {
                        frame = Protocol.Parse(header);
                    }
                    catch
                    {
                        break; // malformed demo input is never expected
                    }

                    switch (frame.PayloadType)
                    {
                        case Protocol.TypePing:
                            await send(Protocol.Pong(botId, botNickname)).ConfigureAwait(false);
                            break;

                        case Protocol.TypeHello:
                        case Protocol.TypeNick:
                            break;

                        case Protocol.TypeText:
                            if (string.Equals(frame.Scope, Protocol.PublicScope, StringComparison.OrdinalIgnoreCase))
                            {
                                await Task.Delay(350).ConfigureAwait(false);
                                await send(Protocol.Text(botId, botNickname, Protocol.PublicScope,
                                    Protocol.TargetPublic, "Demo echo: " + frame.Text)).ConfigureAwait(false);
                            }
                            else if (string.Equals(frame.TargetId, botId, StringComparison.OrdinalIgnoreCase))
                            {
                                await Task.Delay(300).ConfigureAwait(false);
                                await send(Protocol.Text(botId, botNickname, Protocol.PrivateScope,
                                    appId, "Demo reply: " + frame.Text)).ConfigureAwait(false);
                            }
                            break;

                        case Protocol.TypeFile:
                            await FrameReader.DiscardAsync(botStream, frame.FileSize, CancellationToken.None)
                                .ConfigureAwait(false);

                            bool isPublic = string.Equals(frame.Scope, Protocol.PublicScope, StringComparison.OrdinalIgnoreCase);
                            await send(Protocol.Text(
                                botId, botNickname,
                                isPublic ? Protocol.PublicScope : Protocol.PrivateScope,
                                isPublic ? Protocol.TargetPublic : appId,
                                "Demo peer received file \"" + FileNames.Sanitize(frame.FileName) + "\" (" +
                                FileNames.FormatSize(frame.FileSize) + ")."))
                                .ConfigureAwait(false);
                            break;
                    }
                }
            }
            catch
            {
                // The app closed the pipe or the demo peer was removed.
            }
            finally
            {
                try { writeLock.Dispose(); } catch { }
            }
        }
    }
}
