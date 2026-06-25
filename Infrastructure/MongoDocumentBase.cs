namespace MongoDbExamples.Infrastructure;

public class MongoDocumentBase<T>
    where T : class
{
    public Guid Id { get; init; }
    public DateTime UpdatedAt { get; init; } = DateTime.UtcNow;
    public required T Item { get; init; }
}
