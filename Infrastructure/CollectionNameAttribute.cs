namespace MongoDbExamples.Infrastructure;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public class CollectionNameAttribute(string collectionName) : Attribute
{
    public string CollectionName { get; } = collectionName;
}