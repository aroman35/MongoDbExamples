using System.Collections.Concurrent;
using System.Reflection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using MongoDbExamples.DummyModels;

namespace MongoDbExamples.Infrastructure;

public class MongoDbClient : IHostedService
{
    private static ConcurrentDictionary<Type, string> _collectionNames = new();
    private readonly IMongoDatabase _database;
    private readonly ILogger _logger;

    private IMongoClient Client => _database.Client;

    public MongoDbClient(IMongoDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(logger);

        _database = database;
        _logger = logger.ForContext<MongoDbClient>();
    }

    public IMongoCollection<MongoDocumentBase<T>> GetCollection<T>()
        where T : class
    {
        return _database.GetCollection<MongoDocumentBase<T>>(GetCollectionName<T>());
    }

    private static string GetCollectionName<T>()
    {
        var type = typeof(T);
        return _collectionNames.GetOrAdd(type, t =>
        {
            var name = t.GetCustomAttribute<CollectionNameAttribute>()?.CollectionName ?? t.Name.ToLowerInvariant();
            return name;
        });
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        BsonSerializer.RegisterSerializer(GuidSerializer.StandardInstance);
        BsonSerializer.RegisterSerializer(DateTimeSerializer.UtcInstance);

        RegisterPaymentClassMaps();
        await CreatePaymentIndexes(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public IClientSessionHandle Session => Client.StartSession();

    public Task<IClientSessionHandle> SessionAsync() => Client.StartSessionAsync();

    private static void RegisterPaymentClassMaps()
    {
        RegisterClassMap<MongoDocumentBase<Payment>>(map =>
        {
            map.MapIdMember(document => document.Id).SetElementName("_id");
            map.MapMember(document => document.Item).SetElementName("payment");
            map.UnmapMember(document => document.UpdatedAt);
            map.SetIgnoreExtraElements(true);
        });

        RegisterClassMap<Payment>(map =>
        {
            map.MapMember(payment => payment.OrderId).SetElementName("orderId");
            map.MapMember(payment => payment.OrderNumber).SetElementName("orderNumber");
            map.MapMember(payment => payment.Customer).SetElementName("customer");
            map.MapMember(payment => payment.Items).SetElementName("items");
            map.MapMember(payment => payment.Amount).SetElementName("amount");
            map.MapMember(payment => payment.Status)
                .SetElementName("status")
                .SetSerializer(new EnumSerializer<PaymentStatus>(BsonType.String));
            map.MapMember(payment => payment.Method)
                .SetElementName("method")
                .SetSerializer(new EnumSerializer<PaymentMethod>(BsonType.String));
            map.MapMember(payment => payment.Provider)
                .SetElementName("provider")
                .SetSerializer(new EnumSerializer<PaymentProvider>(BsonType.String));
            map.MapMember(payment => payment.ExternalPaymentId)
                .SetElementName("externalPaymentId")
                .SetIgnoreIfNull(true);
            map.MapMember(payment => payment.FailureReason)
                .SetElementName("failureReason")
                .SetIgnoreIfNull(true);
            map.MapMember(payment => payment.CreatedAt).SetElementName("createdAt");
            map.MapMember(payment => payment.PaidAt).SetElementName("paidAt");
            map.MapMember(payment => payment.Attempts).SetElementName("attempts");
            map.SetIgnoreExtraElements(true);
        });

        RegisterClassMap<OrderPaymentItem>(map =>
        {
            map.MapMember(item => item.ProductId).SetElementName("productId");
            map.MapMember(item => item.Name).SetElementName("name");
            map.MapMember(item => item.UnitPrice)
                .SetElementName("unitPrice")
                .SetSerializer(new DecimalSerializer(BsonType.Decimal128));
            map.MapMember(item => item.Quantity).SetElementName("quantity");
            map.UnmapMember(item => item.Total);
            map.SetIgnoreExtraElements(true);
        });

        RegisterClassMap<CustomerInfo>(map =>
        {
            map.MapMember(customer => customer.CustomerId).SetElementName("customerId");
            map.MapMember(customer => customer.Email).SetElementName("email");
            map.MapMember(customer => customer.Phone).SetElementName("phone");
            map.SetIgnoreExtraElements(true);
        });

        RegisterClassMap<Money>(map =>
        {
            map.MapMember(money => money.Value)
                .SetElementName("value")
                .SetSerializer(new DecimalSerializer(BsonType.Decimal128));
            map.MapMember(money => money.Currency).SetElementName("currency");
            map.SetIgnoreExtraElements(true);
        });

        RegisterClassMap<PaymentAttempt>(map =>
        {
            map.MapMember(attempt => attempt.Id).SetElementName("id");
            map.MapMember(attempt => attempt.Status)
                .SetElementName("status")
                .SetSerializer(new EnumSerializer<PaymentAttemptStatus>(BsonType.String));
            map.MapMember(attempt => attempt.ProviderRequestId).SetElementName("providerRequestId");
            map.MapMember(attempt => attempt.ProviderResponseCode)
                .SetElementName("providerResponseCode")
                .SetIgnoreIfNull(true);
            map.MapMember(attempt => attempt.ProviderResponseMessage)
                .SetElementName("providerResponseMessage")
                .SetIgnoreIfNull(true);
            map.MapMember(attempt => attempt.CreatedAt).SetElementName("createdAt");
            map.MapMember(attempt => attempt.CompletedAt).SetElementName("completedAt");
            map.SetIgnoreExtraElements(true);
        });
    }

    private async Task CreatePaymentIndexes(CancellationToken cancellationToken)
    {
        var payments = GetCollection<Payment>();

        await DropIndexIfExists(
            payments,
            "ux_payments_provider_external_payment_id",
            cancellationToken);

        var indexes = new[]
        {
            new CreateIndexModel<MongoDocumentBase<Payment>>(
                Builders<MongoDocumentBase<Payment>>.IndexKeys.Ascending("payment.orderId"),
                new CreateIndexOptions { Name = "ix_payments_order_id" }),

            new CreateIndexModel<MongoDocumentBase<Payment>>(
                Builders<MongoDocumentBase<Payment>>.IndexKeys.Ascending("payment.orderNumber"),
                new CreateIndexOptions { Name = "ux_payments_order_number", Unique = true }),

            new CreateIndexModel<MongoDocumentBase<Payment>>(
                Builders<MongoDocumentBase<Payment>>.IndexKeys
                    .Ascending("payment.status")
                    .Descending("payment.createdAt"),
                new CreateIndexOptions { Name = "ix_payments_status_created_at" }),

            new CreateIndexModel<MongoDocumentBase<Payment>>(
                Builders<MongoDocumentBase<Payment>>.IndexKeys
                    .Ascending("payment.provider")
                    .Ascending("payment.externalPaymentId"),
                new CreateIndexOptions<MongoDocumentBase<Payment>>
                {
                    Name = "ux_payments_provider_external_payment_id",
                    Unique = true,
                    PartialFilterExpression = Builders<MongoDocumentBase<Payment>>.Filter.Exists("payment.externalPaymentId")
                }),

            new CreateIndexModel<MongoDocumentBase<Payment>>(
                Builders<MongoDocumentBase<Payment>>.IndexKeys.Ascending("payment.customer.customerId"),
                new CreateIndexOptions { Name = "ix_payments_customer_id" }),

            new CreateIndexModel<MongoDocumentBase<Payment>>(
                Builders<MongoDocumentBase<Payment>>.IndexKeys.Ascending("payment.attempts.providerRequestId"),
                new CreateIndexOptions
                {
                    Name = "ix_payments_attempt_provider_request_id",
                    Sparse = true
                })
        };

        await payments.Indexes.CreateManyAsync(indexes, cancellationToken);
    }

    private static async Task DropIndexIfExists(
        IMongoCollection<MongoDocumentBase<Payment>> collection,
        string indexName,
        CancellationToken cancellationToken)
    {
        using var cursor = await collection.Indexes.ListAsync(cancellationToken);
        var indexes = await cursor.ToListAsync(cancellationToken);
        var indexExists = indexes.Any(index =>
            index.TryGetValue("name", out var name) && name.AsString == indexName);

        if (indexExists)
        {
            await collection.Indexes.DropOneAsync(indexName, cancellationToken);
        }
    }

    private static void RegisterClassMap<T>(Action<BsonClassMap<T>> configure)
        where T : class
    {
        if (BsonClassMap.IsClassMapRegistered(typeof(T)))
        {
            return;
        }

        BsonClassMap.RegisterClassMap(configure);
    }
}