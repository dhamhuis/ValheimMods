using System;
using System.Collections.Generic;
using System.Globalization;

namespace ServerAliases;

internal static class ServerAliasMap
{
    internal static Dictionary<string, string> Parse(string configuredAliases, Action<string> logWarning)
    {
        if (logWarning == null)
        {
            throw new ArgumentNullException(nameof(logWarning));
        }

        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(configuredAliases))
        {
            return aliases;
        }

        string[] entries = configuredAliases.Split(';');

        for (int index = 0; index < entries.Length; index++)
        {
            string entry = entries[index].Trim();

            if (entry.Length == 0)
            {
                continue;
            }

            int separator = entry.IndexOf('=');

            if (separator <= 0 || separator == entry.Length - 1)
            {
                logWarning($"Ignoring server alias entry {index + 1}: expected host:port=alias.");

                continue;
            }

            string endpoint = entry.Substring(0, separator).Trim();
            string alias = entry.Substring(separator + 1).Trim();

            if (!TryParseEndpoint(endpoint, out string key) || !IsValidAlias(alias))
            {
                logWarning($"Ignoring server alias entry {index + 1}: invalid endpoint or alias.");

                continue;
            }

            if (aliases.ContainsKey(key))
            {
                logWarning($"Ignoring duplicate server alias entry {index + 1}.");

                continue;
            }

            aliases.Add(key, alias);
        }

        return aliases;
    }

    internal static bool TryCreateKey(string host, ushort port, out string key)
    {
        key = null;

        if (port == 0 || string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        string normalizedHost = NormalizeHost(host);

        if (normalizedHost.Length == 0)
        {
            return false;
        }

        foreach (char character in normalizedHost)
        {
            if (char.IsWhiteSpace(character) || char.IsControl(character) || character == ';' || character == '=')
            {
                return false;
            }
        }

        key = normalizedHost + ":" + port.ToString(CultureInfo.InvariantCulture);

        return true;
    }

    internal static bool TrySetAlias(
        Dictionary<string, string> aliases,
        string host,
        ushort port,
        string alias,
        out string error)
    {
        if (aliases == null)
        {
            throw new ArgumentNullException(nameof(aliases));
        }

        if (!TryCreateKey(host, port, out string key))
        {
            error = "The selected server address is invalid.";

            return false;
        }

        string normalizedAlias = alias?.Trim();

        if (!IsValidAlias(normalizedAlias))
        {
            error = "Enter an alias without semicolons or control characters.";

            return false;
        }

        aliases[key] = normalizedAlias;
        error = null;

        return true;
    }

    internal static bool TryRemoveAlias(Dictionary<string, string> aliases, string host, ushort port)
    {
        if (aliases == null)
        {
            throw new ArgumentNullException(nameof(aliases));
        }

        if (!TryCreateKey(host, port, out string key))
        {
            return false;
        }

        aliases.Remove(key);

        return true;
    }

    internal static string FormatEndpoint(string host, ushort port)
    {
        string normalizedHost = NormalizeHost(host);
        string formattedHost = normalizedHost.IndexOf(':') >= 0
            ? "[" + normalizedHost + "]"
            : normalizedHost;

        return formattedHost + ":" + port.ToString(CultureInfo.InvariantCulture);
    }

    internal static string Serialize(Dictionary<string, string> aliases)
    {
        if (aliases == null)
        {
            throw new ArgumentNullException(nameof(aliases));
        }

        var entries = new List<KeyValuePair<string, string>>(aliases);
        entries.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Key, right.Key));
        var serializedEntries = new string[entries.Count];

        for (int index = 0; index < entries.Count; index++)
        {
            string key = entries[index].Key;
            int separator = key.LastIndexOf(':');

            if (separator <= 0 || separator == key.Length - 1)
            {
                throw new InvalidOperationException("Cannot serialize a server alias with an invalid endpoint key.");
            }

            string host = key.Substring(0, separator);
            string port = key.Substring(separator + 1);
            string formattedHost = host.IndexOf(':') >= 0 ? "[" + host + "]" : host;
            serializedEntries[index] = formattedHost + ":" + port + "=" + entries[index].Value;
        }

        return string.Join(";", serializedEntries);
    }

    private static bool TryParseEndpoint(string endpoint, out string key)
    {
        key = null;
        int separator = endpoint.LastIndexOf(':');

        if (separator <= 0 || separator == endpoint.Length - 1)
        {
            return false;
        }

        string host = endpoint.Substring(0, separator).Trim();
        string portText = endpoint.Substring(separator + 1).Trim();

        if (host.StartsWith("[", StringComparison.Ordinal) != host.EndsWith("]", StringComparison.Ordinal)
            || !ushort.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out ushort port))
        {
            return false;
        }

        return TryCreateKey(host, port, out key);
    }

    private static bool IsValidAlias(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias))
        {
            return false;
        }

        foreach (char character in alias)
        {
            if (char.IsControl(character) || character == ';')
            {
                return false;
            }
        }

        return true;
    }

    private static string NormalizeHost(string host)
    {
        string normalizedHost = host.Trim();

        if (normalizedHost.StartsWith("[", StringComparison.Ordinal)
            && normalizedHost.EndsWith("]", StringComparison.Ordinal))
        {
            normalizedHost = normalizedHost.Substring(1, normalizedHost.Length - 2);
        }

        return normalizedHost.TrimEnd('.');
    }
}