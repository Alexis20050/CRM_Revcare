using System.Drawing;
using System.Windows.Forms;

namespace CRM_Revcare_
{
    partial class AdminLoginForm
    {
#pragma warning disable CS0649
        private System.ComponentModel.IContainer components;
#pragma warning restore CS0649

        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            headerPanel = new Panel();
            brandBadgeLabel = new Label();
            systemName = new Label();
            welcomeLabel = new Label();
            loginTitle = new Label();
            contentPanel = new Panel();
            usernameLabel = new Label();
            usernameBorder = new Panel();
            usernameInner = new Panel();
            username = new TextBox();
            passwordLabel = new Label();
            passwordBorder = new Panel();
            passwordInner = new Panel();
            password = new TextBox();
            showPassword = new CheckBox();
            status = new Label();
            login = new Button();
            footerPanel = new Panel();
            footerBorder = new Panel();
            apiStatusLabel = new Label();
            footerNoteLabel = new Label();
            toolTip = new ToolTip(components);

            headerPanel.SuspendLayout();
            contentPanel.SuspendLayout();
            usernameBorder.SuspendLayout();
            usernameInner.SuspendLayout();
            passwordBorder.SuspendLayout();
            passwordInner.SuspendLayout();
            footerPanel.SuspendLayout();
            SuspendLayout();

            // headerPanel (#142235)
            headerPanel.BackColor = Color.FromArgb(20, 34, 53);
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 114;
            headerPanel.Padding = new Padding(32, 22, 32, 18);

            brandBadgeLabel.BackColor = Color.FromArgb(37, 99, 235);
            brandBadgeLabel.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            brandBadgeLabel.ForeColor = Color.White;
            brandBadgeLabel.Location = new Point(32, 24);
            brandBadgeLabel.Name = "brandBadgeLabel";
            brandBadgeLabel.Size = new Size(40, 40);
            brandBadgeLabel.Text = "R";
            brandBadgeLabel.TextAlign = ContentAlignment.MiddleCenter;

            systemName.AutoSize = true;
            systemName.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            systemName.ForeColor = Color.White;
            systemName.Location = new Point(84, 21);
            systemName.Name = "systemName";
            systemName.Text = "RevCare Auto Hub CRM";
            systemName.UseMnemonic = false;

            welcomeLabel.AutoSize = true;
            welcomeLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            welcomeLabel.ForeColor = Color.FromArgb(203, 213, 225);
            welcomeLabel.Location = new Point(85, 50);
            welcomeLabel.Name = "welcomeLabel";
            welcomeLabel.Text = "Welcome back";

            loginTitle.AutoSize = true;
            loginTitle.Font = new Font("Segoe UI", 9F);
            loginTitle.ForeColor = Color.FromArgb(148, 163, 184);
            loginTitle.Location = new Point(85, 72);
            loginTitle.Name = "loginTitle";
            loginTitle.Text = "Sign in to your workspace";

            headerPanel.Controls.Add(brandBadgeLabel);
            headerPanel.Controls.Add(systemName);
            headerPanel.Controls.Add(welcomeLabel);
            headerPanel.Controls.Add(loginTitle);

            // contentPanel (#FFFFFF)
            contentPanel.BackColor = Color.White;
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.Padding = new Padding(32, 24, 32, 16);

            usernameLabel.AutoSize = true;
            usernameLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            usernameLabel.ForeColor = Color.FromArgb(30, 41, 59);
            usernameLabel.Location = new Point(32, 24);
            usernameLabel.Name = "usernameLabel";
            usernameLabel.Text = "Username";

            usernameBorder.BackColor = Color.FromArgb(220, 227, 235);
            usernameBorder.Location = new Point(32, 50);
            usernameBorder.Name = "usernameBorder";
            usernameBorder.Padding = new Padding(1);
            usernameBorder.Size = new Size(396, 38);
            usernameBorder.TabIndex = 0;

            usernameInner.BackColor = Color.White;
            usernameInner.Dock = DockStyle.Fill;
            usernameInner.Padding = new Padding(10, 7, 10, 5);
            usernameInner.TabIndex = 0;

            username.BorderStyle = BorderStyle.None;
            username.Dock = DockStyle.Fill;
            username.Font = new Font("Segoe UI", 10.5F);
            username.ForeColor = Color.FromArgb(30, 41, 59);
            username.Name = "username";
            username.PlaceholderText = "Enter your username";
            username.TabIndex = 0;

            usernameInner.Controls.Add(username);
            usernameBorder.Controls.Add(usernameInner);

            passwordLabel.AutoSize = true;
            passwordLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            passwordLabel.ForeColor = Color.FromArgb(30, 41, 59);
            passwordLabel.Location = new Point(32, 104);
            passwordLabel.Name = "passwordLabel";
            passwordLabel.Text = "Password";

            passwordBorder.BackColor = Color.FromArgb(220, 227, 235);
            passwordBorder.Location = new Point(32, 130);
            passwordBorder.Name = "passwordBorder";
            passwordBorder.Padding = new Padding(1);
            passwordBorder.Size = new Size(396, 38);
            passwordBorder.TabIndex = 1;

            passwordInner.BackColor = Color.White;
            passwordInner.Dock = DockStyle.Fill;
            passwordInner.Padding = new Padding(10, 7, 10, 5);
            passwordInner.TabIndex = 0;

