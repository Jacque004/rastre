using Rastre.Client.Api;
using Rastre.Client.Ui;

namespace Rastre.Client.Forms;

internal sealed class MainForm : Form
{
    private readonly ApiClient _api;
    private readonly TextBox _search = new()
    {
        PlaceholderText = "Matricule, nom ou prénom…",
        Width = 240,
        Height = 30
    };
    private readonly ComboBox _filtreStatut = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly ComboBox _filtreType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox _filtreEntite = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly ComboBox _filtreExpire = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly Button _btnSearch = new() { Text = "Filtrer", Width = 90, Height = 34 };
    private readonly Button _btnClear = new() { Text = "Réinitialiser", Width = 110, Height = 34 };
    private readonly Button _btnNew = new() { Text = "Nouveau dossier", Width = 150, Height = 34 };
    private readonly Button _btnOpen = new() { Text = "Ouvrir", Width = 90, Height = 34 };
    private readonly Button _btnExport = new() { Text = "Export Excel", Width = 120, Height = 34 };
    private readonly Button _btnRefresh = new() { Text = "Actualiser", Width = 100, Height = 34 };
    private readonly Button _btnDashboard = new() { Text = "Tableau de bord", Width = 140, Height = 34 };
    private readonly Button _btnEcheancier = new() { Text = "Échéancier", Width = 110, Height = 34 };

    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly Panel _emptyHost = new() { Dock = DockStyle.Fill, Visible = false, BackColor = UiTheme.Card };
    private readonly Label _empty = new()
    {
        Text = "Aucun dossier trouvé",
        TextAlign = ContentAlignment.MiddleCenter,
        AutoSize = false,
        Height = 28,
        ForeColor = UiTheme.Text,
        Font = UiTheme.FontTitle(13f)
    };
    private readonly Label _emptyHint = new()
    {
        Text = "Modifiez les filtres, réinitialisez la recherche\nou créez un nouveau dossier collaborateur.",
        TextAlign = ContentAlignment.MiddleCenter,
        AutoSize = false,
        Height = 48,
        ForeColor = UiTheme.Muted,
        Font = UiTheme.FontUi(10f)
    };
    private readonly Button _btnEmptyNew = new() { Text = "Créer un dossier", Width = 160, Height = 36 };
    private readonly DataGridView _alertes = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly Label _alerteTitle = new()
    {
        Dock = DockStyle.Top,
        Height = 32,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(10, 0, 0, 0),
        Font = UiTheme.FontUi(9.5f, FontStyle.Bold),
        ForeColor = UiTheme.Text,
        BackColor = UiTheme.SurfaceAlt
    };
    private readonly ToolStripStatusLabel _statusCount = new() { ForeColor = UiTheme.Muted };
    private readonly ToolStripStatusLabel _statusRefresh = new() { ForeColor = UiTheme.Muted };
    private readonly Button _btnLogout = new() { Text = "Se déconnecter", Width = 138, Height = 34 };
    private readonly Button _btnUsers = new() { Text = "Comptes", Width = 96, Height = 34 };
    private readonly Label _kpiAlertes = new();
    private readonly Label _kpiDossiers = new();
    private readonly ToastBanner _toast = new();
    private readonly Panel _loadingOverlay = UiHelpers.CreateLoadingOverlay("Actualisation…");
    private readonly System.Windows.Forms.Timer _searchDebounce = new() { Interval = 380 };
    private readonly ToolTip _tips = new() { InitialDelay = 400, ReshowDelay = 100 };
    private bool _busy;
    private bool _filtersReady;
    private List<RefItem> _types = new();
    private List<EntiteItem> _entites = new();

    /// <summary>True si l'utilisateur a demandé à revenir à l'écran de connexion.</summary>
    public bool ReloginRequested { get; private set; }

