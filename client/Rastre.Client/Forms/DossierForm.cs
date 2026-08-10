using Rastre.Client.Api;
using Rastre.Client.Ui;

namespace Rastre.Client.Forms;

internal sealed partial class DossierForm : Form
{
    private readonly ApiClient _api;
    private int? _id;
    private readonly bool _canWrite;

    private readonly Label _headerTitle = new() { AutoSize = true, ForeColor = Color.White, Font = UiTheme.FontTitle(15f) };
    private readonly Label _headerMeta = new() { AutoSize = true, ForeColor = Color.FromArgb(186, 210, 230), Font = UiTheme.FontUi(9.5f) };
    private readonly Label _completudeBadge = new()
    {
        AutoSize = false,
        Size = new Size(120, 36),
        TextAlign = ContentAlignment.MiddleCenter,
        Font = UiTheme.FontUi(9.5f, FontStyle.Bold),
        ForeColor = Color.White,
        BackColor = Color.FromArgb(55, 50, 48),
        Anchor = AnchorStyles.Top | AnchorStyles.Right,
        Visible = false
    };
    private readonly Panel _checklistPanel = new()
    {
        Dock = DockStyle.Right,
        Width = 280,
        BackColor = UiTheme.SurfaceAlt,
        Padding = new Padding(12, 12, 12, 12),
        Visible = false
    };
    private readonly FlowLayoutPanel _checklistItems = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true
    };
    private readonly ToastBanner _feedback = new();
    private bool _dirty;
    private bool _suppressDirty;

    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage _tabIdentite = new("Identité");
    private readonly TabPage _tabOrganisme = new("Organisme");
    private readonly TabControl _orgTabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage _tabContrat = new("Contrat");
    private readonly TabPage _tabAffectation = new("Affectation");

    private readonly TextBox _matricule = new();
    private readonly ComboBox _statut = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _nom = new();
    private readonly TextBox _nomUsage = new();
    private readonly TextBox _prenom = new();
    private readonly DateTimePicker _dateNaissance = new() { Format = DateTimePickerFormat.Short };
    private readonly TextBox _lieuNaissance = new();
    private readonly TextBox _deptNaissance = new();
    private readonly ComboBox _sexe = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _sitFam = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _nir = new();
    private readonly TextBox _adr1 = new();
    private readonly TextBox _adr2 = new();
    private readonly TextBox _cp = new();
    private readonly TextBox _ville = new();
    private readonly TextBox _pays = new() { Text = "France" };
    private readonly TextBox _tel = new();
    private readonly TextBox _email = new();
    private readonly TextBox _pieceType = new();
    private readonly TextBox _pieceNum = new();
    private readonly DataGridView _enfants = new()
    {
        AllowUserToAddRows = true,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Height = 140
    };

    private readonly DataGridView _contrats = new()
    {
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Dock = DockStyle.Fill
    };
    private readonly Label _contratHint = new()
    {
        Dock = DockStyle.Top,
        Height = 28,
        Text = "Sélectionnez un contrat pour le modifier, ou cliquez sur Nouveau.",
        ForeColor = UiTheme.Muted,
        Font = UiTheme.FontUi(9f),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 0, 0)
    };
    private readonly ComboBox _typeContrat = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly DateTimePicker _cDebut = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _cFin = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
    private readonly TextBox _cRef = new() { Width = 180 };
    private readonly TextBox _cFonction = new() { Width = 220 };
    private readonly TextBox _cObs = new() { Width = 300 };
    private readonly CheckBox _cCourant = new() { Text = "Contrat courant", Checked = true, AutoSize = true };
    private int? _contratEditId;

    private readonly Button _btnSave = new() { Text = "Enregistrer l'identité", Width = 180, Height = 36 };
    private readonly Button _btnClose = new() { Text = "Fermer", Width = 100, Height = 36 };
    private readonly Button _btnSaveContrat = new() { Text = "Enregistrer le contrat", Width = 180, Height = 34 };
    private readonly Button _btnNewContrat = new() { Text = "Nouveau", Width = 100, Height = 34 };
    private readonly Button _btnRenouveler = new() { Text = "Renouveler", Width = 110, Height = 34 };
    private readonly Button _btnDelContrat = new() { Text = "Supprimer", Width = 100, Height = 34 };
    private readonly NumericUpDown _dureeRenouvellement = new()
    {
        Minimum = 1,
        Maximum = 60,
        Value = 12,
        Width = 70
    };

    private readonly DataGridView _affectations = new()
    {
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Dock = DockStyle.Fill
    };
    private readonly ComboBox _entite = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly DateTimePicker _aDebut = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _aFin = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
    private readonly CheckBox _aCloturer = new() { Text = "Clôturer l'affectation précédente", Checked = true, AutoSize = true };
    private readonly Button _btnSaveAff = new() { Text = "Enregistrer l'affectation", Width = 190, Height = 34 };
    private readonly Button _btnNewAff = new() { Text = "Nouvelle", Width = 100, Height = 34 };
    private readonly Button _btnDelAff = new() { Text = "Supprimer", Width = 100, Height = 34 };
    private readonly Label _affHint = new()
    {
        Dock = DockStyle.Top,
        Height = 28,
        Text = "Historique des affectations — l'affectation active n'a pas de date de fin.",
        ForeColor = UiTheme.Muted,
        Font = UiTheme.FontUi(9f),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 0, 0)
    };
    private int? _affectationEditId;

    private List<RefItem> _typesContrat = new();
    private List<EntiteItem> _entites = new();
    private readonly Dictionary<string, string> _statutItems = new()
    {
        ["contractuel"] = "Contractuel",
        ["titulaire"] = "Titulaire",
        ["autre"] = "Autre"
    };

    public DossierForm(ApiClient api, int? collaborateurId)
    {
        _api = api;
        _id = collaborateurId;
        _canWrite = api.CurrentUser?.CanWrite ?? false;

        Text = collaborateurId is null ? "Nouveau dossier" : "Dossier collaborateur";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(980, 720);
        Size = new Size(1080, 780);
        KeyPreview = true;
        UiTheme.StyleForm(this);
        UiTheme.StyleTabControl(_tabs);
        UiTheme.StyleTabControl(_orgTabs);

        BuildIdentiteUi();
        BuildContratUi();
        BuildAffectationUi();
        BuildNotesUi();
        BuildDocumentsUi();

        _orgTabs.TabPages.Add(_tabAffectation);
        _orgTabs.TabPages.Add(_tabContrat);
        _tabOrganisme.Controls.Add(_orgTabs);
        _tabs.TabPages.Add(_tabIdentite);
        _tabs.TabPages.Add(_tabOrganisme);
        _tabs.TabPages.Add(_tabNotes);
        _tabs.TabPages.Add(_tabDocuments);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
        body.Controls.Add(_tabs);

        var checklistTitle = new Label
        {
            Text = "Checklist dossier",
            Dock = DockStyle.Top,
            Height = 28,
            Font = UiTheme.FontUi(10f, FontStyle.Bold),
            ForeColor = UiTheme.Text
        };
        var checklistHint = new Label
        {
            Text = "Éléments à compléter pour un dossier RH exploitable.",
            Dock = DockStyle.Top,
            Height = 36,
            ForeColor = UiTheme.Muted,
            Font = UiTheme.FontUi(8.5f)
        };
        _checklistPanel.Controls.Add(_checklistItems);
        _checklistPanel.Controls.Add(checklistHint);
        _checklistPanel.Controls.Add(checklistTitle);

        Controls.Add(body);
        Controls.Add(_checklistPanel);
        Controls.Add(_feedback);
        Controls.Add(BuildHeader());

        UiTheme.StylePrimaryButton(_btnSave);
        UiTheme.StyleSecondaryButton(_btnClose);
        UiTheme.StylePrimaryButton(_btnSaveContrat);
        UiTheme.StyleSecondaryButton(_btnNewContrat);
        UiTheme.StyleSecondaryButton(_btnRenouveler);
        UiTheme.StyleDangerButton(_btnDelContrat);
        UiTheme.StylePrimaryButton(_btnSaveAff);
        UiTheme.StyleSecondaryButton(_btnNewAff);
        UiTheme.StyleDangerButton(_btnDelAff);
        WireNotesDocumentsStyles();
        _btnSave.Text = "Enregistrer (Ctrl+S)";

        _btnSave.Enabled = _canWrite;
        _btnSaveContrat.Enabled = _canWrite;
        _btnNewContrat.Enabled = _canWrite;
        _btnRenouveler.Enabled = _canWrite;
        _btnDelContrat.Enabled = _canWrite;
        _btnSaveAff.Enabled = _canWrite;
        _btnNewAff.Enabled = _canWrite;
        _btnDelAff.Enabled = _canWrite;
        SetNotesDocumentsEnabled(_canWrite);
        if (!_canWrite)
        {
            ShowFeedback("Mode consultation — modification désactivée.", false);
        }

        WireDirtyTracking();

        _btnSave.Click += async (_, _) => await SaveIdentiteAsync();
        _btnClose.Click += (_, _) => Close();
        _btnSaveContrat.Click += async (_, _) => await SaveContratAsync();
        _btnNewContrat.Click += (_, _) =>
        {
            ClearContratForm();
            ShowFeedback("Saisie d'un nouveau contrat.", false);
        };
        _btnDelContrat.Click += async (_, _) => await DeleteContratAsync();
        _btnRenouveler.Click += async (_, _) => await RenouvelerContratAsync();
        _btnSaveAff.Click += async (_, _) => await SaveAffectationAsync();
        _btnNewAff.Click += (_, _) => ClearAffectationForm();
        _btnDelAff.Click += async (_, _) => await DeleteAffectationAsync();
        WireNotesDocumentsEvents();
        _contrats.SelectionChanged += (_, _) => LoadContratSelection();
        _affectations.SelectionChanged += (_, _) => LoadAffectationSelection();
        _statut.SelectedIndexChanged += (_, _) =>
        {
            ApplyStatutUi();
            MarkDirty();
        };

        KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.S && _canWrite)
            {
                e.SuppressKeyPress = true;
                if (_tabs.SelectedTab == _tabIdentite)
                {
                    await SaveIdentiteAsync();
                }
                else if (_orgTabs.SelectedTab == _tabContrat)
                {
                    await SaveContratAsync();
                }
                else if (_orgTabs.SelectedTab == _tabAffectation)
                {
                    await SaveAffectationAsync();
                }
            }
        };

        FormClosing += (_, e) =>
        {
            if (!_dirty || !_canWrite) return;
            var r = MessageBox.Show(this,
                "Des modifications n'ont peut-être pas été enregistrées.\nFermer quand même ?",
                "Modifications non enregistrées",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (r != DialogResult.Yes)
            {
                e.Cancel = true;
            }
        };

        Shown += async (_, _) =>
        {
            await InitAsync();
            if (_id is null)
            {
                _matricule.Focus();
            }
        };
    }

    private void WireDirtyTracking()
    {
        void OnChange(object? s, EventArgs e) => MarkDirty();
        foreach (var tb in new[]
                 {
                     _matricule, _nom, _nomUsage, _prenom, _lieuNaissance, _deptNaissance, _nir, _adr1, _adr2, _cp, _ville,
                     _pays, _tel, _email, _pieceType, _pieceNum, _cRef, _cFonction, _cObs
                 })
        {
            tb.TextChanged += OnChange;
        }
        _sexe.SelectedIndexChanged += OnChange;
        _sitFam.SelectedIndexChanged += OnChange;
        _dateNaissance.ValueChanged += OnChange;
        _enfants.CellValueChanged += (_, _) => MarkDirty();
    }

    private void MarkDirty()
    {
        if (_suppressDirty || !_canWrite) return;
        if (_dirty) return;
        _dirty = true;
        if (!Text.EndsWith(" *"))
        {
            Text += " *";
        }
    }

    private void ClearDirty()
    {
        _dirty = false;
        Text = Text.TrimEnd(' ', '*');
    }

    private Panel BuildHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 78,
            BackColor = BrandAssets.BrandDark,
            Padding = new Padding(20, 14, 20, 10)
        };
        _headerTitle.Text = _id is null ? "Nouveau dossier collaborateur" : "Dossier collaborateur";
        _headerMeta.Text = _canWrite
            ? "Complétez l'identité, puis les contrats si l'agent est contractuel."
            : "Consultation seule.";
        _headerTitle.Location = new Point(20, 14);
        _headerMeta.Location = new Point(22, 44);
        void PlaceBadge()
        {
            _completudeBadge.Location = new Point(header.ClientSize.Width - _completudeBadge.Width - 20, 20);
        }
        header.Resize += (_, _) => PlaceBadge();
        header.Controls.Add(_headerTitle);
        header.Controls.Add(_headerMeta);
        header.Controls.Add(_completudeBadge);
        PlaceBadge();
        return header;
    }

    private void RenderCompletude(CompletudeDto? cmp)
    {
        if (cmp is null || _id is null)
        {
            _completudeBadge.Visible = false;
            _checklistPanel.Visible = false;
            return;
        }

        _completudeBadge.Visible = true;
        _completudeBadge.Text = $"Complétude\n{cmp.Score} %";
        _completudeBadge.BackColor = cmp.Score >= 80
            ? UiTheme.Success
            : cmp.Score >= 50
                ? Color.FromArgb(180, 120, 20)
                : UiTheme.Danger;

        _checklistPanel.Visible = true;
        _checklistItems.Controls.Clear();
        foreach (var item in cmp.Items)
        {
            var row = new Panel
            {
                Width = 248,
                Height = item.Ok ? 36 : 58,
                Margin = new Padding(0, 0, 0, 8),
                BackColor = UiTheme.Card
            };
            var mark = new Label
            {
                Text = item.Ok ? "✓" : "!",
                Font = UiTheme.FontUi(11f, FontStyle.Bold),
                ForeColor = item.Ok ? UiTheme.Success : UiTheme.Danger,
                AutoSize = true,
                Location = new Point(8, 8)
            };
            var label = new Label
            {
                Text = item.Label,
                Font = UiTheme.FontUi(9f, item.Ok ? FontStyle.Regular : FontStyle.Bold),
                ForeColor = UiTheme.Text,
                AutoSize = true,
                MaximumSize = new Size(200, 0),
                Location = new Point(28, 8)
            };
            row.Controls.Add(mark);
            row.Controls.Add(label);
            if (!item.Ok && !string.IsNullOrWhiteSpace(item.Hint))
            {
                row.Controls.Add(new Label
                {
                    Text = item.Hint,
                    Font = UiTheme.FontUi(8f),
                    ForeColor = UiTheme.Muted,
                    AutoSize = true,
                    MaximumSize = new Size(210, 0),
                    Location = new Point(28, 28)
                });
            }
            _checklistItems.Controls.Add(row);
        }
    }

    private void BuildIdentiteUi()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 14,
            Padding = new Padding(8, 12, 8, 8),
            AutoScroll = true,
            BackColor = UiTheme.Card
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        foreach (var kv in _statutItems)
        {
            _statut.Items.Add(new StatutItem(kv.Key, kv.Value));
        }
        _sexe.Items.AddRange(new object[] { "M", "F", "X" });
        _sexe.SelectedIndex = 0;
        _statut.SelectedIndex = 0;
        _statut.DisplayMember = "Label";
        _statut.ValueMember = "Code";

        foreach (var tb in new[] { _matricule, _nom, _nomUsage, _prenom, _lieuNaissance, _deptNaissance, _nir, _adr1, _adr2, _cp, _ville, _pays, _tel, _email, _pieceType, _pieceNum })
        {
            UiTheme.StyleTextBox(tb);
        }

        UiTheme.StyleGrid(_enfants);
        _enfants.Columns.Add("Nom", "Nom");
        _enfants.Columns.Add("Prenom", "Prénom");
        _enfants.Columns.Add("DateNaissance", "Date naissance (aaaa-mm-jj)");
        _enfants.Columns.Add("Lien", "Lien");

        int r = 0;
        AddSection(panel, r++, "État civil");
        AddRow(panel, r++, "Matricule *", _matricule, "Statut *", _statut);
        AddRow(panel, r++, "Nom *", _nom, "Nom d'usage", _nomUsage);
        AddRow(panel, r++, "Prénom *", _prenom, "Sexe *", _sexe);
        AddRow(panel, r++, "Date naissance *", _dateNaissance, "Lieu naissance *", _lieuNaissance);
        AddRow(panel, r++, "Dept/pays naiss.", _deptNaissance, "Situation fam.", _sitFam);
        AddSection(panel, r++, "Coordonnées & pièce d'identité");
        AddRow(panel, r++, "NIR", _nir, "Téléphone", _tel);
        AddRow(panel, r++, "Adresse *", _adr1, "Complément", _adr2);
        AddRow(panel, r++, "Code postal *", _cp, "Ville *", _ville);
        AddRow(panel, r++, "Pays", _pays, "E-mail", _email);
        AddRow(panel, r++, "Pièce ID (type)", _pieceType, "Pièce ID (n°)", _pieceNum);
        AddSection(panel, r++, "Enfants à charge");
        panel.Controls.Add(_enfants, 0, r);
        panel.SetColumnSpan(_enfants, 4);

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(12, 10, 12, 10),
            BackColor = UiTheme.SurfaceAlt,
            FlowDirection = FlowDirection.RightToLeft
        };
        bottom.Controls.Add(_btnSave);
        bottom.Controls.Add(_btnClose);

        _tabIdentite.BackColor = UiTheme.Card;
        _tabIdentite.Controls.Add(panel);
        _tabIdentite.Controls.Add(bottom);
    }

    private void BuildContratUi()
    {
        var form = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 210,
            Padding = new Padding(12),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = UiTheme.SurfaceAlt
        };

        UiTheme.StyleTextBox(_cRef);
        UiTheme.StyleTextBox(_cFonction);
        UiTheme.StyleTextBox(_cObs);
        UiTheme.StyleGrid(_contrats);

        form.Controls.Add(Labeled("Type *", _typeContrat));
        form.Controls.Add(Labeled("Début *", _cDebut));
        form.Controls.Add(Labeled("Fin", _cFin));
        form.Controls.Add(Labeled("Référence", _cRef));
        form.Controls.Add(Labeled("Fonction", _cFonction));
        form.Controls.Add(Labeled("Observations", _cObs));
        form.Controls.Add(_cCourant);

        form.Controls.Add(Labeled("Durée renouv. (mois)", _dureeRenouvellement));

        var actions = new FlowLayoutPanel { Width = 560, Height = 40, FlowDirection = FlowDirection.LeftToRight };
        actions.Controls.Add(_btnNewContrat);
        actions.Controls.Add(_btnSaveContrat);
        actions.Controls.Add(_btnRenouveler);
        actions.Controls.Add(_btnDelContrat);
        form.Controls.Add(actions);

        _tabContrat.BackColor = UiTheme.Card;
        _tabContrat.Controls.Add(_contrats);
        _tabContrat.Controls.Add(_contratHint);
        _tabContrat.Controls.Add(form);
    }

    private void BuildAffectationUi()
    {
        var form = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 140,
            Padding = new Padding(12),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = UiTheme.SurfaceAlt
        };

        UiTheme.StyleGrid(_affectations);
        form.Controls.Add(Labeled("Entité *", _entite));
        form.Controls.Add(Labeled("Date d'effet *", _aDebut));
        form.Controls.Add(Labeled("Date de fin", _aFin));
        form.Controls.Add(_aCloturer);

        var actions = new FlowLayoutPanel { Width = 440, Height = 40 };
        actions.Controls.Add(_btnNewAff);
        actions.Controls.Add(_btnSaveAff);
        actions.Controls.Add(_btnDelAff);
        form.Controls.Add(actions);

        _tabAffectation.BackColor = UiTheme.Card;
        _tabAffectation.Controls.Add(_affectations);
        _tabAffectation.Controls.Add(_affHint);
        _tabAffectation.Controls.Add(form);
    }

    private static void AddSection(TableLayoutPanel panel, int row, string title)
    {
        var lbl = new Label
        {
            Text = title.ToUpperInvariant(),
            Font = UiTheme.FontUi(8.5f, FontStyle.Bold),
            ForeColor = UiTheme.Accent,
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 4)
        };
        panel.Controls.Add(lbl, 0, row);
        panel.SetColumnSpan(lbl, 4);
    }

    private static void AddRow(TableLayoutPanel panel, int row, string l1, Control c1, string l2, Control c2)
    {
        panel.Controls.Add(UiTheme.CreateFieldLabel(l1), 0, row);
        c1.Dock = DockStyle.Fill;
        panel.Controls.Add(c1, 1, row);
        panel.Controls.Add(UiTheme.CreateFieldLabel(l2), 2, row);
        c2.Dock = DockStyle.Fill;
        panel.Controls.Add(c2, 3, row);
    }

    private static Control Labeled(string text, Control control)
    {
        var p = new Panel { Width = Math.Max(control.Width + 20, 140), Height = 54 };
        var lbl = UiTheme.CreateFieldLabel(text);
        lbl.Location = new Point(0, 0);
        control.Location = new Point(0, 20);
        p.Controls.Add(lbl);
        p.Controls.Add(control);
        return p;
    }

    private async Task InitAsync()
    {
        UseWaitCursor = true;
        try
        {
            var situations = await _api.SituationsFamilialesAsync();
            _sitFam.Items.Clear();
            _sitFam.Items.Add(new RefItem { Id = 0, Libelle = "(non renseigné)" });
            foreach (var s in situations)
            {
                _sitFam.Items.Add(s);
            }
            _sitFam.SelectedIndex = 0;

            _typesContrat = await _api.TypesContratAsync();
            _typeContrat.Items.Clear();
            foreach (var t in _typesContrat)
            {
                _typeContrat.Items.Add(t);
            }
            if (_typeContrat.Items.Count > 0)
            {
                _typeContrat.SelectedIndex = 0;
            }

            _entites = await _api.EntitesAsync();
            _entite.Items.Clear();
            foreach (var e in _entites)
            {
                _entite.Items.Add(e);
            }
            if (_entite.Items.Count > 0)
            {
                _entite.SelectedIndex = 0;
            }

            if (_id is int id)
            {
                await LoadCollaborateurAsync(id);
            }
            else
            {
                ApplyStatutUi();
                ClearDirty();
            }
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private async Task LoadCollaborateurAsync(int id)
    {
        _suppressDirty = true;
        var detail = await _api.GetCollaborateurAsync(id);
        var d = detail.Data;
        Text = $"Dossier — {d.Nom} {d.Prenom}";
        _headerTitle.Text = $"{d.Nom.ToUpperInvariant()} {d.Prenom}";
        _headerMeta.Text = $"Matricule {d.Matricule}  ·  {UiTheme.StatutLabel(d.StatutAgent)}";

        _matricule.Text = d.Matricule;
        SelectStatut(d.StatutAgent);
        _nom.Text = d.Nom;
        _nomUsage.Text = d.NomUsage ?? "";
        _prenom.Text = d.Prenom;
        if (DateTime.TryParse(d.DateNaissance, out var dn))
        {
            _dateNaissance.Value = dn;
        }
        _lieuNaissance.Text = d.LieuNaissance;
        _deptNaissance.Text = d.DeptPaysNaissance ?? "";
        _sexe.SelectedItem = d.Sexe;
        SelectRef(_sitFam, d.SituationFamilialeId);
        _nir.Text = d.Nir ?? "";
        _adr1.Text = d.AdresseLigne1;
        _adr2.Text = d.AdresseLigne2 ?? "";
        _cp.Text = d.CodePostal;
        _ville.Text = d.Ville;
        _pays.Text = d.Pays;
        _tel.Text = d.Telephone ?? "";
        _email.Text = d.Email ?? "";
        _pieceType.Text = d.PieceIdentiteType ?? "";
        _pieceNum.Text = d.PieceIdentiteNumero ?? "";

        _enfants.Rows.Clear();
        foreach (var e in detail.Enfants)
        {
            _enfants.Rows.Add(e.Nom, e.Prenom, e.DateNaissance, e.LienParente);
        }

        ApplyStatutUi();
        await LoadContratsAsync();
        await LoadAffectationsAsync();
        await LoadNotesAsync();
        await LoadDocumentsAsync();
        RenderCompletude(detail.Completude ?? await _api.GetCompletudeAsync(id));
        _suppressDirty = false;
        ClearDirty();
    }

    private async Task RefreshCompletudeAsync()
    {
        if (_id is null) return;
        try
        {
            RenderCompletude(await _api.GetCompletudeAsync(_id.Value));
        }
        catch
        {
            // ignore
        }
    }

    private async Task LoadContratsAsync()
    {
        if (_id is null)
        {
            return;
        }
        var list = await _api.ListContratsAsync(_id.Value);
        _contrats.DataSource = list.Select(c => new
        {
            c.Id,
            Type = c.TypeLibelle,
            Debut = c.DateDebut,
            Fin = c.DateFin,
            c.Reference,
            Courant = c.Courant == 1 ? "Oui" : "Non",
            Fonction = c.Fonctions.FirstOrDefault()?.Intitule ?? ""
        }).ToList();
        if (_contrats.Columns["Id"] != null)
        {
            _contrats.Columns["Id"]!.Visible = false;
        }
        _contratHint.Text = list.Count == 0
            ? "Aucun contrat — cliquez sur Nouveau pour en créer un."
            : "Sélectionnez un contrat pour le modifier, ou cliquez sur Nouveau.";
    }

    private void LoadContratSelection()
    {
        if (_contrats.CurrentRow?.Cells["Id"]?.Value is not (int or long))
        {
            return;
        }
        _contratEditId = Convert.ToInt32(_contrats.CurrentRow.Cells["Id"].Value);

        var type = _contrats.CurrentRow.Cells["Type"].Value?.ToString();
        var item = _typesContrat.FirstOrDefault(t => t.Libelle == type);
        if (item != null)
        {
            _typeContrat.SelectedItem = item;
        }

        if (DateTime.TryParse(_contrats.CurrentRow.Cells["Debut"].Value?.ToString(), out var d1))
        {
            _cDebut.Value = d1;
        }
        var fin = _contrats.CurrentRow.Cells["Fin"].Value?.ToString();
        if (!string.IsNullOrWhiteSpace(fin) && DateTime.TryParse(fin, out var d2))
        {
            _cFin.Checked = true;
            _cFin.Value = d2;
        }
        else
        {
            _cFin.Checked = false;
        }
        _cRef.Text = _contrats.CurrentRow.Cells["Reference"].Value?.ToString() ?? "";
        _cFonction.Text = _contrats.CurrentRow.Cells["Fonction"].Value?.ToString() ?? "";
        _cCourant.Checked = _contrats.CurrentRow.Cells["Courant"].Value?.ToString() == "Oui";
        _contratHint.Text = $"Modification du contrat #{_contratEditId}";
    }

    private void ClearContratForm()
    {
        _contratEditId = null;
        _contrats.ClearSelection();
        if (_typeContrat.Items.Count > 0)
        {
            _typeContrat.SelectedIndex = 0;
        }
        _cDebut.Value = DateTime.Today;
        _cFin.Checked = false;
        _cRef.Text = "";
        _cFonction.Text = "";
        _cObs.Text = "";
        _cCourant.Checked = true;
        _contratHint.Text = "Nouveau contrat — renseignez les champs puis Enregistrer.";
    }

    private void ApplyStatutUi()
    {
        var contractuel = CurrentStatutCode() == "contractuel";
        if (!contractuel && _orgTabs.TabPages.Contains(_tabContrat))
        {
            _orgTabs.TabPages.Remove(_tabContrat);
        }
        else if (contractuel && !_orgTabs.TabPages.Contains(_tabContrat))
        {
            _orgTabs.TabPages.Add(_tabContrat);
        }
    }

    private async Task LoadAffectationsAsync()
    {
        if (_id is null)
        {
            return;
        }
        var list = await _api.ListAffectationsAsync(_id.Value);
        _affectations.DataSource = list.Select(a => new
        {
            a.Id,
            Entite = a.EntiteLibelle,
            Debut = a.DateEffet,
            Fin = a.DateFin,
            Active = a.DateFin is null ? "Oui" : "Non"
        }).ToList();
        if (_affectations.Columns["Id"] != null)
        {
            _affectations.Columns["Id"]!.Visible = false;
        }
        _affHint.Text = list.Count == 0
            ? "Aucune affectation — créez la première avec Nouvelle."
            : "Sélectionnez une ligne pour modifier, ou Nouvelle pour une mutation.";
    }

    private void LoadAffectationSelection()
    {
        if (_affectations.CurrentRow?.Cells["Id"]?.Value is not (int or long))
        {
            return;
        }
        _affectationEditId = Convert.ToInt32(_affectations.CurrentRow.Cells["Id"].Value);
        var libelle = _affectations.CurrentRow.Cells["Entite"].Value?.ToString();
        var item = _entites.FirstOrDefault(e => e.Libelle == libelle);
        if (item != null)
        {
            _entite.SelectedItem = item;
        }
        if (DateTime.TryParse(_affectations.CurrentRow.Cells["Debut"].Value?.ToString(), out var d1))
        {
            _aDebut.Value = d1;
        }
        var fin = _affectations.CurrentRow.Cells["Fin"].Value?.ToString();
        if (!string.IsNullOrWhiteSpace(fin) && DateTime.TryParse(fin, out var d2))
        {
            _aFin.Checked = true;
            _aFin.Value = d2;
        }
        else
        {
            _aFin.Checked = false;
        }
        _aCloturer.Checked = false;
        _affHint.Text = $"Modification de l'affectation #{_affectationEditId}";
    }

    private void ClearAffectationForm()
    {
        _affectationEditId = null;
        _affectations.ClearSelection();
        if (_entite.Items.Count > 0)
        {
            _entite.SelectedIndex = 0;
        }
        _aDebut.Value = DateTime.Today;
        _aFin.Checked = false;
        _aCloturer.Checked = true;
        _affHint.Text = "Nouvelle affectation — l'ancienne active sera clôturée si la case est cochée.";
    }

    private async Task SaveAffectationAsync()
    {
        if (_id is null)
        {
            ShowFeedback("Enregistrez d'abord l'identité du collaborateur.", true);
            _tabs.SelectedTab = _tabIdentite;
            return;
        }
        if (_entite.SelectedItem is not EntiteItem entite)
        {
            ShowFeedback("L'entité d'affectation est obligatoire.", true);
            return;
        }

        _btnSaveAff.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var body = new Dictionary<string, object?>
            {
                ["entite_id"] = entite.Id,
                ["date_effet"] = _aDebut.Value.ToString("yyyy-MM-dd"),
                ["date_fin"] = _aFin.Checked ? _aFin.Value.ToString("yyyy-MM-dd") : null
            };
            if (_affectationEditId is null)
            {
                body["cloturer_precedente"] = _aCloturer.Checked;
            }

            await _api.SaveAffectationAsync(_id.Value, _affectationEditId, body);
            ClearDirty();
            ShowFeedback("Affectation enregistrée.", false);
            ClearAffectationForm();
            await LoadAffectationsAsync();
            await RefreshCompletudeAsync();
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
        finally
        {
            UseWaitCursor = false;
            _btnSaveAff.Enabled = _canWrite;
        }
    }

    private async Task DeleteAffectationAsync()
    {
        if (_affectationEditId is null)
        {
            ShowFeedback("Sélectionnez d'abord une affectation.", true);
            return;
        }
        if (MessageBox.Show(this, "Supprimer cette affectation ?", "Confirmation",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }
        try
        {
            await _api.DeleteAffectationAsync(_affectationEditId.Value);
            ShowFeedback("Affectation supprimée.", false);
            ClearAffectationForm();
            await LoadAffectationsAsync();
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
    }

    private async Task SaveIdentiteAsync()
    {
        if (!ValidateIdentite(out var error))
        {
            ShowFeedback(error, true);
            return;
        }

        _btnSave.Enabled = false;
        _btnSave.Text = "Enregistrement…";
        UseWaitCursor = true;
        try
        {
            var sit = _sitFam.SelectedItem as RefItem;
            var body = new
            {
                matricule = _matricule.Text.Trim(),
                statut_agent = CurrentStatutCode(),
                nom = _nom.Text.Trim(),
                nom_usage = NullIfEmpty(_nomUsage.Text),
                prenom = _prenom.Text.Trim(),
                date_naissance = _dateNaissance.Value.ToString("yyyy-MM-dd"),
                lieu_naissance = _lieuNaissance.Text.Trim(),
                dept_pays_naissance = NullIfEmpty(_deptNaissance.Text),
                sexe = _sexe.SelectedItem?.ToString(),
                situation_familiale_id = sit is null || sit.Id == 0 ? null : (int?)sit.Id,
                nir = NullIfEmpty(_nir.Text),
                adresse_ligne1 = _adr1.Text.Trim(),
                adresse_ligne2 = NullIfEmpty(_adr2.Text),
                code_postal = _cp.Text.Trim(),
                ville = _ville.Text.Trim(),
                pays = string.IsNullOrWhiteSpace(_pays.Text) ? "France" : _pays.Text.Trim(),
                telephone = NullIfEmpty(_tel.Text),
                email = NullIfEmpty(_email.Text),
                piece_identite_type = NullIfEmpty(_pieceType.Text),
                piece_identite_numero = NullIfEmpty(_pieceNum.Text),
                enfants = CollectEnfants()
            };

            var result = await _api.SaveCollaborateurAsync(_id, body);
            _id = result.Data.Id;
            ClearDirty();
            ShowFeedback("Identité enregistrée.", false);
            await LoadCollaborateurAsync(_id.Value);
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
        finally
        {
            UseWaitCursor = false;
            _btnSave.Enabled = _canWrite;
            _btnSave.Text = "Enregistrer (Ctrl+S)";
        }
    }

    private bool ValidateIdentite(out string error)
    {
        if (string.IsNullOrWhiteSpace(_matricule.Text)) { error = "Le matricule est obligatoire."; return false; }
        if (string.IsNullOrWhiteSpace(_nom.Text)) { error = "Le nom est obligatoire."; return false; }
        if (string.IsNullOrWhiteSpace(_prenom.Text)) { error = "Le prénom est obligatoire."; return false; }
        if (string.IsNullOrWhiteSpace(_lieuNaissance.Text)) { error = "Le lieu de naissance est obligatoire."; return false; }
        if (string.IsNullOrWhiteSpace(_adr1.Text)) { error = "L'adresse est obligatoire."; return false; }
        if (string.IsNullOrWhiteSpace(_cp.Text)) { error = "Le code postal est obligatoire."; return false; }
        if (string.IsNullOrWhiteSpace(_ville.Text)) { error = "La ville est obligatoire."; return false; }
        error = "";
        return true;
    }

    private async Task SaveContratAsync()
    {
        if (_id is null)
        {
            ShowFeedback("Enregistrez d'abord l'identité du collaborateur.", true);
            _tabs.SelectedTab = _tabIdentite;
            return;
        }
        if (_typeContrat.SelectedItem is not RefItem type)
        {
            ShowFeedback("Le type de contrat est obligatoire.", true);
            return;
        }
        if (_cFin.Checked && _cFin.Value.Date < _cDebut.Value.Date)
        {
            ShowFeedback("La date de fin doit être postérieure ou égale à la date de début.", true);
            return;
        }

        _btnSaveContrat.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var body = new Dictionary<string, object?>
            {
                ["type_contrat_id"] = type.Id,
                ["date_debut"] = _cDebut.Value.ToString("yyyy-MM-dd"),
                ["date_fin"] = _cFin.Checked ? _cFin.Value.ToString("yyyy-MM-dd") : null,
                ["reference"] = NullIfEmpty(_cRef.Text),
                ["observations"] = NullIfEmpty(_cObs.Text),
                ["courant"] = _cCourant.Checked
            };
            if (_contratEditId is null && !string.IsNullOrWhiteSpace(_cFonction.Text))
            {
                body["fonction_intitule"] = _cFonction.Text.Trim();
            }

            await _api.SaveContratAsync(_id.Value, _contratEditId, body);
            ClearDirty();
            ShowFeedback("Contrat enregistré.", false);
            ClearContratForm();
            await LoadContratsAsync();
            await RefreshCompletudeAsync();
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
        finally
        {
            UseWaitCursor = false;
            _btnSaveContrat.Enabled = _canWrite;
        }
    }

    private async Task DeleteContratAsync()
    {
        if (_contratEditId is null)
        {
            ShowFeedback("Sélectionnez d'abord un contrat à supprimer.", true);
            return;
        }
        if (MessageBox.Show(this, "Supprimer définitivement ce contrat ?", "Confirmation",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }
        try
        {
            await _api.DeleteContratAsync(_contratEditId.Value);
            ShowFeedback("Contrat supprimé.", false);
            ClearContratForm();
            await LoadContratsAsync();
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
    }

    private void ShowFeedback(string message, bool error)
        => _feedback.ShowToast(message, error);

    private List<object> CollectEnfants()
    {
        var list = new List<object>();
        foreach (DataGridViewRow row in _enfants.Rows)
        {
            if (row.IsNewRow)
            {
                continue;
            }
            var nom = row.Cells[0].Value?.ToString()?.Trim() ?? "";
            var prenom = row.Cells[1].Value?.ToString()?.Trim() ?? "";
            var dn = row.Cells[2].Value?.ToString()?.Trim() ?? "";
            if (nom == "" && prenom == "" && dn == "")
            {
                continue;
            }
            list.Add(new
            {
                nom,
                prenom,
                date_naissance = dn,
                lien_parente = row.Cells[3].Value?.ToString()?.Trim() ?? "enfant"
            });
        }
        return list;
    }

    private void SelectStatut(string code)
    {
        for (int i = 0; i < _statut.Items.Count; i++)
        {
            if (_statut.Items[i] is StatutItem s && s.Code == code)
            {
                _statut.SelectedIndex = i;
                return;
            }
        }
        _statut.SelectedIndex = 0;
    }

    private string CurrentStatutCode()
        => _statut.SelectedItem is StatutItem s ? s.Code : "contractuel";

    private static void SelectRef(ComboBox combo, int? id)
    {
        if (id is null)
        {
            combo.SelectedIndex = 0;
            return;
        }
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is RefItem r && r.Id == id)
            {
                combo.SelectedIndex = i;
                return;
            }
        }
        combo.SelectedIndex = 0;
    }

    private static string? NullIfEmpty(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record StatutItem(string Code, string Label)
    {
        public override string ToString() => Label;
    }
}
