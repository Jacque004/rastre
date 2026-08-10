using Rastre.Client.Api;
using Rastre.Client.Ui;

namespace Rastre.Client.Forms;

internal sealed class EcheancierForm : Form
{
    private readonly ApiClient _api;
    private readonly bool _canWrite;
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };
    private readonly ComboBox _filtreStatut = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly TextBox _titre = new() { Width = 280, Height = 32 };
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly DateTimePicker _echeance = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly ComboBox _assigne = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly TextBox _collabId = new()
    {
        Width = 90,
        Height = 32,
        PlaceholderText = "ID collab."
    };
    private readonly TextBox _description = new()
    {
        Width = 520,
        Height = 60,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical
    };
    private readonly Button _btnSave = new() { Text = "Enregistrer", Width = 120, Height = 34 };
    private readonly Button _btnNew = new() { Text = "Nouvelle", Width = 100, Height = 34 };
    private readonly Button _btnDone = new() { Text = "Marquer faite", Width = 120, Height = 34 };
    private readonly Button _btnDelete = new() { Text = "Supprimer", Width = 100, Height = 34 };
    private readonly Label _feedback = new()
    {
        AutoSize = true,
        ForeColor = UiTheme.Muted,
        Font = UiTheme.FontUi(9f)
    };
    private int? _editId;
    private List<UtilisateurDto> _gestionnaires = new();

    public int? OpenCollaborateurId { get; private set; }

    public EcheancierForm(ApiClient api)
    {
        _api = api;
        _canWrite = api.CurrentUser?.CanWrite ?? false;
        Text = "RASTRE — Échéancier RH";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(980, 640);
        Size = new Size(1080, 700);
        UiTheme.StyleForm(this);
        UiTheme.StyleGrid(_grid);
        UiTheme.StyleTextBox(_titre);
        UiTheme.StyleTextBox(_collabId);
        UiTheme.StyleTextBox(_description);
        UiHelpers.StyleCombo(_filtreStatut);
        UiHelpers.StyleCombo(_type);
        UiHelpers.StyleCombo(_assigne);
        UiTheme.StylePrimaryButton(_btnSave);
        UiTheme.StyleSecondaryButton(_btnNew);
        UiTheme.StyleSecondaryButton(_btnDone);
        UiTheme.StyleDangerButton(_btnDelete);

        _filtreStatut.Items.AddRange(new object[]
        {
            new FilterItem("ouverte", "Ouvertes"),
            new FilterItem("faite", "Faites"),
            new FilterItem("annulee", "Annulées"),
            new FilterItem("tous", "Toutes")
        });
        _filtreStatut.DisplayMember = "Label";
        _filtreStatut.SelectedIndex = 0;

        _type.Items.AddRange(new object[]
        {
            new FilterItem("renouvellement", "Renouvellement"),
            new FilterItem("visite", "Visite médicale"),
            new FilterItem("essai", "Fin d'essai"),
            new FilterItem("dossier", "Complétion dossier"),
            new FilterItem("autre", "Autre")
        });
        _type.DisplayMember = "Label";
        _type.SelectedIndex = 0;

        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = BrandAssets.BrandDark };
        header.Controls.Add(new Label
        {
            Text = "Échéancier",
            Font = UiTheme.FontTitle(15f),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });
        var btnClose = new Button
        {
            Text = "Fermer",
            Width = 90,
            Height = 32,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        UiTheme.StyleSecondaryButton(btnClose);
        btnClose.ForeColor = Color.White;
        btnClose.BackColor = Color.FromArgb(55, 50, 48);
        header.Resize += (_, _) => btnClose.Location = new Point(header.ClientSize.Width - 106, 13);
        btnClose.Location = new Point(header.Width - 106, 13);
        btnClose.Click += (_, _) => Close();
        header.Controls.Add(btnClose);

        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = UiTheme.SurfaceAlt
        };
        filterBar.Controls.Add(new Label { Text = "Statut", AutoSize = true, Margin = new Padding(0, 8, 6, 0), ForeColor = UiTheme.Muted });
        filterBar.Controls.Add(_filtreStatut);
        var btnRefresh = new Button { Text = "Actualiser", Width = 100, Height = 32 };
        UiTheme.StyleSecondaryButton(btnRefresh);
        filterBar.Controls.Add(btnRefresh);

        var editor = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 210,
            BackColor = UiTheme.Card,
            Padding = new Padding(16, 12, 16, 12)
        };
        var lblForm = new Label
        {
            Text = "Nouvelle tâche / édition",
            Font = UiTheme.FontUi(10f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 10)
        };
        var y = 40;
        Place(editor, "Titre *", _titre, 16, y);
        Place(editor, "Type", _type, 330, y);
        Place(editor, "Échéance *", _echeance, 520, y);
        y = 90;
        Place(editor, "Assigné à", _assigne, 16, y);
        Place(editor, "ID collab.", _collabId, 230, y);
        y = 140;
        var lblDesc = UiTheme.CreateFieldLabel("DESCRIPTION");
        lblDesc.Location = new Point(16, y);
        _description.Location = new Point(16, y + 18);
        editor.Controls.Add(lblDesc);
        editor.Controls.Add(_description);

        var actions = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight
        };
        actions.Controls.Add(_btnNew);
        actions.Controls.Add(_btnSave);
        actions.Controls.Add(_btnDone);
        actions.Controls.Add(_btnDelete);
        editor.Controls.Add(lblForm);
        editor.Controls.Add(actions);
        editor.Controls.Add(_feedback);
        editor.Resize += (_, _) =>
        {
            actions.Location = new Point(editor.ClientSize.Width - actions.Width - 16, 8);
            _feedback.Location = new Point(16, editor.ClientSize.Height - 28);
        };
        actions.Location = new Point(editor.Width - 460, 8);
        _feedback.Location = new Point(16, 185);

        Controls.Add(_grid);
        Controls.Add(editor);
        Controls.Add(filterBar);
        Controls.Add(header);

        _btnSave.Enabled = _canWrite;
        _btnNew.Enabled = _canWrite;
        _btnDone.Enabled = _canWrite;
        _btnDelete.Enabled = _canWrite;
        if (!_canWrite)
        {
            _feedback.Text = "Mode consultation — création / modification désactivées.";
        }

        _filtreStatut.SelectedIndexChanged += async (_, _) => await LoadAsync();
        btnRefresh.Click += async (_, _) => await LoadAsync();
        _btnNew.Click += (_, _) => ClearForm();
        _btnSave.Click += async (_, _) => await SaveAsync();
        _btnDone.Click += async (_, _) => await MarkDoneAsync();
        _btnDelete.Click += async (_, _) => await DeleteAsync();
        _grid.SelectionChanged += (_, _) => LoadSelection();
        _grid.CellDoubleClick += (_, _) =>
        {
            if (_editId is null) return;
            if (_grid.CurrentRow?.Cells["CollaborateurId"]?.Value is int cid && cid > 0)
            {
                OpenCollaborateurId = cid;
                DialogResult = DialogResult.OK;
                Close();
            }
        };

        Shown += async (_, _) =>
        {
            await LoadRefsAsync();
            await LoadAsync();
            ClearForm();
        };
    }

    private static void Place(Control parent, string label, Control field, int x, int y)
    {
        var lbl = UiTheme.CreateFieldLabel(label);
        lbl.Location = new Point(x, y);
        field.Location = new Point(x, y + 18);
        parent.Controls.Add(lbl);
        parent.Controls.Add(field);
    }

    private async Task LoadRefsAsync()
    {
        try
        {
            _gestionnaires = await _api.ListGestionnairesAsync();
            _assigne.Items.Clear();
            foreach (var u in _gestionnaires)
            {
                _assigne.Items.Add(new AssigneItem(u.Id, $"{u.Prenom} {u.Nom} ({u.Login})"));
            }
            _assigne.DisplayMember = "Label";
            var me = _gestionnaires.FirstOrDefault(u => u.Id == _api.CurrentUser?.Id);
            if (me != null)
            {
                foreach (AssigneItem item in _assigne.Items)
                {
                    if (item.Id == me.Id)
                    {
                        _assigne.SelectedItem = item;
                        break;
                    }
                }
            }
            else if (_assigne.Items.Count > 0)
            {
                _assigne.SelectedIndex = 0;
            }
        }
        catch
        {
            // assignation optionnelle
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            var statut = (_filtreStatut.SelectedItem as FilterItem)?.Code ?? "ouverte";
            var list = await _api.ListTachesAsync(statut);
            _grid.DataSource = list.Select(t => new
            {
                t.Id,
                t.CollaborateurId,
                t.Titre,
                Type = TypeLabel(t.TypeTache),
                Échéance = t.Echeance,
                Jours = t.JoursRestants,
                Statut = StatutLabel(t.Statut),
                Collaborateur = t.CollaborateurId is null ? "—" : $"{t.Matricule} · {t.Nom} {t.Prenom}",
                Assigné = $"{t.AssignePrenom} {t.AssigneNom}".Trim()
            }).ToList();
            _feedback.ForeColor = UiTheme.Muted;
            _feedback.Text = $"{list.Count} tâche(s) — double-clic pour ouvrir le dossier lié";
        }
        catch (Exception ex)
        {
            _feedback.ForeColor = UiTheme.Danger;
            _feedback.Text = ex.Message;
        }
    }

    private void ClearForm()
    {
        _editId = null;
        _titre.Text = "";
        _description.Text = "";
        _collabId.Text = "";
        _echeance.Value = DateTime.Today.AddDays(7);
        _type.SelectedIndex = 0;
        _feedback.ForeColor = UiTheme.Muted;
        _feedback.Text = "Saisie d'une nouvelle tâche.";
    }

    private void LoadSelection()
    {
        if (_grid.CurrentRow?.Cells["Id"]?.Value is null)
        {
            return;
        }
        var raw = _grid.CurrentRow.Cells["Id"].Value;
        _editId = raw is int i ? i : Convert.ToInt32(raw);
        _titre.Text = _grid.CurrentRow.Cells["Titre"]?.Value?.ToString() ?? "";
        if (DateTime.TryParse(_grid.CurrentRow.Cells["Échéance"]?.Value?.ToString(), out var d))
        {
            _echeance.Value = d;
        }
        var typeLabel = _grid.CurrentRow.Cells["Type"]?.Value?.ToString() ?? "";
        foreach (FilterItem item in _type.Items)
        {
            if (item.Label == typeLabel)
            {
                _type.SelectedItem = item;
                break;
            }
        }
        var cid = _grid.CurrentRow.Cells["CollaborateurId"]?.Value;
        _collabId.Text = cid is null or DBNull || Convert.ToInt32(cid) == 0 ? "" : cid.ToString();
        _feedback.Text = $"Édition tâche #{_editId}";
    }

    private async Task SaveAsync()
    {
        if (!_canWrite) return;
        if (string.IsNullOrWhiteSpace(_titre.Text))
        {
            _feedback.ForeColor = UiTheme.Danger;
            _feedback.Text = "Le titre est obligatoire.";
            return;
        }

        int? collab = null;
        if (int.TryParse(_collabId.Text.Trim(), out var cid) && cid > 0)
        {
            collab = cid;
        }

        var body = new Dictionary<string, object?>
        {
            ["titre"] = _titre.Text.Trim(),
            ["description"] = _description.Text.Trim(),
            ["type_tache"] = (_type.SelectedItem as FilterItem)?.Code ?? "autre",
            ["echeance"] = _echeance.Value.ToString("yyyy-MM-dd"),
            ["collaborateur_id"] = collab,
            ["assigne_a"] = (_assigne.SelectedItem as AssigneItem)?.Id
        };

        try
        {
            await _api.SaveTacheAsync(_editId, body);
            _feedback.ForeColor = UiTheme.Success;
            _feedback.Text = _editId is null ? "Tâche créée." : "Tâche mise à jour.";
            await LoadAsync();
            if (_editId is null) ClearForm();
        }
        catch (Exception ex)
        {
            _feedback.ForeColor = UiTheme.Danger;
            _feedback.Text = ex.Message;
        }
    }

    private async Task MarkDoneAsync()
    {
        if (!_canWrite || _editId is null) return;
        try
        {
            await _api.SaveTacheAsync(_editId, new { statut = "faite" });
            _feedback.ForeColor = UiTheme.Success;
            _feedback.Text = "Tâche marquée comme faite.";
            await LoadAsync();
            ClearForm();
        }
        catch (Exception ex)
        {
            _feedback.ForeColor = UiTheme.Danger;
            _feedback.Text = ex.Message;
        }
    }

    private async Task DeleteAsync()
    {
        if (!_canWrite || _editId is null) return;
        if (MessageBox.Show(this, "Supprimer cette tâche ?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }
        try
        {
            await _api.DeleteTacheAsync(_editId.Value);
            ClearForm();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            _feedback.ForeColor = UiTheme.Danger;
            _feedback.Text = ex.Message;
        }
    }

    private static string TypeLabel(string code) => code switch
    {
        "renouvellement" => "Renouvellement",
        "visite" => "Visite médicale",
        "essai" => "Fin d'essai",
        "dossier" => "Complétion dossier",
        _ => "Autre"
    };

    private static string StatutLabel(string code) => code switch
    {
        "faite" => "Faite",
        "annulee" => "Annulée",
        _ => "Ouverte"
    };

    private sealed record FilterItem(string Code, string Label);
    private sealed record AssigneItem(int Id, string Label);
}
