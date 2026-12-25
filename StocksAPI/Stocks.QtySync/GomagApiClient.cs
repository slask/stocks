using System.Globalization;
using System.Net;
using System.Text.Json;
using Stocks.QtySync.Gomag;
using Stocks.QtySync.Gomag.Requests;
using Stocks.QtySync.Gomag.Responses;
using Stocks.QtySync.Gomag.Serialization;

namespace Stocks.QtySync;

/// <summary>
/// Typed client for the Gomag API (https://apidocs.gomag.ro).
/// Methods do not throw for failed calls; they report them on the returned <see cref="Result{T}"/>.
/// Only cancellation by the caller throws.
/// </summary>
public class GomagApiClient(HttpClient httpClient)
{
    private const int MaxPageSize = 100;

    /// <summary>Set on requests that must not be sent twice.</summary>
    internal static readonly HttpRequestOptionsKey<bool> NotRepeatable = new("Gomag.NotRepeatable");

    /// <summary>"Lista de produse": one page of products.</summary>
    public Task<Result<ListProductsResponse>> ListProductsAsync(
        ListProductsRequest request, CancellationToken cancellationToken = default)
    {
        var uri = BuildUri("product/read/json",
            ("id", request.Id),
            ("sku", request.Sku),
            ("category", request.CategoryId),
            ("addVersions", Format(request.AddVersions)),
            ("updated", Format(request.Updated)),
            ("page", Format(request.Page)),
            ("includeFiles", Format(request.IncludeFiles)),
            ("includeVideos", Format(request.IncludeVideos)),
            ("brand", request.BrandId),
            ("promoTag", request.PromoTag),
            ("limit", Format(request.Limit)),
            ("view", request.View));

        return SendAsync<ListProductsResponse>(new HttpRequestMessage(HttpMethod.Get, uri), cancellationToken);
    }

    /// <summary>
    /// "Lista de produse". With <paramref name="allPages"/> set, fetches every page and returns them as one,
    /// ignoring <see cref="ListProductsRequest.Page"/>. If any page fails, the whole call fails.
    /// </summary>
    public async Task<Result<ListProductsResponse>> ListProductsAsync(
        ListProductsRequest request, bool allPages, CancellationToken cancellationToken = default)
    {
        if (!allPages)
            return await ListProductsAsync(request, cancellationToken);

        var pageRequest = request with { Limit = request.Limit ?? MaxPageSize };
        // Keyed by id because products can move between pages while we are reading them
        var products = new Dictionary<string, ProductResponse>();

        for (var page = 1; ; page++)
        {
            var result = await ListProductsAsync(pageRequest with { Page = page }, cancellationToken);
            if (!result.IsSuccess)
                return result;

            foreach (var product in result.Value.Products)
                products[product.Id ?? Guid.NewGuid().ToString()] = product;

            if (result.Value.Products.Count == 0 || page >= (result.Value.Pages ?? 1))
            {
                return Result<ListProductsResponse>.Success(new ListProductsResponse
                {
                    Total = result.Value.Total,
                    Page = 1,
                    Pages = 1,
                    Products = [.. products.Values]
                }, result.StatusCode!.Value);
            }
        }
    }

    /// <summary>"Lista de comenzi": one page of orders.</summary>
    public Task<Result<ListOrdersResponse>> ListOrdersAsync(
        ListOrdersRequest request, CancellationToken cancellationToken = default)
    {
        var uri = BuildUri("order/read/json",
            ("date", Format(request.Date)),
            ("number", request.Number),
            ("startDate", Format(request.StartDate)),
            ("endDate", Format(request.EndDate)),
            ("statusIds", request.StatusIds),
            ("customer", request.CustomerId),
            ("updated", Format(request.Updated)),
            ("awbNumber", request.AwbNumber),
            ("page", Format(request.Page)));

        return SendAsync<ListOrdersResponse>(new HttpRequestMessage(HttpMethod.Get, uri), cancellationToken);
    }

