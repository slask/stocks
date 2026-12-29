// On-demand calls for trying out the Gomag API from this machine. Left out of Release builds.
#if DEBUG
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Stocks.GomagAPI;
using Stocks.GomagAPI.Requests;

namespace Stocks.QtySync.Testing;

public class GomagTestFunctions(GomagApiClient apiClient)
{
    private static readonly JsonSerializerOptions Output = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [Function("TestGomagProducts")]
    public async Task<IActionResult> Products(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "test/gomag/products")] HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (LocalRequest.Refusal(request) is { } refusal)
            return refusal;

        ListProductsRequest filters;
        bool allPages, raw;
        try
        {
            filters = new ListProductsRequest
            {
                Id = Text(request, "id"),
                Sku = Text(request, "sku"),
                CategoryId = Text(request, "categoryId"),
                AddVersions = Bool(request, "addVersions"),
                Updated = Date(request, "updated"),
                Page = Int(request, "page"),
                IncludeFiles = Bool(request, "includeFiles"),
                IncludeVideos = Bool(request, "includeVideos"),
                BrandId = Text(request, "brandId"),
                PromoTag = Text(request, "promoTag"),
                Limit = Int(request, "limit"),
                View = Text(request, "view")
            };
            (allPages, raw) = Modes(request);
        }
        catch (FormatException exception)
        {
            return BadRequest(exception.Message);
        }

        return Respond(await apiClient.ListProductsAsync(filters, allPages, cancellationToken), raw);
    }

    [Function("TestGomagOrders")]
    public async Task<IActionResult> Orders(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "test/gomag/orders")] HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (LocalRequest.Refusal(request) is { } refusal)
            return refusal;

        ListOrdersRequest filters;
        bool allPages, raw;
        try
        {
            filters = new ListOrdersRequest
            {
                Date = Date(request, "date"),
                Number = Text(request, "number"),
                StartDate = Date(request, "startDate"),
                EndDate = Date(request, "endDate"),
                StatusIds = Text(request, "statusIds"),
                CustomerId = Text(request, "customerId"),
                Updated = Date(request, "updated"),
                AwbNumber = Text(request, "awbNumber"),
                Page = Int(request, "page")
            };
            (allPages, raw) = Modes(request);
        }
        catch (FormatException exception)
        {
            return BadRequest(exception.Message);
        }

        return Respond(await apiClient.ListOrdersAsync(filters, allPages, cancellationToken), raw);
    }

    /// <summary>The same orders the nightly sync and "Generate from shop" use.</summary>
    [Function("TestGomagNewOrders")]
    public async Task<IActionResult> NewOrders(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "test/gomag/orders/new")] HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (LocalRequest.Refusal(request) is { } refusal)
            return refusal;

        return Respond(await apiClient.ListNewOrdersAsync(cancellationToken), raw: false);
    }

    /// <summary>This one changes prices and stock in the real shop.</summary>
    [Function("TestGomagInventory")]
    public async Task<IActionResult> Inventory(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "test/gomag/inventory")] HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (LocalRequest.Refusal(request) is { } refusal)
            return refusal;

        // Requiring JSON also stops other web pages open in your browser from posting here
        if (!request.HasJsonContentType())
            return BadRequest("Send the body with Content-Type: application/json.");

        UpdatePriceAndStockRequest? update;
        bool raw;
        try
        {
            update = await request.ReadFromJsonAsync<UpdatePriceAndStockRequest>(cancellationToken);
            raw = Bool(request, "raw") ?? false;
        }
        catch (Exception exception) when (exception is JsonException or FormatException)
        {
            return BadRequest(exception.Message);
        }

        if (update?.Products is not { Count: > 0 }
            || update.Products.Any(product => product is null || string.IsNullOrEmpty(product.Sku) && string.IsNullOrEmpty(product.Ean)))
            return BadRequest("Send at least one product, each with a sku or an ean.");

        return Respond(await apiClient.UpdatePriceAndStockAsync(update, cancellationToken), raw);
    }

    private static IActionResult Respond<T>(Result<T> result, bool raw) where T : class
    {
        if (raw && result.RawBody is not null)
            return new ContentResult { Content = result.RawBody, ContentType = "application/json; charset=utf-8" };

        return new JsonResult(new
        {
            result.IsSuccess,
            StatusCode = (int?)result.StatusCode,
            result.ErrorMessage,
            Exception = result.Exception?.ToString(),
            result.ErrorResponse,
            result.Value,
            // Only useful here when the call failed; use raw=true to see it on success
            RawBody = result.IsSuccess ? null : result.RawBody
        }, Output);
    }

    private static IActionResult BadRequest(string message) => new BadRequestObjectResult(new { error = message });

    private static (bool AllPages, bool Raw) Modes(HttpRequest request)
    {
        var allPages = Bool(request, "allPages") ?? false;
        var raw = Bool(request, "raw") ?? false;

        return allPages && raw
            ? throw new FormatException("'raw' shows a single Gomag response, so it cannot be combined with 'allPages'.")
            : (allPages, raw);
    }

    private static string? Text(HttpRequest request, string name) =>
        request.Query[name].FirstOrDefault() is { Length: > 0 } value ? value : null;

    private static int? Int(HttpRequest request, string name) =>
        Text(request, name) is not { } text ? null
        : int.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value
        : throw new FormatException($"'{name}' must be a whole number.");

    private static bool? Bool(HttpRequest request, string name) =>
        Text(request, name) is not { } text ? null
        : bool.TryParse(text, out var value) ? value
        : throw new FormatException($"'{name}' must be true or false.");

    private static DateOnly? Date(HttpRequest request, string name) =>
        Text(request, name) is not { } text ? null
        : DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value) ? value
        : throw new FormatException($"'{name}' must be a date written as yyyy-MM-dd.");
}
#endif
