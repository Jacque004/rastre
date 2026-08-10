using Rastre.Client.Api;
using Rastre.Client.Ui;

namespace Rastre.Client.Forms;

internal sealed class LoginForm : Form
{
    private readonly ApiClient _api;
    private readonly TextBox _login = new()
    {
        Width = 320,
        Height = 36,
        PlaceholderText = "Votre identifiant"
    };
    private readonly TextBox _password = new()
    {
        Width = 320,
        Height = 36,
        UseSystemPasswordChar = true,
        PlaceholderText = "Votre mot de passe"
    };
    private readonly CheckBox _showPwd = new() { Text = "Afficher le mot de passe", AutoSize = true };
    private readonly Button _btn = new() { Text = "Se connecter", Width = 320, Height = 44 };
    private readonly Button _btnRetryApi = new()
    {
        Text = "Réessayer",
        Width = 90,
        Height = 28,
        Visible = false
    };
    private readonly Label _caps = new()
    {
        Text = "Verr. Maj. activée — attention à la casse",
        ForeColor = Color.FromArgb(180, 120, 20),
        Font = UiTheme.FontUi(8.5f, FontStyle.Bold),
        AutoSize = true,
        Visible = false
    };
    private readonly Panel _errorBox = new()
    {
        Width = 320,
        Height = 0,
        Visible = false,
        BackColor = UiTheme.DangerSoft,
        Padding = new Padding(12, 8, 12, 8)
    };
    private readonly Label _error = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        ForeColor = UiTheme.Danger,
        Font = UiTheme.FontUi(9f)
    };
    private readonly Panel _statusDot = new()
    {
        Size = new Size(8, 8),
        BackColor = UiTheme.Muted
    };
    private readonly Label _status = new()
    {
        Text = "Vérification de la connexion…",
        AutoSize = true,
        ForeColor = UiTheme.Muted,
        Font = UiTheme.FontUi(9f)
    };
    private readonly System.Windows.Forms.Timer _capsTimer = new() { Interval = 400 };
    private bool _apiReady;

    public LoginForm(ApiClient api)
    {
        _api = api;
        Text = "RASTRE — Connexion";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(480, 620);
        BackColor = BrandAssets.BrandDark;
        DoubleBuffered = true;

        // —— Zone marque ——
        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 150,
            BackColor = BrandAssets.BrandDark
        };
        var logo = BrandAssets.CreateFullLogo(92);
        void PlaceLogo()
        {
            logo.Left = Math.Max(24, (brandPanel.ClientSize.Width - logo.Width) / 2);
            logo.Top = 28;
        }
        brandPanel.Resize += (_, _) => PlaceLogo();
        PlaceLogo();

        var secure = new Label
        {
            Text = "Espace sécurisé · données RH confidentielles",
            Font = UiTheme.FontUi(8.5f),
            ForeColor = BrandAssets.BrandMuted,
            AutoSize = true,
            BackColor = Color.Transparent
        };
        void PlaceSecure()
        {
            secure.Left = Math.Max(24, (brandPanel.ClientSize.Width - secure.PreferredWidth) / 2);
            secure.Top = 124;
        }
        brandPanel.Resize += (_, _) => PlaceSecure();
        PlaceSecure();
        brandPanel.Controls.Add(logo);
        brandPanel.Controls.Add(secure);

        // —— Carte formulaire ——
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Surface,
            Padding = new Padding(0)
        };
        var card = new Panel
        {
            Width = 380,
            Height = 430,
            BackColor = UiTheme.Card
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var heading = new Label
        {
            Text = "Connexion",
            Font = UiTheme.FontTitle(18f),
            ForeColor = UiTheme.Text,
            AutoSize = true,
            Location = new Point(30, 22)
        };
        var hint = new Label
        {
            Text = "Accédez aux dossiers collaborateurs.",
            ForeColor = UiTheme.Muted,
            AutoSize = true,
            MaximumSize = new Size(320, 0),
            Location = new Point(30, 52)
        };

        UiTheme.StyleTextBox(_login);
        UiTheme.StyleTextBox(_password);
        StyleLoginButton(_btn);
        _showPwd.ForeColor = UiTheme.Muted;
        _showPwd.Font = UiTheme.FontUi(9f);
        _showPwd.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_showPwd.Checked;
        _errorBox.Controls.Add(_error);

        StyleGhostButton(_btnRetryApi);
        _btnRetryApi.Click += async (_, _) => await CheckApiAsync();

        var lblLogin = UiTheme.CreateFieldLabel("IDENTIFIANT");
        var lblPwd = UiTheme.CreateFieldLabel("MOT DE PASSE");
        lblLogin.Location = new Point(30, 90);
        _login.Location = new Point(30, 110);
        lblPwd.Location = new Point(30, 160);
        _password.Location = new Point(30, 180);
        _caps.Location = new Point(30, 222);
        _showPwd.Location = new Point(30, 244);
        _btn.Location = new Point(30, 282);
        _errorBox.Location = new Point(30, 338);

        var statusRow = new Panel
        {
            Location = new Point(30, 396),
            Size = new Size(320, 24),
            BackColor = Color.Transparent
        };
        _statusDot.Location = new Point(0, 8);
        _status.Location = new Point(14, 4);
        _btnRetryApi.Location = new Point(230, 0);
        statusRow.Controls.Add(_statusDot);
        statusRow.Controls.Add(_status);
        statusRow.Controls.Add(_btnRetryApi);

        AppSettings.Load();
        if (!string.IsNullOrWhiteSpace(AppSettings.LastLogin))
        {
            _login.Text = AppSettings.LastLogin;
        }

        _login.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _password.Focus();
            }
        };
        _password.Enter += (_, _) => UpdateCaps();
        _password.Leave += (_, _) => _caps.Visible = false;
        _password.TextChanged += (_, _) =>
        {
            UpdateCaps();
            ClearError();
        };
        _login.TextChanged += (_, _) => ClearError();
        _capsTimer.Tick += (_, _) => UpdateCaps();

        _btn.Click += async (_, _) => await DoLoginAsync();
        AcceptButton = _btn;
        _btn.Enabled = false;

        card.Controls.Add(heading);
        card.Controls.Add(hint);
        card.Controls.Add(lblLogin);
        card.Controls.Add(_login);
        card.Controls.Add(lblPwd);
        card.Controls.Add(_password);
        card.Controls.Add(_caps);
        card.Controls.Add(_showPwd);
        card.Controls.Add(_btn);
        card.Controls.Add(_errorBox);
        card.Controls.Add(statusRow);

        void PlaceCard()
        {
            card.Left = Math.Max(0, (body.ClientSize.Width - card.Width) / 2);
            card.Top = 18;
        }
        body.Resize += (_, _) => PlaceCard();
        body.Controls.Add(card);
        PlaceCard();

        Controls.Add(body);
        Controls.Add(brandPanel);

        Shown += async (_, _) =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_login.Text))
                {
                    _login.Focus();
                }
                else
                {
                    _password.Focus();
                }

                _capsTimer.Start();
                await CheckApiAsync();
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    ShowError(ex.Message);
                }
            }
        };
        FormClosed += (_, _) =>
        {
            _capsTimer.Stop();
            _capsTimer.Dispose();
        };
    }

    private static void StyleLoginButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = BrandAssets.BrandBlue;
        btn.ForeColor = Color.White;
        btn.Cursor = Cursors.Hand;
        btn.Font = UiTheme.FontUi(10.5f, FontStyle.Bold);
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(36, 80, 130);
        btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(20, 50, 85);
    }

    private static void StyleGhostButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = UiTheme.Border;
        btn.BackColor = UiTheme.Card;
        btn.ForeColor = UiTheme.Text;
        btn.Cursor = Cursors.Hand;
        btn.Font = UiTheme.FontUi(8.5f);
    }

    private void UpdateCaps()
    {
        if (IsDisposed || !_caps.IsHandleCreated) return;
        try
        {
            _caps.Visible = _password.Focused && UiHelpers.IsCapsLockOn();
        }
        catch
        {
            // ignore
        }
    }

    private async Task CheckApiAsync()
    {
        if (IsDisposed) return;
        try
        {
            _apiReady = false;
            SetStatus(UiTheme.Muted, "Vérification de la connexion…", showRetry: false);
            SafeUi(() => _btn.Enabled = false);
            var ok = await _api.HealthCheckAsync();
            if (IsDisposed) return;
            _apiReady = ok;
            if (ok)
            {
                SetStatus(UiTheme.Success, "Prêt — vous pouvez vous connecter.", showRetry: false);
                SafeUi(() => _btn.Enabled = true);
            }
            else
            {
                SetStatus(UiTheme.Danger, "API indisponible (XAMPP).", showRetry: true);
                SafeUi(() =>
                {
                    _btn.Enabled = false;
                    ShowError("Impossible de joindre l'API. Démarrez Apache et MySQL.");
                });
            }
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            _apiReady = false;
            SetStatus(UiTheme.Danger, "Erreur de connexion API.", showRetry: true);
            SafeUi(() =>
            {
                _btn.Enabled = false;
                ShowError(ex.Message);
            });
        }
    }

    private void SetStatus(Color color, string text, bool showRetry)
    {
        SafeUi(() =>
        {
            if (IsDisposed) return;
            _statusDot.BackColor = color;
            _status.ForeColor = color;
            _status.Text = text;
            _btnRetryApi.Visible = showRetry;
        });
    }

    private void SafeUi(Action action)
    {
        if (IsDisposed) return;
        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        catch
        {
            // formulaire fermé pendant l'appel API
        }
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _errorBox.Height = 48;
        _errorBox.Visible = true;
    }

    private void ClearError()
    {
        _error.Text = "";
        _errorBox.Height = 0;
        _errorBox.Visible = false;
    }

    private async Task DoLoginAsync()
    {
        ClearError();
        if (!_apiReady)
        {
            ShowError("L'API n'est pas disponible. Cliquez sur Réessayer.");
            return;
        }
        if (string.IsNullOrWhiteSpace(_login.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            ShowError("Saisissez votre identifiant et votre mot de passe.");
            if (string.IsNullOrWhiteSpace(_login.Text)) _login.Focus();
            else _password.Focus();
            return;
        }

        _btn.Enabled = false;
        _btn.Text = "Connexion…";
        SetStatus(UiTheme.Muted, "Authentification en cours…", showRetry: false);
        UseWaitCursor = true;
        try
        {
            await _api.LoginAsync(_login.Text.Trim(), _password.Text);
            AppSettings.LastLogin = _login.Text.Trim();
            AppSettings.Save();
            DialogResult = DialogResult.OK;
            return;
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            ShowError(ex.Message);
            SetStatus(UiTheme.Danger, "Identifiants incorrects.", showRetry: false);
            _password.SelectAll();
            _password.Focus();
        }
        finally
        {
            if (!IsDisposed)
            {
                UseWaitCursor = false;
                if (DialogResult != DialogResult.OK)
                {
                    _btn.Enabled = _apiReady;
                    _btn.Text = "Se connecter";
                }
            }
        }
    }
}
