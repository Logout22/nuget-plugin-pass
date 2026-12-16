using NuGet.Protocol.Plugins;

namespace PassCredentialProvider;

internal static class PluginHost
{
    // NuGet closes idle plugins itself; this is only a backstop if it never does.
    static readonly TimeSpan MaxLifetime = TimeSpan.FromMinutes(30);

    public static async Task<int> RunAsync()
    {
        using var cts = new CancellationTokenSource(MaxLifetime);
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

        // Create the store lazily: claims/initialize must not touch gpg.
        var lookup = new Lazy<CredentialLookup>(() => new CredentialLookup(StoreFactory.Create()));

        var handlers = new RequestHandlers();
        handlers.TryAdd(MessageMethod.GetOperationClaims, new GetOperationClaimsHandler());
        handlers.TryAdd(MessageMethod.Initialize, new InitializeHandler());
        handlers.TryAdd(MessageMethod.SetLogLevel, new SetLogLevelHandler());
        handlers.TryAdd(MessageMethod.SetCredentials, new SetCredentialsHandler());
        handlers.TryAdd(MessageMethod.GetAuthenticationCredentials, new GetAuthenticationCredentialsHandler(lookup));

        Log.Info($"Plugin starting ({StoreFactory.Describe()})");

        try
        {
            using var plugin = await PluginFactory
                .CreateFromCurrentProcessAsync(handlers, ConnectionOptions.CreateDefault(), cts.Token)
                .ConfigureAwait(false);

            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            plugin.Closed += (_, _) => closed.TrySetResult();
            plugin.Connection.Faulted += (_, e) => Log.Error($"Connection faulted: {e.Exception}");

            await closed.Task.WaitAsync(cts.Token).ConfigureAwait(false);
            Log.Info("Plugin closed by NuGet");
            return 0;
        }
        catch (OperationCanceledException)
        {
            Log.Info("Plugin stopped (cancelled or lifetime exceeded)");
            return 0;
        }
        catch (Exception ex)
        {
            Log.Error($"Plugin failed: {ex}");
            return 1;
        }
    }
}
