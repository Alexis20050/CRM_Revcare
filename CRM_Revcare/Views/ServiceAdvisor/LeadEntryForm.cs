#nullable enable
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CRM_Revcare_;
public partial class TenantInquiryForm : TenantEntryForm
{
    private TenantApiClient? api;
    private int loadVersion;

    public TenantInquiryForm() { InitializeComponent(); }

    internal void ConfigureCustomerAutoFill(TenantApiClient client, bool isNewRecord)
    {
        api = client;
        customerIdInput.SelectedIndexChanged -= OnCustomerChanged;
        customerIdInput.SelectedIndexChanged += OnCustomerChanged;

        if (customerIdInput.SelectedItem is TenantChoice c && c.Value != null)
        {
            ApplyReadOnlyState(true);
            if (isNewRecord || string.IsNullOrWhiteSpace(customerNameInput.Text))
                _ = PopulateFromCustomerAsync(c, isNewRecord);
        }
    }

    private async void OnCustomerChanged(object? sender, EventArgs e)
    {
        if (customerIdInput.SelectedItem is TenantChoice choice && choice.Value != null)
        {
            ApplyReadOnlyState(true);
            await PopulateFromCustomerAsync(choice, overwriteExisting: true);
        }
        else
        {
            loadVersion++;
            ApplyReadOnlyState(false);
            customerNameInput.Clear();
            contactNumberInput.Clear();
            vehicleDetailsInput.Clear();
        }
    }

    private void ApplyReadOnlyState(bool fromExistingCustomer)
    {
        customerNameInput.ReadOnly = fromExistingCustomer;
        contactNumberInput.ReadOnly = fromExistingCustomer;
    }

    private async Task PopulateFromCustomerAsync(TenantChoice choice, bool overwriteExisting)
    {
        int myVersion = ++loadVersion;
        if (choice.Value == null || !int.TryParse(choice.Value.ToString(), out int custId))
            return;

        // Immediate fallback from picker label ("Name - Contact (#Id)")
        string label = choice.Label ?? "";
        int hashIdx = label.LastIndexOf(" (#", StringComparison.Ordinal);
        string core = hashIdx > 0 ? label[..hashIdx] : label;
        int sepIdx = core.LastIndexOf(" - ", StringComparison.Ordinal);
        if (sepIdx > 0)
        {
            string parsedName = core[..sepIdx].Trim();
            string parsedContact = new string(core[(sepIdx + 3)..].Where(char.IsDigit).ToArray());
            if (overwriteExisting || string.IsNullOrWhiteSpace(customerNameInput.Text))
                customerNameInput.Text = parsedName;
            if ((overwriteExisting || string.IsNullOrWhiteSpace(contactNumberInput.Text)) && !string.IsNullOrWhiteSpace(parsedContact))
                contactNumberInput.Text = parsedContact;
        }

        if (api == null) return;
        try
        {
            var cust = await api.Send("GET", $"crm/customers/{custId}") as JsonObject;
            if (myVersion != loadVersion || IsDisposed) return;
            if (cust != null)
            {
                string fullName = cust["fullName"]?.ToString() ?? "";
                string digitsContact = new string((cust["contactNumber"]?.ToString() ?? "").Where(char.IsDigit).ToArray());
                if (!string.IsNullOrWhiteSpace(fullName) && (overwriteExisting || string.IsNullOrWhiteSpace(customerNameInput.Text)))
                    customerNameInput.Text = fullName;
                if (!string.IsNullOrWhiteSpace(digitsContact) && (overwriteExisting || string.IsNullOrWhiteSpace(contactNumberInput.Text)))
                    contactNumberInput.Text = digitsContact;
            }

            var vehicles = (await api.Send("GET", $"crm/vehicles?customerId={custId}"))?.AsArray();
            if (myVersion != loadVersion || IsDisposed) return;
            var firstVehicle = vehicles?.OfType<JsonObject>().FirstOrDefault();
            if (firstVehicle != null && (overwriteExisting || string.IsNullOrWhiteSpace(vehicleDetailsInput.Text)))
            {
                string plate = firstVehicle["plateNumber"]?.ToString()?.Trim() ?? "";
                string makeModel = $"{firstVehicle["year"]?.ToString() ?? ""} {firstVehicle["make"]?.ToString() ?? ""} {firstVehicle["model"]?.ToString() ?? ""}".Trim();
                string? rawDisp = firstVehicle["displayName"]?.ToString();
                string disp = !string.IsNullOrWhiteSpace(rawDisp)
                    ? rawDisp.Trim()
                    : (!string.IsNullOrWhiteSpace(makeModel) && !string.IsNullOrWhiteSpace(plate)
                        ? $"{makeModel} ({plate})"
                        : (!string.IsNullOrWhiteSpace(makeModel) ? makeModel : plate));
                if (!string.IsNullOrWhiteSpace(disp))
                    vehicleDetailsInput.Text = disp;
            }
            else if (overwriteExisting && firstVehicle == null)
            {
                vehicleDetailsInput.Clear();
            }
        }
        catch
        {
        }
    }
}

