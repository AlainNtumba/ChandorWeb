using ChandorProject.Shared.Models;
using Syncfusion.Blazor.Navigations;

namespace ChandorAdmin.Components.Finance.Management;

internal static class FinanceManagementGridSupport
{
    /// <summary>
    /// Add/Update/Cancel must be built-in string tokens so Syncfusion wires inline edit (Normal mode).
    /// Edit and Delete stay custom for selection validation and confirmation.
    /// </summary>
    internal static readonly List<object> CrudToolbarItems =
    [
        "Add",
        new ItemModel { Text = "Modifier", PrefixIcon = "e-edit e-icons", TooltipText = "Modifier", Id = "Edit" },
        new ItemModel { Text = "Supprimer", PrefixIcon = "e-delete e-icons", TooltipText = "Supprimer", Id = "Delete" },
        "Update",
        "Cancel",
        "ExcelExport",
        "Search"
    ];

    internal static bool IsSaveAddAction(string? action) =>
        string.Equals(action, "add", StringComparison.OrdinalIgnoreCase);

    internal static bool IsSaveEditAction(string? action) =>
        string.Equals(action, "edit", StringComparison.OrdinalIgnoreCase);

    internal static bool IsExcelExport(ClickEventArgs args) =>
        string.Equals(args.Item.Id, "Grid_excelexport", StringComparison.OrdinalIgnoreCase)
        || string.Equals(args.Item.Id, "ExcelExport", StringComparison.OrdinalIgnoreCase)
        || args.Item.Text?.Contains("Excel", StringComparison.OrdinalIgnoreCase) == true;

    internal static string FormatApiErrorMessage<T>(DataResponse<T>? response, string fallback)
    {
        if (response?.Message is { Length: > 0 } msg)
        {
            var errors = response.Error?.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray();
            return errors is { Length: > 0 } ? $"{msg} {string.Join(" ", errors)}" : msg;
        }

        if (response?.Error is { Length: > 0 } errs)
        {
            var parts = errs.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray();
            if (parts.Length > 0)
                return string.Join(" ", parts);
        }

        return fallback;
    }
}
