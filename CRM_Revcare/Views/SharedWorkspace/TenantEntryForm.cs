using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

// Shared binding and validation; individual forms own their controls in Designer files.
public partial class TenantEntryForm : Form
{
    private JsonObject initial;
    private List<TenantField> definitions;
    private Func<JsonObject, Task> commit;
    private bool saving;
    private bool hasServices;
    private bool needsPassword;
    private bool readOnly;
    protected void ShowReadOnlyReceipt()
    {
        readOnly = true;
        saveButton.Visible = false;
        cancelButton.Text = "Close";
        titleLabel.Text = "View Receipt";
        recordLabel.Text = "Saved receipt - read only";
        resultLabel.Text = "Additional money requires a new payment. To correct a mistake, void this receipt with a reason and record a replacement.";
    }
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<JsonObject, string> ValidateBeforeSave { get; set; }
    public TenantEntryForm() { InitializeComponent(); }
    internal void Bind(string title, JsonObject original, List<TenantField> fields, Func<JsonObject, Task> save,
        string[] offered = null, string[] selected = null, bool initialPassword = false)
    {
        Text = "RevCare Auto Hub CRM - " + title; titleLabel.Text = title;
        initial = (JsonObject)original.DeepClone(); definitions = fields; commit = save;
        recordLabel.Text = title.StartsWith("Add ")
            ? "New record - ID assigned on save"
            : title.StartsWith("Assign ")
                ? "Assign a qualified workshop staff member and record an audit reason"
                : "Edit selected record - generated IDs and history are preserved";
        foreach (var field in definitions)
        {
            var input = FindOrCreateField(field);
            if (input is ComboBox combo)
            {
                var allChoices = field.Choices ?? new List<TenantChoice>();
                combo.DataSource = allChoices;
                combo.DisplayMember = "Label";
                if (original[field.Key] != null)
                    combo.SelectedItem = allChoices.FirstOrDefault(c => c.Value?.ToJsonString() == original[field.Key]?.ToJsonString());
                else
                    combo.SelectedIndex = -1;

                if (allChoices.Count > 6 || (allChoices.Count > 0 && field.Key is "customerId" or "jobOrderId"))
                {
                    SearchableComboBoxHelper.Attach(this, combo, allChoices, $"Search {field.Label.ToLowerInvariant()}...");
                }
            }
            else if (input is CheckBox check) check.Checked = original[field.Key]?.GetValue<bool>() ?? (field.Key != "clearPin");
            else if (input is DateTimePicker date)
            {
                DateTime parsedDate = DateTime.Now;
                if (original[field.Key] != null && DateTime.TryParse(original[field.Key]!.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
                {
                    parsedDate = parsed;
                }
                date.Value = (parsedDate < DateTimePicker.MinimumDateTime || parsedDate > DateTimePicker.MaximumDateTime)
                    ? DateTime.Now
                    : parsedDate;
            }
            else
            {
                string rawText = original[field.Key]?.ToString() ?? "";
                if (field.Key == "contactNumber" && !string.IsNullOrWhiteSpace(rawText))
                {
                    // Pre-existing seeded records store formatted numbers (e.g. 0918-111-0001); strip formatting when pre-populating DigitsOnly inputs.
                    string digitsOnly = CRM.infrastructure.services.ContactNumberHelper.ExtractDigits(rawText);
                    if (digitsOnly.Length > 0 && rawText.All(c => char.IsDigit(c) || c is '-' or ' ' or '(' or ')' or '+'))
                    {
                        string normalized = CRM.infrastructure.services.ContactNumberHelper.Normalize(rawText);
                        rawText = normalized.Length > 0 && normalized.All(char.IsDigit) ? normalized : digitsOnly;
                    }
                }
                input.Text = rawText;
                if (input is TextBox tb)
                {
                    if (field.Key == "contactNumber")
                    {
                        tb.MaxLength = 11;
                        if (string.IsNullOrWhiteSpace(tb.PlaceholderText))
                            tb.PlaceholderText = "e.g., 09171234567";
                    }
                    NumericInputKind? kind = field.Key == "contactNumber" ? NumericInputKind.DigitsOnly
                        : field.Kind == "decimal" ? NumericInputKind.DecimalCurrency
                        : field.Kind == "int" ? NumericInputKind.IntegerOnly
                        : null;
                    if (kind.HasValue)
                    {
                        NumericInputValidator.Attach(tb, kind.Value, field.Label, msg =>
                        {
                            resultLabel.Text = msg ?? "";
                        });
                    }
                }
            }
        }
        hasServices = offered != null;
        if (hasServices)
        {
            var list = (CheckedListBox)Find("requestedServices");
            foreach (string service in offered.Union(selected ?? Array.Empty<string>())) list.Items.Add(service, selected?.Contains(service) == true);
        }
        needsPassword = initialPassword;
        var password = Controls.Find("initialPassword", true).FirstOrDefault();
        if (password != null) password.Visible = initialPassword;
        var passwordLabel = Controls.Find("initialPasswordLabel", true).FirstOrDefault();
        if (passwordLabel != null) passwordLabel.Visible = initialPassword;
        // Staff usernames and converted inquiry status are intentionally read-only on edit.
        foreach (string key in new[] { "username", "status", "jobOrderId", "isActive" })
        {
            var input = Controls.Find(key, true).FirstOrDefault();
            if (input != null && !definitions.Any(f => f.Key == key))
            {
                input.Enabled = false;
                if (input is CheckBox check) check.Checked = original[key]?.GetValue<bool>() ?? true;
                else if (input is ComboBox combo) { combo.Items.Add(original[key]?.ToString() ?? ""); combo.SelectedIndex = 0; }
                else input.Text = original[key]?.ToString() ?? "";
            }
        }
        saveButton.Click += async (_, _) => await SaveAsync();
        FormClosing += (_, e) => { if (saving) e.Cancel = true; };
        int width = this is TenantAssignmentForm ? 580 : this is TenantJobOrderForm ? 1020 : ClientSize.Width;
        int contentHeight = fieldsLayout.GetPreferredSize(new System.Drawing.Size(width - 36, 0)).Height;
        if (this is TenantAssignmentForm)
        {
            saveButton.Text = "Save Assignment";
            saveButton.Size = new System.Drawing.Size(148, 36);
            int targetHeight = Math.Clamp(contentHeight + 200, 330, 460);
            ClientSize = new System.Drawing.Size(width, targetHeight);
        }
        else if (this is TenantJobOrderForm)
        {
            int targetHeight = Math.Clamp(contentHeight + 190, 540, 680);
            ClientSize = new System.Drawing.Size(width, targetHeight);
        }
        else
        {
            int targetHeight = Math.Clamp(contentHeight + 245, 360, 760);
            ClientSize = new System.Drawing.Size(ClientSize.Width, targetHeight);
        }
    }
    protected Control Find(string name) => 
        Controls.Find(name, true).Single();

    private Control FindOrCreateField(TenantField field)
    {
        var existing = Controls.Find(field.Key, true).FirstOrDefault();
        if (existing != null) return existing;

        int row = fieldsLayout.RowCount++;
        fieldsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lbl = new Label
        {
            Text = field.Required && !field.Label.Contains('*') ? field.Label + " *" : field.Label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 8, 8, 8)
        };

        Control input;
        if (field.Kind == "select" || field.Choices != null)
        {
            input = new ComboBox
            {
                Name = field.Key,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 5, 3, 8)
            };
        }
        else if (field.Kind == "bool")
        {
            input = new CheckBox
            {
                Name = field.Key,
                AutoSize = true,
                Dock = DockStyle.Left,
                Margin = new Padding(3, 6, 3, 8)
            };
        }
        else if (field.Kind == "date")
        {
            input = new DateTimePicker
            {
                Name = field.Key,
                Format = DateTimePickerFormat.Short,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 5, 3, 8)
            };
        }
        else
        {
            bool multi = field.Key is "reason" or "notes";
            input = new TextBox
            {
                Name = field.Key,
                Dock = DockStyle.Fill,
                Multiline = multi,
                Height = multi ? 76 : 26,
                ScrollBars = multi ? ScrollBars.Vertical : ScrollBars.None,
                Margin = new Padding(3, 5, 3, 8)
            };
        }

