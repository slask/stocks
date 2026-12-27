namespace StocksAPI.Backoffice.SetColorSyncable;

public class SetColorSyncableRequest
{
    public Guid ProductId { get; set; }
    public Guid ColorId { get; set; }

    // Nullable, so that a request without the value is rejected instead of turning the sync off
    public bool? IsSyncable { get; set; }
}
