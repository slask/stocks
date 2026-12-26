using System.Text.Json.Serialization;
using Stocks.QtySync.Gomag.Serialization;

namespace Stocks.QtySync.Gomag.Responses;

public class ListOrdersResponse
{
    public int? Total { get; set; }
    public int? Page { get; set; }
    public int? Pages { get; set; }

    /// <summary>Sent by Gomag as an object keyed by order id.</summary>
    [JsonConverter(typeof(KeyedListConverter<OrderResponse>))]
    public List<OrderResponse> Orders { get; set; } = [];

    public bool? ShippingAsProduct { get; set; }
}

public class OrderResponse
{
    public string? Id { get; set; }
    public string? Number { get; set; }
    public DateTime? Date { get; set; }
    public OrderInvoiceResponse? Invoice { get; set; }
    public decimal? Total { get; set; }
    public string? Status { get; set; }
    public string? StatusId { get; set; }

    /// <summary>internal or external.</summary>
    public string? Source { get; set; }

    /// <summary>For example Website, EasySales or Emag.</summary>
    [JsonPropertyName("sales_channel")]
    public string? SalesChannel { get; set; }

    [JsonPropertyName("sales_agent")]
    public string? SalesAgent { get; set; }

    public string? Currency { get; set; }
    public string? Observation { get; set; }
    public OrderPaymentResponse? Payment { get; set; }
    public OrderDeliveryResponse? Delivery { get; set; }
    public OrderShippingResponse? Shipping { get; set; }
    public OrderBillingResponse? Billing { get; set; }

    [JsonConverter(typeof(KeyedListConverter<OrderItemResponse>))]
    public List<OrderItemResponse> Items { get; set; } = [];

    [JsonConverter(typeof(KeyedListConverter<OrderDiscountResponse>))]
    public List<OrderDiscountResponse> Discounts { get; set; } = [];

    /// <summary>Present only on orders that used fidelity points.</summary>
    public int? FidelityPointsUsed { get; set; }

    public OrderCarrierResponse? Carrier { get; set; }
}

public class OrderInvoiceResponse
{
    public string? Series { get; set; }
    public string? Number { get; set; }
    public DateTime? Date { get; set; }
}

public class OrderPaymentResponse
{
    public string? Name { get; set; }
    public bool? Online { get; set; }
    public bool? Completed { get; set; }
}

public class OrderDeliveryResponse
{
    public string? Name { get; set; }

    /// <summary>Delivery cost.</summary>
    public decimal? Total { get; set; }

    public DateTime? Date { get; set; }
    public string? LockerId { get; set; }
}

public class OrderShippingResponse
{
    public string? Company { get; set; }
    public string? Firstname { get; set; }
    public string? Lastname { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Region { get; set; }
    public string? Country { get; set; }
    public string? Zipcode { get; set; }
}

public class OrderBillingResponse
{
    /// <summary>Set for company orders only.</summary>
    [JsonConverter(typeof(ObjectOrEmptyConverter<OrderCompanyResponse>))]
    public OrderCompanyResponse? Company { get; set; }

    public string? Firstname { get; set; }
    public string? Lastname { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Region { get; set; }
    public string? Country { get; set; }
    public string? CustomerId { get; set; }
}

public class OrderCompanyResponse
{
    public string? Name { get; set; }

    /// <summary>Fiscal code.</summary>
    public string? Code { get; set; }

    public string? RegistrationNo { get; set; }
    public string? Bank { get; set; }
    public string? Iban { get; set; }
}

public class OrderItemResponse
{
    public string? Id { get; set; }

    /// <summary>product or service.</summary>
    public string? Type { get; set; }

    public string? Sku { get; set; }
    public string? Ean { get; set; }
    public string? Name { get; set; }
    public decimal? Price { get; set; }

    /// <summary>Price before discount.</summary>
    public decimal? Baseprice { get; set; }

    public decimal? Vat { get; set; }
    public decimal? Quantity { get; set; }
}

public class OrderDiscountResponse
{
    public decimal? Value { get; set; }
    public string? Name { get; set; }
    public string? Voucher { get; set; }
}

public class OrderCarrierResponse
{
    public string? Name { get; set; }
    public string? Awb { get; set; }
}
