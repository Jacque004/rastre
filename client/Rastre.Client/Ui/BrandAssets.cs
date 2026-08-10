namespace Rastre.Client.Ui;

internal static class BrandAssets
{
    public static readonly Color BrandDark = Color.FromArgb(30, 27, 25);
    public static readonly Color BrandBlue = Color.FromArgb(26, 63, 103);
    public static readonly Color BrandMuted = Color.FromArgb(150, 150, 150);

    private static Image? _fullLogo;

    public static Image? FullLogo => _fullLogo ??= Load("logo_rastre_rh.png");

    /// <summary>Logo complet (icône + Rastre + sous-titre), proportions 244×95.</summary>
    public static PictureBox CreateFullLogo(int height = 72)
    {
        var width = (int)Math.Round(height * (244.0 / 95.0));
        return new PictureBox
        {
            Size = new Size(width, height),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Image = FullLogo
        };
    }

    private static Image? Load(string fileName)
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", fileName);
            if (!File.Exists(path))
            {
                path = Path.Combine(AppContext.BaseDirectory, fileName);
            }
            if (!File.Exists(path))
            {
                return null;
            }
            using var fs = File.OpenRead(path);
            return Image.FromStream(fs);
        }
        catch
        {
            return null;
        }
    }
}
