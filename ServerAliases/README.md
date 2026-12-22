# ServerAliases

Give your dedicated server favorites easy-to-recognize names. ServerAliases labels matching entries in Valheim's **Join Game** list and leaves the game's connection data unchanged.

## Edit aliases in game

Select a dedicated server in **Join Game** and use the **Edit Alias** button above **Back**, or press **F2**, to open the alias editor. Editing is unavailable on the Community tab. The dialog title shows the server address, and the current alias is prefilled; select **Save** to update it, or clear the field to remove it. Cancel or press **Escape** to leave it unchanged. Editing an alias does not add a server or change its address.

The editor shortcut can be changed in `BepInEx/config/hoose.valheim.serveraliases.cfg` under `[Editor]` → `Open editor key`.

## Configure aliases manually

You can also edit `Server mappings` in the `[Aliases]` section of the same configuration file. Add one `host:port=alias` mapping per server, separated by semicolons:

```ini
[Aliases]
Server mappings = 127.0.0.1:2456=Home Server;example.com:2456=Friends
```

IPv6 addresses can be bracketed, for example `[2001:db8::1]:2456=North Server`. Host matching ignores case and a trailing DNS dot. Aliases cannot contain semicolons. Manual config edits take effect after restarting Valheim.

Matching rows display the alias; unmatched servers keep Valheim's original label. Aliases are stored in the local BepInEx configuration and are not part of Valheim's cloud-synced favorites.

## Build and deploy

See the [development guide](../docs/Development.md) for build and deployment commands. The project defaults to the `Valheim Mod Building` r2modman profile.

If you enjoy these mods and would ever like to support my work, [I'm on Ko-fi](https://ko-fi.com/hoose_builds). Thanks for using them!

[Project and support](https://github.com/dhamhuis/ValheimMods)