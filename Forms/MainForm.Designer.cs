using System.Drawing;
using System.Windows.Forms;

namespace BluetoothChat.Forms
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private Panel topPanel;
        private Label lblNickname;
        private TextBox txtNickname;
        private Button btnScan;
        private Button btnListen;
        private Button btnDemo;
        private Button btnJoinMac;
        private Button btnAutoJoin;
        private Label lblMac;
        private TextBox txtMac;
        private Button btnCopyMac;

        private Panel leftPanel;
        private GroupBox grpDevices;
        private ListView lvDevices;
        private ColumnHeader colDevName;
        private ColumnHeader colDevAddress;
        private Button btnConnect;
        private Button btnPair;

        private GroupBox grpChannels;
        private ListView lvChannels;
        private ColumnHeader colChName;
        private ColumnHeader colChAddress;
        private ColumnHeader colChStatus;
        private Button btnDisconnect;

        private Panel rightPanel;
        private Panel transcriptPanel;
        private Panel filePanel;
        private Button btnSelectFile;
        private Button btnSendFile;
        private Label lblFile;
        private ProgressBar progressBar;
        private Panel inputPanel;
        private TextBox txtInput;
        private Button btnSend;

        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            this.topPanel = new Panel();
            this.lblNickname = new Label();
            this.txtNickname = new TextBox();
            this.btnScan = new Button();
            this.btnListen = new Button();
            this.btnDemo = new Button();
            this.btnJoinMac = new Button();
            this.btnAutoJoin = new Button();
            this.lblMac = new Label();
            this.txtMac = new TextBox();
            this.btnCopyMac = new Button();

            this.leftPanel = new Panel();
            this.grpDevices = new GroupBox();
            this.lvDevices = new ListView();
            this.colDevName = new ColumnHeader();
            this.colDevAddress = new ColumnHeader();
            this.btnConnect = new Button();
            this.btnPair = new Button();
            this.grpChannels = new GroupBox();
            this.lvChannels = new ListView();
            this.colChName = new ColumnHeader();
            this.colChAddress = new ColumnHeader();
            this.colChStatus = new ColumnHeader();
            this.btnDisconnect = new Button();

            this.rightPanel = new Panel();
            this.transcriptPanel = new Panel();
            this.filePanel = new Panel();
            this.btnSelectFile = new Button();
            this.btnSendFile = new Button();
            this.lblFile = new Label();
            this.progressBar = new ProgressBar();
            this.inputPanel = new Panel();
            this.txtInput = new TextBox();
            this.btnSend = new Button();

            this.statusStrip = new StatusStrip();
            this.statusLabel = new ToolStripStatusLabel();

            // ---------------------------------------------------------- top panel
            this.topPanel.Dock = DockStyle.Top;
            this.topPanel.Height = 78;
            this.topPanel.Padding = new Padding(8, 6, 8, 6);

            this.lblNickname.AutoSize = true;
            this.lblNickname.Location = new Point(10, 16);
            this.lblNickname.Text = "Nickname:";

            this.txtNickname.Location = new Point(82, 12);
            this.txtNickname.Size = new Size(150, 23);
            this.txtNickname.MaxLength = 32;
            this.txtNickname.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            this.btnScan.Location = new Point(244, 10);
            this.btnScan.Size = new Size(110, 27);
            this.btnScan.Text = "Scan Devices";
            this.btnScan.UseVisualStyleBackColor = true;
            this.btnScan.Click += new System.EventHandler(this.btnScan_Click);

            this.btnListen.Location = new Point(360, 10);
            this.btnListen.Size = new Size(120, 27);
            this.btnListen.Text = "Listen";
            this.btnListen.UseVisualStyleBackColor = true;
            this.btnListen.Click += new System.EventHandler(this.btnListen_Click);

            this.btnDemo.Location = new Point(490, 10);
            this.btnDemo.Size = new Size(128, 27);
            this.btnDemo.Text = "Add Demo Peer";
            this.btnDemo.UseVisualStyleBackColor = true;
            this.btnDemo.Click += new System.EventHandler(this.btnDemo_Click);

            this.btnJoinMac.Location = new Point(626, 10);
            this.btnJoinMac.Size = new Size(110, 27);
            this.btnJoinMac.Text = "Join by MAC...";
            this.btnJoinMac.UseVisualStyleBackColor = true;
            this.btnJoinMac.Click += new System.EventHandler(this.btnJoinMac_Click);

            this.btnAutoJoin.Location = new Point(742, 10);
            this.btnAutoJoin.Size = new Size(96, 27);
            this.btnAutoJoin.Text = "Auto-Join";
            this.btnAutoJoin.UseVisualStyleBackColor = true;
            this.btnAutoJoin.Click += new System.EventHandler(this.btnAutoJoin_Click);

            this.lblMac.AutoSize = true;
            this.lblMac.Location = new Point(10, 50);
            this.lblMac.Text = "This PC MAC:";

            this.txtMac.Location = new Point(100, 46);
            this.txtMac.Size = new Size(150, 23);
            this.txtMac.ReadOnly = true;
            this.txtMac.BackColor = SystemColors.Window;
            this.txtMac.TabStop = false;

            this.btnCopyMac.Location = new Point(258, 45);
            this.btnCopyMac.Size = new Size(62, 25);
            this.btnCopyMac.Text = "Copy";
            this.btnCopyMac.UseVisualStyleBackColor = true;
            this.btnCopyMac.Click += new System.EventHandler(this.btnCopyMac_Click);
            this.topPanel.Controls.Add(this.lblNickname);
            this.topPanel.Controls.Add(this.txtNickname);
            this.topPanel.Controls.Add(this.btnScan);
            this.topPanel.Controls.Add(this.btnListen);
            this.topPanel.Controls.Add(this.btnDemo);
            this.topPanel.Controls.Add(this.btnJoinMac);
            this.topPanel.Controls.Add(this.btnAutoJoin);
            this.topPanel.Controls.Add(this.lblMac);
            this.topPanel.Controls.Add(this.txtMac);
            this.topPanel.Controls.Add(this.btnCopyMac);

            // ---------------------------------------------------------- left panel
            this.leftPanel.Dock = DockStyle.Left;
            this.leftPanel.Width = 320;
            this.leftPanel.Padding = new Padding(6);

            this.grpDevices.Dock = DockStyle.Top;
            this.grpDevices.Height = 250;
            this.grpDevices.Text = "Nearby Bluetooth devices";
            this.grpDevices.Padding = new Padding(6);

            this.lvDevices.Dock = DockStyle.Fill;
            this.lvDevices.View = View.Details;
            this.lvDevices.FullRowSelect = true;
            this.lvDevices.MultiSelect = false;
            this.lvDevices.HideSelection = false;
            this.lvDevices.Columns.AddRange(new ColumnHeader[] { this.colDevName, this.colDevAddress });
            this.lvDevices.DoubleClick += new System.EventHandler(this.lvDevices_DoubleClick);
            this.lvDevices.SelectedIndexChanged += new System.EventHandler(this.lvDevices_SelectedIndexChanged);

            this.colDevName.Text = "Device";
            this.colDevName.Width = 170;
            this.colDevAddress.Text = "Address";
            this.colDevAddress.Width = 122;

            this.btnConnect.Dock = DockStyle.Bottom;
            this.btnConnect.Height = 30;
            this.btnConnect.Text = "Connect to Selected";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);

            this.btnPair.Dock = DockStyle.Bottom;
            this.btnPair.Height = 30;
            this.btnPair.Text = "Pair Selected (no Settings)";
            this.btnPair.UseVisualStyleBackColor = true;
            this.btnPair.Click += new System.EventHandler(this.btnPair_Click);

            this.grpDevices.Controls.Add(this.lvDevices);
            this.grpDevices.Controls.Add(this.btnPair);
            this.grpDevices.Controls.Add(this.btnConnect);

            this.grpChannels.Dock = DockStyle.Fill;
            this.grpChannels.Text = "Rooms and online peers";
            this.grpChannels.Padding = new Padding(6);

            this.lvChannels.Dock = DockStyle.Fill;
            this.lvChannels.View = View.Details;
            this.lvChannels.FullRowSelect = true;
            this.lvChannels.MultiSelect = false;
            this.lvChannels.HideSelection = false;
            this.lvChannels.Columns.AddRange(new ColumnHeader[] { this.colChName, this.colChAddress, this.colChStatus });
            this.lvChannels.SelectedIndexChanged += new System.EventHandler(this.lvChannels_SelectedIndexChanged);

            this.colChName.Text = "Channel";
            this.colChName.Width = 168;
            this.colChAddress.Text = "Address";
            this.colChAddress.Width = 108;
            this.colChStatus.Text = "Status";
            this.colChStatus.Width = 72;

            this.btnDisconnect.Dock = DockStyle.Bottom;
            this.btnDisconnect.Height = 30;
            this.btnDisconnect.Text = "Disconnect Selected Peer";
            this.btnDisconnect.UseVisualStyleBackColor = true;
            this.btnDisconnect.Click += new System.EventHandler(this.btnDisconnect_Click);

            this.grpChannels.Controls.Add(this.lvChannels);
            this.grpChannels.Controls.Add(this.btnDisconnect);

            this.leftPanel.Controls.Add(this.grpChannels);
            this.leftPanel.Controls.Add(this.grpDevices);

            // ---------------------------------------------------------- right panel
            this.rightPanel.Dock = DockStyle.Fill;
            this.rightPanel.Padding = new Padding(6);

            this.transcriptPanel.Dock = DockStyle.Fill;
            this.transcriptPanel.BackColor = Color.White;
            this.transcriptPanel.BorderStyle = BorderStyle.FixedSingle;

            this.filePanel.Dock = DockStyle.Bottom;
            this.filePanel.Height = 38;
            this.filePanel.Padding = new Padding(0, 5, 0, 5);

            this.btnSelectFile.Dock = DockStyle.Left;
            this.btnSelectFile.Width = 100;
            this.btnSelectFile.Text = "Select File...";
            this.btnSelectFile.UseVisualStyleBackColor = true;
            this.btnSelectFile.Click += new System.EventHandler(this.btnSelectFile_Click);

            this.btnSendFile.Dock = DockStyle.Left;
            this.btnSendFile.Width = 90;
            this.btnSendFile.Text = "Send File";
            this.btnSendFile.Enabled = false;
            this.btnSendFile.UseVisualStyleBackColor = true;
            this.btnSendFile.Click += new System.EventHandler(this.btnSendFile_Click);

            this.progressBar.Dock = DockStyle.Right;
            this.progressBar.Width = 220;
            this.progressBar.Minimum = 0;
            this.progressBar.Maximum = 1000;

            this.lblFile.Dock = DockStyle.Fill;
            this.lblFile.Text = "No file selected.";
            this.lblFile.TextAlign = ContentAlignment.MiddleLeft;
            this.lblFile.AutoEllipsis = true;

            this.filePanel.Controls.Add(this.lblFile);
            this.filePanel.Controls.Add(this.progressBar);
            this.filePanel.Controls.Add(this.btnSendFile);
            this.filePanel.Controls.Add(this.btnSelectFile);

            this.inputPanel.Dock = DockStyle.Bottom;
            this.inputPanel.Height = 100;
            this.inputPanel.Padding = new Padding(0, 6, 0, 0);

            this.txtInput.Dock = DockStyle.Fill;
            this.txtInput.Multiline = true;
            this.txtInput.ScrollBars = ScrollBars.Vertical;
            this.txtInput.Font = new Font("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
            this.txtInput.KeyDown += new KeyEventHandler(this.txtInput_KeyDown);

            this.btnSend.Dock = DockStyle.Right;
            this.btnSend.Width = 90;
            this.btnSend.Text = "Send";
            this.btnSend.UseVisualStyleBackColor = true;
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);

            this.inputPanel.Controls.Add(this.txtInput);
            this.inputPanel.Controls.Add(this.btnSend);

            this.rightPanel.Controls.Add(this.transcriptPanel);
            this.rightPanel.Controls.Add(this.filePanel);
            this.rightPanel.Controls.Add(this.inputPanel);

            // ---------------------------------------------------------- status strip
            this.statusStrip.Items.AddRange(new ToolStripItem[] { this.statusLabel });
            this.statusLabel.Text = "Ready.";
            this.statusLabel.Spring = true;
            this.statusLabel.TextAlign = ContentAlignment.MiddleLeft;

            // ---------------------------------------------------------- form
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(1000, 700);
            this.MinimumSize = new Size(900, 600);
            this.Text = "Bluetooth Chat";
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            this.Controls.Add(this.rightPanel);
            this.Controls.Add(this.leftPanel);
            this.Controls.Add(this.topPanel);
            this.Controls.Add(this.statusStrip);
            this.FormClosing += new FormClosingEventHandler(this.MainForm_FormClosing);

            this.txtNickname.Leave += new System.EventHandler(this.txtNickname_Leave);
            this.txtNickname.KeyDown += new KeyEventHandler(this.txtNickname_KeyDown);
        }
    }
}
