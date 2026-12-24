using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Niobium.AI.OpenAI;

public static class DependencyModule
{
    public static IHostApplicationBuilder AddOpenAI(this IHostApplicationBuilder builder)
    {
        builder.AddAI().Services.AddOpenAI(builder.Configuration.GetSection(OpenAIOptions.SectionName).Bind);
        return builder;
    }

    public static IServiceCollection AddOpenAI(this IServiceCollection services, Action<OpenAIOptions> options)
    {
        // Idempotent per service collection, not process-wide. Independent
        // hosts must resolve their own options/configuration and clients.
        if (services.Any(item => item.ServiceType == typeof(OpenAIClientFactory)))
        {
            return services;
        }

        services.Configure<OpenAIOptions>(options.Invoke);
        services.AddSingleton<OpenAIClientFactory>()
            .AddTransient<IImageClientFactory, OpenAIImageClientFactory>()
            .AddTransient<IChatClientFactory, OpenAIChatClientFactory>()
            .AddTransient<IVideoClientFactory, OpenAIVideoClientFactory>()
            .AddHttpClient<SoraVideoClient>().AddStandardResilienceHandler();
        return services;
    }
}
