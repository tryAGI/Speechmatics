#nullable enable

using System.Text;

namespace Speechmatics;

/// <summary>
/// Options for <see cref="SpeechmaticsClient.TranscribeAsync"/>.
/// </summary>
public sealed class SpeechmaticsTranscriptionOptions
{
    /// <summary>
    /// Language model to process the audio input, normally specified as an ISO language code.
    /// Null or empty means <c>en</c>.
    /// </summary>
    public string? Language { get; set; } = "en";

    /// <summary>
    /// Specific model to use in transcription (for example <c>enhanced</c> or <c>standard</c>),
    /// sent as <c>transcription_config.model</c>. Null or empty omits it and lets the
    /// service pick its default.
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// File name sent with the audio data. Null or empty means <c>audio.mp3</c>;
    /// the extension also decides the content type of the uploaded part.
    /// </summary>
    public string? FileName { get; set; } = "audio.mp3";

    /// <summary>
    /// When true, speaker diarization is requested
    /// (<c>transcription_config.diarization</c> is <c>speaker</c>) and recognition
    /// alternatives carry speaker labels. When false, no diarization is requested.
    /// </summary>
    public bool Diarize { get; set; }

    /// <summary>
    /// How long to wait between job status polls. Defaults to 2 seconds.
    /// </summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);
}

/// <summary>
/// Result of <see cref="SpeechmaticsClient.TranscribeAsync"/>.
/// </summary>
public sealed class SpeechmaticsTranscriptionResult
{
    /// <summary>
    /// The transcribed text, built from the best alternative of each recognition result.
    /// </summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// The transcription job id.
    /// </summary>
    public string? ResponseId { get; init; }

    /// <summary>
    /// The model that was requested, or the one echoed back in the job configuration.
    /// Null when neither is known.
    /// </summary>
    public string? Model { get; init; }

    /// <summary>
    /// Start of the transcribed audio. Always zero for a batch job.
    /// </summary>
    public TimeSpan? StartTime { get; init; }

    /// <summary>
    /// End of the transcribed audio, from the job duration when the service reports one.
    /// </summary>
    public TimeSpan? EndTime { get; init; }

    /// <summary>
    /// The full transcript response as returned by the service, including per-word
    /// results, alternatives and speaker labels.
    /// </summary>
    public RetrieveTranscriptResponse? RawRepresentation { get; init; }

    /// <summary>
    /// Additional data that does not fit the properties above. Contains the final
    /// <see cref="JobDetails"/> under the <c>job</c> key.
    /// </summary>
    public IDictionary<string, object?> AdditionalProperties { get; } =
        new Dictionary<string, object?>();
}

public partial class SpeechmaticsClient
{
    /// <summary>
    /// Transcribes audio with the Speechmatics batch API: submits a transcription job,
    /// polls it until it completes and returns the transcript.
    /// </summary>
    /// <param name="audioStream">The audio to transcribe. Read to the end, not disposed.</param>
    /// <param name="options">Transcription options, or null for the defaults.</param>
    /// <param name="cancellationToken">The token to cancel the operation with.</param>
    public async Task<SpeechmaticsTranscriptionResult> TranscribeAsync(
        Stream audioStream,
        SpeechmaticsTranscriptionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        _ = audioStream ?? throw new ArgumentNullException(nameof(audioStream));
        options ??= new SpeechmaticsTranscriptionOptions();
        if (options.PollInterval < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options), options.PollInterval, "PollInterval must not be negative.");
        }

        var language = options.Language is { Length: > 0 } lang ? lang : "en";
        var model = options.Model is { Length: > 0 } modelValue ? modelValue : null;
        var fileName = options.FileName is { Length: > 0 } name ? name : "audio.mp3";

        // Typed config: values are escaped by the serializer, and null members are
        // omitted, so the default wire config stays exactly
        // {"type":"transcription","transcription_config":{"language":"en"}}.
        var configJson = new JobConfig
        {
            Type = JobType.Transcription,
            TranscriptionConfig = new TranscriptionConfig
            {
                Language = language,
                Model = model,
                Diarization = options.Diarize
                    ? TranscriptionConfigDiarization.Speaker
                    : null,
            },
        }.ToJson();

        // Read audio into byte array for the generated API
        using var ms = new MemoryStream();
        await audioStream.CopyToAsync(ms, cancellationToken).ConfigureAwait(false);
        var audioBytes = ms.ToArray();

        // Submit job
        var createResponse = await CreateJobsAsync(
            config: configJson,
            dataFile: audioBytes,
            dataFilename: fileName,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var jobId = createResponse.Id;

        // Poll until job completes
        JobDetails job;
        do
        {
            await Task.Delay(options.PollInterval, cancellationToken).ConfigureAwait(false);
            var jobResponse = await GetJobsByJobidAsync(
                jobid: jobId,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            job = jobResponse.Job;
        }
        while (job.Status == JobDetailsStatus.Running);

        if (job.Status != JobDetailsStatus.Done)
        {
            var errorMsg = job.Errors is { Count: > 0 }
                ? string.Join("; ", job.Errors.Select(e => e.Message ?? "unknown"))
                : job.Status.ToValueString();
            throw new InvalidOperationException(
                $"Speechmatics transcription job {jobId} failed: {errorMsg}");
        }

        // Get transcript
        var transcript = await GetJobsByJobidTranscriptAsync(
            jobid: jobId,
            format: GetJobsTranscriptFormat.JsonV2,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        // Build full text from recognition results
        var textBuilder = new StringBuilder();
        if (transcript.Results is { Count: > 0 })
        {
            foreach (var result in transcript.Results)
            {
                if (result.Alternatives is { Count: > 0 })
                {
                    var best = result.Alternatives[0];
                    if (result.Type == RecognitionResultType.Punctuation)
                    {
                        textBuilder.Append(best.Content);
                    }
                    else
                    {
                        if (textBuilder.Length > 0)
                            textBuilder.Append(' ');
                        textBuilder.Append(best.Content);
                    }
                }
            }
        }

        TimeSpan? endTime = job.Duration > 0
            ? TimeSpan.FromSeconds(job.Duration.Value)
            : null;

        var transcriptionResult = new SpeechmaticsTranscriptionResult
        {
            Text = textBuilder.ToString().Trim(),
            RawRepresentation = transcript,
            ResponseId = jobId,
            Model = model ?? job.Config?.TranscriptionConfig?.Model,
            StartTime = TimeSpan.Zero,
            EndTime = endTime,
        };
        transcriptionResult.AdditionalProperties["job"] = job;
        return transcriptionResult;
    }
}
