using NuGet.Protocol.Plugins;

namespace PassCredentialProvider;

internal abstract class RequestHandler<TRequest, TResponse> : IRequestHandler
    where TRequest : class
    where TResponse : class
{
    public CancellationToken CancellationToken => CancellationToken.None;

    public async Task HandleResponseAsync(
        IConnection connection, Message message, IResponseHandler responseHandler, CancellationToken cancellationToken)
    {
        var request = MessageUtilities.DeserializePayload<TRequest>(message)
            ?? throw new InvalidOperationException($"{message.Method} request without a payload.");
        var response = await HandleAsync(request, cancellationToken).ConfigureAwait(false);
        await responseHandler.SendResponseAsync(message, response, cancellationToken).ConfigureAwait(false);
    }

    protected abstract Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

internal sealed class GetOperationClaimsHandler : RequestHandler<GetOperationClaimsRequest, GetOperationClaimsResponse>
{
    protected override Task<GetOperationClaimsResponse> HandleAsync(GetOperationClaimsRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new GetOperationClaimsResponse(new List<OperationClaim> { OperationClaim.Authentication }));
}

internal sealed class InitializeHandler : RequestHandler<InitializeRequest, InitializeResponse>
{
    protected override Task<InitializeResponse> HandleAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        Log.Info($"Initialize: client {request.ClientVersion}, culture {request.Culture}");
        return Task.FromResult(new InitializeResponse(MessageResponseCode.Success));
    }
}

internal sealed class SetLogLevelHandler : RequestHandler<SetLogLevelRequest, SetLogLevelResponse>
{
    protected override Task<SetLogLevelResponse> HandleAsync(SetLogLevelRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new SetLogLevelResponse(MessageResponseCode.Success));
}

internal sealed class SetCredentialsHandler : RequestHandler<SetCredentialsRequest, SetCredentialsResponse>
{
    // NuGet pushes proxy/feed credentials it already has; nothing to do with them.
    protected override Task<SetCredentialsResponse> HandleAsync(SetCredentialsRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new SetCredentialsResponse(MessageResponseCode.Success));
}

internal sealed class GetAuthenticationCredentialsHandler(Lazy<CredentialLookup> lookup)
    : RequestHandler<GetAuthenticationCredentialsRequest, GetAuthenticationCredentialsResponse>
{
    protected override Task<GetAuthenticationCredentialsResponse> HandleAsync(
        GetAuthenticationCredentialsRequest request, CancellationToken cancellationToken)
    {
        var uri = request.Uri;

        if (request.IsRetry)
        {
            // The server rejected what we returned. Returning it again would just loop,
            // so step aside and let NuGet try other providers or fail with a clear 401.
            Log.Info($"Retry for {uri}: stored credential was rejected, declining.");
            return Respond(NotFound("Stored credential was rejected by the server."));
        }

        try
        {
            var match = lookup.Value.Find(uri);
            if (match is null)
            {
                Log.Info($"No credential for {uri}");
                return Respond(NotFound($"No stored credential for {uri}"));
            }

            Log.Info($"Matched {uri} -> {match.Service} as '{match.Credential.Account}'");
            return Respond(new GetAuthenticationCredentialsResponse(
                match.Credential.Account,
                match.Credential.Password,
                message: null,
                authenticationTypes: new List<string> { "Basic" },
                responseCode: MessageResponseCode.Success));
        }
        catch (Exception ex)
        {
            Log.Error($"Lookup failed for {uri}: {ex}");
            return Respond(new GetAuthenticationCredentialsResponse(
                null, null, ex.Message, null, MessageResponseCode.Error));
        }
    }

    static GetAuthenticationCredentialsResponse NotFound(string message) =>
        new(null, null, message, null, MessageResponseCode.NotFound);

    static Task<GetAuthenticationCredentialsResponse> Respond(GetAuthenticationCredentialsResponse response) =>
        Task.FromResult(response);
}
