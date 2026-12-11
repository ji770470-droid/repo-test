using System;

[Obsolete("This will be removed in the next update. Use SteamLobbyManager instead.")]
public static class SteamManager
{
	public static SteamLobbyManager instance => SteamLobbyManager.instance;
}
