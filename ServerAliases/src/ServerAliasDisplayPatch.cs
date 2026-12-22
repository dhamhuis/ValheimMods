using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;

namespace ServerAliases;

[HarmonyPatch(typeof(ServerListElement), nameof(ServerListElement.UpdateDisplayData))]
internal static class ServerAliasDisplayPatch
{
    private static FieldInfo _serverNameField;
    private static bool _missingServerNameReported;
    private static readonly ConditionalWeakTable<ServerListElement, RowState> _rowStates = new ConditionalWeakTable<ServerListElement, RowState>();

    internal static bool TryInitialize(out string error)
    {
        _serverNameField = typeof(ServerListElement).GetField("m_serverName", BindingFlags.Instance | BindingFlags.NonPublic);

        if (_serverNameField == null || _serverNameField.FieldType != typeof(TMP_Text))
        {
            error = "Could not find the expected private TMP_Text field ServerListElement.m_serverName.";

            return false;
        }

        error = null;

        return true;
    }

    [HarmonyPostfix]
    private static void AfterDisplay(ServerListElement __instance, ref ServerListEntryData serverEntry)
    {
        string alias = null;

        if (serverEntry.m_joinData.m_type == ServerJoinDataType.Dedicated)
        {
            ServerJoinDataDedicated dedicated = serverEntry.m_joinData.Dedicated;

            if (ServerAliasMap.TryCreateKey(dedicated.m_host, dedicated.m_port, out string key))
            {
                ServerAliasesPlugin.Aliases.TryGetValue(key, out alias);
            }
        }

        if (alias == null && !_rowStates.TryGetValue(__instance, out _))
        {
            return;
        }

        TMP_Text serverName = _serverNameField.GetValue(__instance) as TMP_Text;

        if (serverName == null)
        {
            if (!_missingServerNameReported)
            {
                ServerAliasesPlugin.Log.LogWarning("A server row had no name label; its alias was not displayed.");
                _missingServerNameReported = true;
            }

            return;
        }

        RowState state = _rowStates.GetOrCreateValue(__instance);
        bool sameEntry = state.HasEntry && state.Entry.Equals(ref serverEntry);
        string displayName = state.Label.Update(serverName.text, alias, sameEntry);

        if (serverName.text != displayName)
        {
            serverName.text = displayName;
        }

        if (alias == null)
        {
            _rowStates.Remove(__instance);
        }
        else
        {
            state.Entry = serverEntry;
            state.HasEntry = true;
        }
    }

    private sealed class RowState
    {
        public RowState()
        {
            Label = new ServerAliasLabel();
        }

        internal ServerListEntryData Entry { get; set; }

        internal bool HasEntry { get; set; }

        internal ServerAliasLabel Label { get; }
    }
}