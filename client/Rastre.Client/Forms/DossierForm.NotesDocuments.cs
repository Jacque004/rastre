using Rastre.Client.Api;
using Rastre.Client.Ui;

namespace Rastre.Client.Forms;

internal sealed partial class DossierForm
{
    private readonly TabPage _tabNotes = new("Notes RH");
    private readonly TabPage _tabDocuments = new("Documents");

    private readonly DataGridView _notes = new()
    {
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Dock = DockStyle.Fill
    };
    private readonly TextBox _noteText = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        Height = 90,
        Width = 700,
        MaxLength = 4000
    };
    private readonly Button _btnSaveNote = new() { Text = "Ajouter la note", Width = 150, Height = 34 };
    private readonly Button _btnDelNote = new() { Text = "Supprimer", Width = 110, Height = 34 };
    private int? _noteEditId;

    private readonly DataGridView _documents = new()
    {
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Dock = DockStyle.Fill
    };
    private readonly ComboBox _docType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly Button _btnUploadDoc = new() { Text = "Ajouter un fichier…", Width = 160, Height = 34 };
    private readonly Button _btnDownloadDoc = new() { Text = "Télécharger", Width = 120, Height = 34 };
    private readonly Button _btnDelDoc = new() { Text = "Supprimer", Width = 110, Height = 34 };
    private readonly Label _docHint = new()
    {
        Dock = DockStyle.Top,
        Height = 28,
        Text = "PDF, images ou Word — max 10 Mo. Types : contrat, pièce d'identité, arrêté, courrier, autre.",
        ForeColor = UiTheme.Muted,
        Font = UiTheme.FontUi(9f),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 0, 0)
    };

    private void BuildNotesUi()
    {
        UiTheme.StyleGrid(_notes);
        UiTheme.StyleTextBox(_noteText);

        var form = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 150,
            BackColor = UiTheme.SurfaceAlt,
            Padding = new Padding(12)
        };
        var lbl = UiTheme.CreateFieldLabel("MÉMO RH INTERNE");
        lbl.Location = new Point(12, 8);
        _noteText.Location = new Point(12, 28);
        _noteText.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        var actions = new FlowLayoutPanel
        {
            Location = new Point(12, 124),
            Height = 40,
            Width = 400,
            FlowDirection = FlowDirection.LeftToRight
        };
        actions.Controls.Add(_btnSaveNote);
        actions.Controls.Add(_btnDelNote);
        form.Controls.Add(lbl);
        form.Controls.Add(_noteText);
        form.Controls.Add(actions);
        form.Resize += (_, _) => _noteText.Width = Math.Max(300, form.ClientSize.Width - 24);

        _tabNotes.BackColor = UiTheme.Card;
        _tabNotes.Controls.Add(_notes);
        _tabNotes.Controls.Add(form);
    }

    private void BuildDocumentsUi()
    {
        UiTheme.StyleGrid(_documents);
        UiHelpers.StyleCombo(_docType);
        _docType.Items.AddRange(new object[]
        {
            new DocTypeItem("contrat", "Contrat"),
            new DocTypeItem("piece_identite", "Pièce d'identité"),
            new DocTypeItem("arrete", "Arrêté"),
            new DocTypeItem("courrier", "Courrier"),
            new DocTypeItem("autre", "Autre"),
        });
        _docType.SelectedIndex = 0;

        var form = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 70,
            Padding = new Padding(12),
            BackColor = UiTheme.SurfaceAlt,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        form.Controls.Add(Labeled("Type", _docType));
        form.Controls.Add(_btnUploadDoc);
        form.Controls.Add(_btnDownloadDoc);
        form.Controls.Add(_btnDelDoc);

        _tabDocuments.BackColor = UiTheme.Card;
        _tabDocuments.Controls.Add(_documents);
        _tabDocuments.Controls.Add(_docHint);
        _tabDocuments.Controls.Add(form);
    }

    private void WireNotesDocumentsStyles()
    {
        UiTheme.StylePrimaryButton(_btnSaveNote);
        UiTheme.StyleDangerButton(_btnDelNote);
        UiTheme.StylePrimaryButton(_btnUploadDoc);
        UiTheme.StyleSecondaryButton(_btnDownloadDoc);
        UiTheme.StyleDangerButton(_btnDelDoc);
    }

    private void SetNotesDocumentsEnabled(bool canWrite)
    {
        _btnSaveNote.Enabled = canWrite;
        _btnDelNote.Enabled = canWrite;
        _btnUploadDoc.Enabled = canWrite;
        _btnDelDoc.Enabled = canWrite;
        _noteText.ReadOnly = !canWrite;
    }

    private void WireNotesDocumentsEvents()
    {
        _btnSaveNote.Click += async (_, _) => await SaveNoteAsync();
        _btnDelNote.Click += async (_, _) => await DeleteNoteAsync();
        _notes.SelectionChanged += (_, _) => LoadNoteSelection();
        _btnUploadDoc.Click += async (_, _) => await UploadDocumentAsync();
        _btnDownloadDoc.Click += async (_, _) => await DownloadDocumentAsync();
        _btnDelDoc.Click += async (_, _) => await DeleteDocumentAsync();
    }

    private async Task RenouvelerContratAsync()
    {
        if (_contratEditId is null)
        {
            ShowFeedback("Sélectionnez d'abord le contrat à renouveler.", true);
            return;
        }
        if (_id is null)
        {
            ShowFeedback("Enregistrez d'abord le dossier.", true);
            return;
        }

        var mois = (int)_dureeRenouvellement.Value;
        var confirm = MessageBox.Show(
            this,
            $"Renouveler ce contrat pour {mois} mois ?\nL'ancien contrat ne sera plus courant ; un nouveau contrat sera créé.",
            "Renouvellement de contrat",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _btnRenouveler.Enabled = false;
        UseWaitCursor = true;
        try
        {
            await _api.RenouvelerContratAsync(_contratEditId.Value, new { duree_mois = mois, copier_fonction = true });
            ClearDirty();
            ShowFeedback($"Contrat renouvelé pour {mois} mois.", false);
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
            _btnRenouveler.Enabled = _canWrite;
        }
    }

    private async Task LoadNotesAsync()
    {
        if (_id is null)
        {
            _notes.DataSource = null;
            return;
        }
        var list = await _api.ListNotesAsync(_id.Value);
        _notes.DataSource = list.Select(n => new
        {
            n.Id,
            Date = n.CreatedAt,
            Auteur = $"{n.AuteurPrenom} {n.AuteurNom}".Trim(),
            Contenu = n.Contenu.Length > 120 ? n.Contenu[..120] + "…" : n.Contenu
        }).ToList();
        if (_notes.Columns["Id"] != null)
        {
            _notes.Columns["Id"]!.Visible = false;
        }
    }

    private void LoadNoteSelection()
    {
        if (_notes.CurrentRow?.Cells["Id"]?.Value is not (int or long))
        {
            return;
        }
        _noteEditId = Convert.ToInt32(_notes.CurrentRow.Cells["Id"].Value);
        // Recharger le contenu complet depuis la liste API serait mieux ; on utilise la cellule tronquée en fallback.
        _ = LoadFullNoteAsync(_noteEditId.Value);
    }

    private async Task LoadFullNoteAsync(int noteId)
    {
        if (_id is null) return;
        try
        {
            var list = await _api.ListNotesAsync(_id.Value);
            var note = list.FirstOrDefault(n => n.Id == noteId);
            if (note != null)
            {
                _noteText.Text = note.Contenu;
                _btnSaveNote.Text = "Mettre à jour";
            }
        }
        catch
        {
            // ignore
        }
    }

    private async Task SaveNoteAsync()
    {
        if (_id is null)
        {
            ShowFeedback("Enregistrez d'abord l'identité du collaborateur.", true);
            _tabs.SelectedTab = _tabIdentite;
            return;
        }
        var contenu = _noteText.Text.Trim();
        if (contenu == "")
        {
            ShowFeedback("Saisissez le contenu de la note.", true);
            return;
        }

        try
        {
            await _api.SaveNoteAsync(_id.Value, _noteEditId, contenu);
            _noteEditId = null;
            _noteText.Text = "";
            _btnSaveNote.Text = "Ajouter la note";
            ShowFeedback("Note enregistrée.", false);
            await LoadNotesAsync();
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
    }

    private async Task DeleteNoteAsync()
    {
        if (_noteEditId is null)
        {
            ShowFeedback("Sélectionnez une note à supprimer.", true);
            return;
        }
        if (MessageBox.Show(this, "Supprimer cette note ?", "Confirmation",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }
        try
        {
            await _api.DeleteNoteAsync(_noteEditId.Value);
            _noteEditId = null;
            _noteText.Text = "";
            _btnSaveNote.Text = "Ajouter la note";
            ShowFeedback("Note supprimée.", false);
            await LoadNotesAsync();
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
    }

    private async Task LoadDocumentsAsync()
    {
        if (_id is null)
        {
            _documents.DataSource = null;
            return;
        }
        var list = await _api.ListDocumentsAsync(_id.Value);
        _documents.DataSource = list.Select(d => new
        {
            d.Id,
            Type = TypeDocLabel(d.TypeDoc),
            Fichier = d.NomOriginal,
            Taille = FormatSize(d.Taille),
            Date = d.CreatedAt,
            Auteur = $"{d.AuteurPrenom} {d.AuteurNom}".Trim()
        }).ToList();
        if (_documents.Columns["Id"] != null)
        {
            _documents.Columns["Id"]!.Visible = false;
        }
    }

    private async Task UploadDocumentAsync()
    {
        if (_id is null)
        {
            ShowFeedback("Enregistrez d'abord l'identité du collaborateur.", true);
            _tabs.SelectedTab = _tabIdentite;
            return;
        }

        using var dlg = new OpenFileDialog
        {
            Title = "Sélectionner un document",
            Filter = "Documents|*.pdf;*.png;*.jpg;*.jpeg;*.gif;*.webp;*.doc;*.docx;*.odt|Tous les fichiers|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var type = _docType.SelectedItem is DocTypeItem t ? t.Code : "autre";
        UseWaitCursor = true;
        try
        {
            await _api.UploadDocumentAsync(_id.Value, dlg.FileName, type);
            ShowFeedback("Document ajouté.", false);
            await LoadDocumentsAsync();
            await RefreshCompletudeAsync();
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

    private async Task DownloadDocumentAsync()
    {
        if (_documents.CurrentRow?.Cells["Id"]?.Value is not (int or long))
        {
            ShowFeedback("Sélectionnez un document.", true);
            return;
        }
        var id = Convert.ToInt32(_documents.CurrentRow.Cells["Id"].Value);
        try
        {
            var (bytes, filename) = await _api.DownloadDocumentAsync(id);
            using var dlg = new SaveFileDialog
            {
                FileName = filename,
                Title = "Enregistrer le document"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            await File.WriteAllBytesAsync(dlg.FileName, bytes);
            ShowFeedback("Document téléchargé.", false);
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
    }

    private async Task DeleteDocumentAsync()
    {
        if (_documents.CurrentRow?.Cells["Id"]?.Value is not (int or long))
        {
            ShowFeedback("Sélectionnez un document.", true);
            return;
        }
        var id = Convert.ToInt32(_documents.CurrentRow.Cells["Id"].Value);
        if (MessageBox.Show(this, "Supprimer ce document ?", "Confirmation",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }
        try
        {
            await _api.DeleteDocumentAsync(id);
            ShowFeedback("Document supprimé.", false);
            await LoadDocumentsAsync();
        }
        catch (Exception ex)
        {
            ShowFeedback(ex.Message, true);
        }
    }

    private static string TypeDocLabel(string code) => code switch
    {
        "contrat" => "Contrat",
        "piece_identite" => "Pièce d'identité",
        "arrete" => "Arrêté",
        "courrier" => "Courrier",
        _ => "Autre"
    };

    private static string FormatSize(int bytes)
    {
        if (bytes < 1024) return $"{bytes} o";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.#} Ko";
        return $"{bytes / (1024.0 * 1024.0):0.#} Mo";
    }

    private sealed record DocTypeItem(string Code, string Label)
    {
        public override string ToString() => Label;
    }
}
