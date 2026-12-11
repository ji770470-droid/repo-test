using System.Buffers;
using UnityEngine;

public static class AudioSourceExt
{
	private const int DEFAULT_SAMPLE_DATA_LENGTH = 1024;

	internal const AudioClipLoadType EXPECTED_SAMPLEABLE_LOAD_TYPE = AudioClipLoadType.DecompressOnLoad;

	public static float SampleLoudness(this AudioSource source, int sampleDataLength = 1024)
	{
		float num = 0f;
		if (source == null || source.clip == null || !source.isPlaying || source.clip.loadType != AudioClipLoadType.DecompressOnLoad)
		{
			if (source != null && source.clip != null && source.clip.loadType != AudioClipLoadType.DecompressOnLoad)
			{
				Debug.LogError($"Attempted to sample loudness for audio clip \"{source.clip}\" with improper load type: {source.clip.loadType}");
			}
			return num;
		}
		float[] array = ArrayPool<float>.Shared.Rent(sampleDataLength);
		try
		{
			source.clip.GetData(array, source.timeSamples);
			float[] array2 = array;
			foreach (float f in array2)
			{
				num += Mathf.Abs(f);
			}
			return num / 1024f;
		}
		finally
		{
			ArrayPool<float>.Shared.Return(array, clearArray: true);
		}
	}
}