            password.BorderStyle = BorderStyle.None;
            password.Dock = DockStyle.Fill;
            password.Font = new Font("Segoe UI", 10.5F);
            password.ForeColor = Color.FromArgb(30, 41, 59);
            password.Name = "password";
            password.PlaceholderText = "Enter your password";
            password.TabIndex = 0;
            password.UseSystemPasswordChar = true;

            passwordInner.Controls.Add(password);
            passwordBorder.Controls.Add(passwordInner);

            showPassword.AutoSize = true;
            showPassword.Cursor = Cursors.Hand;
            showPassword.Font = new Font("Segoe UI", 9F);
            showPassword.ForeColor = Color.FromArgb(100, 116, 139);
            showPassword.Location = new Point(32, 180);
            showPassword.Name = "showPassword";
            showPassword.TabIndex = 3;
            showPassword.TabStop = false;
            showPassword.Text = "Show password";
            showPassword.UseVisualStyleBackColor = true;
            toolTip.SetToolTip(showPassword, "Show or hide password characters");

            status.Font = new Font("Segoe UI", 9F);
            status.ForeColor = Color.FromArgb(185, 28, 28);
            status.Location = new Point(32, 210);
            status.Name = "status";
            status.Size = new Size(396, 42);
            status.TextAlign = ContentAlignment.MiddleLeft;

            login.BackColor = Color.FromArgb(37, 99, 235);
            login.Cursor = Cursors.Hand;
            login.FlatAppearance.BorderSize = 0;
            login.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
            login.FlatStyle = FlatStyle.Flat;
            login.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            login.ForeColor = Color.White;
            login.Location = new Point(32, 262);
            login.Name = "login";
            login.Size = new Size(396, 44);
            login.TabIndex = 2;
            login.Text = "Sign In";
            login.UseVisualStyleBackColor = false;

            contentPanel.Controls.Add(usernameLabel);
            contentPanel.Controls.Add(usernameBorder);
            contentPanel.Controls.Add(passwordLabel);
            contentPanel.Controls.Add(passwordBorder);
            contentPanel.Controls.Add(showPassword);
            contentPanel.Controls.Add(status);
            contentPanel.Controls.Add(login);

            // footerPanel (#F5F7FA)
            footerPanel.BackColor = Color.FromArgb(245, 247, 250);
            footerPanel.Dock = DockStyle.Bottom;
            footerPanel.Height = 46;
            footerPanel.Padding = new Padding(24, 0, 24, 0);

            footerBorder.BackColor = Color.FromArgb(220, 227, 235);
            footerBorder.Dock = DockStyle.Top;
            footerBorder.Height = 1;

            apiStatusLabel.AutoSize = true;
            apiStatusLabel.Dock = DockStyle.Left;
            apiStatusLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            apiStatusLabel.ForeColor = Color.FromArgb(100, 116, 139);
            apiStatusLabel.Name = "apiStatusLabel";
            apiStatusLabel.Padding = new Padding(0, 14, 0, 0);
            apiStatusLabel.Text = "●  Checking connection...";

            footerNoteLabel.AutoSize = true;
            footerNoteLabel.Dock = DockStyle.Right;
            footerNoteLabel.Font = new Font("Segoe UI", 8.5F);
            footerNoteLabel.ForeColor = Color.FromArgb(100, 116, 139);
            footerNoteLabel.Name = "footerNoteLabel";
            footerNoteLabel.Padding = new Padding(0, 14, 0, 0);
            footerNoteLabel.Text = "Authorized personnel only";

            footerPanel.Controls.Add(apiStatusLabel);
            footerPanel.Controls.Add(footerNoteLabel);
            footerPanel.Controls.Add(footerBorder);

            // AdminLoginForm
            AcceptButton = login;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(460, 496);
            Controls.Add(contentPanel);
            Controls.Add(footerPanel);
            Controls.Add(headerPanel);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "AdminLoginForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "RevCare Auto Hub CRM — Sign In";
            Load += AdminLoginForm_Load;

            headerPanel.ResumeLayout(false);
            headerPanel.PerformLayout();
            contentPanel.ResumeLayout(false);
            contentPanel.PerformLayout();
            usernameBorder.ResumeLayout(false);
            usernameInner.ResumeLayout(false);
            usernameInner.PerformLayout();
            passwordBorder.ResumeLayout(false);
            passwordInner.ResumeLayout(false);
            passwordInner.PerformLayout();
            footerPanel.ResumeLayout(false);
            footerPanel.PerformLayout();
            ResumeLayout(false);
        }

        private Panel headerPanel;
        private Label brandBadgeLabel;
        private Label systemName;
        private Label welcomeLabel;
        private Label loginTitle;
        private Panel contentPanel;
        private Label usernameLabel;
        private Panel usernameBorder;
        private Panel usernameInner;
        private TextBox username;
        private Label passwordLabel;
        private Panel passwordBorder;
        private Panel passwordInner;
        private TextBox password;
        private CheckBox showPassword;
        private Label status;
        private Button login;
        private Panel footerPanel;
        private Panel footerBorder;
        private Label apiStatusLabel;
        private Label footerNoteLabel;
        private ToolTip toolTip;
    }
}
