using System.ClientModel.Primitives;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenAI;

namespace Niobium.AI.OpenAI.Tests;

[TestClass]
public sealed class ResponseAdapterTests
{
    private const string InputMarker = "fictional-private-input-4b50";
    private const string OutputMarker = "fictional-private-output-0a85";
    private const string DefaultEndpoint = "https://default.responses.fixture.invalid/v1";
    private const string NamedEndpoint = "https://named.responses.fixture.invalid/v1";
    private const string RotatedEndpoint = "https://rotated.responses.fixture.invalid/v1";

    private static OpenAIOptions Settings() => new()
    {
        ResponseEndpoint = DefaultEndpoint, ResponseEndpointKey = "synthetic-default-key",
        ImageEndpoint = "", ImageEndpointKey = "", VideoEndpoint = "", VideoEndpointKey = ""
    };

    private static IConfigurationRoot Config() => new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?>
        {
            [$"{OpenAIOptions.SectionName}:ALPHARESPONSEENDPOINT"] = NamedEndpoint,
            [$"{OpenAIOptions.SectionName}:ALPHARESPONSEENDPOINTKEY"] = "synthetic-alpha-key"
        }).Build();

    [TestMethod]
    public async Task ProviderEndpointCredentialAndModelSelectionStayIsolated()
    {
        using var wire = new ResponseWire();
        using HttpClient http = new(wire, false);
        var options = Options.Create(Settings());
        IConfigurationRoot configuration = Config();
        OpenAIClientFactory factory = new(options, configuration, (credential, sdk) =>
        {
            sdk.Transport = new HttpClientPipelineTransport(http);
            return new OpenAIClient(credential, sdk);
        });
        OpenAIClient defaultClient = factory.GetOrCreateClient("");
        OpenAIClient alpha = factory.GetOrCreateClient("alpha");
        Assert.AreNotSame(defaultClient, alpha);
        Assert.AreSame(alpha, factory.GetOrCreateClient(" ALPHA "));
        OpenAIChatClientFactory chats = new(factory, options, NullLogger<OpenAIChatClientFactory>.Instance);
        using (IChatClient one = chats.CreateChatClient("deployment-one", null))
            _ = await one.GetResponseAsync(InputMarker);
        using (IChatClient two = chats.CreateChatClient("deployment-two", "alpha"))
            _ = await two.GetResponseAsync(InputMarker);
        using (IChatClient three = chats.CreateChatClient("deployment-three", "ALPHA"))
            _ = await three.GetResponseAsync(InputMarker);
        configuration[$"{OpenAIOptions.SectionName}:ALPHARESPONSEENDPOINTKEY"] = "synthetic-rotated-key";
        OpenAIClient rotatedCredential = factory.GetOrCreateClient("alpha");
        Assert.AreNotSame(alpha, rotatedCredential);
        using (IChatClient rotated = chats.CreateChatClient("deployment-two", "alpha"))
            _ = await rotated.GetResponseAsync(InputMarker);
        configuration[$"{OpenAIOptions.SectionName}:ALPHARESPONSEENDPOINT"] = RotatedEndpoint;
        Assert.AreNotSame(rotatedCredential, factory.GetOrCreateClient("alpha"));
        Assert.AreSame(defaultClient, factory.GetOrCreateClient(""));
        using (IChatClient four = chats.CreateChatClient("deployment-two", "alpha"))
            _ = await four.GetResponseAsync(InputMarker);
        // Exact endpoint/key/model paths are synthetic. No network transport or
        // real provider credentials are possible through this handler.
        CollectionAssert.AreEqual(new[] {
            ("default.responses.fixture.invalid", "synthetic-default-key", "deployment-one"),
            ("named.responses.fixture.invalid", "synthetic-alpha-key", "deployment-two"),
            ("named.responses.fixture.invalid", "synthetic-alpha-key", "deployment-three"),
            ("named.responses.fixture.invalid", "synthetic-rotated-key", "deployment-two"),
            ("rotated.responses.fixture.invalid", "synthetic-rotated-key", "deployment-two")
        }, wire.Calls.ToArray());
    }

    [TestMethod]
    public void RegistrationIsIdempotentPerHostNotGlobal()
    {
        var first = new ServiceCollection();
        var second = new ServiceCollection();
        first.AddSingleton<IConfiguration>(Config());
        second.AddSingleton<IConfiguration>(Config());
        first.AddLogging();
        second.AddLogging();
        first.AddOpenAI(o => { o.ResponseEndpoint = DefaultEndpoint; o.ResponseEndpointKey = "first"; });
        first.AddOpenAI(_ => throw new AssertFailedException("Duplicate options registration"));
        second.AddOpenAI(o => { o.ResponseEndpoint = NamedEndpoint; o.ResponseEndpointKey = "second"; });
        using ServiceProvider a = first.BuildServiceProvider();
        using ServiceProvider b = second.BuildServiceProvider();
        Assert.AreNotSame(a.GetRequiredService<OpenAIClientFactory>(), b.GetRequiredService<OpenAIClientFactory>());
        Assert.AreEqual(DefaultEndpoint, a.GetRequiredService<IOptions<OpenAIOptions>>().Value.ResponseEndpoint);
        Assert.AreEqual(NamedEndpoint, b.GetRequiredService<IOptions<OpenAIOptions>>().Value.ResponseEndpoint);
        Assert.IsFalse(a.GetRequiredService<IOptions<OpenAIOptions>>().Value.EnableSensitiveDataTelemetry);
    }

    [TestMethod]
    public async Task ExistingTypedResponseAgentProducesStructuredOutputWithoutSensitiveTelemetry()
    {
        using var wire = new ResponseWire();
        using HttpClient http = new(wire, false);
        var options = Options.Create(Settings());
        OpenAIClientFactory factory = new(options, Config(), (credential, sdk) =>
        {
            sdk.Transport = new HttpClientPipelineTransport(http);
            return new OpenAIClient(credential, sdk);
        });
        OpenAIChatClientFactory chats = new(factory, options, NullLogger<OpenAIChatClientFactory>.Instance);
        List<string> trace = [];
        int spans = 0;
        using ActivityListener listener = new()
        {
            ShouldListenTo = source => source.Name == "Niobium.AI.OpenAI",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                spans++;
                trace.Add(activity.Source.Name + ":" + (activity.StatusDescription ?? ""));
                trace.AddRange(activity.TagObjects.Select(tag => tag.Key + "=" + tag.Value));
                trace.AddRange(activity.Events.SelectMany(item => item.Tags.Select(tag => item.Name + ":" + tag.Key + "=" + tag.Value)));
            }
        };
        ActivitySource.AddActivityListener(listener);
        var agent = new FixtureRewriteAgent(chats);
        RewriteResult result = await agent.RunAsync(InputMarker);
        Assert.AreEqual(OutputMarker, result.RewrittenText);
        Assert.IsTrue(wire.StructuredRequest);
        Assert.IsTrue(wire.SawInput);
        Assert.IsGreaterThan(0, spans);
        string telemetry = string.Join("\n", trace);
        Assert.DoesNotContain(InputMarker, telemetry);
        Assert.DoesNotContain(OutputMarker, telemetry);
        Assert.DoesNotContain("synthetic-default-key", telemetry);
    }

    [TestMethod]
    public async Task VisionInputUsesSyntheticTransportWithoutImageOrTextTelemetry()
    {
        using var wire = new ResponseWire();
        using HttpClient http = new(wire, false);
        var options = Options.Create(Settings());
        var factory = new OpenAIClientFactory(options, Config(), (credential, sdk) =>
        {
            Assert.AreEqual(false, sdk.ClientLoggingOptions?.EnableMessageContentLogging);
            sdk.Transport = new HttpClientPipelineTransport(http);
            return new OpenAIClient(credential, sdk);
        });
        OpenAIChatClientFactory chats = new(factory, options, NullLogger<OpenAIChatClientFactory>.Instance);
        const string image = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jNxcAAAAASUVORK5CYII=";
        wire.ExpectedImage = image;
        List<string> trace = [];
        int spans = 0;
        using ActivityListener listener = new()
        {
            ShouldListenTo = source => source.Name == "Niobium.AI.OpenAI"
                || source.Name.StartsWith("OpenAI", StringComparison.Ordinal)
                || source.Name.StartsWith("System.ClientModel", StringComparison.Ordinal),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                spans++;
                trace.Add(activity.Source.Name + ":" + (activity.StatusDescription ?? ""));
                trace.AddRange(activity.TagObjects.Select(tag => tag.Key + "=" + tag.Value));
                trace.AddRange(activity.Events.SelectMany(item => item.Tags.Select(tag => item.Name + ":" + tag.Key + "=" + tag.Value)));
            }
        };
        ActivitySource.AddActivityListener(listener);
        using IChatClient chat = chats.CreateChatClient("deployment-vision-fixture", null);
        ChatMessage message = new(ChatRole.User, [new TextContent(InputMarker),
            new DataContent(Convert.FromBase64String(image), "image/png")]);
        _ = await chat.GetResponseAsync([message]);
        Assert.IsTrue(wire.SawImage);
        Assert.IsTrue(wire.SawInput);
        Assert.IsGreaterThan(0, spans);
        string telemetry = string.Join("\n", trace);
        Assert.DoesNotContain(InputMarker, telemetry);
        Assert.DoesNotContain(OutputMarker, telemetry);
        Assert.DoesNotContain(image, telemetry);
        Assert.DoesNotContain("synthetic-default-key", telemetry);
    }

    [TestMethod]
    public async Task ProviderFailureDoesNotEmitEchoedPrivateTextInDefaultTelemetry()
    {
        using var wire = new ResponseWire { FailWithPrivateMarker = true };
        using HttpClient http = new(wire, false);
        var options = Options.Create(Settings());
        var factory = new OpenAIClientFactory(options, Config(), (credential, sdk) =>
        {
            sdk.Transport = new HttpClientPipelineTransport(http);
            return new OpenAIClient(credential, sdk);
        });
        OpenAIChatClientFactory chats = new(factory, options, NullLogger<OpenAIChatClientFactory>.Instance);
        List<string> trace = [];
        int spans = 0;
        using ActivityListener listener = new()
        {
            ShouldListenTo = source => source.Name == "Niobium.AI.OpenAI"
                || source.Name.StartsWith("OpenAI", StringComparison.Ordinal)
                || source.Name.StartsWith("System.ClientModel", StringComparison.Ordinal),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                spans++;
                trace.Add(activity.Source.Name + ":" + (activity.StatusDescription ?? ""));
                trace.AddRange(activity.TagObjects.Select(tag => tag.Key + "=" + tag.Value));
                trace.AddRange(activity.Events.SelectMany(item => item.Tags.Select(tag => item.Name + ":" + tag.Key + "=" + tag.Value)));
            }
        };
        ActivitySource.AddActivityListener(listener);
        using IChatClient chat = chats.CreateChatClient("deployment-error-fixture", null);
        var unary = await Assert.ThrowsAsync<System.ClientModel.ClientResultException>(() => chat.GetResponseAsync(InputMarker));
        Assert.AreEqual(400, unary.Status);
        Assert.Contains(InputMarker, unary.Message); // The caller receives the original SDK exception, not telemetry's surrogate.
        var streaming = await Assert.ThrowsAsync<System.ClientModel.ClientResultException>(async () =>
        {
            await foreach (var update in chat.GetStreamingResponseAsync(InputMarker))
                Assert.Fail("Unexpected provider update.");
        });
        Assert.AreEqual(400, streaming.Status);
        Assert.Contains(InputMarker, streaming.Message);
        Assert.IsGreaterThan(1, spans);
        Assert.DoesNotContain(InputMarker, string.Join("\n", trace));
    }

    public sealed record RewriteResult([property: JsonPropertyName("rewritten_text")] string RewrittenText);

    private sealed class FixtureRewriteAgent(IChatClientFactory clients) : TypedResponseAgent<string, RewriteResult>(
        clients, NullLogger.Instance)
    {
        public override string Id => "FixtureRewrite";
        protected override string Model => "deployment-fixture";
        protected override Type? ResponseType => typeof(RewriteResult);
        protected override string GetInstructions() => "Return the requested fictional structured result. No tools.";
    }

    private sealed class ResponseWire : HttpMessageHandler
    {
        internal List<(string Host, string Key, string Model)> Calls { get; } = [];
        internal bool StructuredRequest, SawInput, SawImage;
        internal string? ExpectedImage;
        internal bool FailWithPrivateMarker;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.IsTrue(request.RequestUri!.Host.EndsWith(".fixture.invalid", StringComparison.Ordinal));
            Assert.AreEqual("/v1/responses", request.RequestUri.AbsolutePath);
            Assert.AreEqual(HttpMethod.Post, request.Method);
            string input = await request.Content!.ReadAsStringAsync(cancellationToken);
            SawInput |= input.Contains(InputMarker, StringComparison.Ordinal);
            SawImage |= ExpectedImage is not null && input.Contains(ExpectedImage, StringComparison.Ordinal);
            using JsonDocument body = JsonDocument.Parse(input);
            string model = body.RootElement.GetProperty("model").GetString()!;
            Calls.Add((request.RequestUri.Host, request.Headers.Authorization!.Parameter!, model));
            StructuredRequest |= body.RootElement.TryGetProperty("text", out JsonElement format)
                && format.TryGetProperty("format", out JsonElement kind)
                && kind.TryGetProperty("type", out JsonElement type) && type.GetString() == "json_schema";
            if (FailWithPrivateMarker)
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent(JsonSerializer.Serialize(new { error = new { message = InputMarker,
                        type = "invalid_request_error", code = "invalid_request" } }), System.Text.Encoding.UTF8, "application/json")
                };
            string output = JsonSerializer.Serialize(new RewriteResult(OutputMarker));
            string response = JsonSerializer.Serialize(new
            {
                id = "resp_fixture", @object = "response", created_at = 1760000000, status = "completed",
                model, output = new[] { new {
                    id = "msg_fixture", type = "message", status = "completed", role = "assistant",
                    content = new[] { new { type = "output_text", text = output, annotations = Array.Empty<object>() } }
                } },
                usage = new { input_tokens = 10, output_tokens = 5, total_tokens = 15,
                    input_tokens_details = new { cached_tokens = 0 }, output_tokens_details = new { reasoning_tokens = 0 } }
            });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response, System.Text.Encoding.UTF8, "application/json")
            };
        }
    }
}
