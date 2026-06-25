using MediatR;
using MongoDB.Driver;
using MongoDbExamples.DummyModels;
using MongoDbExamples.Infrastructure;

namespace MongoDbExamples.Features.Payments;

public sealed record MovePaymentStatusCommand(
    Guid Id,
    PaymentStatus FromStatus,
    PaymentStatus ToStatus,
    string? ExternalPaymentId = null,
    string? FailureReason = null,
    PaymentAttemptInput? Attempt = null) : IRequest<PaymentEntity?>;

public sealed class MovePaymentStatusCommandHandler(MongoDbClient mongoDbClient)
    : IRequestHandler<MovePaymentStatusCommand, PaymentEntity?>
{
    public async Task<PaymentEntity?> Handle(MovePaymentStatusCommand request, CancellationToken cancellationToken)
    {
        var collection = mongoDbClient.GetCollection<Payment>();
        var filter = Builders<MongoDocumentBase<Payment>>.Filter.And(
            Builders<MongoDocumentBase<Payment>>.Filter.Eq(document => document.Id, request.Id),
            Builders<MongoDocumentBase<Payment>>.Filter.Eq("payment.status", request.FromStatus.ToString()));
        var update = Builders<MongoDocumentBase<Payment>>.Update.Combine(BuildUpdates(request));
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

    private static IEnumerable<UpdateDefinition<MongoDocumentBase<Payment>>> BuildUpdates(
        MovePaymentStatusCommand request)
    {
        yield return Builders<MongoDocumentBase<Payment>>.Update.Set("payment.status", request.ToStatus.ToString());

        if (request.ToStatus == PaymentStatus.Paid)
        {
            yield return Builders<MongoDocumentBase<Payment>>.Update.Set("payment.paidAt", DateTime.UtcNow);
            yield return Builders<MongoDocumentBase<Payment>>.Update.Set<string?>("payment.failureReason", null);
        }

        if (request.ToStatus == PaymentStatus.Failed)
        {
            yield return Builders<MongoDocumentBase<Payment>>.Update.Set("payment.failureReason", request.FailureReason);
        }

        if (request.ExternalPaymentId is not null)
        {
            yield return Builders<MongoDocumentBase<Payment>>.Update.Set(
                "payment.externalPaymentId",
                request.ExternalPaymentId);
        }

        if (request.Attempt is not null)
        {
            yield return Builders<MongoDocumentBase<Payment>>.Update.Push(
                "payment.attempts",
                new PaymentAttempt
                {
                    Id = request.Attempt.Id,
                    Status = request.Attempt.Status,
                    ProviderRequestId = request.Attempt.ProviderRequestId,
                    ProviderResponseCode = request.Attempt.ProviderResponseCode,
                    ProviderResponseMessage = request.Attempt.ProviderResponseMessage,
                    CreatedAt = request.Attempt.CreatedAt,
                    CompletedAt = request.Attempt.CompletedAt
                });
        }
    }
}
