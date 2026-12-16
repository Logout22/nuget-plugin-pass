using System.Text;

namespace PassCredentialProvider;

internal static class Cli
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length > 0 && IsPluginSwitch(args[0]))
            return await PluginHost.RunAsync().ConfigureAwait(false);

        try
        {
            return args switch
            {
                ["add", var url, var user] => Add(url, user),
                ["get", var url] => Get(url, showPassword: false),
                ["get", var url, "--show-password"] => Get(url, showPassword: true),
                ["remove", var url, var user] => Remove(url, user),
                _ => Usage(),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 1;
        }
    }

    static bool IsPluginSwitch(string arg) =>
        arg.Equals("-Plugin", StringComparison.OrdinalIgnoreCase) ||
        arg.Equals("--plugin", StringComparison.OrdinalIgnoreCase) ||
        arg.Equals("-p", StringComparison.OrdinalIgnoreCase);

    static int Add(string url, string user)
    {
        var service = ServiceKey.Normalize(ServiceKey.Parse(url));
        var secret = ReadSecret($"Password or token for {user} at {service}: ");
        if (secret.Length == 0)
        {
            Console.Error.WriteLine("Empty secret, nothing stored.");
            return 1;
        }

        StoreFactory.Create().AddOrUpdate(service, user, secret);
        Console.WriteLine($"Stored '{user}' for {service}");
        return 0;
    }

    static int Get(string url, bool showPassword)
    {
        var uri = ServiceKey.Parse(url);
        var match = new CredentialLookup(StoreFactory.Create()).Find(uri);

        if (match is null)
        {
            Console.WriteLine("No credential found. Looked up, in order:");
            foreach (var candidate in ServiceKey.Candidates(uri))
                Console.WriteLine($"  {candidate}");
            return 1;
        }

        Console.WriteLine($"service:  {match.Service}");
        Console.WriteLine($"username: {match.Credential.Account}");
        if (showPassword)
            Console.WriteLine($"password: {match.Credential.Password}");
        return 0;
    }

    static int Remove(string url, string user)
    {
        var service = ServiceKey.Normalize(ServiceKey.Parse(url));
        var removed = StoreFactory.Create().Remove(service, user);
        Console.WriteLine(removed ? $"Removed '{user}' for {service}" : $"Nothing stored for '{user}' at {service}");
        return removed ? 0 : 1;
    }

    static string ReadSecret(string prompt)
    {
        // Allows: echo "$TOKEN" | nuget-plugin-pass add <url> <user>
        if (Console.IsInputRedirected)
            return Console.In.ReadLine()?.Trim() ?? "";

        Console.Error.Write(prompt);
        var secret = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (secret.Length > 0)
                    secret.Length--;
                continue;
            }
            if (!char.IsControl(key.KeyChar))
                secret.Append(key.KeyChar);
        }
        Console.Error.WriteLine();
        return secret.ToString();
    }

    static int Usage()
    {
        Console.Error.WriteLine("""
            nuget-plugin-pass: NuGet credential provider backed by pass / Git Credential Manager stores

            Usage:
              nuget-plugin-pass add <source-url> <username>     store a credential (secret from prompt or stdin)
              nuget-plugin-pass get <source-url> [--show-password]
                                                                show which stored credential a feed resolves to
              nuget-plugin-pass remove <source-url> <username>  delete a stored credential
              nuget-plugin-pass -Plugin                         plugin mode (run by NuGet, not by you)

            A credential stored at https://host covers every feed on that host; a deeper
            path takes precedence for feeds under it.
            """);
        Console.Error.WriteLine($"Store: {StoreFactory.Describe()}");
        return 2;
    }
}
