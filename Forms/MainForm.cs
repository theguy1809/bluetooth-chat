using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using InTheHand.Net;
using InTheHand.Net.Bluetooth;

namespace BluetoothChat.Forms
{
    public partial class MainForm : Form
    {
        private sealed class Channel
        {
            public string Key;
            public string Title;
            public string Address;
            public bool IsPublic;
            public bool IsOnline;
            public int Unread;
            public RichTextBox View;
        }

        private const string PublicKey = "PUBLIC";

        private readonly ChatServer _server;
        private readonly BluetoothDiscovery _discovery = new BluetoothDiscovery();
        private readonly Dictionary<string, Channel> _channels =
            new Dictionary<string, Channel>(StringComparer.OrdinalIgnoreCase);

        private string _activeKey = PublicKey;
        private string _selectedFilePath;
        private bool _scanning;
        private bool _transferring;
        private bool _autoJoining;
        private bool _pairing;
        private bool _suppressSelection;
        private Font _boldFont;

        public MainForm()
        {
            InitializeComponent();

            _boldFont = new Font(lvChannels.Font, FontStyle.Bold);
            _server = new ChatServer();

            _server.PeerConnected += peer => Post(() => HandlePeerConnected(peer));
            _server.PeerUpdated += peer => Post(() => HandlePeerUpdated(peer));
            _server.PeerDisconnected += (peerId, reason) => Post(() => HandlePeerDisconnected(peerId, reason));
            _server.MessageReceived += message => Post(() => HandleMessage(message));
            _server.TransferProgressReceived += progress => Post(() => HandleTransferProgress(progress));
            _server.Status += text => Post(() => SetStatus(text));

            txtNickname.Text = _server.Nickname;

            Channel publicRoom = GetOrCreateChannel(PublicKey, "Public Room", string.Empty, true);
            if (FindItem(PublicKey) == null)
            {
                var item = new ListViewItem(new[] { "Public Room", string.Empty, "Online" });
                item.Tag = PublicKey;
                lvChannels.Items.Add(item);
            }

            ActivateChannel(publicRoom.Key);
            UpdateAdapterState();
            UpdateDemoButton();
        }

        // ------------------------------------------------------------- channels

        private Channel PublicChannel
        {
            get { return GetOrCreateChannel(PublicKey, "Public Room", string.Empty, true); }
        }

        private Channel GetChannel(string key)
        {
            Channel channel;
            return _channels.TryGetValue(key, out channel) ? channel : null;
        }

        private Channel GetOrCreateChannel(string key, string title, string address, bool isPublic)
        {
            Channel existing;
            if (_channels.TryGetValue(key, out existing))
            {
                if (!string.IsNullOrEmpty(title)) existing.Title = title;
                if (!string.IsNullOrEmpty(address)) existing.Address = address;
                return existing;
            }

            var view = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
                HideSelection = false,
                DetectUrls = false,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Visible = false
            };

            var channel = new Channel
            {
                Key = key,
                Title = string.IsNullOrEmpty(title) ? key : title,
                Address = address ?? string.Empty,
                IsPublic = isPublic,
                IsOnline = true,
                View = view
            };

            transcriptPanel.Controls.Add(view);
            _channels[key] = channel;
            return channel;
        }

        private ListViewItem FindItem(string key)
        {
            foreach (ListViewItem item in lvChannels.Items)
            {
                string tag = item.Tag as string;
                if (string.Equals(tag, key, StringComparison.OrdinalIgnoreCase)) return item;
            }
            return null;
        }

        private void UpdateChannelItem(Channel channel)
        {
            ListViewItem item = FindItem(channel.Key);
            if (item == null) return;

            item.Text = channel.Unread > 0 ? channel.Title + " (" + channel.Unread + ")" : channel.Title;
            item.SubItems[1].Text = channel.Address;
            item.SubItems[2].Text = (channel.IsPublic || channel.IsOnline) ? "Online" : "Offline";
            item.Font = channel.Unread > 0 ? _boldFont : lvChannels.Font;
            item.ForeColor = channel.Unread > 0 ? Color.DarkRed : lvChannels.ForeColor;
        }

