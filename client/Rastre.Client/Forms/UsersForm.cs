using Rastre.Client.Api;
using Rastre.Client.Ui;

namespace Rastre.Client.Forms;

internal sealed class UsersForm : Form
{
    private readonly ApiClient _api;
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly TextBox _login = new() { Width = 160 };
    private readonly TextBox _password = new() { Width = 160, UseSystemPasswordChar = true };
    private readonly TextBox _nom = new() { Width = 140 };
    private readonly TextBox _prenom = new() { Width = 140 };
    private readonly ComboBox _role = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly CheckBox _showPwd = new() { Text = "Afficher", AutoSize = true };
    private readonly Label _strength = new() { AutoSize = true, ForeColor = UiTheme.Muted, Font = UiTheme.FontUi(8.5f) };
    private readonly Button _btnCreate = new() { Text = "Créer le compte", Width = 150, Height = 34 };
    private readonly Button _btnClose = new() { Text = "Fermer", Width = 100, Height = 34 };
    private readonly ToastBanner _toast = new();
    private readonly Label _hint = new()
    {
        Dock = DockStyle.Top,
        Height = 30,
        Text = "Créez un compte admin, RH ou consultation. Le login doit être unique.",
        ForeColor = UiTheme.Muted,
        Font = UiTheme.FontUi(9f),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(16, 0, 0, 0),
        BackColor = UiTheme.Surface
    };

    public UsersForm(ApiClient api)
    {
        _api = api;
        Text = "RASTRE — Comptes utilisateurs";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(820, 560);
        Size = new Size(920, 600);
        UiTheme.StyleForm(this);

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = UiTheme.Navy };
        header.Controls.Add(new Label
        {
            Text = "Comptes utilisateurs",
            ForeColor = Color.White,
            Font = UiTheme.FontTitle(15f),
            AutoSize = true,
            Location = new Point(20, 18)
        });

        var form = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 150,
            Padding = new Padding(12),
            BackColor = UiTheme.SurfaceAlt,
            WrapContents = true
        };

        UiTheme.StyleTextBox(_login);
        UiTheme.StyleTextBox(_password);
        UiTheme.StyleTextBox(_nom);
        UiTheme.StyleTextBox(_prenom);
        UiHelpers.StyleCombo(_role);
        UiTheme.StylePrimaryButton(_btnCreate);
        UiTheme.StyleSecondaryButton(_btnClose);
        UiTheme.StyleGrid(_grid);

        _role.Items.AddRange(new object[]
        {
            new RoleItem("rh_carriere", "Gestionnaire RH"),
            new RoleItem("admin", "Administrateur"),
            new RoleItem("lecture", "Consultation"),
            new RoleItem("paye", "Paye (stub)"),
        });
        _role.SelectedIndex = 0;

        _showPwd.ForeColor = UiTheme.Muted;
        _showPwd.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_showPwd.Checked;
        _password.TextChanged += (_, _) =>
        {
            var label = UiHelpers.PasswordStrengthLabel(_password.Text);
            _strength.Text = string.IsNullOrEmpty(label) ? "" : $"Force : {label}";
            _strength.ForeColor = UiHelpers.PasswordStrengthColor(label);
        };

        form.Controls.Add(Labeled("Login *", _login));
        form.Controls.Add(Labeled("Mot de passe *", _password));
        form.Controls.Add(Labeled("Nom *", _nom));
        form.Controls.Add(Labeled("Prénom *", _prenom));
        form.Controls.Add(Labeled("Rôle *", _role));
        var extras = new FlowLayoutPanel { Width = 280, Height = 54, FlowDirection = FlowDirection.TopDown };
        extras.Controls.Add(_showPwd);
        extras.Controls.Add(_strength);
        form.Controls.Add(extras);
        form.Controls.Add(_btnCreate);
        form.Controls.Add(_btnClose);

        Controls.Add(_grid);
        Controls.Add(form);
        Controls.Add(_hint);
        Controls.Add(_toast);
        Controls.Add(header);

        _btnCreate.Click += async (_, _) => await CreateAsync();
        _btnClose.Click += (_, _) => Close();
        AcceptButton = _btnCreate;
        Shown += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var users = await _api.ListUtilisateursAsync();
            _grid.DataSource = users.Select(u => new
            {
                u.Id,
                u.Login,
                u.Nom,
                u.Prenom,
                Role = RoleLabel(u.Role),
                Actif = u.Actif == 1 ? "Oui" : "Non"
            }).ToList();
            if (_grid.Columns["Id"] != null)
            {
                _grid.Columns["Id"]!.Visible = false;
            }
            _hint.Text = $"{users.Count} compte(s) — créez un admin, RH ou consultation. Login unique requis.";
        }
        catch (Exception ex)
        {
            _toast.ShowToast(ex.Message, true);
        }
    }

    private async Task CreateAsync()
    {
        if (_role.SelectedItem is not RoleItem role)
        {
            _toast.ShowToast("Choisissez un rôle.", true);
            return;
        }
        if (string.IsNullOrWhiteSpace(_login.Text) || string.IsNullOrWhiteSpace(_password.Text)
            || string.IsNullOrWhiteSpace(_nom.Text) || string.IsNullOrWhiteSpace(_prenom.Text))
        {
            _toast.ShowToast("Tous les champs marqués * sont obligatoires.", true);
            return;
        }
        if (_password.Text.Length < 8)
        {
            _toast.ShowToast("Mot de passe trop court (minimum 8 caractères).", true);
            return;
        }

        _btnCreate.Enabled = false;
        _btnCreate.Text = "Création…";
        try
        {
            await _api.CreateUtilisateurAsync(new
            {
                login = _login.Text.Trim(),
                password = _password.Text,
                nom = _nom.Text.Trim(),
                prenom = _prenom.Text.Trim(),
                role = role.Code
            });
            _toast.ShowToast($"Compte « {_login.Text.Trim()} » créé.", false);
            _login.Text = "";
            _password.Text = "";
            _nom.Text = "";
            _prenom.Text = "";
            _role.SelectedIndex = 0;
            _strength.Text = "";
            await LoadAsync();
            _login.Focus();
        }
        catch (Exception ex)
        {
            _toast.ShowToast(ex.Message, true);
        }
        finally
        {
            _btnCreate.Enabled = true;
            _btnCreate.Text = "Créer le compte";
        }
    }

    private static Control Labeled(string text, Control control)
    {
        var p = new Panel { Width = control.Width + 12, Height = 54 };
        var lbl = UiTheme.CreateFieldLabel(text);
        lbl.Location = new Point(0, 0);
        control.Location = new Point(0, 20);
        p.Controls.Add(lbl);
        p.Controls.Add(control);
        return p;
    }

    private static string RoleLabel(string role) => role switch
    {
        "admin" => "Administrateur",
        "rh_carriere" => "Gestionnaire RH",
        "lecture" => "Consultation",
        "paye" => "Paye",
        _ => role
    };

    private sealed record RoleItem(string Code, string Label)
    {
        public override string ToString() => Label;
    }
}
