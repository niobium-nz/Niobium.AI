using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Niobium.AI;
using Niobium.AI.OpenAI;

var first = new ServiceCollection();
var second = new ServiceCollection();
foreach (var services in new[] {first,second})
{
    services.AddLogging();
    services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
    services.AddOpenAI(o =>
    {
        o.ResponseEndpoint = "https://fiction.invalid/v1";
        o.ResponseEndpointKey = "fictional-not-a-key";
    });
}
using var host = first.BuildServiceProvider();
using var other = second.BuildServiceProvider();
if (host.GetRequiredService<IOptions<OpenAIOptions>>().Value.EnableSensitiveDataTelemetry
    || other.GetRequiredService<IOptions<OpenAIOptions>>().Value.EnableSensitiveDataTelemetry)
    throw new InvalidOperationException("Unexpected sensitive telemetry.");
if (host.GetRequiredService<IChatClientFactory>() is null || other.GetRequiredService<IChatClientFactory>() is null)
    throw new InvalidOperationException("Packaged adapter registration unavailable.");

// Actual packaged TypedResponseAgent with a local synthetic ChatClient.
// No network transport or real provider call is used.
var agent = new ProofAgent(new FixtureFactory());
var result = await agent.RunAsync("fictional input");
if (result.RewrittenText != "fictional output")
    throw new InvalidOperationException("Packaged structured result mismatch.");
var core = typeof(TypedResponseAgent<,>).Assembly.GetName().Name;
var adapter = typeof(OpenAIOptions).Assembly.GetName().Name;
if(core != "Niobium.AI" || adapter != "Niobium.AI.OpenAI")
    throw new InvalidOperationException("Package assembly identities differ.");
Console.WriteLine("Verified package-only typed response and independent adapter registration.");

public sealed record Rewrite([property:JsonPropertyName("rewritten_text")] string RewrittenText);
sealed class ProofAgent(IChatClientFactory factory) : TypedResponseAgent<string,Rewrite>(factory,NullLogger.Instance)
{
    public override string Id => "PackageProof";
    protected override string Model => "fictional-model";
    protected override Type? ResponseType => typeof(Rewrite);
    protected override string GetInstructions() => "Return the fictional typed output.";
}
sealed class FixtureFactory : IChatClientFactory
{
    public IChatClient CreateChatClient(string model,string? provider) => new FixtureChat();
}
sealed class FixtureChat : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,ChatOptions? options = null,CancellationToken cancellationToken=default)
        => Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant,"{\"rewritten_text\":\"fictional output\"}")));
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,ChatOptions? options=null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken=default)
    { await Task.CompletedTask; yield break; }
    public object? GetService(Type serviceType,object? serviceKey=null) => serviceType==typeof(ChatClientMetadata)
        ? new ChatClientMetadata("fictional",new Uri("https://fiction.invalid"),"fictional-model")
        : serviceType.IsInstanceOfType(this) ? this : null;
    public void Dispose() { }
}
