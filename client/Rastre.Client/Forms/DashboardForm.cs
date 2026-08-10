using Rastre.Client.Api;
using Rastre.Client.Ui;

namespace Rastre.Client.Forms;

internal sealed class DashboardForm : Form
{
    private readonly ApiClient _api;
    private readonly FlowLayoutPanel _kpis = new()
    {
        Dock = DockStyle.Top,
        Height = 92,
        WrapContents = false,
        AutoScroll = true,
        Padding = new Padding(12, 10, 12, 6),
        BackColor = UiTheme.SurfaceAlt
    };
    private readonly DataGridView _echeances = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly DataGridView _incomplets = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly DataGridView _taches = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly Label _status = new()
    {
        Dock = DockStyle.Bottom,
        Height = 28,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(12, 0, 0, 0),
        ForeColor = UiTheme.Muted,
        BackColor = UiTheme.SurfaceAlt
    };

    public int? OpenCollaborateurId { get; private set; }
    public bool OpenEcheancierRequested { get; private set; }

    public DashboardForm(ApiClient api)
    {
        _api = api;
        Text = "RASTRE — Tableau de bord RH";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(1000, 680);
        Size = new Size(1120, 740);
        UiTheme.StyleForm(this);

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = BrandAssets.BrandDark };
        var title = new Label
        {
            Text = "Tableau de bord",
            Font = UiTheme.FontTitle(16f),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 12)
        };
        var sub = new Label
        {
            Text = "Priorités du jour — échéances, dossiers incomplets, tâches",
            ForeColor = Color.FromArgb(170, 165, 160),
            AutoSize = true,
            Location = new Point(22, 38)
        };
        var btnRefresh = new Button { Text = "Actualiser", Width = 110, Height = 32, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var btnClose = new Button { Text = "Fermer", Width = 90, Height = 32, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var btnEch = new Button { Text = "Échéancier…", Width = 120, Height = 32, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        UiTheme.StyleSecondaryButton(btnRefresh);
        UiTheme.StyleSecondaryButton(btnClose);
        UiTheme.StylePrimaryButton(btnEch);
        btnRefresh.ForeColor = Color.White;
        btnRefresh.BackColor = Color.FromArgb(55, 50, 48);
        btnClose.ForeColor = Color.White;
        btnClose.BackColor = Color.FromArgb(55, 50, 48);
        void PlaceHeaderBtns()
        {
            btnClose.Location = new Point(header.ClientSize.Width - btnClose.Width - 16, 16);
            btnRefresh.Location = new Point(btnClose.Left - btnRefresh.Width - 8, 16);
            btnEch.Location = new Point(btnRefresh.Left - btnEch.Width - 8, 16);
        }
        header.Resize += (_, _) => PlaceHeaderBtns();
        header.Controls.Add(title);
        header.Controls.Add(sub);
        header.Controls.Add(btnEch);
        header.Controls.Add(btnRefresh);
        header.Controls.Add(btnClose);
        PlaceHeaderBtns();

        UiTheme.StyleGrid(_echeances);
        UiTheme.StyleGrid(_incomplets);
        UiTheme.StyleGrid(_taches);

        var splitMain = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 6
        };
        var splitTop = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 6
        };

        splitTop.Panel1.Controls.Add(WrapGrid("Échéances contrats (30 j)", _echeances));
        splitTop.Panel2.Controls.Add(WrapGrid("Dossiers incomplets (< 80 %)", _incomplets));
        splitMain.Panel1.Controls.Add(splitTop);
        splitMain.Panel2.Controls.Add(WrapGrid("Tâches à traiter (14 j)", _taches));

        Shown += (_, _) =>
        {
            try
            {
                if (splitTop.Width > 200)
                {
                    splitTop.SplitterDistance = splitTop.Width / 2;
                }
                if (splitMain.Height > 200)
                {
                    splitMain.SplitterDistance = Math.Max(220, splitMain.Height * 55 / 100);
                }
            }
            catch { /* layout */ }
        };

        Controls.Add(splitMain);
        Controls.Add(_kpis);
        Controls.Add(header);
        Controls.Add(_status);

        btnClose.Click += (_, _) => Close();
        btnRefresh.Click += async (_, _) => await LoadAsync();
        btnEch.Click += (_, _) =>
        {
            OpenEcheancierRequested = true;
            Close();
        };
        _echeances.CellDoubleClick += (_, _) => OpenFromGrid(_echeances, "CollaborateurId");
        _incomplets.CellDoubleClick += (_, _) => OpenFromGrid(_incomplets, "CollaborateurId");
        _taches.CellDoubleClick += (_, _) => OpenFromGrid(_taches, "CollaborateurId");

        Shown += async (_, _) => await LoadAsync();
    }

    private static Control WrapGrid(string title, DataGridView grid)
    {
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8), BackColor = UiTheme.Surface };
        var card = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Card };
        var lbl = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            Font = UiTheme.FontUi(9.5f, FontStyle.Bold),
            ForeColor = UiTheme.Text,
            BackColor = UiTheme.SurfaceAlt
        };
        card.Controls.Add(grid);
        card.Controls.Add(lbl);
        host.Controls.Add(card);
        return host;
    }

    private async Task LoadAsync()
    {
        UseWaitCursor = true;
        _status.Text = "Chargement…";
        try
        {
            var dash = await _api.GetDashboardAsync();
            RenderKpis(dash.Kpis);
            _echeances.DataSource = dash.EcheancesUrgentes.Select(e => new
            {
                e.CollaborateurId,
                e.Matricule,
                Collaborateur = $"{e.Nom} {e.Prenom}",
                Type = e.TypeContrat,
                Fin = e.DateFin,
                Jours = e.JoursRestants
            }).ToList();
            _incomplets.DataSource = dash.DossiersIncomplets.Select(d => new
            {
                d.CollaborateurId,
                d.Matricule,
                Collaborateur = $"{d.Nom} {d.Prenom}",
                Score = $"{d.Score} %",
                Manque = string.Join(" · ", d.Manquants.Take(3))
            }).ToList();
            _taches.DataSource = dash.TachesATraiter.Select(t => new
            {
                t.Id,
                t.CollaborateurId,
                t.Titre,
                Type = TypeLabel(t.TypeTache),
                Échéance = t.Echeance,
                Jours = t.JoursRestants,
                Collaborateur = t.CollaborateurId is null ? "—" : $"{t.Nom} {t.Prenom}",
                Assigné = $"{t.AssignePrenom} {t.AssigneNom}".Trim()
            }).ToList();
            _status.Text = $"Actualisé {DateTime.Now:HH:mm} — double-clic pour ouvrir un dossier";
        }
        catch (Exception ex)
        {
            _status.ForeColor = UiTheme.Danger;
            _status.Text = ex.Message;
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void RenderKpis(DashboardKpis k)
    {
        _kpis.Controls.Clear();
        void Add(string label, int value, Color accent, bool danger = false)
        {
            var card = new Panel
            {
                Width = 118,
                Height = 70,
                Margin = new Padding(0, 0, 10, 0),
                BackColor = UiTheme.Card
            };
            card.Paint += (_, e) =>
            {
                using var pen = new Pen(UiTheme.Border);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using var brush = new SolidBrush(accent);
                e.Graphics.FillRectangle(brush, 0, 0, 4, card.Height);
            };
            var v = new Label
            {
                Text = value.ToString(),
                Font = UiTheme.FontTitle(18f),
                ForeColor = danger && value > 0 ? UiTheme.Danger : UiTheme.Text,
                AutoSize = true,
                Location = new Point(14, 8)
            };
            var l = new Label
            {
                Text = label,
                Font = UiTheme.FontUi(8f),
                ForeColor = UiTheme.Muted,
                AutoSize = true,
                MaximumSize = new Size(100, 0),
                Location = new Point(14, 40)
            };
            card.Controls.Add(v);
            card.Controls.Add(l);
            _kpis.Controls.Add(card);
        }

        Add("Échéances 7 j", k.EcheancesJ7, Color.FromArgb(185, 28, 28), true);
        Add("Échéances 14 j", k.EcheancesJ14, Color.FromArgb(194, 120, 30));
        Add("Échéances 30 j", k.EcheancesJ30, BrandAssets.BrandBlue);
        Add("Échéances 90 j", k.EcheancesJ90, UiTheme.Accent);
        Add("Expirés", k.ExpiresPasses, UiTheme.Danger, true);
        Add("Incomplets", k.DossiersIncomplets, Color.FromArgb(120, 80, 160));
        Add("Tâches retard", k.TachesRetard, UiTheme.Danger, true);
        Add("Tâches jour", k.TachesAujourdhui, BrandAssets.BrandBlue);
        Add("Tâches 7 j", k.Taches7j, UiTheme.Accent);
    }

    private void OpenFromGrid(DataGridView grid, string col)
    {
        if (grid.CurrentRow?.Cells[col]?.Value is int id && id > 0)
        {
            OpenCollaborateurId = id;
            DialogResult = DialogResult.OK;
            Close();
            return;
        }
        if (grid.CurrentRow?.Cells[col]?.Value is long lid && lid > 0)
        {
            OpenCollaborateurId = (int)lid;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    private static string TypeLabel(string code) => code switch
    {
        "renouvellement" => "Renouvellement",
        "visite" => "Visite médicale",
        "essai" => "Fin d'essai",
        "dossier" => "Dossier",
        _ => "Autre"
    };
}
