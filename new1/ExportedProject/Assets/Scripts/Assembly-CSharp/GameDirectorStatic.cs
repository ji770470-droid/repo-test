using UnityEngine;

public static class GameDirectorStatic
{
	public static bool CatchCutscenePlayed;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		CatchCutscenePlayed = false;
	}
}
