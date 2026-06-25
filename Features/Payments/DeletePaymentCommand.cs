using MediatR;
using MongoDB.Driver;
using MongoDbExamples.DummyModels;
using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.Features.Payments;

public sealed record DeletePaymentCommand(Guid Id) : IRequest<bool>;

public sealed class DeletePaymentCommandHandler(MongoDbClient mongoDbClient)
    : IRequestHandler<DeletePaymentCommand, bool>
{
    public async Task<bool> Handle(DeletePaymentCommand request, CancellationToken cancellationToken)
    {
        var filter = Builders<MongoDocumentBase<Payment>>.Filter.Eq(document => document.Id, request.Id);
        var result = await mongoDbClient.GetCollection<Payment>().DeleteOneAsync(filter, cancellationToken);

        return result.DeletedCount == 1;
    }
}
