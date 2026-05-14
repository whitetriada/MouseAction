using MouseAction.Interop;
using MouseAction.Models;

namespace MouseAction.Forms;

public sealed class HotkeyEditorForm : Form
{
    private readonly TextBox _previewTextBox = new();
    private readonly Label _validationLabel = new();
    private readonly Button _okButton = new();
    private HotkeyDefinition? _capturedHotkey;

    public HotkeyDefinition? SelectedHotkey => _capturedHotkey?.Clone();

    public HotkeyEditorForm(HotkeyDefinition currentHotkey)
    {
        _capturedHotkey = currentHotkey.Clone();

        Text = "Capture Hotkey";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(420, 180);
        KeyPreview = true;
        ShowInTaskbar = false;

        InitializeLayout();
        UpdatePreview();
    }

    private void InitializeLayout()
    {
        var instructionLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 44,
            Text = "Press the new global hotkey combination.\r\nUse Ctrl, Shift, or Alt plus a regular key.",
            Padding = new Padding(12, 12, 12, 0)
        };

        _previewTextBox.Dock = DockStyle.Top;
        _previewTextBox.Margin = new Padding(12);
        _previewTextBox.ReadOnly = true;
        _previewTextBox.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _previewTextBox.TextAlign = HorizontalAlignment.Center;
        _previewTextBox.Height = 36;

        _validationLabel.Dock = DockStyle.Top;
        _validationLabel.Height = 24;
        _validationLabel.Padding = new Padding(12, 4, 12, 0);
        _validationLabel.TextAlign = ContentAlignment.MiddleCenter;
        _validationLabel.ForeColor = Color.Firebrick;

        var buttonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 8, 12, 8)
        };

        _okButton.Text = "OK";
        _okButton.AutoSize = true;
        _okButton.Enabled = _capturedHotkey is not null;
        _okButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancelButton = new Button
        {
            Text = "Cancel",
            AutoSize = true,
            DialogResult = DialogResult.Cancel
        };

        var clearButton = new Button
        {
            Text = "Reset Default",
            AutoSize = true
        };

        clearButton.Click += (_, _) =>
        {
            _capturedHotkey = HotkeyDefinition.Default();
            UpdatePreview();
        };

        buttonsPanel.Controls.Add(_okButton);
        buttonsPanel.Controls.Add(cancelButton);
        buttonsPanel.Controls.Add(clearButton);

        Controls.Add(buttonsPanel);
        Controls.Add(_validationLabel);
        Controls.Add(_previewTextBox);
        Controls.Add(instructionLabel);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        if (IsModifierKey(e.KeyCode))
        {
            e.SuppressKeyPress = true;
            return;
        }

        var modifiers = HotkeyModifiers.None;

        if (e.Control)
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (e.Shift)
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (e.Alt)
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        _capturedHotkey = new HotkeyDefinition
        {
            Key = e.KeyCode,
            Modifiers = modifiers
        };

        UpdatePreview();
        e.SuppressKeyPress = true;
    }

    private static bool IsModifierKey(Keys key)
    {
        return key is Keys.ShiftKey or Keys.ControlKey or Keys.Menu
            or Keys.LShiftKey or Keys.RShiftKey
            or Keys.LControlKey or Keys.RControlKey
            or Keys.LMenu or Keys.RMenu;
    }

    private void UpdatePreview()
    {
        _previewTextBox.Text = _capturedHotkey?.ToString() ?? "Not set";
        var hasValidHotkey = HasValidHotkey(_capturedHotkey);
        _validationLabel.Text = hasValidHotkey
            ? string.Empty
            : "Global hotkeys must include Ctrl, Alt, or Shift.";
        _okButton.Enabled = hasValidHotkey;
    }

    private static bool HasValidHotkey(HotkeyDefinition? hotkey)
    {
        return hotkey is not null
            && !hotkey.IsEmpty
            && hotkey.Modifiers != HotkeyModifiers.None;
    }
}
