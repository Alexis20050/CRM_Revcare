using System.Text.Json.Nodes;
using System.Windows.Forms;

namespace CRM_Revcare_;
public partial class TenantCustomerForm : TenantEntryForm
{
    public TenantCustomerForm()
    {
        InitializeComponent();
        VehicleInputValidator.Attach(plateInput, makeInput, modelInput, yearInput, colorInput);
    }

    internal void ConfigureOptionalVehicle(bool isNewCustomer)
    {
        foreach (Control c in new Control[] { vehicleSectionLabel, plateLabel, plateInput, makeLabel, makeInput, modelLabel, modelInput, yearLabel, yearInput, colorLabel, colorInput })
            c.Visible = isNewCustomer;
    }

    private bool HasAnyVehicleInput() =>
        !string.IsNullOrWhiteSpace(plateInput.Text) ||
        !string.IsNullOrWhiteSpace(makeInput.Text) ||
        !string.IsNullOrWhiteSpace(modelInput.Text) ||
        !string.IsNullOrWhiteSpace(yearInput.Text) ||
        !string.IsNullOrWhiteSpace(colorInput.Text);

    internal string ValidateOptionalVehicle()
    {
        if (!plateInput.Visible || !HasAnyVehicleInput())
            return null;

        return VehicleInputValidator.Validate(plateInput.Text, makeInput.Text, modelInput.Text, yearInput.Text, colorInput.Text);
    }

    internal JsonObject TryBuildVehiclePayload(int customerId)
    {
        if (!plateInput.Visible || !HasAnyVehicleInput() || customerId <= 0)
            return null;

        int? year = int.TryParse(yearInput.Text.Trim(), out int yr) && yr >= 1950 && yr <= VehicleInputValidator.MaxYear ? yr : null;
        return new JsonObject
        {
            ["customerId"] = customerId,
            ["plateNumber"] = VehicleInputValidator.FormatPlateInput(plateInput.Text.Trim()),
            ["make"] = makeInput.Text.Trim(),
            ["model"] = modelInput.Text.Trim(),
            ["year"] = year,
            ["color"] = colorInput.Text.Trim()
        };
    }
}

