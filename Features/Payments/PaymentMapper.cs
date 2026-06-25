using MongoDbExamples.DummyModels;
using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.Features.Payments;

internal static class PaymentMapper
{
    public static PaymentEntity ToEntity(MongoDocumentBase<Payment> document)
    {
        var payment = document.Item;

        return new PaymentEntity
        {
            Id = document.Id,
            OrderId = payment.OrderId,
            OrderNumber = payment.OrderNumber,
            Customer = new PaymentCustomer
            {
                CustomerId = payment.Customer.CustomerId,
                Email = payment.Customer.Email,
                Phone = payment.Customer.Phone
            },
            Items = payment.Items
                .Select(item => new PaymentItem
                {
                    ProductId = item.ProductId,
                    Name = item.Name,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity
                })
                .ToArray(),
            Amount = new PaymentMoney
            {
                Value = payment.Amount.Value,
                Currency = payment.Amount.Currency
            },
            Status = payment.Status,
            Method = payment.Method,
            Provider = payment.Provider,
            ExternalPaymentId = payment.ExternalPaymentId,
            FailureReason = payment.FailureReason,
            CreatedAt = payment.CreatedAt,
            PaidAt = payment.PaidAt,
            Attempts = payment.Attempts
                .Select(attempt => new PaymentAttemptEntity
                {
                    Id = attempt.Id,
                    Status = attempt.Status,
                    ProviderRequestId = attempt.ProviderRequestId,
                    ProviderResponseCode = attempt.ProviderResponseCode,
                    ProviderResponseMessage = attempt.ProviderResponseMessage,
                    CreatedAt = attempt.CreatedAt,
                    CompletedAt = attempt.CompletedAt
                })
                .ToArray()
        };
    }
}
