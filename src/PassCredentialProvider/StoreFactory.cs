using GitCredentialManager;

namespace PassCredentialProvider;

internal static class StoreFactory
{
    const string StoreVariable = "GCM_CREDENTIAL_STORE";
    const string NamespaceVariable = "NUGET_PASS_NAMESPACE";
    const string DefaultNamespace = "nuget";

    public static string Namespace =>
        Environment.GetEnvironmentVariable(NamespaceVariable) is { Length: > 0 } ns ? ns : DefaultNamespace;

    public static ICredentialStore Create()
    {
        ApplyDefaultStore();
        return CredentialManager.Create(Namespace);
    }

    public static string Describe()
    {
        ApplyDefaultStore();
        var store = Environment.GetEnvironmentVariable(StoreVariable) ?? "(GCM platform default)";
        return $"{StoreVariable}={store}, namespace={Namespace}";
    }

    /// <summary>
    /// This provider is mainly for pass, so default to GCM's gpg store on Linux and macOS.
    /// An explicit GCM_CREDENTIAL_STORE always wins. On Windows, GCM's own default applies.
    /// Note: because this sets the environment variable, it takes precedence over
    /// git's credential.credentialStore setting for this process.
    /// </summary>
    static void ApplyDefaultStore()
    {
        if (OperatingSystem.IsWindows())
            return;

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(StoreVariable)))
            Environment.SetEnvironmentVariable(StoreVariable, "gpg");
    }
}
