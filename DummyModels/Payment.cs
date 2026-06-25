using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.DummyModels;

[CollectionName("payments")]
public class Payment
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public CustomerInfo Customer { get; set; } = new();
    public List<OrderPaymentItem> Items { get; set; } = [];
    public Money Amount { get; set; } = new();
    public PaymentStatus Status { get; set; } = PaymentStatus.Created;
    public PaymentMethod Method { get; set; } = PaymentMethod.BankCard;
    public PaymentProvider Provider { get; set; } = PaymentProvider.DemoAcquiring;
    public string? ExternalPaymentId { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    public List<PaymentAttempt> Attempts { get; set; } = [];
}

public class OrderPaymentItem
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal Total => UnitPrice * Quantity;
}

public class CustomerInfo
{
    public Guid CustomerId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public class Money
{
    public decimal Value { get; set; }
    public string Currency { get; set; } = "RUB";
}

public class PaymentAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public PaymentAttemptStatus Status { get; set; } = PaymentAttemptStatus.Pending;
    public string ProviderRequestId { get; set; } = string.Empty;
    public string? ProviderResponseCode { get; set; }
    public string? ProviderResponseMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}

public enum PaymentMethod
{
    BankCard,
    Sbp,
    Cash,
    BonusPoints
}

public enum PaymentProvider
{
    DemoAcquiring,
    YooKassa,
    CloudPayments,
    Tinkoff
}

public enum PaymentAttemptStatus
{
    Pending,
    Succeeded,
    Failed
}
