using MediatR;
using MongoDB.Driver;
using MongoDbExamples.DummyModels;
using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.Features.Payments;

public sealed record UpdatePaymentCommand(
    Guid Id,
    string OrderNumber,
    PaymentCustomerInput Customer,
    IReadOnlyCollection<PaymentItemInput> Items,
    PaymentMoneyInput Amount,
    PaymentMethod Method,
    PaymentProvider Provider,
    string? ExternalPaymentId = null,
    string? FailureReason = null) : IRequest<PaymentEntity?>;

public sealed class UpdatePaymentCommandHandler(MongoDbClient mongoDbClient)
    : IRequestHandler<UpdatePaymentCommand, PaymentEntity?>
{
    public async Task<PaymentEntity?> Handle(UpdatePaymentCommand request, CancellationToken cancellationToken)
    {
        var collection = mongoDbClient.GetCollection<Payment>();
        var filter = Builders<MongoDocumentBase<Payment>>.Filter.Eq(document => document.Id, request.Id);
        var update = Builders<MongoDocumentBase<Payment>>.Update
            .Set("payment.orderNumber", request.OrderNumber)
            .Set("payment.customer", new CustomerInfo
            {
                CustomerId = request.Customer.CustomerId,
                Email = request.Customer.Email,
                Phone = request.Customer.Phone
            })
            .Set("payment.items", request.Items
                .Select(item => new OrderPaymentItem
                {
                    ProductId = item.ProductId,
                    Name = item.Name,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity
                })
                .ToList())
            .Set("payment.amount", new Money
            {
                Value = request.Amount.Value,
                Currency = request.Amount.Currency
            })
            .Set("payment.method", request.Method.ToString())
            .Set("payment.provider", request.Provider.ToString())
            .Set("payment.externalPaymentId", request.ExternalPaymentId)
            .Set("payment.failureReason", request.FailureReason);
        var projection = Builders<MongoDocumentBase<Payment>>.Projection.Expression(document =>
            new MongoDocumentBase<Payment> { Id = document.Id, Item = document.Item });

        var document = await collection.FindOneAndUpdateAsync(
            filter,
            update,
            new FindOneAndUpdateOptions<MongoDocumentBase<Payment>, MongoDocumentBase<Payment>>
            {
                ReturnDocument = ReturnDocument.After,
                Projection = projection
            },
            cancellationToken);

        return document is null ? null : PaymentMapper.ToEntity(document);
    }
}
