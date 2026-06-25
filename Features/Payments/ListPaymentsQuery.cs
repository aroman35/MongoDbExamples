using System.Runtime.CompilerServices;
using System.Xml;
using MediatR;
using MongoDB.Driver;
using MongoDbExamples.DummyModels;
using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.Features.Payments;

public sealed record ListPaymentsQuery(
    PaymentStatus? Status = null,
    Guid? CustomerId = null,
    Guid? OrderId = null,
    int Skip = 0,
    int Take = 100) : IStreamRequest<PaymentEntity>;

public sealed class ListPaymentsQueryHandler(MongoDbClient mongoDbClient)
    : IStreamRequestHandler<ListPaymentsQuery, PaymentEntity>
{
    public async IAsyncEnumerable<PaymentEntity> Handle(
        ListPaymentsQuery request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var collection = mongoDbClient.GetCollection<Payment>();
        var filter = BuildFilter(request);
        var sort = Builders<MongoDocumentBase<Payment>>.Sort.Descending(x => x.Item.CreatedAt);
        var projection = Builders<MongoDocumentBase<Payment>>.Projection.Expression(document =>
            new MongoDocumentBase<Payment> { Id = document.Id, Item = document.Item });

        using var cursor = await collection
            .Find(filter)
            .Sort(sort)
            .Skip(Math.Max(request.Skip, 0))
            .Limit(Math.Clamp(request.Take, 1, 500))
            .Project(projection)
            .ToCursorAsync(cancellationToken);

        while (await cursor.MoveNextAsync(cancellationToken))
        {
            foreach (var document in cursor.Current)
            {
                yield return PaymentMapper.ToEntity(document);
            }
        }
    }

    private static FilterDefinition<MongoDocumentBase<Payment>> BuildFilter(ListPaymentsQuery request)
    {
        var filters = new List<FilterDefinition<MongoDocumentBase<Payment>>>();

        if (request.Status is not null)
        {
            filters.Add(Builders<MongoDocumentBase<Payment>>.Filter.Eq(x => x.Item.Status, request.Status.Value));
        }

        if (request.CustomerId is not null)
        {
            filters.Add(Builders<MongoDocumentBase<Payment>>.Filter.Eq("payment.customer.customerId", request.CustomerId));
        }

        if (request.OrderId is not null)
        {
            filters.Add(Builders<MongoDocumentBase<Payment>>.Filter.Eq("payment.orderId", request.OrderId));
        }

        return filters.Count == 0
            ? Builders<MongoDocumentBase<Payment>>.Filter.Empty
            : Builders<MongoDocumentBase<Payment>>.Filter.And(filters);
    }
}