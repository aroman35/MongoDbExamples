using MediatR;
using MongoDB.Driver;
using MongoDbExamples.DummyModels;
using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.Features.Payments;

public sealed record CreatePaymentCommand(
    Guid OrderId,
    string OrderNumber,
    PaymentCustomerInput Customer,
    IReadOnlyCollection<PaymentItemInput> Items,
    PaymentMoneyInput Amount,
    PaymentMethod Method,
    PaymentProvider Provider,
    string? ExternalPaymentId = null) : IRequest<PaymentEntity>;

public sealed class CreatePaymentCommandHandler(MongoDbClient mongoDbClient)
    : IRequestHandler<CreatePaymentCommand, PaymentEntity>
{
    public async Task<PaymentEntity> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
    {
        var document = new MongoDocumentBase<Payment>
        {
            Id = Guid.NewGuid(),
            Item = new Payment
            {
                OrderId = request.OrderId,
                OrderNumber = request.OrderNumber,
                Customer = new CustomerInfo
                {
                    CustomerId = request.Customer.CustomerId,
                    Email = request.Customer.Email,
                    Phone = request.Customer.Phone
                },
                Items = request.Items
                    .Select(item => new OrderPaymentItem
                    {
                        ProductId = item.ProductId,
                        Name = item.Name,
                        UnitPrice = item.UnitPrice,
                        Quantity = item.Quantity
                    })
                    .ToList(),
                Amount = new Money
                {
                    Value = request.Amount.Value,
                    Currency = request.Amount.Currency
                },
                Status = PaymentStatus.Created,
                Method = request.Method,
                Provider = request.Provider,
                ExternalPaymentId = request.ExternalPaymentId,
                CreatedAt = DateTime.UtcNow
            }
        };

        var insertModel = new InsertOneModel<MongoDocumentBase<Payment>>(document);
        var delModel = new DeleteOneModel<MongoDocumentBase<Payment>>(Builders<MongoDocumentBase<Payment>>.Filter.Eq(x => x.Id, Guid.Empty));
        var update = new UpdateManyModel<MongoDocumentBase<Payment>>(
            Builders<MongoDocumentBase<Payment>>.Filter.Eq(x => x.Id, Guid.Empty),
            Builders<MongoDocumentBase<Payment>>.Update.Set(x => x.Id, document.Id));

        using var session = await mongoDbClient.SessionAsync();
        try
        {
            var result = await mongoDbClient.GetCollection<Payment>().BulkWriteAsync(session, new List<WriteModel<MongoDocumentBase<Payment>>>
            {
                insertModel,
                delModel,
                update
            }, cancellationToken: cancellationToken);
            await mongoDbClient.GetCollection<Payment>().InsertOneAsync(session, document, cancellationToken: cancellationToken);

            await session.CommitTransactionAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            // log error
            await session.AbortTransactionAsync(cancellationToken);
        }

        return PaymentMapper.ToEntity(document);
    }
}