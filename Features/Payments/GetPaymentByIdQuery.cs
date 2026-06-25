using MediatR;
using MongoDB.Driver;
using MongoDbExamples.DummyModels;
using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.Features.Payments;

public sealed record GetPaymentByIdQuery(Guid Id) : IRequest<PaymentEntity?>;

public sealed class GetPaymentByIdQueryHandler(MongoDbClient mongoDbClient)
    : IRequestHandler<GetPaymentByIdQuery, PaymentEntity?>
{
    public async Task<PaymentEntity?> Handle(GetPaymentByIdQuery request, CancellationToken cancellationToken)
    {
        var collection = mongoDbClient.GetCollection<Payment>();
        var filter = Builders<MongoDocumentBase<Payment>>.Filter.Eq(document => document.Id, request.Id);
        var projection = Builders<MongoDocumentBase<Payment>>.Projection.Expression(document =>
            new MongoDocumentBase<Payment> { Id = document.Id, Item = document.Item });

        var document = await collection
            .Find(filter)
            .Project(projection)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null ? null : PaymentMapper.ToEntity(document);
    }
}