    public MainForm(ApiClient api)
    {
        _api = api;
        Text = "RASTRE — Dossiers collaborateurs";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1100, 700);
        Size = new Size(1240, 780);
        KeyPreview = true;
        UiTheme.StyleForm(this);

        var status = new StatusStrip { BackColor = UiTheme.SurfaceAlt, SizingGrip = false };
        status.Items.Add(new ToolStripStatusLabel("Ctrl+N nouveau  ·  Ctrl+F recherche  ·  Ctrl+E export  ·  Entrée ouvrir")
        {
            ForeColor = UiTheme.Muted
        });
        status.Items.Add(new ToolStripStatusLabel { Spring = true });
        status.Items.Add(_statusRefresh);
        status.Items.Add(new ToolStripStatusLabel("  |  ") { ForeColor = UiTheme.Border });
        status.Items.Add(_statusCount);

        var contentHost = new Panel { Dock = DockStyle.Fill };
        contentHost.Controls.Add(BuildSplit());
        contentHost.Controls.Add(_loadingOverlay);
        _loadingOverlay.BringToFront();

        Controls.Add(contentHost);
        Controls.Add(_toast);
        Controls.Add(BuildKpiBar());
        Controls.Add(BuildToolbar());
        Controls.Add(BuildHeader());
        Controls.Add(status);

        UiHelpers.StyleCombo(_filtreStatut);
        UiHelpers.StyleCombo(_filtreType);
        UiHelpers.StyleCombo(_filtreEntite);
        UiHelpers.StyleCombo(_filtreExpire);
        UiHelpers.EnableDoubleBuffer(_grid);
        UiHelpers.EnableDoubleBuffer(_alertes);

        _tips.SetToolTip(_btnNew, "Créer un dossier (Ctrl+N)");
        _tips.SetToolTip(_btnExport, "Exporter la liste filtrée (Ctrl+E)");
        _tips.SetToolTip(_btnRefresh, "Recharger alertes et liste");
        _tips.SetToolTip(_btnDashboard, "Priorités RH du jour");
        _tips.SetToolTip(_btnEcheancier, "Tâches et échéances RH");
        _tips.SetToolTip(_search, "Recherche instantanée après une courte pause");
        _tips.SetToolTip(_alertes, "Double-clic pour ouvrir le dossier");
        _tips.SetToolTip(_grid, "Double-clic ou Entrée pour ouvrir");