        private void ActivateChannel(string key)
        {
            Channel channel = GetChannel(key);
            if (channel == null) return;

            _activeKey = channel.Key;

            foreach (Channel other in _channels.Values)
            {
                other.View.Visible = ReferenceEquals(other, channel);
            }
            channel.View.BringToFront();

            channel.Unread = 0;
            UpdateChannelItem(channel);

            ListViewItem item = FindItem(channel.Key);
            if (item != null)
            {
                _suppressSelection = true;
                item.Selected = true;
                item.Focused = true;
                _suppressSelection = false;
            }

            Text = "Bluetooth Chat - " + (channel.IsPublic ? "Public Room" : channel.Title);
            UpdateComposerState();
        }

        private void UpdateComposerState()
        {
            bool isPublic = string.Equals(_activeKey, PublicKey, StringComparison.OrdinalIgnoreCase);
            bool online = isPublic || FindPeer(_activeKey) != null;

            txtInput.Enabled = online;
            btnSend.Enabled = online;
            btnSendFile.Enabled = online && _selectedFilePath != null && !_transferring;
            btnDisconnect.Enabled = !isPublic && online;
        }

        private PeerSession FindPeer(string peerId)
        {
            return _server.Peers.FirstOrDefault(
                p => string.Equals(p.PeerId, peerId, StringComparison.OrdinalIgnoreCase));
        }

        private static string ChannelAddress(PeerSession peer)
        {
            return string.Equals(peer.PeerId, ChatServer.DemoPeerId, StringComparison.OrdinalIgnoreCase)
                ? "local demo"
                : peer.AddressText;
        }

        // ------------------------------------------------------------- server events

        private void HandlePeerConnected(PeerSession peer)
        {
            string address = ChannelAddress(peer);
            Channel channel = GetOrCreateChannel(peer.PeerId, peer.Nickname, address, false);
            channel.IsOnline = true;
            channel.Title = peer.Nickname;
            channel.Address = address;

            if (FindItem(peer.PeerId) == null)
            {
                var item = new ListViewItem(new[] { peer.Nickname, address, "Online" });
                item.Tag = peer.PeerId;
                lvChannels.Items.Add(item);
            }

            UpdateChannelItem(channel);
            AppendSystem(channel, "Connected to " + peer.Nickname + " (" + address + ").");
            AppendSystem(PublicChannel, peer.Nickname + " (" + address + ") joined.");
            UpdateComposerState();
            UpdateDemoButton();
        }

        private void HandlePeerUpdated(PeerSession peer)
        {
            Channel channel = GetChannel(peer.PeerId);
            if (channel == null) return;

            channel.Title = peer.Nickname;
            channel.Address = ChannelAddress(peer);
            UpdateChannelItem(channel);

            if (string.Equals(_activeKey, peer.PeerId, StringComparison.OrdinalIgnoreCase))
                Text = "Bluetooth Chat - " + peer.Nickname;
        }

        private void HandlePeerDisconnected(string peerId, string reason)
        {
            Channel channel = GetChannel(peerId);
            string name = channel != null ? channel.Title : peerId;

            if (channel != null)
            {
                channel.IsOnline = false;
                channel.Unread = 0;
                AppendSystem(channel, "Disconnected: " + reason);
            }

            ListViewItem item = FindItem(peerId);
            if (item != null)
            {
                _suppressSelection = true;
                lvChannels.Items.Remove(item);
                _suppressSelection = false;
            }

            AppendSystem(PublicChannel, name + " left (" + reason + ")");

            if (string.Equals(_activeKey, peerId, StringComparison.OrdinalIgnoreCase))
                ActivateChannel(PublicKey);
            else
                UpdateComposerState();

            UpdateDemoButton();
        }

        private void HandleMessage(ChatMessage message)
        {
            bool isPublic = string.Equals(message.ChannelKey, PublicKey, StringComparison.OrdinalIgnoreCase);
            Channel channel = GetOrCreateChannel(
                message.ChannelKey,
                isPublic ? "Public Room" : message.Sender,
                string.Empty,
                isPublic);

            Append(channel, message);

            bool countsAsUnread = message.Kind == ChatMessageKind.Text || message.Kind == ChatMessageKind.File;
            if (countsAsUnread && !string.Equals(_activeKey, channel.Key, StringComparison.OrdinalIgnoreCase))
            {
                channel.Unread++;
                UpdateChannelItem(channel);
            }
        }

