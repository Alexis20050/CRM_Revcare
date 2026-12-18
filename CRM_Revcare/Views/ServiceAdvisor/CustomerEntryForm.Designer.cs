namespace CRM_Revcare_;
partial class TenantCustomerForm
{
    private System.Windows.Forms.Label firstNameLabel;
    private System.Windows.Forms.TextBox firstNameInput;
    private System.Windows.Forms.Label lastNameLabel;
    private System.Windows.Forms.TextBox lastNameInput;
    private System.Windows.Forms.Label contactNumberLabel;
    private System.Windows.Forms.TextBox contactNumberInput;
    private System.Windows.Forms.Label emailLabel;
    private System.Windows.Forms.TextBox emailInput;
    private System.Windows.Forms.Label isActiveLabel;
    private System.Windows.Forms.CheckBox isActiveInput;
    private System.Windows.Forms.Label vehicleSectionLabel;
    private System.Windows.Forms.Label plateLabel;
    private System.Windows.Forms.TextBox plateInput;
    private System.Windows.Forms.Label makeLabel;
    private System.Windows.Forms.TextBox makeInput;
    private System.Windows.Forms.Label modelLabel;
    private System.Windows.Forms.TextBox modelInput;
    private System.Windows.Forms.Label yearLabel;
    private System.Windows.Forms.TextBox yearInput;
    private System.Windows.Forms.Label colorLabel;
    private System.Windows.Forms.TextBox colorInput;
    private void InitializeComponent()
    {
        fieldsLayout.SuspendLayout();
        SuspendLayout();
        firstNameLabel = new System.Windows.Forms.Label();
        firstNameInput = new System.Windows.Forms.TextBox();
        firstNameLabel.Name = "firstNameLabel"; firstNameLabel.Text = "First name *";
        firstNameLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); firstNameLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        firstNameLabel.AutoSize = true; firstNameLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        firstNameInput.Name = "firstName"; firstNameInput.Dock = System.Windows.Forms.DockStyle.Fill;
        firstNameInput.PlaceholderText = "e.g., Juan";
        firstNameInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(firstNameLabel, 0, 0); fieldsLayout.Controls.Add(firstNameInput, 1, 0);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        lastNameLabel = new System.Windows.Forms.Label();
        lastNameInput = new System.Windows.Forms.TextBox();
        lastNameLabel.Name = "lastNameLabel"; lastNameLabel.Text = "Last name *";
        lastNameLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); lastNameLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        lastNameLabel.AutoSize = true; lastNameLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        lastNameInput.Name = "lastName"; lastNameInput.Dock = System.Windows.Forms.DockStyle.Fill;
        lastNameInput.PlaceholderText = "e.g., Dela Cruz";
        lastNameInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(lastNameLabel, 0, 1); fieldsLayout.Controls.Add(lastNameInput, 1, 1);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        contactNumberLabel = new System.Windows.Forms.Label();
        contactNumberInput = new System.Windows.Forms.TextBox();
        contactNumberLabel.Name = "contactNumberLabel"; contactNumberLabel.Text = "Contact number *";
        contactNumberLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); contactNumberLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        contactNumberLabel.AutoSize = true; contactNumberLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        contactNumberInput.Name = "contactNumber"; contactNumberInput.Dock = System.Windows.Forms.DockStyle.Fill;
        contactNumberInput.MaxLength = 11;
        contactNumberInput.PlaceholderText = "e.g., 09171234567";
        contactNumberInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(contactNumberLabel, 0, 2); fieldsLayout.Controls.Add(contactNumberInput, 1, 2);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        emailLabel = new System.Windows.Forms.Label();
        emailInput = new System.Windows.Forms.TextBox();
        emailLabel.Name = "emailLabel"; emailLabel.Text = "Email";
        emailLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); emailLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        emailLabel.AutoSize = true; emailLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        emailInput.Name = "email"; emailInput.Dock = System.Windows.Forms.DockStyle.Fill;
        emailInput.PlaceholderText = "e.g., juan@example.com (optional)";
        emailInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(emailLabel, 0, 3); fieldsLayout.Controls.Add(emailInput, 1, 3);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        isActiveLabel = new System.Windows.Forms.Label();
        isActiveInput = new System.Windows.Forms.CheckBox();
        isActiveLabel.Name = "isActiveLabel"; isActiveLabel.Text = "Active customer";
        isActiveLabel.AutoSize = true; isActiveLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        isActiveLabel.Visible = false;
        isActiveInput.Name = "isActive"; isActiveInput.Dock = System.Windows.Forms.DockStyle.Fill;
        isActiveInput.Text = "Customer profile is active";
        isActiveInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        isActiveInput.Visible = false;
        fieldsLayout.Controls.Add(isActiveLabel, 0, 4); fieldsLayout.Controls.Add(isActiveInput, 1, 4);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        vehicleSectionLabel = new System.Windows.Forms.Label();
        vehicleSectionLabel.Name = "vehicleSectionLabel";
        vehicleSectionLabel.Text = "Vehicle (optional — leave blank to add later)";
        vehicleSectionLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold);
        vehicleSectionLabel.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
        vehicleSectionLabel.AutoSize = true;
        vehicleSectionLabel.Margin = new System.Windows.Forms.Padding(3, 14, 3, 6);
        fieldsLayout.Controls.Add(vehicleSectionLabel, 0, 5);
        fieldsLayout.SetColumnSpan(vehicleSectionLabel, 2);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        plateLabel = new System.Windows.Forms.Label { Name = "plateLabel", Text = "Plate number", AutoSize = true, Margin = new System.Windows.Forms.Padding(3, 10, 10, 8) };
        plateInput = new System.Windows.Forms.TextBox { Name = "vehiclePlateInput", Dock = System.Windows.Forms.DockStyle.Fill, Margin = new System.Windows.Forms.Padding(3, 6, 3, 8), PlaceholderText = "Plate (ABC-1234)" };
        fieldsLayout.Controls.Add(plateLabel, 0, 6); fieldsLayout.Controls.Add(plateInput, 1, 6);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        makeLabel = new System.Windows.Forms.Label { Name = "makeLabel", Text = "Make", AutoSize = true, Margin = new System.Windows.Forms.Padding(3, 10, 10, 8) };
        makeInput = new System.Windows.Forms.TextBox { Name = "vehicleMakeInput", Dock = System.Windows.Forms.DockStyle.Fill, Margin = new System.Windows.Forms.Padding(3, 6, 3, 8), PlaceholderText = "Make (Toyota)" };
        fieldsLayout.Controls.Add(makeLabel, 0, 7); fieldsLayout.Controls.Add(makeInput, 1, 7);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        modelLabel = new System.Windows.Forms.Label { Name = "modelLabel", Text = "Model", AutoSize = true, Margin = new System.Windows.Forms.Padding(3, 10, 10, 8) };
        modelInput = new System.Windows.Forms.TextBox { Name = "vehicleModelInput", Dock = System.Windows.Forms.DockStyle.Fill, Margin = new System.Windows.Forms.Padding(3, 6, 3, 8), PlaceholderText = "Model (Vios)" };
        fieldsLayout.Controls.Add(modelLabel, 0, 8); fieldsLayout.Controls.Add(modelInput, 1, 8);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        yearLabel = new System.Windows.Forms.Label { Name = "yearLabel", Text = "Year", AutoSize = true, Margin = new System.Windows.Forms.Padding(3, 10, 10, 8) };
        yearInput = new System.Windows.Forms.TextBox { Name = "vehicleYearInput", Dock = System.Windows.Forms.DockStyle.Fill, Margin = new System.Windows.Forms.Padding(3, 6, 3, 8), PlaceholderText = "Year (2023)", MaxLength = 4 };
        fieldsLayout.Controls.Add(yearLabel, 0, 9); fieldsLayout.Controls.Add(yearInput, 1, 9);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        colorLabel = new System.Windows.Forms.Label { Name = "colorLabel", Text = "Color", AutoSize = true, Margin = new System.Windows.Forms.Padding(3, 10, 10, 8) };
        colorInput = new System.Windows.Forms.TextBox { Name = "vehicleColorInput", Dock = System.Windows.Forms.DockStyle.Fill, Margin = new System.Windows.Forms.Padding(3, 6, 3, 8), PlaceholderText = "Color (White)" };
        fieldsLayout.Controls.Add(colorLabel, 0, 10); fieldsLayout.Controls.Add(colorInput, 1, 10);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        fieldsLayout.RowCount = 11;
        Text = "RevCare Auto Hub CRM";
        fieldsLayout.ResumeLayout(false); fieldsLayout.PerformLayout();
        ResumeLayout(false);
    }
}

