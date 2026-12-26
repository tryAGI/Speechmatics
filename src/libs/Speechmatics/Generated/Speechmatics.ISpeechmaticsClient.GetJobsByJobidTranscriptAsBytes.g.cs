#nullable enable

namespace Speechmatics
{
    public partial interface ISpeechmaticsClient
    {
        /// <summary>
        /// Get the transcript for a transcription job
        /// </summary>
        /// <param name="jobid"></param>
        /// <param name="format"></param>
        /// <param name="wait"></param>
        /// <param name="requestOptions">Per-request overrides such as headers, query parameters, timeout, retries, and response buffering.</param>
        /// <param name="cancellationToken">The token to cancel the operation with</param>
        /// <exception cref="global::Speechmatics.ApiException"></exception>
        /// <remarks>
        /// import { BatchClient } from "@speechmatics/batch-client";<br/>
        /// const client = new BatchClient({ apiKey: "YOUR_API_KEY", appId: "my-app" });<br/>
        /// const transcript = await client.getJobResult("JOB_ID", "text");<br/>
        /// console.log(transcript);
        /// </remarks>
        global::System.Threading.Tasks.Task<byte[]> GetJobsByJobidTranscriptAsBytesAsync(
            string jobid,
            global::Speechmatics.GetJobsTranscriptFormat? format = default,
            int? wait = default,
            global::Speechmatics.AutoSDKRequestOptions? requestOptions = default,
            global::System.Threading.CancellationToken cancellationToken = default);
        /// <summary>
        /// Get the transcript for a transcription job
        /// </summary>
        /// <param name="jobid"></param>
        /// <param name="format"></param>
        /// <param name="wait"></param>
        /// <param name="requestOptions">Per-request overrides such as headers, query parameters, timeout, retries, and response buffering.</param>
        /// <param name="cancellationToken">The token to cancel the operation with</param>
        /// <exception cref="global::Speechmatics.ApiException"></exception>
        /// <remarks>
        /// import { BatchClient } from "@speechmatics/batch-client";<br/>
        /// const client = new BatchClient({ apiKey: "YOUR_API_KEY", appId: "my-app" });<br/>
        /// const transcript = await client.getJobResult("JOB_ID", "text");<br/>
        /// console.log(transcript);
        /// </remarks>
        global::System.Threading.Tasks.Task<global::System.IO.Stream> GetJobsByJobidTranscriptAsBytesAsStreamAsync(
            string jobid,
            global::Speechmatics.GetJobsTranscriptFormat? format = default,
            int? wait = default,
            global::Speechmatics.AutoSDKRequestOptions? requestOptions = default,
            global::System.Threading.CancellationToken cancellationToken = default);
        /// <summary>
        /// Get the transcript for a transcription job
        /// </summary>
        /// <param name="jobid"></param>
        /// <param name="format"></param>
        /// <param name="wait"></param>
        /// <returns>The response metadata and an unbuffered body stream. The caller must dispose Body to release the HTTP response.</returns>
        /// <param name="requestOptions">Per-request overrides such as headers, query parameters, timeout, retries, and response buffering.</param>
        /// <param name="cancellationToken">The token to cancel the operation with</param>
        /// <exception cref="global::Speechmatics.ApiException"></exception>
        /// <remarks>
        /// import { BatchClient } from "@speechmatics/batch-client";<br/>
        /// const client = new BatchClient({ apiKey: "YOUR_API_KEY", appId: "my-app" });<br/>
        /// const transcript = await client.getJobResult("JOB_ID", "text");<br/>
        /// console.log(transcript);
        /// </remarks>
        global::System.Threading.Tasks.Task<global::Speechmatics.AutoSDKHttpResponse<global::System.IO.Stream>> GetJobsByJobidTranscriptAsBytesAsStreamAsResponseAsync(
            string jobid,
            global::Speechmatics.GetJobsTranscriptFormat? format = default,
            int? wait = default,
            global::Speechmatics.AutoSDKRequestOptions? requestOptions = default,
            global::System.Threading.CancellationToken cancellationToken = default);
        /// <summary>
        /// Get the transcript for a transcription job
        /// </summary>
        /// <param name="jobid"></param>
        /// <param name="format"></param>
        /// <param name="wait"></param>
        /// <param name="destination">The buffer writer the response body is written to without materializing a byte array.</param>
        /// <param name="requestOptions">Per-request overrides such as headers, query parameters, timeout, retries, and response buffering.</param>
        /// <param name="cancellationToken">The token to cancel the operation with</param>
        /// <returns>The number of bytes written to <paramref name="destination"/>.</returns>
        /// <exception cref="global::Speechmatics.ApiException"></exception>
        global::System.Threading.Tasks.Task<long> GetJobsByJobidTranscriptAsBytesWriteToAsync(
            string jobid,
            global::System.Buffers.IBufferWriter<byte> destination,
            global::Speechmatics.GetJobsTranscriptFormat? format = default,
            int? wait = default,
            global::Speechmatics.AutoSDKRequestOptions? requestOptions = default,
            global::System.Threading.CancellationToken cancellationToken = default);
        /// <summary>
        /// Get the transcript for a transcription job
        /// </summary>
        /// <param name="jobid"></param>
        /// <param name="format"></param>
        /// <param name="wait"></param>
        /// <param name="requestOptions">Per-request overrides such as headers, query parameters, timeout, retries, and response buffering.</param>
        /// <param name="cancellationToken">The token to cancel the operation with</param>
        /// <exception cref="global::Speechmatics.ApiException"></exception>
        /// <remarks>
        /// import { BatchClient } from "@speechmatics/batch-client";<br/>
        /// const client = new BatchClient({ apiKey: "YOUR_API_KEY", appId: "my-app" });<br/>
        /// const transcript = await client.getJobResult("JOB_ID", "text");<br/>
        /// console.log(transcript);
        /// </remarks>
        global::System.Threading.Tasks.Task<global::Speechmatics.AutoSDKHttpResponse<byte[]>> GetJobsByJobidTranscriptAsBytesAsResponseAsync(
            string jobid,
            global::Speechmatics.GetJobsTranscriptFormat? format = default,
            int? wait = default,
            global::Speechmatics.AutoSDKRequestOptions? requestOptions = default,
            global::System.Threading.CancellationToken cancellationToken = default);
    }
}