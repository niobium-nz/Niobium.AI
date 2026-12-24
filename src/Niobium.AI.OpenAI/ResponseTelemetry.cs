using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.AI;

namespace Niobium.AI.OpenAI;

// MEAI's non-sensitive mode omits prompt/response events, but its activity
// status still contains exception.Message. A provider may echo private text in
// an error. Present a safe exception only to telemetry, then rethrow the
// original (including status/type/stack) outside that instrumentation.
internal static class ResponseTelemetry
{
    public static IChatClient Wrap(IChatClient client, string? sourceName, bool sensitive)
    {
        IChatClient observed = sensitive ? client : new ErrorBoundary(client, Redact);
        IChatClient telemetry = observed.AsBuilder().UseOpenTelemetry(sourceName: sourceName,
            configure: cfg => cfg.EnableSensitiveData = sensitive).Build();
        return sensitive ? telemetry : new ErrorBoundary(telemetry, Restore);
    }

    private static Exception Redact(Exception error)
        => error is OperationCanceledException cancelled
            ? new RedactedCancellation(cancelled)
            : new RedactedFailure(error);

    private static Exception Restore(Exception error)
    {
        if (error is IRedacted redacted)
            redacted.Original.Throw();
        ExceptionDispatchInfo.Capture(error).Throw();
        return error;
    }

    private interface IRedacted
    {
        ExceptionDispatchInfo Original { get; }
    }

    private sealed class RedactedFailure(Exception original)
        : Exception(original is ClientResultException result
            ? $"Response provider request failed (HTTP {result.Status})."
            : "Response provider request failed."), IRedacted
    {
        public ExceptionDispatchInfo Original { get; } = ExceptionDispatchInfo.Capture(original);
    }

    private sealed class RedactedCancellation(OperationCanceledException original)
        : OperationCanceledException("Response provider request cancelled.", original.CancellationToken), IRedacted
    {
        public ExceptionDispatchInfo Original { get; } = ExceptionDispatchInfo.Capture(original);
    }

    private sealed class ErrorBoundary(IChatClient inner, Func<Exception, Exception> translate)
        : DelegatingChatClient(inner)
    {
        public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            try
            {
                return await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception error)
            {
                throw translate(error);
            }
        }

        public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            IAsyncEnumerator<ChatResponseUpdate> updates;
            try
            {
                updates = base.GetStreamingResponseAsync(messages, options, cancellationToken).GetAsyncEnumerator(cancellationToken);
            }
            catch (Exception error)
            {
                throw translate(error);
            }
            try
            {
                while (true)
                {
                    ChatResponseUpdate update;
                    try
                    {
                        if (!await updates.MoveNextAsync().ConfigureAwait(false))
                            yield break;
                        update = updates.Current;
                    }
                    catch (Exception error)
                    {
                        throw translate(error);
                    }
                    yield return update;
                }
            }
            finally
            {
                try
                {
                    await updates.DisposeAsync().ConfigureAwait(false);
                }
                catch (Exception error)
                {
                    throw translate(error);
                }
            }
        }
    }
}
