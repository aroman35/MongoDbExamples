using MongoDbExamples.DummyModels;

namespace MongoDbExamples.Features.Payments;

public sealed class PaymentEntity
{
    public Guid Id { get; init; }
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public PaymentCustomer Customer { get; init; } = new();
    public IReadOnlyCollection<PaymentItem> Items { get; init; } = [];
    public PaymentMoney Amount { get; init; } = new();
    public PaymentStatus Status { get; init; }
    public PaymentMethod Method { get; init; }
    public PaymentProvider Provider { get; init; }
    public string? ExternalPaymentId { get; init; }
    public string? FailureReason { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? PaidAt { get; init; }
    public IReadOnlyCollection<PaymentAttemptEntity> Attempts { get; init; } = [];
}

public sealed class PaymentCustomer
{
    public Guid CustomerId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
}

public sealed class PaymentItem
{
    public Guid ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal Total => UnitPrice * Quantity;
}

public sealed class PaymentMoney
{
    public decimal Value { get; init; }
    public string Currency { get; init; } = "RUB";
}

public sealed class PaymentAttemptEntity
{
    public Guid Id { get; init; }
    public PaymentAttemptStatus Status { get; init; }
    public string ProviderRequestId { get; init; } = string.Empty;
    public string? ProviderResponseCode { get; init; }
    public string? ProviderResponseMessage { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
}
