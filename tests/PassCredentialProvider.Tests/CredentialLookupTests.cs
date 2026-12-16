using GitCredentialManager;

namespace PassCredentialProvider.Tests;

public class CredentialLookupTests
{
    [Fact]
    public void Origin_credential_covers_any_feed_on_host()
    {
        var store = new FakeStore().With("https://pkgs.example.com", "bob", "s3cret");

        var match = new CredentialLookup(store).Find(new Uri("https://pkgs.example.com/team/v3/index.json"));

        Assert.NotNull(match);
        Assert.Equal("https://pkgs.example.com", match.Service);
        Assert.Equal("bob", match.Credential.Account);
        Assert.Equal("s3cret", match.Credential.Password);
    }

    [Fact]
    public void Most_specific_path_wins()
    {
        var store = new FakeStore()
            .With("https://pkgs.example.com", "bob", "host-wide")
            .With("https://pkgs.example.com/team", "ci", "team-only");

        var match = new CredentialLookup(store).Find(new Uri("https://pkgs.example.com/team/v3/index.json"));

        Assert.Equal("ci", match!.Credential.Account);
    }

    [Fact]
    public void Username_in_url_selects_that_account()
    {
        var store = new FakeStore()
            .With("https://pkgs.example.com", "bob", "b")
            .With("https://pkgs.example.com", "alice", "a");

        var match = new CredentialLookup(store).Find(new Uri("https://alice@pkgs.example.com/v3/index.json"));

        Assert.Equal("alice", match!.Credential.Account);
    }

    [Fact]
    public void Other_hosts_do_not_match()
    {
        var store = new FakeStore().With("https://pkgs.example.com", "bob", "s3cret");

        Assert.Null(new CredentialLookup(store).Find(new Uri("https://pkgs.example.org/v3/index.json")));
    }

    sealed class FakeStore : ICredentialStore
    {
        readonly List<(string Service, string Account, string Secret)> items = [];

        public FakeStore With(string service, string account, string secret)
        {
            AddOrUpdate(service, account, secret);
            return this;
        }

        public IList<string> GetAccounts(string service) =>
            items.Where(i => i.Service == service).Select(i => i.Account).ToList();

        public ICredential Get(string service, string account) =>
            items.Where(i => i.Service == service && (account is null || i.Account == account))
                 .Select(i => (ICredential)new FakeCredential(i.Account, i.Secret))
                 .FirstOrDefault()!;

        public void AddOrUpdate(string service, string account, string secret)
        {
            Remove(service, account);
            items.Add((service, account, secret));
        }

        public bool Remove(string service, string account) =>
            items.RemoveAll(i => i.Service == service && i.Account == account) > 0;
    }

    sealed record FakeCredential(string Account, string Password) : ICredential;
}
