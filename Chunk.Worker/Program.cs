using Chunk.Core;
using Chunk.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services
    .AddChunkCore(builder.Configuration["FINNHUB_API_KEY"])
    .AddChunkWorker(builder.Configuration);

var host = builder.Build();
host.Run();