        private void HandleTransferProgress(TransferProgress progress)
        {
            int value = (int)Math.Round(progress.Percent * 10.0);
            progressBar.Value = Math.Max(progressBar.Minimum, Math.Min(progressBar.Maximum, value));

            lblFile.Text = (progress.Incoming ? "Receiving \"" : "Sending \"") + progress.FileName + "\"  " +
                           FileNames.FormatSize(progress.BytesDone) + " / " + FileNames.FormatSize(progress.BytesTotal) +
                           "  (" + (int)progress.Percent + "%)";
        }

        private void Append(Channel channel, ChatMessage message)
        {
            Color color;
            string prefix;

            switch (message.Kind)
            {
                case ChatMessageKind.Text:
                    color = Color.Black;
                    prefix = "[" + message.TimestampLocal.ToString("HH:mm:ss") + "] " + message.Sender + ": ";
                    break;
                case ChatMessageKind.File:
                    color = Color.FromArgb(0, 102, 153);
                    prefix = "[" + message.TimestampLocal.ToString("HH:mm:ss") + "] " + message.Sender + " ";
                    break;
                case ChatMessageKind.Error:
                    color = Color.Firebrick;
                    prefix = "[" + message.TimestampLocal.ToString("HH:mm:ss") + "] ! ";
                    break;
                case ChatMessageKind.History:
                    color = Color.SlateGray;
                    prefix = "[" + message.TimestampLocal.ToString("HH:mm:ss") + "] (history) " + message.Sender + ": ";
                    break;
                default:
                    color = Color.Gray;
                    prefix = "[" + message.TimestampLocal.ToString("HH:mm:ss") + "] * ";
                    break;
            }

            RichTextBox view = channel.View;
            view.SelectionStart = view.TextLength;
            view.SelectionLength = 0;
            view.SelectionColor = color;
            view.AppendText(prefix + message.Text + Environment.NewLine);
            view.SelectionColor = view.ForeColor;
            view.SelectionStart = view.TextLength;
            view.ScrollToCaret();
        }

        private void AppendSystem(Channel channel, string text)
        {
            Append(channel, new ChatMessage
            {
                ChannelKey = channel.Key,
                Sender = "System",
                Text = text,
                Kind = ChatMessageKind.System,
                TimestampLocal = DateTime.Now
            });
        }

        private void SetStatus(string text)
        {
            statusLabel.Text = text;
        }

        private void UpdateAdapterState()
        {
            string adapterDetail = null;
            bool available;
            try { available = ChatServer.TryGetAdapterStatus(out adapterDetail); }
            catch (Exception ex) { available = false; adapterDetail = ex.Message; }

            // Never disable the actions: the adapter may be switched on after startup,
            // and every action reports a precise error if it still cannot run.
            btnScan.Enabled = !_scanning;
            btnListen.Enabled = true;
            btnConnect.Enabled = !_pairing;
            btnPair.Enabled = !_pairing;
            btnJoinMac.Enabled = true;
            btnAutoJoin.Enabled = !_autoJoining;

            if (!available)
            {
                string reason = string.IsNullOrWhiteSpace(adapterDetail) ? string.Empty : " Windows said: " + adapterDetail;
                SetStatus("Bluetooth is off or unavailable. Turn it on, then click Listen to retry." + reason);
            }
            else if (statusLabel.Text == "Ready." || statusLabel.Text.StartsWith("Bluetooth is off", StringComparison.Ordinal))
            {
                SetStatus("Ready. This PC is " + LocalAddressText() + ". Listening uses RFCOMM channels " +
                          string.Join("/", BtTransport.ChannelCandidates) + ".");
            }

            UpdateMacBar();
        }

        private string LocalAddressText()
        {
            string id = _server.MyId;
            return id != null && id.Length == 12 ? BluetoothAddressUtil.Format(id) : id;
        }

        private void UpdateMacBar()
        {
            DiscoveredDevice selected = SelectedDevice();
            if (selected != null && selected.Address != null)
            {
                lblMac.Text = "Selected MAC:";
                txtMac.Text = selected.AddressText;
                return;
            }

            lblMac.Text = "This PC MAC:";
            string id = _server.MyId;
            txtMac.Text = id != null && id.Length == 12
                ? BluetoothAddressUtil.Format(id)
                : "(Bluetooth off)";
        }

