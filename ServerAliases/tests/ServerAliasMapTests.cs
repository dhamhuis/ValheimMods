using System;
using System.Collections.Generic;
using ValheimMods.Testing;

namespace ServerAliases.Tests;

internal static class ServerAliasMapTests
{
    internal static void Run(TestRunner runner)
    {
        runner.Run(ParsesAliasesAndNormalizesHosts);
        runner.Run(ParsesBracketedIpv6Addresses);
        runner.Run(IgnoresInvalidAndDuplicateEntries);
        runner.Run(EditsSerializesAndRemovesAliases);
    }

    private static void ParsesAliasesAndNormalizesHosts(Action<bool, string> check)
    {
        var warnings = new List<string>();
        Dictionary<string, string> aliases = ServerAliasMap.Parse(
            "example.com.:2456=Home Server;127.0.0.1:2457=Friends=Group",
            warnings.Add);

        check(ServerAliasMap.TryCreateKey("EXAMPLE.COM", 2456, out string homeKey), "Could not normalize hostname.");
        check(aliases.TryGetValue(homeKey, out string homeAlias) && homeAlias == "Home Server", "Hostname alias was not parsed.");
        check(ServerAliasMap.TryCreateKey("127.0.0.1", 2457, out string friendsKey), "Could not create IPv4 key.");
        check(aliases.TryGetValue(friendsKey, out string friendsAlias) && friendsAlias == "Friends=Group", "Alias text after the first equals sign was lost.");
        check(warnings.Count == 0, "Valid aliases produced warnings.");
    }

    private static void ParsesBracketedIpv6Addresses(Action<bool, string> check)
    {
        var warnings = new List<string>();
        Dictionary<string, string> aliases = ServerAliasMap.Parse("[2001:db8::1]:2456=North Server", warnings.Add);

        check(ServerAliasMap.TryCreateKey("2001:DB8::1", 2456, out string key), "Could not create IPv6 key.");
        check(aliases.TryGetValue(key, out string alias) && alias == "North Server", "Bracketed IPv6 alias did not match.");
        check(ServerAliasMap.FormatEndpoint("2001:db8::1", 2456) == "[2001:db8::1]:2456", "IPv6 endpoint was not formatted with brackets.");
        check(warnings.Count == 0, "Valid IPv6 alias produced warnings.");
    }

    private static void IgnoresInvalidAndDuplicateEntries(Action<bool, string> check)
    {
        var warnings = new List<string>();
        Dictionary<string, string> aliases = ServerAliasMap.Parse(
            "missing separator;example.com:0=Invalid;example.com:2456=First;EXAMPLE.COM.:2456=Second",
            warnings.Add);

        check(ServerAliasMap.TryCreateKey("example.com", 2456, out string key), "Could not create duplicate test key.");
        check(aliases.TryGetValue(key, out string alias) && alias == "First", "Invalid or duplicate entries replaced a valid alias.");
        check(warnings.Count == 3, "Invalid and duplicate entries were not all reported.");
        check(!ServerAliasMap.TryCreateKey("example.com", 0, out _), "Port zero was accepted.");
    }

    private static void EditsSerializesAndRemovesAliases(Action<bool, string> check)
    {
        Dictionary<string, string> aliases = ServerAliasMap.Parse(
            "example.com:2456=Old Name;[2001:db8::1]:2457=North Server",
            _ => { });

        check(ServerAliasMap.TrySetAlias(aliases, "EXAMPLE.COM.", 2456, " New Home ", out string error), error);
        check(!ServerAliasMap.TrySetAlias(aliases, "example.com", 2456, "Invalid;Alias", out _), "Semicolon was accepted in an alias.");

        string serialized = ServerAliasMap.Serialize(aliases);
        Dictionary<string, string> reloaded = ServerAliasMap.Parse(serialized, _ => { });
        check(ServerAliasMap.TryCreateKey("example.com", 2456, out string homeKey), "Could not create edited alias key.");
        check(reloaded.TryGetValue(homeKey, out string homeAlias) && homeAlias == "New Home", "Edited alias did not survive serialization.");
        check(ServerAliasMap.TryCreateKey("2001:db8::1", 2457, out string northKey), "Could not create existing IPv6 alias key.");
        check(reloaded.TryGetValue(northKey, out string northAlias) && northAlias == "North Server", "Serializing an edit lost an existing alias.");
        check(ServerAliasMap.TryRemoveAlias(reloaded, "example.com", 2456), "Could not remove an alias.");
        check(ServerAliasMap.Serialize(reloaded) == "[2001:db8::1]:2457=North Server", "Removed alias remained in the serialized mappings.");
    }
}