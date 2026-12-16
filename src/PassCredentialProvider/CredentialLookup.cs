using GitCredentialManager;

namespace PassCredentialProvider;

internal sealed record CredentialMatch(string Service, ICredential Credential);

internal sealed class CredentialLookup(ICredentialStore store)
{
    public CredentialMatch? Find(Uri uri)
    {
        // https://alice@host/feed pins the account; otherwise any account for the service matches.
        var account = AccountFromUri(uri);

        foreach (var service in ServiceKey.Candidates(uri))
        {
            var credential = store.Get(service, account);
            if (credential is not null)
                return new CredentialMatch(service, credential);
        }

        return null;
    }

    static string? AccountFromUri(Uri uri) =>
        string.IsNullOrEmpty(uri.UserInfo)
            ? null
            : Uri.UnescapeDataString(uri.UserInfo.Split(':')[0]);
}
