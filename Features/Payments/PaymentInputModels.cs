using MongoDbExamples.DummyModels;

namespace MongoDbExamples.Features.Payments;

public sealed record PaymentCustomerInput(Guid CustomerId, string Email, string Phone);

public sealed record PaymentItemInput(Guid ProductId, string Name, decimal UnitPrice, int Quantity);

public sealed record PaymentMoneyInput(decimal Value, string Currency);

public sealed record PaymentAttemptInput(
    Guid Id,
    PaymentAttemptStatus Status,
    string ProviderRequestId,
    string? ProviderResponseCode,
    string? ProviderResponseMessage,
    DateTime CreatedAt,
    DateTime? CompletedAt);
