using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Speechmatics.IntegrationTests;

/// <summary>
/// Native transcription surface and its MEAI delegation, against a fake transport.
/// No API key and no network: the handler answers submit, poll and transcript
/// exactly as the batch API shapes them.
/// </summary>
[TestClass]
public class TranscriptionTests
{
    private sealed record RecordedRequest(string Method, string Uri, string Body);

    private sealed class FakeSpeechmaticsHandler(int pollsBeforeDone = 1) : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        private int _polls;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            Requests.Add(new RecordedRequest(
                request.Method.Method, request.RequestUri!.ToString(), body));

            var path = request.RequestUri!.AbsolutePath;
            var json = (request.Method.Method, path) switch
            {
                ("POST", "/v2/jobs") => """{"id":"job-123"}""",
                ("GET", "/v2/jobs/job-123") => ++_polls <= pollsBeforeDone
                    ? JobJson("running")
                    : JobJson("done"),
                ("GET", "/v2/jobs/job-123/transcript") => TranscriptJson,
                _ => throw new InvalidOperationException(
                    $"Unexpected request {request.Method} {request.RequestUri}"),
            };

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };
        }

        private static string JobJson(string status) =>
            "{\"job\":{\"created_at\":\"2026-12-27T00:00:00Z\",\"data_name\":\"audio.mp3\"," +
            "\"duration\":7,\"id\":\"job-123\",\"status\":\"" + status + "\"}}";

        private const string TranscriptJson = """
            {
              "format": "2.9",
              "job": {
                "created_at": "2026-12-27T00:00:00Z",
                "data_name": "audio.mp3",
                "duration": 7,
                "id": "job-123"
              },
              "metadata": {
                "created_at": "2026-12-27T00:00:00Z",
                "type": "transcription"
              },
              "results": [
                {
                  "start_time": 0.1, "end_time": 0.5, "type": "word",
                  "alternatives": [
                    { "content": "Hello", "confidence": 0.99, "language": "en", "speaker": "S1" }
                  ]
                },
                {
                  "start_time": 0.6, "end_time": 1.0, "type": "word",
                  "alternatives": [
                    { "content": "world", "confidence": 0.98, "language": "en", "speaker": "S1" }
                  ]
                },
                {
                  "start_time": 1.0, "end_time": 1.0, "type": "punctuation",
                  "alternatives": [
                    { "content": ".", "confidence": 1.0, "language": "en" }
                  ]
                }
              ]
            }
            """;
    }

    private static SpeechmaticsClient CreateClient(FakeSpeechmaticsHandler handler) =>
        new("test-key", httpClient: new HttpClient(handler));

    private static MemoryStream Audio() => new(Encoding.UTF8.GetBytes("fake-audio"));

    private static JsonDocument ParseConfig(string multipartBody)
    {
        var start = multipartBody.IndexOf("{\"type\"", StringComparison.Ordinal);
        Assert.IsTrue(start >= 0, $"No config JSON in multipart body: {multipartBody}");
        var end = multipartBody.IndexOf("\r\n", start, StringComparison.Ordinal);
        return JsonDocument.Parse(multipartBody[start..end]);
    }

    [TestMethod]
    public async Task TranscribeAsync_SubmitsPollsAndReturnsTranscript()
    {
        var handler = new FakeSpeechmaticsHandler(pollsBeforeDone: 1);
        using var client = CreateClient(handler);
        using var audio = Audio();

        var result = await client.TranscribeAsync(audio, new SpeechmaticsTranscriptionOptions
        {
            Language = "ru",
            Model = "enhanced",
            FileName = "call.wav",
            Diarize = true,
            PollInterval = TimeSpan.Zero,
        });

        Assert.AreEqual("Hello world.", result.Text);
        Assert.AreEqual("job-123", result.ResponseId);
        Assert.AreEqual("enhanced", result.Model);
        Assert.AreEqual(TimeSpan.Zero, result.StartTime);
        Assert.AreEqual(TimeSpan.FromSeconds(7), result.EndTime);
        Assert.IsNotNull(result.RawRepresentation);
        Assert.AreEqual(3, result.RawRepresentation.Results.Count);
        Assert.AreEqual("S1", result.RawRepresentation.Results[0].Alternatives![0].Speaker);
        Assert.IsInstanceOfType<JobDetails>(result.AdditionalProperties["job"]);

        // Submit, one running poll, one done poll, transcript.
        Assert.AreEqual(4, handler.Requests.Count);
        var submit = handler.Requests[0];
        Assert.AreEqual("POST", submit.Method);
        Assert.AreEqual("https://asr.api.speechmatics.com/v2/jobs", submit.Uri);
        StringAssert.Contains(submit.Body, "data_file");
        StringAssert.Contains(submit.Body, "call.wav");
        StringAssert.Contains(submit.Body, "fake-audio");
        using var config = ParseConfig(submit.Body);
        var transcriptionConfig = config.RootElement.GetProperty("transcription_config");
        Assert.AreEqual("transcription", config.RootElement.GetProperty("type").GetString());
        Assert.AreEqual("ru", transcriptionConfig.GetProperty("language").GetString());
        Assert.AreEqual("enhanced", transcriptionConfig.GetProperty("model").GetString());
        Assert.AreEqual("speaker", transcriptionConfig.GetProperty("diarization").GetString());

        Assert.AreEqual("GET", handler.Requests[1].Method);
        Assert.AreEqual("https://asr.api.speechmatics.com/v2/jobs/job-123", handler.Requests[1].Uri);
        Assert.AreEqual(handler.Requests[1].Uri, handler.Requests[2].Uri);
        Assert.AreEqual(
            "https://asr.api.speechmatics.com/v2/jobs/job-123/transcript?format=json-v2",
            handler.Requests[3].Uri);
    }

    [TestMethod]
    public async Task TranscribeAsync_DefaultsKeepThePreviousWireConfig()
    {
        var handler = new FakeSpeechmaticsHandler(pollsBeforeDone: 0);
        using var client = CreateClient(handler);
        using var audio = Audio();

        var result = await client.TranscribeAsync(audio, new SpeechmaticsTranscriptionOptions
        {
            PollInterval = TimeSpan.Zero,
        });

        Assert.AreEqual("Hello world.", result.Text);
        Assert.IsNull(result.Model);
        var submit = handler.Requests[0];
        StringAssert.Contains(submit.Body, "audio.mp3");
        StringAssert.Contains(
            submit.Body,
            """{"type":"transcription","transcription_config":{"language":"en"}}""");
    }

    [TestMethod]
    public async Task TranscribeAsync_EscapesConfigValues()
    {
        var handler = new FakeSpeechmaticsHandler(pollsBeforeDone: 0);
        using var client = CreateClient(handler);
        using var audio = Audio();
        const string language = "en\"},\"evil\":1,\"x\":\"";

        await client.TranscribeAsync(audio, new SpeechmaticsTranscriptionOptions
        {
            Language = language,
            PollInterval = TimeSpan.Zero,
        });

        using var config = ParseConfig(handler.Requests[0].Body);
        Assert.AreEqual(
            language,
            config.RootElement.GetProperty("transcription_config")
                .GetProperty("language").GetString());
        Assert.IsFalse(config.RootElement.TryGetProperty("evil", out _));
    }

    [TestMethod]
    public async Task MeaiClient_DelegatesOnlySpeechLanguage()
    {
        var handler = new FakeSpeechmaticsHandler(pollsBeforeDone: 0);
        using var client = CreateClient(handler);
        ISpeechToTextClient sttClient = client;
        using var audio = Audio();

        var response = await sttClient.GetTextAsync(audio, new SpeechToTextOptions
        {
            SpeechLanguage = "de",
            ModelId = "enhanced",
        });

        Assert.AreEqual("Hello world.", response.Text);
        Assert.AreEqual("job-123", response.ResponseId);
        Assert.AreEqual(TimeSpan.Zero, response.StartTime);
        Assert.AreEqual(TimeSpan.FromSeconds(7), response.EndTime);
        Assert.IsInstanceOfType<RetrieveTranscriptResponse>(response.RawRepresentation);

        var submit = handler.Requests[0];
        StringAssert.Contains(submit.Body, "audio.mp3");
        using var config = ParseConfig(submit.Body);
        var transcriptionConfig = config.RootElement.GetProperty("transcription_config");
        Assert.AreEqual("de", transcriptionConfig.GetProperty("language").GetString());
        Assert.IsFalse(transcriptionConfig.TryGetProperty("model", out _));
        Assert.IsFalse(transcriptionConfig.TryGetProperty("diarization", out _));
    }
}
