using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure;

/// <summary>
/// The HTTP exchange with one panel: sends one call on the client the host's transport provided, with the key as a
/// Bearer token, reads the answer with a deadline and a size limit, and turns every fault into a
/// <see cref="PterodactylApiException"/>. It disposes that client with itself. It decides nothing about what an
/// answer means: that is the job of <see cref="PterodactylApiClient"/>. It logs the call's name, the HTTP status and
/// the kind of a transport fault, and nothing the panel said.
/// </summary>
internal sealed class PterodactylChannel : IDisposable
{
    /// <summary>The most bytes of an answer the client reads; no answer the plugin asks for comes near it.</summary>
    public const int MaxResponseBytes = 4 * 1024 * 1024;

    /// <summary>How long the answer's headers may take to arrive after the request is sent.</summary>
    public static readonly TimeSpan HeadersTimeout = TimeSpan.FromSeconds(60);

    /// <summary>How long reading an answer's body may take, counted from the moment the headers arrived.</summary>
    public static readonly TimeSpan BodyTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The media type the plugin sends and asks the panel to answer in.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>The client from the host's transport; the host owns its connection pool and its TLS settings.</summary>
    private readonly HttpClient _http;

    /// <summary>Where the panel answers and the key the calls are authenticated with.</summary>
    private readonly PterodactylEndpoint _endpoint;

    /// <summary>Sends the requests and reads the answers with a deadline, a size limit and one kind of fault.</summary>
    private readonly PluginHttp _pluginHttp;

    /// <summary>Structured logger; it never receives a key, an e-mail address or a panel sentence.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="PterodactylChannel"/> class.</summary>
    /// <param name="http">The client the host's transport created for this operation; disposed with this one.</param>
    /// <param name="endpoint">Where the panel answers and the key to send.</param>
    /// <param name="pluginHttp">Sends the requests and reads the answers with a deadline and a size limit.</param>
    /// <param name="logger">Structured logger.</param>
    public PterodactylChannel(HttpClient http, PterodactylEndpoint endpoint, PluginHttp pluginHttp, ILogger logger)
    {
        _http = http;
        _endpoint = endpoint;
        _pluginHttp = pluginHttp;
        _logger = logger;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _http.Dispose();
    }

    /// <summary>Sends one call and reads its answer.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The status and body of any answer that is not decided here.</returns>
    /// <exception cref="PterodactylApiException">
    /// The panel could not be reached or answered too slowly, the answer came from another host, is too large, is a
    /// server error, or is HTTP 401 or 403.
    /// </exception>
    public async Task<PterodactylReply> SendAsync(PterodactylCall call, CancellationToken ct)
    {
        using var message = BuildRequest(call);
        int? status = null;
        try
        {
            using var response = await _pluginHttp.SendAsync(_http, message, HeadersTimeout, ct);
            status = (int)response.StatusCode;

            // A redirect to another host must not be followed: its answer is not the panel's, and the key must not be
            // sent there.
            PluginHttp.EnsureFinalHost(response, _endpoint.BaseAddress);
            ThrowForStatus(call, response.StatusCode);

            var bytes = await _pluginHttp.ReadBoundedAsync(response, MaxResponseBytes, BodyTimeout, ct);
            return new PterodactylReply(status.Value, Encoding.UTF8.GetString(bytes));
        }
        catch (PluginHttpException ex)
        {
            throw Failure(call.Operation, status, ex.Fault);
        }
    }

    /// <summary>
    /// Decides the statuses that need no body: HTTP 401 (the key is not accepted), HTTP 403 (the key's owner is not an
    /// administrator or the key lacks the permission) and any server error, which leaves the outcome unknown.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="statusCode">The status of the answer.</param>
    /// <exception cref="PterodactylApiException">The status is 401, 403 or a server error.</exception>
    private void ThrowForStatus(PterodactylCall call, HttpStatusCode statusCode)
    {
        var status = (int)statusCode;
        if (statusCode == HttpStatusCode.Unauthorized)
        {
            _logger.LogWarning("Pterodactyl {Operation} was not authenticated (HTTP {Status}).", call.Operation, status);
            throw new PterodactylApiException(
                call.Operation,
                PterodactylFailureKind.CredentialsRejected,
                status,
                "the panel did not accept the saved Application API key");
        }

        if (statusCode == HttpStatusCode.Forbidden)
        {
            _logger.LogWarning("Pterodactyl {Operation} was forbidden (HTTP {Status}).", call.Operation, status);
            throw new PterodactylApiException(
                call.Operation,
                PterodactylFailureKind.AccessDenied,
                status,
                "the Application API key lacks the permission for this call");
        }

        if (status >= (int)HttpStatusCode.InternalServerError)
        {
            _logger.LogWarning("Pterodactyl {Operation} answered a server error (HTTP {Status}).", call.Operation, status);
            throw new PterodactylApiException(
                call.Operation,
                PterodactylFailureKind.UnexpectedStatus,
                status,
                "the panel answered a server error");
        }
    }

    /// <summary>Builds the request of a call.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The request; the caller disposes it.</returns>
    private HttpRequestMessage BuildRequest(PterodactylCall call)
    {
        var message = new HttpRequestMessage(call.Method, _endpoint.Address(call.Path));
        message.Headers.Authorization = _endpoint.Authorization();
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        if (call.Body is not null)
        {
            message.Content = new StringContent(call.Body.ToJsonString(), Encoding.UTF8, JsonMediaType);
        }

        return message;
    }

    /// <summary>
    /// Turns a fault <see cref="PluginHttp"/> reported into the failure the host retries on. Only the call's name and
    /// the kind of fault are logged, because the text of a transport fault can name the address.
    /// </summary>
    /// <param name="operation">The call's name.</param>
    /// <param name="status">The HTTP status of the answer, or <see langword="null"/> when none had arrived.</param>
    /// <param name="fault">The kind of fault.</param>
    /// <returns>The exception to throw, with no inner exception.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="fault"/> is not a known fault.</exception>
    private PterodactylApiException Failure(string operation, int? status, PluginHttpFault fault)
    {
        _logger.LogWarning("Pterodactyl {Operation} could not get a usable answer ({Fault}).", operation, fault);
        return fault switch
        {
            PluginHttpFault.TooLarge => new PterodactylApiException(
                operation,
                PterodactylFailureKind.ResponseTooLarge,
                status,
                "the answer is too large"),
            PluginHttpFault.UnexpectedHost => new PterodactylApiException(
                operation,
                PterodactylFailureKind.UnexpectedHost,
                status,
                "the answer did not come from the panel's address"),
            PluginHttpFault.Transport => new PterodactylApiException(
                operation,
                PterodactylFailureKind.TransportFailed,
                status,
                "the connection to the panel failed"),
            PluginHttpFault.TimedOut => new PterodactylApiException(
                operation,
                PterodactylFailureKind.TimedOut,
                status,
                "the panel did not answer in time"),
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "Unknown plugin HTTP fault."),
        };
    }
}