        private void btnCopyMac_Click(object sender, EventArgs e)
        {
            string value = txtMac.Text;
            if (string.IsNullOrWhiteSpace(value) || BluetoothAddressUtil.Normalize(value) == null)
            {
                SetStatus("No MAC address to copy yet. Turn Bluetooth on, then click Listen.");
                return;
            }

            try
            {
                Clipboard.SetText(value);
                SetStatus("Copied " + value + " to the clipboard.");
            }
            catch (Exception ex)
            {
                SetStatus("Could not copy the MAC address: " + ex.Message);
            }
        }

        private void lvDevices_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateMacBar();
        }

        private void UpdateDemoButton()
        {
            btnDemo.Text = _server.HasDemoPeer ? "Remove Demo Peer" : "Add Demo Peer";
        }

        /// <summary>Marshals a callback from any thread onto the UI thread.</summary>
        private void Post(Action action)
        {
            if (IsDisposed || Disposing) return;

            try
            {
                if (IsHandleCreated && InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch (InvalidOperationException) { }
        }

        // ------------------------------------------------------------- UI handlers

        private void btnScan_Click(object sender, EventArgs e)
        {
            ScanAsync();
        }

        private async void ScanAsync()
        {
            if (_scanning) return;

            _scanning = true;
            btnScan.Enabled = false;
            SetStatus("Reading the Bluetooth device list...");

            try
            {
                List<DiscoveredDevice> devices = await _discovery.ScanAsync(CancellationToken.None);

                lvDevices.BeginUpdate();
                lvDevices.Items.Clear();
                foreach (DiscoveredDevice device in devices)
                {
                    string name = device.Name + (device.Remembered ? "  [paired]" : string.Empty);
                    var item = new ListViewItem(new[] { name, device.AddressText });
                    item.Tag = device;
                    lvDevices.Items.Add(item);
                }
                lvDevices.EndUpdate();

                SetStatus(devices.Count == 0
                    ? "No known Bluetooth devices. Pair the other PC in Windows Settings, then scan again."
                    : "Scan complete: " + devices.Count + " device(s) known to Windows.");
            }
            catch (Exception ex)
            {
                SetStatus("Scan failed: " + ex.Message);
            }
            finally
            {
                _scanning = false;
                btnScan.Enabled = true;
                UpdateAdapterState();
            }
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            await ConnectSelectedDeviceAsync();
        }

        private async void lvDevices_DoubleClick(object sender, EventArgs e)
        {
            await ConnectSelectedDeviceAsync();
        }

        private async System.Threading.Tasks.Task ConnectSelectedDeviceAsync()
        {
            DiscoveredDevice device = SelectedDevice();
            if (device == null || device.Address == null)
            {
                SetStatus("Select a Bluetooth device first.");
                return;
            }

            btnConnect.Enabled = false;
            SetStatus("Connecting to " + device.Name + " (" + device.AddressText + ")...");

            try
            {
                await _server.ConnectAsync(device.Address);
                SetStatus("Connected to " + device.Name + ".");
            }
            catch (Exception ex)
            {
                string message = ex.Message;
                if (message.IndexOf("authenticat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("pair", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    message += " Use \"Pair Selected\" to pair without leaving the app.";
                }
                SetStatus("Connect failed: " + message);
            }
            finally
            {
                btnConnect.Enabled = true;
                UpdateComposerState();
            }
        }

        private async void btnPair_Click(object sender, EventArgs e)
        {
            if (_pairing) return;

            DiscoveredDevice device = SelectedDevice();
            if (device == null || device.Address == null)
            {
                SetStatus("Select a Bluetooth device first, then press Pair.");
                return;
            }

            _pairing = true;
            btnPair.Enabled = false;
            btnConnect.Enabled = false;
            SetStatus("Pairing with " + device.Name + ". Confirm the code on both PCs if asked...");

            try
            {
                string result = await BluetoothPairing.PairAsync(Handle, device.Address, device.Name);
                SetStatus(result);

                if (result.StartsWith("Paired with", StringComparison.Ordinal))
                {
                    await ConnectSelectedDeviceAsync();
                }
            }
            catch (Exception ex)
            {
                SetStatus("Pairing failed: " + ex.Message);
            }
            finally
            {
                _pairing = false;
                btnPair.Enabled = true;
                btnConnect.Enabled = true;
            }
        }

        private DiscoveredDevice SelectedDevice()
        {
            if (lvDevices.SelectedItems.Count == 0) return null;
            return lvDevices.SelectedItems[0].Tag as DiscoveredDevice;
        }

        private void btnListen_Click(object sender, EventArgs e)
        {
            try
            {
                if (_server.IsListening)
                {
                    _server.StopListening();
                    btnListen.Text = "Listen";
                }
                else
                {
                    _server.StartListening();
                    btnListen.Text = "Stop Listening";
                }
            }
            catch (Exception ex)
            {
                SetStatus("Bluetooth error: " + ex.Message);
            }
            finally
            {
                // The radio may have been switched on since startup: refresh the MAC bar
                // and the status text from the live adapter probe.
                UpdateAdapterState();
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            if (string.Equals(_activeKey, PublicKey, StringComparison.OrdinalIgnoreCase)) return;
            _server.DisconnectPeer(_activeKey, "Disconnected by you.");
        }

        private void btnDemo_Click(object sender, EventArgs e)
        {
            try
            {
                if (_server.HasDemoPeer)
                    _server.DisconnectPeer(ChatServer.DemoPeerId, "Demo peer removed.");
                else
                    _server.AddDemoPeer();
            }
            catch (Exception ex)
            {
                SetStatus("Demo peer error: " + ex.Message);
            }

            UpdateDemoButton();
        }

        private async void btnJoinMac_Click(object sender, EventArgs e)
        {
            using (var dialog = new MacPromptForm())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                string normalized = BluetoothAddressUtil.Normalize(dialog.MacText);
                if (normalized == null)
                {
                    MessageBox.Show(this,
                        "That is not a valid Bluetooth MAC address. Use 12 hex digits, for example AA:BB:CC:DD:EE:FF.",
                        "Invalid MAC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string formatted = BluetoothAddressUtil.Format(normalized);
                btnJoinMac.Enabled = false;
                SetStatus("Joining " + formatted + "...");

                try
                {
                    BluetoothAddress address = BluetoothAddress.Parse(formatted);
                    await _server.ConnectAsync(address);
                    SetStatus("Connected to " + formatted + ".");
                }
                catch (Exception ex)
                {
                    SetStatus("Join failed: " + ex.Message);
                }
                finally
                {
                    btnJoinMac.Enabled = true;
                    UpdateComposerState();
                }
            }
        }

        private async void btnAutoJoin_Click(object sender, EventArgs e)
        {
            if (_autoJoining)
            {
                _autoJoining = false;
                SetStatus("Auto-join will stop after the current step.");
                return;
            }

            if (_server.Peers.Count > 0)
            {
                SetStatus("Already connected to a peer.");
                return;
            }

            _autoJoining = true;
            btnAutoJoin.Text = "Stop Auto-Join";

            try
            {
                SetStatus("Auto-join: scanning for devices...");
                List<DiscoveredDevice> devices = await _discovery.ScanAsync(CancellationToken.None);

                List<DiscoveredDevice> candidates = devices
                    .Where(d => d.Address != null)
                    .Where(d => !string.Equals(BluetoothAddressUtil.Normalize(d.Address), _server.MyId,
                                               StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(d => d.Remembered)
                    .Take(5)
                    .ToList();

                if (candidates.Count == 0)
                {
                    SetStatus("Auto-join: no candidate devices found.");
                    return;
                }

                foreach (DiscoveredDevice device in candidates)
                {
                    if (!_autoJoining || _server.Peers.Count > 0) break;

                    SetStatus("Auto-join: trying " + device.Name + " (" + device.AddressText + ")...");
                    try
                    {
                        await _server.ConnectAsync(device.Address, 8000);
                    }
                    catch
                    {
                        // Not a chat peer, busy, or out of range: try the next candidate.
                    }
                }

                SetStatus(_server.Peers.Count > 0
                    ? "Auto-join connected."
                    : "Auto-join finished: no chat peer answered.");
            }
            catch (Exception ex)
            {
                SetStatus("Auto-join failed: " + ex.Message);
            }
            finally
            {
                _autoJoining = false;
                btnAutoJoin.Text = "Auto-Join";
            }
        }

        private void lvChannels_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressSelection) return;
            if (lvChannels.SelectedItems.Count == 0) return;

            string key = lvChannels.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(key)) return;
            if (string.Equals(key, _activeKey, StringComparison.OrdinalIgnoreCase)) return;

            ActivateChannel(key);
        }

        private void txtNickname_Leave(object sender, EventArgs e)
        {
            ApplyNickname();
        }

        private void txtNickname_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyNickname();
            }
        }

        private void ApplyNickname()
        {
            string clean = MessageRouter.SanitizeNickname(txtNickname.Text);
            txtNickname.Text = clean;
            _server.Nickname = clean;
            SetStatus("Nickname set to \"" + clean + "\".");
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            SendCurrentMessageAsync();
        }

        private void txtInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                SendCurrentMessageAsync();
            }
        }

        private async void SendCurrentMessageAsync()
        {
            string text = txtInput.Text;
            if (string.IsNullOrWhiteSpace(text)) return;

            try
            {
                if (string.Equals(_activeKey, PublicKey, StringComparison.OrdinalIgnoreCase))
                    await _server.SendTextAsync(Protocol.PublicScope, Protocol.TargetPublic, text);
                else
                    await _server.SendTextAsync(Protocol.PrivateScope, _activeKey, text);

                txtInput.Clear();
                txtInput.Focus();
            }
            catch (Exception ex)
            {
                HandleMessage(new ChatMessage
                {
                    ChannelKey = _activeKey,
                    Sender = "System",
                    Text = "Send failed: " + ex.Message,
                    Kind = ChatMessageKind.Error,
                    TimestampLocal = DateTime.Now
                });
            }
        }

        private void btnSelectFile_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Select a small file to send";
                dialog.Filter = "All files (*.*)|*.*";
                dialog.CheckFileExists = true;

                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                var info = new FileInfo(dialog.FileName);
                if (!info.Exists)
                {
                    MessageBox.Show(this, "The selected file no longer exists.", "File not found",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (info.Length <= 0)
                {
                    MessageBox.Show(this, "Empty files cannot be sent.", "Invalid file",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (info.Length > AppSettings.MaxFileBytes)
                {
                    MessageBox.Show(this,
                        "The file is larger than the " + (AppSettings.MaxFileBytes / (1024 * 1024)) + " MB limit.",
                        "File too large", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _selectedFilePath = dialog.FileName;
                lblFile.Text = info.Name + " (" + FileNames.FormatSize(info.Length) + ")";
                progressBar.Value = 0;
                UpdateComposerState();
            }
        }

        private async void btnSendFile_Click(object sender, EventArgs e)
        {
            if (_selectedFilePath == null || _transferring) return;

            _transferring = true;
            btnSelectFile.Enabled = false;
            UpdateComposerState();
            SetStatus("Transferring file...");

            try
            {
                var progress = new Progress<TransferProgress>(HandleTransferProgress);

                if (string.Equals(_activeKey, PublicKey, StringComparison.OrdinalIgnoreCase))
                    await _server.SendFileAsync(Protocol.PublicScope, Protocol.TargetPublic, _selectedFilePath, progress);
                else
                    await _server.SendFileAsync(Protocol.PrivateScope, _activeKey, _selectedFilePath, progress);

                SetStatus("File transfer finished.");
            }
            catch (Exception ex)
            {
                SetStatus("File transfer failed: " + ex.Message);
                HandleMessage(new ChatMessage
                {
                    ChannelKey = _activeKey,
                    Sender = "System",
                    Text = "File transfer failed: " + ex.Message,
                    Kind = ChatMessageKind.Error,
                    TimestampLocal = DateTime.Now
                });
            }
            finally
            {
                _transferring = false;
                btnSelectFile.Enabled = true;
                UpdateComposerState();
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try { _server.Shutdown(); } catch { }
            try { _server.Dispose(); } catch { }
            try { if (_boldFont != null) _boldFont.Dispose(); } catch { }
        }
    }
}
