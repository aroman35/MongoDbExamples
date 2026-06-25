using MediatR;
using MongoDbExamples.DummyModels;
using MongoDbExamples.Features.Payments;

namespace MongoDbExamples;

public class Worker(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<Worker> logger,
    IHostApplicationLifetime applicationLifetime) : BackgroundService
{
    private static readonly string[] ProductNames =
    [
        "Keyboard",
        "Mouse",
        "Monitor",
        "Usb Hub",
        "Dock Station",
        "Headset",
        "Webcam"
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = serviceScopeFactory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var payments = await CreateRandomPayments(mediator, stoppingToken);
            var movedPayments = await MoveRandomStatuses(mediator, payments, stoppingToken);

            await LogCreatedPayments(mediator, stoppingToken);

            logger.LogInformation(
                "Seed completed. Created: {CreatedCount}, moved by status: {MovedStatuses}",
                payments.Count,
                string.Join(", ", movedPayments
                    .GroupBy(payment => payment.Status)
                    .Select(group => $"{group.Key}={group.Count()}")));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Payment seed was cancelled");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Payment seed failed");
        }
        finally
        {
            applicationLifetime.StopApplication();
        }
    }

    private async Task<List<PaymentEntity>> CreateRandomPayments(
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var random = Random.Shared;
        var batchId = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var count = random.Next(15, 31);
        var payments = new List<PaymentEntity>(count);

        for (var index = 1; index <= count; index++)
        {
            var items = CreateRandomItems(random);
            var amount = items.Sum(item => item.UnitPrice * item.Quantity);
            var provider = GetRandomValue<PaymentProvider>(random);

            var payment = await mediator.Send(
                new CreatePaymentCommand(
                    OrderId: Guid.NewGuid(),
                    OrderNumber: $"ORD-{batchId}-{index:000}",
                    Customer: new PaymentCustomerInput(
                        CustomerId: Guid.NewGuid(),
                        Email: $"customer{index:000}@example.local",
                        Phone: $"+7999{random.Next(1000000, 9999999)}"),
                    Items: items,
                    Amount: new PaymentMoneyInput(amount, "RUB"),
                    Method: GetRandomValue<PaymentMethod>(random),
                    Provider: provider,
                    ExternalPaymentId: random.Next(0, 2) == 0
                        ? null
                        : $"{provider.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}"),
                cancellationToken);

            payments.Add(payment);
        }

        return payments;
    }

    private async Task<List<PaymentEntity>> MoveRandomStatuses(
        IMediator mediator,
        IReadOnlyCollection<PaymentEntity> payments,
        CancellationToken cancellationToken)
    {
        var random = Random.Shared;
        var movedPayments = new List<PaymentEntity>();

        foreach (var payment in payments)
        {
            var targetStatus = GetRandomPaymentStatus(random);
            if (targetStatus == PaymentStatus.Created)
            {
                movedPayments.Add(payment);
                continue;
            }

            var movedPayment = await mediator.Send(
                new MovePaymentStatusCommand(
                    Id: payment.Id,
                    FromStatus: PaymentStatus.Created,
                    ToStatus: targetStatus,
                    ExternalPaymentId: payment.ExternalPaymentId ?? $"demo-{Guid.NewGuid():N}",
                    FailureReason: targetStatus == PaymentStatus.Failed ? "Demo acquiring declined payment" : null,
                    Attempt: CreateAttempt(targetStatus)),
                cancellationToken);

            movedPayments.Add(movedPayment ?? payment);
        }

        return movedPayments;
    }

    private async Task LogCreatedPayments(IMediator mediator, CancellationToken cancellationToken)
    {
        var payments = mediator.CreateStream(new ListPaymentsQuery(Take: 10), cancellationToken);

        await foreach (var payment in payments)
        {
            logger.LogInformation(
                "Payment {PaymentId}: order={OrderNumber}, status={Status}, amount={Amount} {Currency}, items={ItemCount}",
                payment.Id,
                payment.OrderNumber,
                payment.Status,
                payment.Amount.Value,
                payment.Amount.Currency,
                payment.Items.Count);
        }
    }

    private static IReadOnlyCollection<PaymentItemInput> CreateRandomItems(Random random)
    {
        var count = random.Next(1, 5);
        var items = new List<PaymentItemInput>(count);

        for (var index = 0; index < count; index++)
        {
            items.Add(new PaymentItemInput(
                ProductId: Guid.NewGuid(),
                Name: ProductNames[random.Next(ProductNames.Length)],
                UnitPrice: random.Next(500, 25000),
                Quantity: random.Next(1, 4)));
        }

        return items;
    }

    private static PaymentAttemptInput CreateAttempt(PaymentStatus targetStatus)
    {
        var isSuccess = targetStatus == PaymentStatus.Paid;
        var isFailed = targetStatus == PaymentStatus.Failed;

        return new PaymentAttemptInput(
            Id: Guid.NewGuid(),
            Status: isSuccess
                ? PaymentAttemptStatus.Succeeded
                : isFailed
                    ? PaymentAttemptStatus.Failed
                    : PaymentAttemptStatus.Pending,
            ProviderRequestId: $"req-{Guid.NewGuid():N}",
            ProviderResponseCode: isSuccess ? "00" : isFailed ? "05" : null,
            ProviderResponseMessage: isSuccess ? "Approved" : isFailed ? "Declined" : null,
            CreatedAt: DateTime.UtcNow,
            CompletedAt: isSuccess || isFailed ? DateTime.UtcNow : null);
    }

    private static PaymentStatus GetRandomPaymentStatus(Random random)
    {
        var statuses = new[]
        {
            PaymentStatus.Created,
            PaymentStatus.PendingConfirmation,
            PaymentStatus.Paid,
            PaymentStatus.Cancelled,
            PaymentStatus.Failed
        };

        return statuses[random.Next(statuses.Length)];
    }

    private static TEnum GetRandomValue<TEnum>(Random random)
        where TEnum : struct, Enum
    {
        var values = Enum.GetValues<TEnum>();
        return values[random.Next(values.Length)];
    }
}