using System;
using System.Drawing;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_
{
    public sealed partial class AdminLoginForm : Form
    {
        private readonly AdminAuthentication authentication;
        private readonly Func<string, string, Task<bool>> apiLogin;
        private readonly Func<Task<bool>> healthCheck;
        private bool busy;

        internal AdminLoginForm(Func<string, string, Task<bool>> loginAction, Func<Task<bool>> healthCheckAction = null) : this(new AdminAuthentication())
        {
            apiLogin = loginAction;
            healthCheck = healthCheckAction;
        }

        public AdminLoginForm() : this(new AdminAuthentication()) { }

        public AdminLoginForm(AdminAuthentication authentication)
        {
            this.authentication = authentication;
            InitializeComponent();
            DoubleBuffered = true;
            showPassword.CheckedChanged += (_, _) => password.UseSystemPasswordChar = !showPassword.Checked;
            username.Enter += (_, _) => usernameBorder.BackColor = Color.FromArgb(37, 99, 235);
            username.Leave += (_, _) => usernameBorder.BackColor = Color.FromArgb(220, 227, 235);
            password.Enter += (_, _) => passwordBorder.BackColor = Color.FromArgb(37, 99, 235);
            password.Leave += (_, _) => passwordBorder.BackColor = Color.FromArgb(220, 227, 235);
            login.Click += async (_, _) => await LogInAsync();
            Shown += async (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(username.Text)) username.Focus();
                else password.Focus();
                await RefreshConnectivityAsync();
            };
            FormClosing += (_, e) => { if (busy) e.Cancel = true; };
        }

        private async Task RefreshConnectivityAsync()
        {
            if (healthCheck == null)
            {
                apiStatusLabel.ForeColor = RevCareTheme.TextSecondary;
                apiStatusLabel.Text = "●  Local session";
                return;
            }

            apiStatusLabel.ForeColor = RevCareTheme.TextSecondary;
            apiStatusLabel.Text = "●  Checking connection...";
            bool connected = await healthCheck();
            if (IsDisposed) return;

            apiStatusLabel.ForeColor = connected ? RevCareTheme.Success : Color.FromArgb(185, 28, 28);
            apiStatusLabel.Text = connected ? "●  API connected" : "●  API unavailable";
        }

        private async Task LogInAsync()
        {
            if (busy) return;
            if (string.IsNullOrWhiteSpace(username.Text))
            {
                status.ForeColor = Color.FromArgb(185, 28, 28);
                status.Text = "Username is required.";
                username.Focus();
                return;
            }
            if (password.Text.Length == 0)
            {
                status.ForeColor = Color.FromArgb(185, 28, 28);
                status.Text = "Password is required.";
                password.Focus();
                return;
            }

            busy = true;
            login.Enabled = false;
            login.BackColor = Color.FromArgb(148, 163, 184);
            login.Text = "Signing in...";
            username.Enabled = false;
            password.Enabled = false;
            showPassword.Enabled = false;
            status.ForeColor = RevCareTheme.TextSecondary;
            status.Text = "Verifying credentials...";

            string enteredName = username.Text;
            string enteredPassword = password.Text;
            bool authenticated = false;

            try
            {
                authenticated = apiLogin != null
                    ? await apiLogin(enteredName, enteredPassword)
                    : await Task.Run(() =>
                    {
                        authentication.EnsureAdminAccount();
                        return authentication.Validate(enteredName, enteredPassword);
                    });

                if (authenticated)
                {
                    status.ForeColor = RevCareTheme.Success;
                    status.Text = "Signed in.";
                }
                else
                {
                    status.ForeColor = Color.FromArgb(185, 28, 28);
                    status.Text = "Invalid username or password.";
                }
            }
            catch (HttpRequestException)
            {
                status.ForeColor = Color.FromArgb(185, 28, 28);
                status.Text = "Authentication server unavailable. Check your connection and try again.";
            }
            catch (TaskCanceledException)
            {
                status.ForeColor = Color.FromArgb(185, 28, 28);
                status.Text = "Authentication server unavailable. Request timed out.";
            }
            catch (Exception ex)
            {
                status.ForeColor = Color.FromArgb(185, 28, 28);
                bool sqlFailure = false;
                for (Exception cause = ex; cause != null; cause = cause.InnerException)
                    if (cause is Microsoft.Data.SqlClient.SqlException) sqlFailure = true;
                status.Text = apiLogin != null
                    ? ex.Message
                    : (sqlFailure
                        ? "Cannot connect to the database. Check database availability and try again."
                        : "Login could not finish. Check your configuration and try again.");
            }
            finally
            {
                busy = false;
                login.Enabled = true;
                login.BackColor = RevCareTheme.Primary;
                login.Text = "Sign In";
                username.Enabled = true;
                password.Enabled = true;
                showPassword.Enabled = true;
                password.Clear();
            }

            if (authenticated)
            {
                DialogResult = DialogResult.OK;
            }
            else
            {
                password.Focus();
            }
        }

        private void AdminLoginForm_Load(object sender, EventArgs e)
        {
        }
    }
}
