namespace PassCredentialProvider;

/// <summary>
/// Maps package source URLs to credential-store service keys.
/// A credential stored at https://host covers every feed on that host;
/// one stored at a deeper path wins for feeds under that path.
/// </summary>
internal static class ServiceKey
{
    public static Uri Parse(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new ArgumentException($"Expected an absolute http(s) URL, got '{value}'.");

        return uri;
    }

    /// <summary>scheme://host[:port]/path with no userinfo, query, fragment or trailing slash.</summary>
    public static string Normalize(Uri uri) => Candidates(uri).First();

    /// <summary>Most specific first: the full path, each parent path, then the bare origin.</summary>
    public static IEnumerable<string> Candidates(Uri uri)
    {
        // Authority excludes userinfo and includes the port only when it isn't the default.
        var origin = $"{uri.Scheme}://{uri.Authority}";
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        for (var i = segments.Length; i > 0; i--)
            yield return origin + "/" + string.Join('/', segments, 0, i);

        yield return origin;
    }
}
