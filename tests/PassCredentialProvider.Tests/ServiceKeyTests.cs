namespace PassCredentialProvider.Tests;

public class ServiceKeyTests
{
    [Fact]
    public void Candidates_go_from_full_path_to_origin()
    {
        var uri = new Uri("https://nuget.pkg.github.com/acme/index.json");

        Assert.Equal(
            new[]
            {
                "https://nuget.pkg.github.com/acme/index.json",
                "https://nuget.pkg.github.com/acme",
                "https://nuget.pkg.github.com",
            },
            ServiceKey.Candidates(uri));
    }

    [Theory]
    [InlineData("https://alice@Example.COM/feed/index.json?x=1#frag", "https://example.com/feed/index.json")]
    [InlineData("https://example.com/feed/", "https://example.com/feed")]
    [InlineData("https://example.com/", "https://example.com")]
    [InlineData("https://example.com:443/v3", "https://example.com/v3")]
    [InlineData("http://localhost:5555/v3/index.json", "http://localhost:5555/v3/index.json")]
    public void Normalize_strips_noise_but_keeps_meaningful_parts(string input, string expected) =>
        Assert.Equal(expected, ServiceKey.Normalize(ServiceKey.Parse(input)));

    [Theory]
    [InlineData("example.com/feed")]
    [InlineData("/home/me/feed")]
    [InlineData("ftp://example.com/feed")]
    public void Parse_rejects_non_http_urls(string input) =>
        Assert.Throws<ArgumentException>(() => ServiceKey.Parse(input));
}
