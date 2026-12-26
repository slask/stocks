using System.Globalization;
using System.Text;

namespace Stocks.QtySync;

/// <summary>
/// Writes the outcome of a sync for the people who read it in the admin page.
/// The first line always stands on its own as a summary.
/// </summary>
public static class SyncReport
{
    public static string OrdersNotRead(string reason) =>
        $"""
        No stock was updated because the new orders could not be read from Gomag.

        Reason: {reason}
        """;

    public static string Stopped(string reason) =>
        $"""
        The stock update stopped before it finished, so some products may not be up to date.

        Technical details: {reason}
        """;

    public static string NoProducts() => "There was nothing to update: the database has no products with colors.";

    public static string NothingWhitelisted(int total) =>
        $"Nothing was sent to Gomag: the whitelist is on and none of the products are on it ({Number(total)} skipped).";

    /// <param name="sent">How many products were sent to Gomag.</param>
    /// <param name="skipped">How many products the whitelist held back, or null when the whitelist is off.</param>
    /// <param name="failures">The products that were still not updated after all retries.</param>
    public static string Finished(int sent, int? skipped, IReadOnlyCollection<(string Sku, string Reason)> failures)
    {
        var products = skipped is null ? "products" : "whitelisted products";
        var whitelistNote = skipped is null ? "" : $", {Number(skipped.Value)} skipped because the whitelist is on";

        if (failures.Count == 0)
            return $"All {products} were updated successfully ({Number(sent)} in total{whitelistNote}).";

        var report = new StringBuilder(
            $"{Number(failures.Count)} of {Number(sent)} {products} could not be updated after all retries{whitelistNote}.");

        foreach (var group in failures.GroupBy(failure => failure.Reason))
        {
            report.Append($"\n\nReason: {group.Key}");
            foreach (var sku in group.Select(failure => failure.Sku).Order(StringComparer.OrdinalIgnoreCase))
                report.Append($"\n- {sku}");
        }

        return report.ToString();
    }

    private static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
