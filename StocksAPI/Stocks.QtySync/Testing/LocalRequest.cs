#if DEBUG
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Stocks.QtySync.Testing;

internal static class LocalRequest
{
    private const string KeySetting = "GOMAG_TEST_KEY";
    private const string KeyHeader = "X-Test-Key";

    /// <summary>
    /// Returns the response to send when the request must be refused, or null when it may go ahead.
    /// It has to be addressed to this machine by a loopback name, outside Azure, and carry the secret key.
    /// The Host header can be faked from the network, so the key is what keeps other machines out.
    /// </summary>
    public static IActionResult? Refusal(HttpRequest request)
    {
        if (Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID") is not null || !IsLoopback(request.Host.Host))
            return new NotFoundResult();

        var key = Environment.GetEnvironmentVariable(KeySetting);
        if (string.IsNullOrWhiteSpace(key))
            return Unauthorized($"Set {KeySetting} under Values in local.settings.json and restart the app.");

        var sent = request.Headers[KeyHeader].ToString();
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(key))
            ? null
            : Unauthorized($"Send the {KeySetting} value in the {KeyHeader} header.");
    }

    private static bool IsLoopback(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || IPAddress.TryParse(host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address);

    private static IActionResult Unauthorized(string message) => new UnauthorizedObjectResult(new { error = message });
}
#endif
