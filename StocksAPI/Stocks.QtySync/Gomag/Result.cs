using System.Diagnostics.CodeAnalysis;
using System.Net;
using Stocks.QtySync.Gomag.Responses;

namespace Stocks.QtySync.Gomag;

/// <summary>
/// Outcome of a call to the Gomag API.
/// </summary>
public sealed class Result<T> where T : class
{
    private Result() { }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(ErrorMessage))]
    public bool IsSuccess { get; private init; }

    /// <summary>The response payload. Set only on success.</summary>
    public T? Value { get; private init; }

    /// <summary>HTTP status code, or null when no response was received (network error, timeout).</summary>
    public HttpStatusCode? StatusCode { get; private init; }

    public string? ErrorMessage { get; private init; }

    public Exception? Exception { get; private init; }

    /// <summary>The error returned by Gomag, when the response body could be read as one.</summary>
    public GomagErrorResponse? ErrorResponse { get; private init; }

    /// <summary>The response body exactly as Gomag sent it. Null when nothing was received or for all-pages calls.</summary>
    public string? RawBody { get; private init; }

    public static Result<T> Success(T value, HttpStatusCode statusCode, string? rawBody = null) =>
        new() { IsSuccess = true, Value = value, StatusCode = statusCode, RawBody = rawBody };

    public static Result<T> Failure(
        string errorMessage,
        HttpStatusCode? statusCode = null,
        Exception? exception = null,
        GomagErrorResponse? errorResponse = null,
        string? rawBody = null) =>
        new()
        {
            ErrorMessage = errorMessage,
            StatusCode = statusCode,
            Exception = exception,
            ErrorResponse = errorResponse,
            RawBody = rawBody
        };

    /// <summary>Carries the details of this failure over to a result of another type.</summary>
    internal Result<TOther> ToFailure<TOther>() where TOther : class =>
        Result<TOther>.Failure(ErrorMessage!, StatusCode, Exception, ErrorResponse, RawBody);
}
