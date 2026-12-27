#nullable enable

using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Speechmatics;

public partial class SpeechmaticsClient : ISpeechToTextClient
{
    private SpeechToTextClientMetadata? _speechMetadata;

    /// <inheritdoc />
    object? ISpeechToTextClient.GetService(Type serviceType, object? serviceKey) =>
        serviceType is null ? throw new ArgumentNullException(nameof(serviceType)) :
        serviceKey is not null ? null :
        serviceType == typeof(SpeechToTextClientMetadata) ? (_speechMetadata ??= new("speechmatics", new Uri(DefaultBaseUrl))) :
        serviceType.IsInstanceOfType(this) ? this :
        null;

    /// <inheritdoc />
    async Task<SpeechToTextResponse> ISpeechToTextClient.GetTextAsync(
        Stream audioSpeechStream,
        SpeechToTextOptions? options,
        CancellationToken cancellationToken)
    {
        // Only SpeechLanguage maps onto the native surface; model, file name and
        // diarization stay at their native defaults, as before.
        var result = await TranscribeAsync(
            audioSpeechStream,
            new SpeechmaticsTranscriptionOptions
            {
                Language = options?.SpeechLanguage,
            },
            cancellationToken).ConfigureAwait(false);

        return new SpeechToTextResponse(result.Text)
        {
            RawRepresentation = result.RawRepresentation,
            ResponseId = result.ResponseId,
            StartTime = result.StartTime,
            EndTime = result.EndTime,
        };
    }

    /// <inheritdoc />
    async IAsyncEnumerable<SpeechToTextResponseUpdate> ISpeechToTextClient.GetStreamingTextAsync(
        Stream audioSpeechStream,
        SpeechToTextOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // Speechmatics batch API doesn't have streaming REST — use non-streaming path
        var response = await ((ISpeechToTextClient)this).GetTextAsync(
            audioSpeechStream, options, cancellationToken).ConfigureAwait(false);

        yield return new SpeechToTextResponseUpdate
        {
            Kind = SpeechToTextResponseUpdateKind.SessionOpen,
            ResponseId = response.ResponseId,
        };

        yield return new SpeechToTextResponseUpdate(response.Text)
        {
            Kind = SpeechToTextResponseUpdateKind.TextUpdated,
            ResponseId = response.ResponseId,
            StartTime = response.StartTime,
            EndTime = response.EndTime,
            RawRepresentation = response.RawRepresentation,
        };

        yield return new SpeechToTextResponseUpdate
        {
            Kind = SpeechToTextResponseUpdateKind.SessionClose,
            ResponseId = response.ResponseId,
        };
    }

    /// <summary>
    /// Converts the ApiKeyInHeader auth to Bearer auth.
    /// The generated constructor uses ApiKeyInHeader, but Speechmatics expects Bearer token.
    /// </summary>
    partial void Authorized(System.Net.Http.HttpClient client)
    {
        var apiKey = Authorizations.FirstOrDefault()?.Value;
        if (apiKey is { Length: > 0 })
        {
            AuthorizeUsingBearer(apiKey);
        }
    }
}
