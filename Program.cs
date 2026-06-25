using MongoDB.Driver;
using MongoDbExamples;
using MongoDbExamples.Infrastructure;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSerilog(logging => logging.ReadFrom.Configuration(builder.Configuration));
builder.Services.AddMediatR(mediator =>
    {
        mediator.RegisterServicesFromAssemblyContaining<Program>();
        mediator.Lifetime = ServiceLifetime.Scoped;
    }
);
builder.Services.AddSingleton<MongoDbClient>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<MongoDbClient>());
builder.Services.AddHostedService<Worker>();
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(builder.Configuration.GetConnectionString(nameof(MongoDbClient))));
builder.Services.AddSingleton<IMongoDatabase>(provider =>
{
    var client = provider.GetRequiredService<IMongoClient>();
    var databaseName = builder.Configuration.GetValue<string>("MongoDb:DatabaseName") ?? "MongoDbExamples";

    return client.GetDatabase(databaseName);
});
var host = builder.Build();
host.Run();
