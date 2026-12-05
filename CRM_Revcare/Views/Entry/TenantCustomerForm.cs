using System.Text.Json.Nodes;
using System.Windows.Forms;

namespace CRM_Revcare_;
public partial class TenantCustomerForm : TenantEntryForm
{
    public TenantCustomerForm()
    {
        InitializeComponent();
        plateInput.CharacterCasing = CharacterCasing.Upper;
        NumericInputValidator.Attach(yearInput, NumericInputKind.IntegerOnly, "Year");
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

        if (string.IsNullOrWhiteSpace(plateInput.Text) ||
            string.IsNullOrWhiteSpace(makeInput.Text) ||
            string.IsNullOrWhiteSpace(modelInput.Text))
        {
            return "When adding a vehicle, Plate number, Make, and Model are required.";
        }

        if (!string.IsNullOrWhiteSpace(yearInput.Text))
        {
            if (!int.TryParse(yearInput.Text.Trim(), out int yr) || yr < 1900 || yr > 2100)
                return "Vehicle year must be a 4-digit year between 1900 and 2100.";
        }

        return null;
    }

    internal JsonObject TryBuildVehiclePayload(int customerId)
    {
        if (!plateInput.Visible || !HasAnyVehicleInput() || customerId <= 0)
            return null;

        int? year = int.TryParse(yearInput.Text.Trim(), out int yr) && yr >= 1900 && yr <= 2100 ? yr : null;
        return new JsonObject
        {
            ["customerId"] = customerId,
            ["plateNumber"] = plateInput.Text.Trim().ToUpperInvariant(),
            ["make"] = makeInput.Text.Trim(),
            ["model"] = modelInput.Text.Trim(),
            ["year"] = year,
            ["color"] = colorInput.Text.Trim()
        };
    }
}

