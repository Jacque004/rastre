namespace Rastre.Client.Ui;

internal static class UiTheme
{
    public static readonly Color Navy = Color.FromArgb(26, 47, 74);
    public static readonly Color NavySoft = Color.FromArgb(36, 64, 99);
    public static readonly Color Surface = Color.FromArgb(245, 247, 250);
    public static readonly Color SurfaceAlt = Color.FromArgb(232, 237, 243);
    public static readonly Color Card = Color.White;
    public static readonly Color Text = Color.FromArgb(28, 40, 51);
    public static readonly Color Muted = Color.FromArgb(100, 116, 139);
    public static readonly Color Accent = Color.FromArgb(15, 118, 110);
    public static readonly Color AccentHover = Color.FromArgb(13, 148, 136);
    public static readonly Color Danger = Color.FromArgb(185, 28, 28);
    public static readonly Color DangerSoft = Color.FromArgb(254, 226, 226);
    public static readonly Color Success = Color.FromArgb(22, 101, 52);
    public static readonly Color SuccessSoft = Color.FromArgb(220, 252, 231);
    public static readonly Color Border = Color.FromArgb(203, 213, 225);
    public static readonly Color GridHeader = Color.FromArgb(241, 245, 249);
    public static readonly Color GridAlt = Color.FromArgb(248, 250, 252);

    public static Font FontUi(float size = 10f, FontStyle style = FontStyle.Regular)
        => SafeFont("Segoe UI", size, style);

    public static Font FontBrand(float size = 22f)
        => SafeFont("Georgia", size, FontStyle.Bold);

    public static Font FontTitle(float size = 14f)
        => SafeFont("Segoe UI", size, FontStyle.Bold);

    private static Font SafeFont(string family, float size, FontStyle style)
    {
        try
        {
            return new Font(family, size, style);
        }
        catch
        {
            return new Font(FontFamily.GenericSansSerif, size, style);
        }
    }

    public static void StyleForm(Form form)
    {
        form.Font = FontUi();
        form.BackColor = Surface;
        form.ForeColor = Text;
    }

    public static void StylePrimaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = Accent;
        btn.ForeColor = Color.White;
        btn.Cursor = Cursors.Hand;
        btn.Font = FontUi(10f, FontStyle.Bold);
        btn.Padding = new Padding(8, 4, 8, 4);
        btn.FlatAppearance.MouseOverBackColor = AccentHover;
    }

    public static void StyleSecondaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderColor = Border;
        btn.FlatAppearance.BorderSize = 1;
        btn.BackColor = Card;
        btn.ForeColor = Text;
        btn.Cursor = Cursors.Hand;
        btn.Font = FontUi(9.5f);
    }

    public static void StyleDangerButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = DangerSoft;
        btn.ForeColor = Danger;
        btn.Cursor = Cursors.Hand;
        btn.Font = FontUi(9.5f, FontStyle.Bold);
    }

    public static void StyleTextBox(TextBox tb)
    {
        tb.BorderStyle = BorderStyle.FixedSingle;
        tb.BackColor = Card;
        tb.ForeColor = Text;
        tb.Enter += (_, _) => tb.BackColor = Color.FromArgb(240, 253, 250);
        tb.Leave += (_, _) => tb.BackColor = Card;
    }

    public static void StyleTabControl(TabControl tabs)
    {
        tabs.Font = FontUi(10f);
        tabs.Padding = new Point(14, 6);
        tabs.SizeMode = TabSizeMode.Normal;
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Card;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridHeader,
            ForeColor = Muted,
            Font = FontUi(9f, FontStyle.Bold),
            SelectionBackColor = GridHeader,
            SelectionForeColor = Muted,
            Padding = new Padding(8, 4, 8, 4)
        };
        grid.ColumnHeadersHeight = 40;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Card,
            ForeColor = Text,
            SelectionBackColor = Color.FromArgb(204, 251, 241),
            SelectionForeColor = Text,
            Padding = new Padding(8, 2, 8, 2),
            Font = FontUi(9.5f)
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridAlt,
            ForeColor = Text,
            SelectionBackColor = Color.FromArgb(204, 251, 241),
            SelectionForeColor = Text
        };
        grid.RowTemplate.Height = 36;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.AllowUserToResizeRows = false;
    }

    public static Label CreateFieldLabel(string text)
        => new()
        {
            Text = text,
            AutoSize = true,
            ForeColor = Muted,
            Font = FontUi(8.5f, FontStyle.Bold),
            Margin = new Padding(0, 2, 0, 2)
        };

    public static string StatutLabel(string? code) => code switch
    {
        "contractuel" => "Contractuel",
        "titulaire" => "Titulaire",
        "autre" => "Autre",
        _ => code ?? ""
    };
}
