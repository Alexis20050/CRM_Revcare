using System;
using System.Windows.Forms;

namespace CRM_Revcare_;
public partial class TenantStaffForm : TenantEntryForm
{
    public TenantStaffForm()
    {
        InitializeComponent();
        createLoginAccountInput.CheckedChanged += (_, _) => UpdateLoginFieldsVisibility();
    }

    internal void ConfigureStaffMode(bool isCreate)
    {
        usernameLabel.Visible = isCreate;
        usernameInput.Visible = isCreate;
        initialPasswordLabel.Visible = isCreate;
        initialPasswordInput.Visible = isCreate;
        createLoginAccountLabel.Visible = isCreate;
        createLoginAccountInput.Visible = isCreate;
        isActiveLabel.Visible = !isCreate;
        isActiveInput.Visible = !isCreate;
        clearPinLabel.Visible = !isCreate;
        clearPinInput.Visible = !isCreate;
        clearPinInput.Checked = false;
        if (isCreate)
            UpdateLoginFieldsVisibility();
    }

    internal bool WantsLoginAccount => createLoginAccountInput.Checked;

    private void UpdateLoginFieldsVisibility()
    {
        bool showLogin = createLoginAccountInput.Checked;
        usernameInput.Enabled = showLogin;
        initialPasswordInput.Enabled = showLogin;
        if (!showLogin)
        {
            usernameInput.Text = "(Directory Only)";
            initialPasswordInput.Clear();
        }
        else if (usernameInput.Text == "(Directory Only)")
        {
            usernameInput.Clear();
        }
    }
}

