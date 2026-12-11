using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Strobotnik.Klattersynth
{
	public class Speech : MonoBehaviour
	{
		private struct ScheduledUnit
		{
			public string text;

			public string displayText;

			public int voiceBaseFrequency;

			public SpeechSynth.VoicingSource voicingSource;

			public bool bracketsAsPhonemes;

			public SpeechClip pregenClip;
		}

		[Tooltip("When true, speech is real-time generated (played using a single small looping audio clip).\n\nNOTE: Not supported with WebGL, will be auto-disabled in Start() when running in WebGL!")]
		public bool useStreamingMode = true;

		[Tooltip("Maximum amount of speech clips to automatically cache in non-streaming mode.\n(Least recently used are discarded when going over this amount.)")]
		public int maxAutoCachedClips = 10;

		[Tooltip("Base frequency for the synthesized voice.\nCan be runtime-adjusted.")]
		public int voiceBaseFrequency = 220;

		[Tooltip("Type of \"voicing source\".\nCan be runtime-adjusted.")]
		public SpeechSynth.VoicingSource voicingSource;

		[Tooltip("How many milliseconds to use per one \"speech frame\".")]
		[Range(1f, 100f)]
		public int msPerSpeechFrame = 10;

		[Tooltip("Amount of flutter in voice.")]
		[Range(0f, 200f)]
		public int flutter = 10;

		[Tooltip("Speed of the flutter.")]
		[Range(0.001f, 100f)]
		public float flutterSpeed = 1f;

		private TTSVoice ttsVoice;

		private const int sampleRate = 11025;

		private bool talking;

		private SpeechClip activeClip;

		private AudioClip transientClip;

		private readonly float[] clipLoudness = new float[256];

		private AudioSource audioSrc;

		private SpeechSynth speechSynth;

		private SpeechSynth toneSynth;

		private StringBuilder speakSB;

		private List<SpeechClip> cachedSpeechClips;

		private List<ScheduledUnit> scheduled = new List<ScheduledUnit>(5);

		private bool errCheck(bool errorWhenTrue, string logErrorString)
		{
			if (errorWhenTrue)
			{
				if (logErrorString != null)
				{
					Debug.LogError(logErrorString, this);
				}
				return true;
			}
			return false;
		}

		private void cache(SpeechClip sc)
		{
			if (maxAutoCachedClips <= 0)
			{
				return;
			}
			if (cachedSpeechClips == null)
			{
				cachedSpeechClips = new List<SpeechClip>(maxAutoCachedClips);
			}
			else
			{
				int num = cachedSpeechClips.FindIndex((SpeechClip x) => x.hash == sc.hash);
				if (num >= 0)
				{
					cachedSpeechClips[num] = sc;
					return;
				}
				if (cachedSpeechClips.Count >= maxAutoCachedClips)
				{
					cachedSpeechClips.RemoveRange(0, cachedSpeechClips.Count - (maxAutoCachedClips - 1));
				}
			}
			cachedSpeechClips.Add(sc);
		}

		private SpeechClip findFromCache(StringBuilder text, int freq, SpeechSynth.VoicingSource voicingSrc, bool bracketsAsPhonemes)
		{
			if (cachedSpeechClips == null)
			{
				return null;
			}
			ulong hash = SpeechSynth.makeHashCode(text, freq, voicingSrc, bracketsAsPhonemes);
			int num = cachedSpeechClips.FindIndex((SpeechClip x) => x.hash == hash);
			if (num < 0)
			{
				return null;
			}
			SpeechClip speechClip = cachedSpeechClips[num];
			if (num < cachedSpeechClips.Count - 1)
			{
				cachedSpeechClips.RemoveAt(num);
				cachedSpeechClips.Add(speechClip);
			}
			return speechClip;
		}

		public void speakNextScheduled()
		{
			if (scheduled != null && scheduled.Count != 0)
			{
				ScheduledUnit scheduledUnit = scheduled[0];
				scheduled.RemoveAt(0);
				if (scheduledUnit.pregenClip != null)
				{
					speak(scheduledUnit.pregenClip);
				}
				else
				{
					speak(scheduledUnit.voiceBaseFrequency, scheduledUnit.voicingSource, scheduledUnit.text, scheduledUnit.bracketsAsPhonemes, scheduledUnit.displayText);
				}
			}
		}

		public bool isTalking()
		{
			return talking;
		}

		public float getCurrentLoudness()
		{
			if (activeClip != null)
			{
				if (!audioSrc || !audioSrc.isPlaying)
				{
					return 0f;
				}
				audioSrc.GetOutputData(clipLoudness, 0);
				float num = 0f;
				float[] array = clipLoudness;
				foreach (float f in array)
				{
					num += Mathf.Abs(f);
				}
				return num / (float)clipLoudness.Length;
			}
			return speechSynth.getCurrentLoudness();
		}

		public string getPhonemes()
		{
			return speechSynth.getPhonemes();
		}

		public void speak(SpeechClip pregenSpeech)
		{
			stop();
			if (pregenSpeech != null && (bool)pregenSpeech.pregenAudio)
			{
				activeClip = pregenSpeech;
				audioSrc.clip = pregenSpeech.pregenAudio;
				audioSrc.loop = false;
				audioSrc.Play();
				talking = true;
			}
		}

		public void speak(string text, bool bracketsAsPhonemes = false)
		{
			speak(voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes);
		}

		public void speak(int voiceBaseFrequency, SpeechSynth.VoicingSource voicingSource, string text, bool bracketsAsPhonemes = false, string displayText = null)
		{
			if (!errCheck(text == null, "null text"))
			{
				if (speakSB == null)
				{
					speakSB = new StringBuilder(text.Length * 3 / 2);
				}
				speakSB.Length = 0;
				speakSB.Append(text);
				speak(voiceBaseFrequency, voicingSource, speakSB, bracketsAsPhonemes, displayText);
			}
		}

		public void speak(StringBuilder text, bool bracketsAsPhonemes = false)
		{
			speak(voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes);
		}

		private void VoiceText(string text, float wordTime)
		{
			if ((bool)ttsVoice)
			{
				ttsVoice.VoiceText(text, wordTime);
			}
		}

		public void speak(int voiceBaseFrequency, SpeechSynth.VoicingSource voicingSource, StringBuilder text, bool bracketsAsPhonemes = false, string displayText = null)
		{
			if (errCheck(text == null, "null text (SB)"))
			{
				return;
			}
			if (activeClip != null)
			{
				stop();
			}
			VoiceText(displayText ?? text.ToString(), Time.time);
			if (!bracketsAsPhonemes)
			{
				text = new StringBuilder(text.ToString().ToLower());
			}
			if (bracketsAsPhonemes && TTSTone.Contains(text.ToString()))
			{
				speechSynth.stop();
				SpeechClip speechClip = GenerateTones(text, voiceBaseFrequency, voicingSource);
				speak(speechClip);
				transientClip = speechClip?.pregenAudio;
			}
			else if (!useStreamingMode)
			{
				SpeechClip speechClip2 = findFromCache(text, voiceBaseFrequency, voicingSource, bracketsAsPhonemes);
				if (speechClip2 == null)
				{
					pregenerate(out speechClip2, voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes, addToCache: true);
				}
				if (speechClip2 != null)
				{
					speak(speechClip2);
				}
			}
			else
			{
				talking = true;
				speechSynth.speak(text, voiceBaseFrequency, voicingSource, bracketsAsPhonemes);
			}
		}

		public void pregenerate(string text, bool bracketsAsPhonemes = false)
		{
			pregenerate(out var _, text, bracketsAsPhonemes, addToCache: true);
		}

		public void pregenerate(out SpeechClip speechClip, string text, bool bracketsAsPhonemes = false, bool addToCache = false)
		{
			speechClip = null;
			if (!errCheck(text == null, "null text"))
			{
				if (speakSB == null)
				{
					speakSB = new StringBuilder(text.Length * 3 / 2);
				}
				speakSB.Length = 0;
				speakSB.Append(text);
				pregenerate(out speechClip, speakSB, bracketsAsPhonemes, addToCache);
			}
		}

		public void pregenerate(out SpeechClip speechClip, StringBuilder text, bool bracketsAsPhonemes = false, bool addToCache = false)
		{
			pregenerate(out speechClip, voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes, addToCache);
		}

		public void pregenerate(out SpeechClip speechClip, int voiceBaseFrequency, SpeechSynth.VoicingSource voicingSource, StringBuilder text, bool bracketsAsPhonemes = false, bool addToCache = false)
		{
			speechClip = null;
			if (!errCheck(text == null, "null text (SB)"))
			{
				speechClip = ((bracketsAsPhonemes && TTSTone.Contains(text.ToString())) ? GenerateTones(text, voiceBaseFrequency, voicingSource) : speechSynth.pregenerate(text, voiceBaseFrequency, voicingSource, bracketsAsPhonemes));
				if ((speechClip != null) & addToCache)
				{
					cache(speechClip);
				}
			}
		}

		public void schedule(SpeechClip speechClip)
		{
			ScheduledUnit item = new ScheduledUnit
			{
				pregenClip = speechClip
			};
			scheduled.Add(item);
		}

		public void scheduleClear()
		{
			scheduled.Clear();
		}

		public void schedule(string text, bool bracketsAsPhonemes = false, string displayText = null)
		{
			schedule(voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes, displayText);
		}

		public void schedule(StringBuilder text, bool bracketsAsPhonemes = false)
		{
			schedule(voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes);
		}

		public void schedule(int voiceBaseFrequency, SpeechSynth.VoicingSource voicingSource, string text, bool bracketsAsPhonemes = false, string displayText = null)
		{
			if (!talking && scheduled.Count == 0)
			{
				speak(voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes, displayText);
				return;
			}
			ScheduledUnit item = new ScheduledUnit
			{
				voiceBaseFrequency = voiceBaseFrequency,
				voicingSource = voicingSource,
				text = text,
				displayText = displayText,
				bracketsAsPhonemes = bracketsAsPhonemes,
				pregenClip = null
			};
			scheduled.Add(item);
		}

		public void schedule(int voiceBaseFrequency, SpeechSynth.VoicingSource voicingSource, StringBuilder text, bool bracketsAsPhonemes = false)
		{
			if (!talking && scheduled.Count == 0)
			{
				speak(voiceBaseFrequency, voicingSource, text, bracketsAsPhonemes);
			}
			else
			{
				schedule(voiceBaseFrequency, voicingSource, text.ToString(), bracketsAsPhonemes);
			}
		}

		public void stop(bool allScheduled = false)
		{
			if (allScheduled)
			{
				scheduled.Clear();
			}
			if (speechSynth != null)
			{
				speechSynth.stop();
			}
			if (activeClip != null && (bool)audioSrc)
			{
				audioSrc.Stop();
			}
			activeClip = null;
			talking = false;
			ReleaseTransientClip();
		}

		private SpeechClip GenerateTones(StringBuilder _text, int _frequency, SpeechSynth.VoicingSource _voice)
		{
			if (toneSynth == null)
			{
				toneSynth = new SpeechSynth();
				toneSynth.init(audioSrc, useStreamingMode: false, 11025, msPerSpeechFrame, flutter, flutterSpeed);
			}
			return TTSTone.Generate(toneSynth, _text.ToString(), _frequency, _voice, 11025);
		}

		private void ReleaseTransientClip()
		{
			if ((bool)transientClip)
			{
				if ((bool)audioSrc && audioSrc.clip == transientClip)
				{
					audioSrc.clip = null;
				}
				Object.Destroy(transientClip);
				transientClip = null;
			}
		}

		public void cacheClear()
		{
			if (cachedSpeechClips != null)
			{
				cachedSpeechClips.Clear();
			}
		}

		private void Awake()
		{
			audioSrc = GetComponentInParent<AudioSource>();
			speechSynth = new SpeechSynth();
			speechSynth.init(audioSrc, useStreamingMode, 11025, msPerSpeechFrame, flutter, flutterSpeed);
			ttsVoice = GetComponentInParent<TTSVoice>();
		}

		private void Update()
		{
			if (activeClip != null)
			{
				talking = (bool)audioSrc && audioSrc.isPlaying;
				if (!talking)
				{
					activeClip = null;
					ReleaseTransientClip();
				}
			}
			else
			{
				talking = speechSynth.update();
			}
			if (!talking)
			{
				speakNextScheduled();
			}
		}

		private void OnDestroy()
		{
			ClearAllData();
		}

		private void ClearAllData()
		{
			stop(allScheduled: true);
			cacheClear();
			scheduleClear();
			if (speakSB != null)
			{
				speakSB.Clear();
			}
			if ((bool)audioSrc)
			{
				audioSrc.Stop();
			}
		}

		private void OnDisable()
		{
			ClearAllData();
		}
	}
}