        fieldsLayout.Controls.Add(lbl, 0, row);
        fieldsLayout.Controls.Add(input, 1, row);
        return input;
    }

    protected virtual void OnBeforeSave() { }
    private async Task SaveAsync()
    {
        if (saving || readOnly) return;
        OnBeforeSave();
        try
        {
            var body = (JsonObject)initial.DeepClone();
            foreach (var field in definitions)
            {
                var input = Find(field.Key);
                if (input is ComboBox combo)
                {
                    var choice = combo.SelectedItem as TenantChoice;
                    if (choice == null && !string.IsNullOrWhiteSpace(combo.Text))
                        choice = field.Choices?.FirstOrDefault(c => string.Equals(c.Label, combo.Text.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (choice == null && !string.IsNullOrWhiteSpace(combo.Text))
                        throw new InvalidOperationException("Choose a valid option from the list for " + field.Label + ".");
                    body[field.Key] = choice?.Value?.DeepClone();
                    if (field.Required && body[field.Key] == null) throw new InvalidOperationException("Choose " + field.Label + ".");
                }
                else if (input is CheckBox check) body[field.Key] = check.Checked;
                else if (input is DateTimePicker date) body[field.Key] = date.Value;
                else
                {
                    string text = input.Text.Trim();
                    if (field.Required && text.Length == 0) throw new InvalidOperationException(field.Label + " is required.");
                    if (field.Key == "contactNumber")
                    {
                        string err = NumericInputValidator.GetValidationError(text, field.Label, NumericInputKind.DigitsOnly, field.Required);
                        if (err != null) throw new InvalidOperationException(err);
                        if (text.Length > 0 && text.Length != 11)
                            throw new InvalidOperationException($"{field.Label} must be exactly 11 digits (e.g., 09171234567).");
                        body[field.Key] = text;
                    }
                    else if (field.Kind == "int")
                    {
                        string err = NumericInputValidator.GetValidationError(text, field.Label, NumericInputKind.IntegerOnly, field.Required);
                        if (err != null) throw new InvalidOperationException(err);
                        body[field.Key] = text.Length == 0 ? null : int.Parse(text, CultureInfo.InvariantCulture);
                    }
                    else if (field.Kind == "decimal")
                    {
                        string err = NumericInputValidator.GetValidationError(text, field.Label, NumericInputKind.DecimalCurrency, field.Required);
                        if (err != null) throw new InvalidOperationException(err);
                        if (text.Length == 0 && !field.Required) body[field.Key] = null;
                        else if (decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out decimal amount)) body[field.Key] = amount;
                        else throw new InvalidOperationException("Enter a valid amount for " + field.Label + ".");
                    }
                    else body[field.Key] = text;
                }
            }
            if (hasServices) body["services"] = new JsonArray(((CheckedListBox)Find("requestedServices")).CheckedItems.Cast<string>().Select(s => (JsonNode)JsonValue.Create(s)).ToArray());
            if (needsPassword) body["password"] = Find("initialPassword").Text;
            string validationMessage = ValidateBeforeSave?.Invoke(body);
            if (!string.IsNullOrEmpty(validationMessage))
            {
                resultLabel.Text = validationMessage;
                return;
            }
            saving = true; saveButton.Enabled = false;
            await commit(body);
            if (needsPassword) Find("initialPassword").Text = "";
            saving = false; DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { resultLabel.Text = ex.Message; }
        finally { saving = false; saveButton.Enabled = true; }
    }
}
