using System.ClientModel;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OpenAI;

namespace Niobium.AI.OpenAI;

internal class OpenAIClientFactory
{
    private readonly IOptions<OpenAIOptions> options;
    private readonly IConfiguration configuration;
    private readonly Func<ApiKeyCredential, OpenAIClientOptions, OpenAIClient> createClient;
    private readonly Dictionary<string, ClientEntry> clients = new(StringComparer.Ordinal);
    private readonly object sync = new();

    // The underlying SDK client is endpoint-level; a model/deployment is bound
    // by each fresh Responses chat adapter, not by the shared transport client.
    public OpenAIClientFactory(IOptions<OpenAIOptions> options, IConfiguration configuration)
        : this(options, configuration, static (credential, settings) => new OpenAIClient(credential, settings))
    {
    }

    internal OpenAIClientFactory(IOptions<OpenAIOptions> options, IConfiguration configuration,
        Func<ApiKeyCredential, OpenAIClientOptions, OpenAIClient> createClient)
    {
        this.options = options;
        this.configuration = configuration;
        this.createClient = createClient;
    }

    public OpenAIClient GetOrCreateClient(string provider)
    {
        string name = provider.Trim().ToUpperInvariant();
        string? endpoint = options.Value.ResponseEndpoint;
        string? key = options.Value.ResponseEndpointKey;
        if (name.Length != 0)
        {
            IConfigurationSection config = configuration.GetRequiredSection(OpenAIOptions.SectionName);
            endpoint = config.GetValue<string>($"{name}{nameof(OpenAIOptions.ResponseEndpoint).ToUpperInvariant()}");
            key = config.GetValue<string>($"{name}{nameof(OpenAIOptions.ResponseEndpointKey).ToUpperInvariant()}");
        }
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(key)
            || !Uri.TryCreate(endpoint, UriKind.Absolute, out Uri? uri))
        {
            throw new ArgumentException("Response endpoint and key must be configured.");
        }

        // Keep one latest configuration per normalized provider. Rotation
        // replaces that entry rather than reusing the prior credential or
        // accumulating a permanent cache keyed by every historical secret.
        string credentialDigest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        lock (sync)
        {
            if (clients.TryGetValue(name, out ClientEntry? existing)
                && existing.Endpoint == endpoint && existing.CredentialDigest == credentialDigest)
            {
                return existing.Client;
            }

            OpenAIClient client = createClient(new ApiKeyCredential(key), new OpenAIClientOptions
            {
                Endpoint = uri,
                NetworkTimeout = TimeSpan.FromMinutes(15),
                // Defense in depth: never emit SDK HTTP body logging for
                // prompts, source images, or successful responses.
                ClientLoggingOptions = new() { EnableMessageContentLogging = false },
            });
            clients[name] = new ClientEntry(endpoint, credentialDigest, client);
            return client;
        }
    }

    private sealed class ClientEntry(string endpoint, string credentialDigest, OpenAIClient client)
    {
        public string Endpoint { get; } = endpoint;
        public string CredentialDigest { get; } = credentialDigest;
        public OpenAIClient Client { get; } = client;
    }
}
