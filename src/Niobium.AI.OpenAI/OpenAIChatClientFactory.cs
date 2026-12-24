using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Niobium.AI.OpenAI;

internal class OpenAIChatClientFactory(OpenAIClientFactory clientFactory, IOptions<OpenAIOptions> options, ILogger<OpenAIChatClientFactory> logger) : IChatClientFactory
{
    public IChatClient CreateChatClient(string model, string? provider)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            throw new ArgumentException("Select a configured response model or deployment.", nameof(model));
        }

        IChatClient chatClient = clientFactory.GetOrCreateClient(provider ?? String.Empty)
            .GetResponsesClient()
            .AsIChatClient(model);
        chatClient = ResponseTelemetry.Wrap(chatClient, this.GetType().Assembly.GetName().Name,
            options.Value.EnableSensitiveDataTelemetry);

        return options.Value.RetryKeywords.Count > 0 && options.Value.MaxRetries > 0
            ? new KeywordRetryChatClient(chatClient, options.Value, logger)
            : chatClient;
    }
}
