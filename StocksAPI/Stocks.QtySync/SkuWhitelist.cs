namespace Stocks.QtySync;

/// <summary>
/// The only products sent to Gomag while the whitelist is on, for testing and for a gradual release.
/// It is on unless the SKU_WHITELIST_ENABLED setting is "false".
/// </summary>
public static class SkuWhitelist
{
    public const string EnabledSetting = "SKU_WHITELIST_ENABLED";

    private static readonly HashSet<string> Skus = new(StringComparer.OrdinalIgnoreCase)
    {
        "ALLEGRO-PLUS-702","MERINO DE LUXE-098","CAMELIA-NEW-423"
        // Add the SKUs here, written exactly as in Gomag
    };

    public static bool Contains(string? sku) => sku is not null && Skus.Contains(sku);
}
