using System.Drawing;
using System.Windows.Forms;

namespace BluetoothChat.Forms
{
    /// <summary>Small modal prompt for the "Join by MAC" command (RFCOMM peer address).</summary>
    internal sealed class MacPromptForm : Form
    {
        private readonly TextBox _textBox;

        public MacPromptForm()
        {
            Text = "Join room by MAC";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(380, 118);
            Font = new Font("Segoe UI", 9F);

            var label = new Label
            {
                Text = "Peer Bluetooth MAC address (e.g. AA:BB:CC:DD:EE:FF):",
                Location = new Point(12, 12),
                AutoSize = true
            };

            _textBox = new TextBox
            {
                Location = new Point(12, 34),
                Width = 356,
                MaxLength = 32
            };

            var ok = new Button
            {
                Text = "Connect",
                DialogResult = DialogResult.OK,
                Location = new Point(212, 76),
                Size = new Size(75, 27)
            };

            var cancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new Point(293, 76),
                Size = new Size(75, 27)
            };

            Controls.Add(label);
            Controls.Add(_textBox);
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        public string MacText
        {
            get { return _textBox.Text; }
        }
    }
}
