namespace StocksAPI.Backoffice.ListStockSyncRuns;

public class ListStockSyncRunsResponse
{
    public List<StockSyncRunRow> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}

public class StockSyncRunRow
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
}
