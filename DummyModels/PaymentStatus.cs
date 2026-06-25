namespace MongoDbExamples.DummyModels;

public enum PaymentStatus
{
    Created,
    PendingConfirmation,
    Paid,
    Cancelled,
    Refunded,
    Failed
}