        _btnNew.Enabled = api.CurrentUser?.CanWrite ?? false;
        _btnSearch.Click += async (_, _) => await ReloadAllAsync();
        _btnClear.Click += async (_, _) => { ResetFilters(); await ReloadAllAsync(); };
        _btnRefresh.Click += async (_, _) => await ReloadAllAsync();
        _btnNew.Click += (_, _) => OpenDossier(null);
        _btnOpen.Click += (_, _) => OpenSelected();
        _btnExport.Click += async (_, _) => await ExportAsync();
        _btnLogout.Click += async (_, _) => await LogoutAsync();
        _btnDashboard.Click += (_, _) => OpenDashboard();
        _btnEcheancier.Click += (_, _) => OpenEcheancier();
        _btnUsers.Click += (_, _) =>
        {
            using var form = new UsersForm(_api);
            form.ShowDialog(this);
        };
        _btnUsers.Visible = api.CurrentUser?.IsAdmin ?? false;
        _grid.CellDoubleClick += (_, _) => OpenSelected();
        _alertes.CellDoubleClick += (_, _) => OpenAlerteSelected();
        _grid.CellFormatting += Grid_CellFormatting;
        _alertes.CellFormatting += Alertes_CellFormatting;
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.Handled = true; OpenSelected(); }
        };
        _search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _searchDebounce.Stop(); await LoadAsync(); }
        };
        _search.TextChanged += (_, _) =>
        {
            if (!_filtersReady) return;
            _searchDebounce.Stop();
            _searchDebounce.Start();
        };
        _searchDebounce.Tick += async (_, _) =>
        {
            _searchDebounce.Stop();
            await LoadAsync();
        };
        void AutoFilter(object? s, EventArgs e)
        {
            if (_filtersReady) _ = LoadAsync();
        }
        _filtreStatut.SelectedIndexChanged += AutoFilter;
        _filtreType.SelectedIndexChanged += AutoFilter;
        _filtreEntite.SelectedIndexChanged += AutoFilter;
        _filtreExpire.SelectedIndexChanged += AutoFilter;

        KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.N && _btnNew.Enabled) OpenDossier(null);
            if (e.Control && e.KeyCode == Keys.F) { _search.Focus(); _search.SelectAll(); }
            if (e.Control && e.KeyCode == Keys.E) await ExportAsync();
            if (e.KeyCode == Keys.F5) await ReloadAllAsync();
            if (e.KeyCode == Keys.Escape && !string.IsNullOrEmpty(_search.Text))
            {
                _search.Text = "";
                await LoadAsync();
            }
        };

        var ctx = new ContextMenuStrip();
        ctx.Items.Add("Ouvrir le dossier", null, (_, _) => OpenSelected());
        ctx.Items.Add("Copier le matricule", null, (_, _) => CopyMatricule());
        _grid.ContextMenuStrip = ctx;
        _alertes.ContextMenuStrip = ctx;

        _kpiAlertes.Cursor = Cursors.Hand;
        _kpiAlertes.Click += async (_, _) =>
        {
            // Filtre rapide : échéances ≤ 90 j
            for (int i = 0; i < _filtreExpire.Items.Count; i++)
            {
                if (_filtreExpire.Items[i] is FilterOption fo && fo.Value == "90")
                {
                    _filtreExpire.SelectedIndex = i;
                    break;
                }
            }
            await LoadAsync();
            _toast.ShowToast("Filtre appliqué : échéance ≤ 90 jours.", false);
        };
        _tips.SetToolTip(_kpiAlertes, "Cliquer pour filtrer les dossiers à échéance (90 j)");

        Shown += async (_, _) =>
        {
            await InitFiltersAsync();
            _filtersReady = true;
            await ReloadAllAsync();
            var u = _api.CurrentUser;
            if (u != null)
            {
                _toast.ShowToast($"Bienvenue {u.Prenom} {u.Nom}.", false);
            }
            _search.Focus();
        };
    }

    private void CopyMatricule()
    {
        string? matricule = null;
        if (_grid.Focused && _grid.CurrentRow?.Cells["Matricule"]?.Value is string m1)
        {
            matricule = m1;
        }
        else if (_alertes.Focused && _alertes.CurrentRow?.Cells["Matricule"]?.Value is string m2)
        {
            matricule = m2;
        }
        else if (_grid.CurrentRow?.Cells["Matricule"]?.Value is string m3)
        {
            matricule = m3;
        }

        if (string.IsNullOrWhiteSpace(matricule))
        {
            _toast.ShowToast("Aucun matricule sélectionné.", true);
            return;
        }
        Clipboard.SetText(matricule);
        _toast.ShowToast($"Matricule {matricule} copié.", false);
    }

    private Panel BuildKpiBar()
    {
        var bar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            BackColor = UiTheme.Surface,
            Padding = new Padding(16, 8, 16, 4)
        };
        StyleKpi(_kpiAlertes, "Échéances 90 j", "—");
        StyleKpi(_kpiDossiers, "Dossiers affichés", "—");
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        flow.Controls.Add(_kpiAlertes);
        flow.Controls.Add(new Panel { Width = 10, Height = 1 });
        flow.Controls.Add(_kpiDossiers);
        bar.Controls.Add(flow);
        return bar;
    }

    private static void StyleKpi(Label lbl, string title, string value)
    {
        lbl.AutoSize = false;
        lbl.Size = new Size(200, 38);
        lbl.BackColor = UiTheme.Card;
        lbl.ForeColor = UiTheme.Text;
        lbl.Font = UiTheme.FontUi(9f);
        lbl.TextAlign = ContentAlignment.MiddleLeft;
        lbl.Padding = new Padding(12, 0, 12, 0);
        lbl.BorderStyle = BorderStyle.FixedSingle;
        lbl.Tag = title;
        lbl.Text = $"{title}\n{value}";
    }

    private static void SetKpi(Label lbl, string value, Color? accent = null)
    {
        var title = lbl.Tag as string ?? "";
        lbl.Text = $"{title}   ·   {value}";
        if (accent is Color c)
        {
            lbl.ForeColor = c;
        }
        else
        {
            lbl.ForeColor = UiTheme.Text;
        }
    }

    private async Task ReloadAllAsync()
    {
        await LoadAlertesAsync();
        await LoadAsync();
    }

    private Control BuildSplit()
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            BackColor = UiTheme.Surface,
            SplitterWidth = 6,
            Panel1MinSize = 80,
            Panel2MinSize = 120
        };

        var alertePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 4), BackColor = UiTheme.Surface };
        var alerteCard = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Card };
        UiTheme.StyleGrid(_alertes);
        _alerteTitle.Text = "Contrats arrivant à échéance (90 jours)";
        alerteCard.Controls.Add(_alertes);
        alerteCard.Controls.Add(_alerteTitle);
        alertePanel.Controls.Add(alerteCard);

        var listPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 4, 16, 12), BackColor = UiTheme.Surface };
        var listCard = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Card };
        UiTheme.StyleGrid(_grid);
        UiTheme.StylePrimaryButton(_btnEmptyNew);
        _btnEmptyNew.Click += (_, _) => { if (_btnNew.Enabled) OpenDossier(null); };
        var emptyFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Anchor = AnchorStyles.None
        };
        _empty.Width = 420;
        _emptyHint.Width = 420;
        emptyFlow.Controls.Add(_empty);
        emptyFlow.Controls.Add(_emptyHint);
        emptyFlow.Controls.Add(new Panel { Height = 8, Width = 1 });
        emptyFlow.Controls.Add(_btnEmptyNew);
        _emptyHost.Controls.Add(emptyFlow);
        _emptyHost.Resize += (_, _) =>
        {
            emptyFlow.Left = Math.Max(0, (_emptyHost.Width - emptyFlow.Width) / 2);
            emptyFlow.Top = Math.Max(0, (_emptyHost.Height - emptyFlow.Height) / 2);
        };
        listCard.Controls.Add(_grid);
        listCard.Controls.Add(_emptyHost);
        listPanel.Controls.Add(listCard);

        split.Panel1.Controls.Add(alertePanel);
        split.Panel2.Controls.Add(listPanel);

        void Place()
        {
            try
            {
                // Évite InvalidOperationException si la hauteur est encore trop faible.
                var minTotal = split.Panel1MinSize + split.Panel2MinSize + split.SplitterWidth;
                if (split.Height <= minTotal)
                {
                    return;
                }
                var target = Math.Max(split.Panel1MinSize, split.Height / 3);
                var max = split.Height - split.Panel2MinSize - split.SplitterWidth;
                split.SplitterDistance = Math.Min(target, max);
            }
            catch
            {
                // ignore layout race au démarrage
            }
        }
        Shown += (_, _) => Place();
        Resize += (_, _) => Place();

        return split;
    }

    private Panel BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = BrandAssets.BrandDark };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(55, 50, 48));
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        var logo = BrandAssets.CreateFullLogo(60);
        logo.Location = new Point(24, 16);

        var user = _api.CurrentUser;
        var userChip = new Panel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.FromArgb(48, 44, 42),
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 4, 16, 0)
        };
        var userFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        var userLabel = new Label
        {
            Text = user is null ? "" : $"{user.Prenom} {user.Nom}",
            ForeColor = Color.White,
            Font = UiTheme.FontUi(9.5f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 0),
            BackColor = Color.Transparent
        };
        var roleLabel = new Label
        {
            Text = user is null ? "" : RoleLabel(user.Role),
            ForeColor = Color.FromArgb(170, 165, 160),
            Font = UiTheme.FontUi(8f),
            AutoSize = true,
            Margin = new Padding(0),
            BackColor = Color.Transparent
        };
        userFlow.Controls.Add(userLabel);
        userFlow.Controls.Add(roleLabel);
        userChip.Controls.Add(userFlow);

        void StyleHeaderBtn(Button btn, bool primaryAction)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.Cursor = Cursors.Hand;
            btn.Font = UiTheme.FontUi(9f);
            btn.Margin = new Padding(0, 6, 0, 0);
            btn.Padding = new Padding(12, 0, 12, 0);
            if (primaryAction)
            {
                btn.FlatAppearance.BorderColor = BrandAssets.BrandBlue;
                btn.BackColor = BrandAssets.BrandBlue;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(36, 80, 130);
            }
            else
            {
                btn.FlatAppearance.BorderColor = Color.FromArgb(80, 74, 70);
                btn.BackColor = Color.Transparent;
                btn.ForeColor = Color.FromArgb(220, 215, 210);
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 50, 48);
            }
        }
        StyleHeaderBtn(_btnUsers, primaryAction: true);
        StyleHeaderBtn(_btnLogout, primaryAction: false);

        var separator = new Panel
        {
            Width = 1,
            Height = 28,
            BackColor = Color.FromArgb(70, 64, 60),
            Margin = new Padding(14, 8, 14, 0)
        };

        var actions = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        actions.Controls.Add(userChip);
        if (_btnUsers.Visible)
        {
            actions.Controls.Add(_btnUsers);
            actions.Controls.Add(separator);
        }
        actions.Controls.Add(_btnLogout);

        void PlaceActions()
        {
            actions.Location = new Point(
                Math.Max(280, header.ClientSize.Width - actions.PreferredSize.Width - 24),
                22);
        }
        header.Resize += (_, _) => PlaceActions();
        header.Controls.Add(logo);
        header.Controls.Add(actions);
        PlaceActions();
        return header;
    }

    private async Task LogoutAsync()
    {
        var confirm = MessageBox.Show(
            this,
            "Voulez-vous vous déconnecter ?",
            "Déconnexion",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _btnLogout.Enabled = false;
        try
        {
            await _api.LogoutAsync();
        }
        finally
        {
            ReloginRequested = true;
            Close();
        }
    }

    private Panel BuildToolbar()
    {
        var bar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 108,
            BackColor = UiTheme.SurfaceAlt,
            Padding = new Padding(12, 10, 12, 8)
        };

        UiTheme.StyleTextBox(_search);
        UiTheme.StylePrimaryButton(_btnNew);
        UiTheme.StyleSecondaryButton(_btnSearch);
        UiTheme.StyleSecondaryButton(_btnClear);
        UiTheme.StyleSecondaryButton(_btnOpen);
        UiTheme.StyleSecondaryButton(_btnExport);
        UiTheme.StyleSecondaryButton(_btnRefresh);
        UiTheme.StyleSecondaryButton(_btnDashboard);
        UiTheme.StyleSecondaryButton(_btnEcheancier);

        var row1 = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight
        };
        row1.Controls.Add(LabeledMini("Recherche", _search));
        row1.Controls.Add(LabeledMini("Statut", _filtreStatut));
        row1.Controls.Add(LabeledMini("Type contrat", _filtreType));
        row1.Controls.Add(LabeledMini("Entité", _filtreEntite));
        row1.Controls.Add(LabeledMini("Échéance", _filtreExpire));

        var row2 = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };
        row2.Controls.Add(_btnDashboard);
        row2.Controls.Add(_btnEcheancier);
        row2.Controls.Add(Spacer(12));
        row2.Controls.Add(_btnSearch);
        row2.Controls.Add(_btnClear);
        row2.Controls.Add(Spacer(12));
        row2.Controls.Add(_btnOpen);
        row2.Controls.Add(_btnRefresh);
        row2.Controls.Add(_btnExport);
        row2.Controls.Add(Spacer(16));
        row2.Controls.Add(_btnNew);

        bar.Controls.Add(row2);
        bar.Controls.Add(row1);
        return bar;
    }

    private async Task InitFiltersAsync()
    {
        _filtreStatut.Items.Clear();
        _filtreStatut.Items.Add(new FilterOption(null, "Tous statuts"));
        _filtreStatut.Items.Add(new FilterOption("contractuel", "Contractuel"));
        _filtreStatut.Items.Add(new FilterOption("titulaire", "Titulaire"));
        _filtreStatut.Items.Add(new FilterOption("autre", "Autre"));
        _filtreStatut.SelectedIndex = 0;

        _filtreExpire.Items.Clear();
        _filtreExpire.Items.Add(new FilterOption(null, "Toutes échéances"));
        _filtreExpire.Items.Add(new FilterOption("30", "Expire ≤ 30 j"));
        _filtreExpire.Items.Add(new FilterOption("60", "Expire ≤ 60 j"));
        _filtreExpire.Items.Add(new FilterOption("90", "Expire ≤ 90 j"));
        _filtreExpire.SelectedIndex = 0;

        try
        {
            _types = await _api.TypesContratAsync();
            _filtreType.Items.Clear();
            _filtreType.Items.Add(new FilterOption(null, "Tous types"));
            foreach (var t in _types)
            {
                _filtreType.Items.Add(new FilterOption(t.Id.ToString(), t.Libelle));
            }
            _filtreType.SelectedIndex = 0;

            _entites = await _api.EntitesAsync();
            _filtreEntite.Items.Clear();
            _filtreEntite.Items.Add(new FilterOption(null, "Toutes entités"));
            foreach (var e in _entites)
            {
                _filtreEntite.Items.Add(new FilterOption(e.Id.ToString(), e.Libelle));
            }
            _filtreEntite.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ResetFilters()
    {
        _search.Text = "";
        _filtreStatut.SelectedIndex = 0;
        if (_filtreType.Items.Count > 0) _filtreType.SelectedIndex = 0;
        if (_filtreEntite.Items.Count > 0) _filtreEntite.SelectedIndex = 0;
        _filtreExpire.SelectedIndex = 0;
    }

    private CollaborateurFilter CurrentFilter()
    {
        var f = new CollaborateurFilter { Q = _search.Text.Trim() };
        if (_filtreStatut.SelectedItem is FilterOption s && s.Value != null)
        {
            f.StatutAgent = s.Value;
        }
        if (_filtreType.SelectedItem is FilterOption t && int.TryParse(t.Value, out var tid))
        {
            f.TypeContratId = tid;
        }
        if (_filtreEntite.SelectedItem is FilterOption e && int.TryParse(e.Value, out var eid))
        {
            f.EntiteId = eid;
        }
        if (_filtreExpire.SelectedItem is FilterOption x && int.TryParse(x.Value, out var jours))
        {
            f.ExpireJours = jours;
        }
        return f;
    }

    private async Task LoadAlertesAsync()
    {
        try
        {
            var alertes = await _api.AlertesContratsAsync(90);
            _alerteTitle.Text = alertes.Count == 0
                ? "Aucune échéance dans les 90 jours — double-clic sur une ligne pour ouvrir un dossier"
                : $"{alertes.Count} contrat{(alertes.Count > 1 ? "s" : "")} à échéance sous 90 j"
                  + (alertes.ExpiresPasses > 0 ? $"  ·  {alertes.ExpiresPasses} déjà expiré(s)" : "")
                  + "  ·  double-clic pour ouvrir";
            _alerteTitle.ForeColor = alertes.Count > 0 ? Color.FromArgb(146, 64, 14) : UiTheme.Muted;
            _alerteTitle.BackColor = alertes.Count > 0 ? Color.FromArgb(254, 243, 199) : UiTheme.SurfaceAlt;
            SetKpi(_kpiAlertes, alertes.Count.ToString(), alertes.Count > 0 ? Color.FromArgb(146, 64, 14) : UiTheme.Success);

            _alertes.DataSource = alertes.Data.Select(a => new
            {
                a.CollaborateurId,
                a.Matricule,
                Nom = $"{a.Nom} {a.Prenom}",
                Type = a.TypeContrat,
                Fin = a.DateFin,
                Jours = a.JoursRestants
            }).ToList();
            HideCol(_alertes, "CollaborateurId");
            SetHeader(_alertes, "Matricule", "Matricule");
            SetHeader(_alertes, "Nom", "Collaborateur");
            SetHeader(_alertes, "Type", "Type");
            SetHeader(_alertes, "Fin", "Fin de contrat");
            SetHeader(_alertes, "Jours", "Jours restants");
        }
        catch
        {
            _alerteTitle.Text = "Impossible de charger les alertes contrats";
            SetKpi(_kpiAlertes, "erreur", UiTheme.Danger);
        }
    }

    private async Task LoadAsync()
    {
        if (_busy) return;
        _busy = true;
        _loadingOverlay.Visible = true;
        _btnSearch.Enabled = false;
        try
        {
            var data = await _api.ListCollaborateursAsync(CurrentFilter());
            var rows = data.Select(c => new
            {
                c.Id,
                c.Matricule,
                c.Nom,
                c.Prenom,
                Statut = UiTheme.StatutLabel(c.StatutAgent),
                Type = c.TypeContrat ?? "",
                Fin = c.ContratDateFin ?? "",
                Entite = c.Entite ?? "",
                Jours = c.JoursRestants,
                c.Ville
            }).ToList();

            _grid.DataSource = rows;
            HideCol(_grid, "Id");
            SetHeader(_grid, "Matricule", "Matricule");
            SetHeader(_grid, "Nom", "Nom");
            SetHeader(_grid, "Prenom", "Prénom");
            SetHeader(_grid, "Statut", "Statut");
            SetHeader(_grid, "Type", "Contrat");
            SetHeader(_grid, "Fin", "Fin contrat");
            SetHeader(_grid, "Entite", "Entité");
            SetHeader(_grid, "Jours", "Jours");
            SetHeader(_grid, "Ville", "Ville");

            var empty = rows.Count == 0;
            _emptyHost.Visible = empty;
            _grid.Visible = !empty;
            _btnOpen.Enabled = !empty;
            _btnEmptyNew.Visible = _btnNew.Enabled;
            _statusCount.Text = empty
                ? "Aucun résultat"
                : $"{rows.Count} dossier{(rows.Count > 1 ? "s" : "")}";
            SetKpi(_kpiDossiers, rows.Count.ToString());
            _statusRefresh.Text = $"Actualisé {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            _toast.ShowToast(ex.Message, true);
        }
        finally
        {
            _busy = false;
            _loadingOverlay.Visible = false;
            _btnSearch.Enabled = true;
        }
    }

    private void Alertes_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _alertes.Columns[e.ColumnIndex]?.Name != "Jours") return;
        if (e.Value is int jours)
        {
            e.CellStyle!.BackColor = UiHelpers.UrgencyBackColor(jours);
            e.CellStyle.ForeColor = UiHelpers.UrgencyForeColor(jours);
            e.CellStyle.Font = UiTheme.FontUi(9.5f, FontStyle.Bold);
            e.CellStyle.SelectionBackColor = e.CellStyle.BackColor;
            e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
        }
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex]?.Name != "Jours") return;
        if (e.Value is int jours)
        {
            e.CellStyle!.BackColor = UiHelpers.UrgencyBackColor(jours);
            e.CellStyle.ForeColor = UiHelpers.UrgencyForeColor(jours);
            e.CellStyle.SelectionBackColor = e.CellStyle.BackColor;
            e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
        }
        else if (e.Value is null)
        {
            e.Value = "—";
            e.FormattingApplied = true;
            e.CellStyle!.ForeColor = UiTheme.Muted;
        }
    }

    private async Task ExportAsync()
    {
        try
        {
            _loadingOverlay.Visible = true;
            var (bytes, filename) = await _api.ExportCollaborateursAsync(CurrentFilter());
            using var dlg = new SaveFileDialog
            {
                Filter = "Excel CSV (*.csv)|*.csv",
                FileName = filename.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? filename : filename + ".csv",
                Title = "Exporter la liste (Excel)"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            await File.WriteAllBytesAsync(dlg.FileName, bytes);
            _toast.ShowToast("Export Excel enregistré.", false);
        }
        catch (Exception ex)
        {
            _toast.ShowToast(ex.Message, true);
        }
        finally
        {
            _loadingOverlay.Visible = false;
        }
    }

    private void OpenSelected()
    {
        if (_grid.CurrentRow == null || !_grid.Visible) return;
        if (_grid.CurrentRow.Cells["Id"]?.Value is int id) OpenDossier(id);
        else if (_grid.CurrentRow.Cells["Id"]?.Value is long lid) OpenDossier((int)lid);
    }

    private void OpenAlerteSelected()
    {
        if (_alertes.CurrentRow?.Cells["CollaborateurId"]?.Value is int id) OpenDossier(id);
        else if (_alertes.CurrentRow?.Cells["CollaborateurId"]?.Value is long lid) OpenDossier((int)lid);
    }

    private void OpenDossier(int? id)
    {
        using var form = new DossierForm(_api, id);
        form.ShowDialog(this);
        _ = LoadAlertesAsync();
        _ = LoadAsync();
    }

    private void OpenDashboard()
    {
        using var form = new DashboardForm(_api);
        var result = form.ShowDialog(this);
        if (form.OpenEcheancierRequested)
        {
            OpenEcheancier();
            return;
        }
        if (result == DialogResult.OK && form.OpenCollaborateurId is int id)
        {
            OpenDossier(id);
        }
        _ = ReloadAllAsync();
    }

    private void OpenEcheancier()
    {
        using var form = new EcheancierForm(_api);
        if (form.ShowDialog(this) == DialogResult.OK && form.OpenCollaborateurId is int id)
        {
            OpenDossier(id);
        }
        _ = ReloadAllAsync();
    }

    private static Control LabeledMini(string text, Control control)
    {
        var p = new Panel { Width = control.Width + 8, Height = 48 };
        var lbl = UiTheme.CreateFieldLabel(text);
        lbl.Location = new Point(0, 0);
        control.Location = new Point(0, 16);
        p.Controls.Add(lbl);
        p.Controls.Add(control);
        return p;
    }

    private static Control Spacer(int width) => new Panel { Width = width, Height = 1 };

    private static void HideCol(DataGridView grid, string name)
    {
        if (grid.Columns[name] != null) grid.Columns[name]!.Visible = false;
    }

    private static void SetHeader(DataGridView grid, string name, string header)
    {
        if (grid.Columns[name] != null) grid.Columns[name]!.HeaderText = header;
    }

    private static string RoleLabel(string role) => role switch
    {
        "admin" => "Administrateur",
        "rh_carriere" => "Gestionnaire RH",
        "lecture" => "Consultation",
        "paye" => "Paye",
        _ => role
    };

    private sealed record FilterOption(string? Value, string Label)
    {
        public override string ToString() => Label;
    }
}
