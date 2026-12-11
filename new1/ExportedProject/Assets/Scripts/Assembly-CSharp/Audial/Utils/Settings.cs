using UnityEngine;

namespace Audial.Utils
{
	public static class Settings
	{
		public static float SampleRate;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void RuntimeInitializeOnLoad()
		{
			SampleRate = 0f;
		}
	}
}
