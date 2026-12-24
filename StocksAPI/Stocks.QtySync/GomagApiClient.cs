namespace Stocks.QtySync;

public class GomagApiClient(HttpClient httpClient)
{
    public async Task<(int StatusCode, string Body)> GetHelloWorldAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(string.Empty, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        return ((int)response.StatusCode, body);
    }
}
