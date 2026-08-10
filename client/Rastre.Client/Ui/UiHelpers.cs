namespace Rastre.Client.Ui;

internal static class UiHelpers
{
    public static void EnableDoubleBuffer(Control control)
    {
        typeof(Control)
            .GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(control, true, null);
    }

    public static Panel CreateLoadingOverlay(string message = "Chargement…")
    {
        var overlay = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(220, 245, 247, 250),
            Visible = false
        };
        var box = new Panel
        {
            Size = new Size(220, 64),
            BackColor = UiTheme.Card,
            BorderStyle = BorderStyle.FixedSingle
        };
        var lbl = new Label
        {
            Text = message,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = UiTheme.FontUi(10f, FontStyle.Bold),
            ForeColor = UiTheme.Navy
        };
        box.Controls.Add(lbl);
        overlay.Controls.Add(box);
        overlay.Resize += (_, _) =>
        {
            box.Left = Math.Max(0, (overlay.Width - box.Width) / 2);
            box.Top = Math.Max(0, (overlay.Height - box.Height) / 2);
        };
        return overlay;
    }

    public static void StyleCombo(ComboBox combo)
    {
        combo.FlatStyle = FlatStyle.Flat;
        combo.BackColor = UiTheme.Card;
        combo.ForeColor = UiTheme.Text;
        combo.Font = UiTheme.FontUi(9.5f);
    }

    public static Color UrgencyBackColor(int? joursRestants)
    {
        if (joursRestants is null) return Color.Empty;
        if (joursRestants <= 14) return Color.FromArgb(254, 226, 226);
        if (joursRestants <= 30) return Color.FromArgb(255, 237, 213);
        if (joursRestants <= 60) return Color.FromArgb(254, 249, 195);
        return Color.FromArgb(236, 253, 245);
    }

    public static Color UrgencyForeColor(int? joursRestants)
    {
        if (joursRestants is null) return UiTheme.Text;
        if (joursRestants <= 14) return UiTheme.Danger;
        if (joursRestants <= 30) return Color.FromArgb(154, 52, 18);
        if (joursRestants <= 60) return Color.FromArgb(113, 63, 18);
        return UiTheme.Success;
    }

    public static bool IsCapsLockOn()
        => Control.IsKeyLocked(Keys.CapsLock);

    public static string PasswordStrengthLabel(string password)
    {
        if (string.IsNullOrEmpty(password)) return "";
        int score = 0;
        if (password.Length >= 6) score++;
        if (password.Length >= 10) score++;
        if (password.Any(char.IsDigit)) score++;
        if (password.Any(char.IsUpper) && password.Any(char.IsLower)) score++;
        if (password.Any(ch => !char.IsLetterOrDigit(ch))) score++;
        return score switch
        {
            <= 1 => "Faible",
            2 or 3 => "Moyen",
            _ => "Fort"
        };
    }

    public static Color PasswordStrengthColor(string label) => label switch
    {
        "Faible" => UiTheme.Danger,
        "Moyen" => Color.FromArgb(180, 120, 20),
        "Fort" => UiTheme.Success,
        _ => UiTheme.Muted
    };
}

/// <summary>Bandeau de feedback qui disparaît tout seul.</summary>
internal sealed class ToastBanner : Label
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 4200 };

    public ToastBanner()
    {
        Dock = DockStyle.Top;
        Height = 0;
        Visible = false;
        TextAlign = ContentAlignment.MiddleLeft;
        Padding = new Padding(16, 0, 16, 0);
        Font = UiTheme.FontUi(9.5f);
        _timer.Tick += (_, _) => HideToast();
    }

    public void ShowToast(string message, bool error)
    {
        Text = "  " + message;
        BackColor = error ? UiTheme.DangerSoft : UiTheme.SuccessSoft;
        ForeColor = error ? UiTheme.Danger : UiTheme.Success;
        Height = 36;
        Visible = true;
        _timer.Stop();
        _timer.Start();
    }

    public void HideToast()
    {
        _timer.Stop();
        Visible = false;
        Height = 0;
        Text = "";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }
        base.Dispose(disposing);
    }
}