    /// <summary>
    /// "Lista de comenzi". With <paramref name="allPages"/> set, fetches every page and returns them as one,
    /// ignoring <see cref="ListOrdersRequest.Page"/>. If any page fails, the whole call fails.
    /// </summary>
    public async Task<Result<ListOrdersResponse>> ListOrdersAsync(
        ListOrdersRequest request, bool allPages, CancellationToken cancellationToken = default)
    {
        if (!allPages)
            return await ListOrdersAsync(request, cancellationToken);

        var orders = new Dictionary<string, OrderResponse>();

        for (var page = 1; ; page++)
        {
            var result = await ListOrdersAsync(request with { Page = page }, cancellationToken);
            if (!result.IsSuccess)
                return result;

            foreach (var order in result.Value.Orders)
                orders[order.Id ?? Guid.NewGuid().ToString()] = order;

            if (result.Value.Orders.Count == 0 || page >= (result.Value.Pages ?? 1))
            {
                return Result<ListOrdersResponse>.Success(new ListOrdersResponse
                {
                    Total = result.Value.Total,
                    Page = 1,
                    Pages = 1,
                    Orders = [.. orders.Values],
                    ShippingAsProduct = result.Value.ShippingAsProduct
                }, result.StatusCode!.Value);
            }
        }
    }

    /// <summary>
    /// "Update pret si stoc": update price and stock. A successful result can still contain failed items,
    /// see <see cref="InventoryItemResponse.IsSuccess"/>.
    /// </summary>
    public async Task<Result<UpdatePriceAndStockResponse>> UpdatePriceAndStockAsync(
        UpdatePriceAndStockRequest request, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent
        {
            { new StringContent(JsonSerializer.Serialize(request, GomagJson.Request)), "data" }
        };
        var message = new HttpRequestMessage(HttpMethod.Post, "product/inventory/json") { Content = content };

        if (request.Products.Any(product => product.AddStock is not (null or 0)))
            message.Options.Set(NotRepeatable, true);

        return await SendAsync<UpdatePriceAndStockResponse>(message, cancellationToken);
    }

    private async Task<Result<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
        where T : class
    {
        HttpStatusCode? statusCode = null;
        string? body = null;

        try
        {
            using (request)
            using (var response = await httpClient.SendAsync(request, cancellationToken))
            {
                statusCode = response.StatusCode;
                body = await response.Content.ReadAsStringAsync(cancellationToken);

                var error = ReadError(body);
                if (!response.IsSuccessStatusCode || error is not null)
                {
                    var reason = error is { Message.Count: > 0 }
                        ? string.Join("; ", error.Message)
                        : response.ReasonPhrase;
                    var code = error?.Error is null ? string.Empty : $", Gomag code {error.Error}";

                    return Result<T>.Failure(
                        $"Gomag request failed (HTTP {(int)response.StatusCode}{code}): {reason}",
                        statusCode, errorResponse: error, rawBody: body);
                }

                var value = JsonSerializer.Deserialize<T>(body, GomagJson.Response);
                return value is null
                    ? Result<T>.Failure("Gomag returned an empty response.", statusCode, rawBody: body)
                    : Result<T>.Success(value, response.StatusCode, body);
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            var message = exception is JsonException
                ? $"Could not read the Gomag response: {exception.Message}"
                : $"Gomag request failed: {exception.Message}";

            return Result<T>.Failure(message, statusCode, exception, rawBody: body);
        }
    }

    /// <summary>
    /// Returns the Gomag error described by the body, or null when the body does not describe one.
    /// Gomag reports many failures with HTTP 200 and an "error" code in the body.
    /// </summary>
    private static GomagErrorResponse? ReadError(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("error", out var code))
                return null;

            var codeText = code.ToString();
            if (codeText is "" or "0" or "200")
                return null;

            return new GomagErrorResponse
            {
                Error = codeText,
                Status = root.TryGetProperty("status", out var status) ? status.ToString() : null,
                Message = root.TryGetProperty("message", out var message) ? ReadMessages(message) : [],
                Data = root.TryGetProperty("data", out var data) ? data.Clone() : null
            };
        }
        catch (JsonException)
        {
            // Not JSON, for example an HTML error page from a proxy
            return null;
        }
    }

    private static List<string> ReadMessages(JsonElement message) => message.ValueKind switch
    {
        JsonValueKind.Array => message.EnumerateArray().Select(item => item.ToString()).ToList(),
        JsonValueKind.Null => [],
        _ => [message.ToString()]
    };

    private static string BuildUri(string path, params (string Name, string? Value)[] parameters)
    {
        var query = string.Join('&', parameters
            .Where(parameter => !string.IsNullOrEmpty(parameter.Value))
            .Select(parameter => $"{parameter.Name}={Uri.EscapeDataString(parameter.Value!)}"));

        return query.Length == 0 ? path : $"{path}?{query}";
    }

    private static string? Format(bool? value) => value is null ? null : value.Value ? "true" : "false";

    private static string? Format(int? value) => value?.ToString(CultureInfo.InvariantCulture);

    private static string? Format(DateOnly? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
