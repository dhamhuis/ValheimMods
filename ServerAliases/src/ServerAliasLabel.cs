namespace ServerAliases;

internal sealed class ServerAliasLabel
{
    private string _originalName;
    private string _lastAlias;

    internal string Update(string displayedName, string alias, bool sameEntry)
    {
        if (alias != null)
        {
            if (_lastAlias == null || !sameEntry || displayedName != _lastAlias)
            {
                _originalName = displayedName;
            }

            _lastAlias = alias;

            return alias;
        }

        string result = sameEntry && _lastAlias != null && displayedName == _lastAlias
            ? _originalName
            : displayedName;
        _originalName = null;
        _lastAlias = null;

        return result;
    }
}