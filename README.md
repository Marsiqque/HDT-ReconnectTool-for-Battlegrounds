# HDT Reconnect Tool for Battlegrounds

A tiny plugin for [Hearthstone Deck Tracker](https://github.com/HearthSim/Hearthstone-Deck-Tracker) that adds a Hearthstone-styled **RECONNECT** button to the bottom-right corner of the game overlay.

Clicking it briefly closes Hearthstone's connection and triggers the normal in-game reconnect, skipping queued animations.

## Install

<p align="center">
  <a href="https://github.com/Marsiqque/HDT-ReconnectTool-for-Battlegrounds/releases/download/v1.0.0/HDT-ReconnectButton.zip">
    <img alt="Download HDT Reconnect Button" src="https://img.shields.io/badge/DOWNLOAD-HDT--ReconnectButton.zip-D08A28?style=for-the-badge&logo=github&logoColor=white">
  </a>
</p>

1. Click the **DOWNLOAD** button above.
2. In HDT, open **Options → Tracker → Plugins → Plugins Folder**.
3. Extract the downloaded folder there.
4. Restart **Hearthstone Deck Tracker as administrator**.
5. Enable **Reconnect Button** in the plugins list.

The installed file should be here:

```text
%AppData%\HearthstoneDeckTracker\Plugins\HDT-ReconnectButton\HDT-ReconnectButton.dll
```

If the plugin does not appear, open the DLL's **Properties**, click **Unblock**, and restart HDT.

## Use

Start Hearthstone and click **RECONNECT** when you want to trigger a reconnect. HDT must run as administrator because Windows protects TCP connections owned by other processes.

> Reconnecting can fail or take too long, causing a missed turn or loss. Use at your own risk.

<details>
<summary>Build from source</summary>

Requires Windows, .NET Framework 4.7.2 developer tools, and an installed copy of HDT.

```powershell
msbuild .\src\HDT-ReconnectButton\HDT-ReconnectButton.csproj `
  /p:Configuration=Release `
  /p:HdtExe="C:\path\to\HearthstoneDeckTracker.exe"
```

</details>

## License

MIT
