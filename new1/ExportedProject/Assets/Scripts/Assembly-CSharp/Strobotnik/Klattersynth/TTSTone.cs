using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Strobotnik.Klattersynth
{
	internal static class TTSTone
	{
		private static readonly Regex blocks = new Regex("\\[(?<body>[^\\]]*)\\]");

		private static readonly Regex syllables = new Regex("(?<phones>[^\\[\\]\\^;]+)\\^(?<tone>10|[1-9]);");

		internal static bool Contains(string _text)
		{
			if (_text.IndexOf('^') >= 0)
			{
				return syllables.IsMatch(_text);
			}
			return false;
		}

		internal static SpeechClip Generate(SpeechSynth _synth, string _text, int _frequency, SpeechSynth.VoicingSource _voice, int _sampleRate)
		{
			List<float> list = new List<float>();
			int num = 0;
			foreach (Match item in blocks.Matches(_text))
			{
				Append(_synth, _text.Substring(num, item.Index - num), 0, _frequency, _voice, list);
				string value = item.Groups["body"].Value;
				int num2 = 0;
				foreach (Match item2 in syllables.Matches(value))
				{
					Append(_synth, "[" + value.Substring(num2, item2.Index - num2) + "]", 0, _frequency, _voice, list);
					int tone = int.Parse(item2.Groups["tone"].Value, CultureInfo.InvariantCulture);
					Append(_synth, "[" + item2.Groups["phones"].Value.Trim() + "]", tone, _frequency, _voice, list);
					num2 = item2.Index + item2.Length;
				}
				Append(_synth, "[" + value.Substring(num2) + "]", 0, _frequency, _voice, list);
				num = item.Index + item.Length;
			}
			Append(_synth, _text.Substring(num), 0, _frequency, _voice, list);
			if (list.Count == 0)
			{
				return null;
			}
			AudioClip audioClip = AudioClip.Create("tts tones", list.Count, 1, _sampleRate, stream: false);
			audioClip.SetData(list.ToArray(), 0);
			return new SpeechClip
			{
				hash = SpeechSynth.makeHashCode(new StringBuilder(_text), _frequency, _voice, bracketsAsPhonemes: true),
				sampleCount = list.Count,
				pregenAudio = audioClip
			};
		}

		private static void Append(SpeechSynth _synth, string _text, int _tone, int _frequency, SpeechSynth.VoicingSource _voice, List<float> _output)
		{
			if (string.IsNullOrWhiteSpace(_text) || _text == "[]")
			{
				return;
			}
			SpeechClip speechClip = _synth.pregenerate(new StringBuilder(_text), _frequency, _voice, bracketsAsPhonemes: true);
			if (speechClip == null || !speechClip.pregenAudio)
			{
				return;
			}
			try
			{
				float[] array = new float[speechClip.pregenAudio.samples];
				if (!speechClip.pregenAudio.GetData(array, 0))
				{
					return;
				}
				if (_tone == 0)
				{
					_output.AddRange(array);
					return;
				}
				int count = _output.Count;
				for (float num = 0f; num < (float)(array.Length - 1); num += Pitch(_tone, num / (float)(array.Length - 1)))
				{
					int num2 = (int)num;
					_output.Add(Mathf.Lerp(array[num2], array[num2 + 1], num - (float)num2));
				}
				int num3 = _output.Count - count;
				int num4 = Math.Min(32, num3 / 2);
				for (int i = 0; i < num4; i++)
				{
					float num5 = (float)i / (float)num4;
					_output[count + i] *= num5;
					_output[count + num3 - 1 - i] *= num5;
				}
			}
			finally
			{
				UnityEngine.Object.Destroy(speechClip.pregenAudio);
			}
		}

		internal static float Pitch(int _tone, float _time)
		{
			switch (_tone)
			{
			case 1:
				return 1.1f;
			case 2:
				return Mathf.Lerp(0.915f, 1.14f, _time);
			case 3:
				if (!(_time < 0.55f))
				{
					return Mathf.Lerp(0.825f, 1.03f, (_time - 0.55f) / 0.45f);
				}
				return Mathf.Lerp(0.925f, 0.825f, _time / 0.55f);
			case 4:
				return Mathf.Lerp(1.15f, 0.86f, _time);
			case 5:
				return 1.06f;
			case 6:
				return 1f;
			case 7:
				return Mathf.Lerp(0.9f, 0.72f, _time);
			case 8:
				if (!(_time < 0.25f))
				{
					return Mathf.Lerp(1.25f, 0.7f, (_time - 0.25f) / 0.75f);
				}
				return Mathf.Lerp(1.1f, 1.25f, _time / 0.25f);
			case 9:
				return Mathf.Lerp(1.06f, 1.28f, _time);
			case 10:
				if (!(_time < 0.4f))
				{
					return Mathf.Lerp(0.72f, 1.25f, (_time - 0.4f) / 0.6f);
				}
				return Mathf.Lerp(0.9f, 0.72f, _time / 0.4f);
			default:
				return 1f;
			}
		}
	}
}
