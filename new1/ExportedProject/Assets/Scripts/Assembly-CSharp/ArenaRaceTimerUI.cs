using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ArenaRaceTimerUI : SemiUI
{
	public static ArenaRaceTimerUI instance;

	public TextMeshProUGUI secondsText;

	public TextMeshProUGUI hundredthsText;

	public TextMeshProUGUI clearedText;

	public TextMeshProUGUI progressText;

	public TextMeshProUGUI placeText;

	public TextMeshProUGUI trackPieceText;

	public TextMeshProUGUI allPlacementsText;

	public float countdownScootUpAmount = 40f;

	public float bigTimerDropAmount = 15f;

	public float clearedDropAmount = 10f;

	public int progressBarLength = 20;

	[Space]
	[Header("Size Multipliers")]
	public float countdownSizeMultiplier = 0.7f;

	public float clearedSizeMultiplier = 0.7f;

	public float placeSizeMultiplier = 0.7f;

	public float progressSizeMultiplier = 1f;

	public float trackPieceSizeMultiplier = 0.7f;

	[Space]
	public Sound soundCleared;

	public float tickPitchMin = 0.8f;

	public float tickPitchMax = 1.5f;

	public float tickNegativePitch = 0.5f;

	private int lastDisplayedSecond = -1;

	private int lastPieceIndex = -1;

	private float activeTimer;

	private bool clearedAnimationPlaying;

	private bool isBigTimer;

	private Vector3 secondsInitialPos;

	private Vector3 hundredthsInitialPos;

	private Vector3 clearedInitialPos;

	private Vector3 progressInitialPos;

	private float displayedProgress;

	private float progressUpdateTimer;

	private int lastArrowPos = -1;

	private float[] segmentFlashTimers;

	private float progressResetTimer;

	private float progressGlitchFrameTimer;

	private string progressGlitchCachedBar;

	private float clearedBaseFontSize;

	private float progressBaseFontSize;

	private float trackPieceBaseFontSize;

	private int currentTrackPiece = -1;

	private Coroutine trackPieceAnimCoroutine;

	private float countdownScaleSpringTime;

	private float countdownScaleSpringAmount;

	private float countdownScaleSpringFreq;

	private float countdownScaleSpringDuration;

	private float clearedScaleSpringTime;

	private float clearedScaleSpringAmount;

	private float clearedScaleSpringFreq;

	private float clearedScaleSpringDuration;

	private float progressScaleSpringTime;

	private float progressScaleSpringAmount;

	private float progressScaleSpringFreq;

	private float progressScaleSpringDuration;

	private float placeScaleSpringTime;

	private float placeScaleSpringAmount;

	private float placeScaleSpringFreq;

	private float placeScaleSpringDuration;

	private float trackPieceScaleSpringTime;

	private float trackPieceScaleSpringAmount;

	private float trackPieceScaleSpringFreq;

	private float trackPieceScaleSpringDuration;

	private Vector3 countdownBaseScale = Vector3.one;

	private Vector3 clearedBaseScale = Vector3.one;

	private Vector3 progressBaseScale = Vector3.one;

	private Vector3 placeBaseScale = Vector3.one;

	private Vector3 trackPieceBaseScale = Vector3.one;

	private int lastPlace = -1;

	private Color placeFlashColor;

	private float placeFlashTimer;

	private List<PlayerAvatar> placementCurrentOrder = new List<PlayerAvatar>();

	private Dictionary<PlayerAvatar, int> placementPrevious = new Dictionary<PlayerAvatar, int>();

	private Dictionary<PlayerAvatar, Coroutine> placementGlitchCoroutines = new Dictionary<PlayerAvatar, Coroutine>();

	private Dictionary<PlayerAvatar, string> placementGlitchOverrides = new Dictionary<PlayerAvatar, string>();

	private HashSet<PlayerAvatar> deathGlitchActive = new HashSet<PlayerAvatar>();

	private static readonly string[] placementSuffixes = new string[6] { "1st", "2nd", "3rd", "4th", "5th", "6th" };

	private static readonly string placementGlitchChars = "!@#$%&*?=~";

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		clearedText.enabled = false;
		progressText.text = "";
		secondsInitialPos = secondsText.transform.localPosition;
		hundredthsInitialPos = hundredthsText.transform.localPosition;
		clearedInitialPos = clearedText.transform.localPosition;
		progressInitialPos = progressText.transform.localPosition;
		segmentFlashTimers = new float[progressBarLength];
		countdownBaseScale = secondsText.transform.localScale;
		progressBaseScale = progressText.transform.localScale;
		clearedBaseScale = clearedText.transform.localScale;
		placeBaseScale = placeText.transform.localScale;
		clearedBaseFontSize = clearedText.fontSize;
		progressBaseFontSize = progressText.fontSize;
		trackPieceBaseFontSize = trackPieceText.fontSize;
		trackPieceBaseScale = trackPieceText.transform.localScale;
		trackPieceText.text = "";
		placeText.text = "";
	}

	protected override void Update()
	{
		base.Update();
		if (SemiFunc.IsSpectating())
		{
			Hide();
			return;
		}
		Vector3 vector = (isBigTimer ? (Vector3.down * bigTimerDropAmount) : Vector3.zero);
		Vector3 vector2 = (clearedAnimationPlaying ? (Vector3.up * countdownScootUpAmount) : Vector3.zero) + vector;
		float t = Time.deltaTime * 10f;
		secondsText.transform.localPosition = Vector3.Lerp(secondsText.transform.localPosition, secondsInitialPos + vector2, t);
		hundredthsText.transform.localPosition = Vector3.Lerp(hundredthsText.transform.localPosition, hundredthsInitialPos + vector2, t);
		progressText.transform.localPosition = progressInitialPos;
		Vector3 vector3 = Vector3.down * clearedDropAmount + vector;
		clearedText.transform.localPosition = Vector3.Lerp(clearedText.transform.localPosition, clearedInitialPos + vector3, t);
		UpdateCountdownSpring();
		UpdateClearedSpring();
		UpdateProgressSpring();
		UpdatePlaceSpring();
		UpdatePlaceFlash();
		UpdateTrackPieceSpring();
		if (activeTimer > 0f)
		{
			activeTimer -= Time.deltaTime;
		}
		else if (!clearedAnimationPlaying)
		{
			Hide();
		}
	}

	private void CountdownBounce(float _amount, float _freq, float _duration)
	{
		countdownScaleSpringTime = 0f;
		countdownScaleSpringAmount = _amount;
		countdownScaleSpringFreq = _freq;
		countdownScaleSpringDuration = _duration;
	}

	private void ProgressBounce(float _amount, float _freq, float _duration)
	{
		progressScaleSpringTime = 0f;
		progressScaleSpringAmount = _amount;
		progressScaleSpringFreq = _freq;
		progressScaleSpringDuration = _duration;
	}

	private void PlaceBounce(float _amount, float _freq, float _duration)
	{
		placeScaleSpringTime = 0f;
		placeScaleSpringAmount = _amount;
		placeScaleSpringFreq = _freq;
		placeScaleSpringDuration = _duration;
	}

	private void TrackPieceBounce(float _amount, float _freq, float _duration)
	{
		trackPieceScaleSpringTime = 0f;
		trackPieceScaleSpringAmount = _amount;
		trackPieceScaleSpringFreq = _freq;
		trackPieceScaleSpringDuration = _duration;
	}

	private void ClearedBounce(float _amount, float _freq, float _duration)
	{
		clearedScaleSpringTime = 0f;
		clearedScaleSpringAmount = _amount;
		clearedScaleSpringFreq = _freq;
		clearedScaleSpringDuration = _duration;
	}

	private float SpringOffset(float _time, float _amount, float _freq, float _duration)
	{
		float num = _time / _duration;
		float num2 = _freq * (1f - num);
		return _amount * Mathf.Sin(num2 * num * MathF.PI * 2f) * (1f - num);
	}

	private void UpdateCountdownSpring()
	{
		if (countdownScaleSpringTime < countdownScaleSpringDuration)
		{
			float num = SpringOffset(countdownScaleSpringTime, countdownScaleSpringAmount, countdownScaleSpringFreq, countdownScaleSpringDuration);
			Vector3 localScale = countdownBaseScale * (1f + num);
			secondsText.transform.localScale = localScale;
			hundredthsText.transform.localScale = localScale;
			countdownScaleSpringTime += Time.deltaTime;
		}
		else
		{
			secondsText.transform.localScale = countdownBaseScale;
			hundredthsText.transform.localScale = countdownBaseScale;
		}
	}

	private void UpdateProgressSpring()
	{
		if (progressScaleSpringTime < progressScaleSpringDuration)
		{
			float num = SpringOffset(progressScaleSpringTime, progressScaleSpringAmount, progressScaleSpringFreq, progressScaleSpringDuration);
			progressText.transform.localScale = progressBaseScale * (1f + num);
			progressScaleSpringTime += Time.deltaTime;
		}
		else
		{
			progressText.transform.localScale = progressBaseScale;
		}
	}

	private void UpdatePlaceSpring()
	{
		if (placeScaleSpringTime < placeScaleSpringDuration)
		{
			float num = SpringOffset(placeScaleSpringTime, placeScaleSpringAmount, placeScaleSpringFreq, placeScaleSpringDuration);
			placeText.transform.localScale = placeBaseScale * (1f + num);
			placeScaleSpringTime += Time.deltaTime;
		}
		else
		{
			placeText.transform.localScale = placeBaseScale;
		}
	}

	private void UpdateClearedSpring()
	{
		if (clearedScaleSpringTime < clearedScaleSpringDuration)
		{
			float num = SpringOffset(clearedScaleSpringTime, clearedScaleSpringAmount, clearedScaleSpringFreq, clearedScaleSpringDuration);
			clearedText.transform.localScale = clearedBaseScale * (1f + num);
			clearedScaleSpringTime += Time.deltaTime;
		}
		else
		{
			clearedText.transform.localScale = clearedBaseScale;
		}
	}

	private void UpdateTrackPieceSpring()
	{
		if (trackPieceScaleSpringTime < trackPieceScaleSpringDuration)
		{
			float num = SpringOffset(trackPieceScaleSpringTime, trackPieceScaleSpringAmount, trackPieceScaleSpringFreq, trackPieceScaleSpringDuration);
			trackPieceText.transform.localScale = trackPieceBaseScale * (1f + num);
			trackPieceScaleSpringTime += Time.deltaTime;
		}
		else
		{
			trackPieceText.transform.localScale = trackPieceBaseScale;
		}
	}

	public void SetTimer(float _countdownTimer, int _pieceIndex, float _progress)
	{
		activeTimer = 0.1f;
		if (_countdownTimer < 0f)
		{
			_countdownTimer = 0f;
		}
		int num = Mathf.FloorToInt(_countdownTimer);
		if (num < 0)
		{
			num = 0;
		}
		if (_pieceIndex != lastPieceIndex)
		{
			if (lastPieceIndex != -1 && num > 3)
			{
				CountdownBounce(0.2f, 8f, 0.2f);
				StartCoroutine(ClearedAnimation());
				progressResetTimer = 0.4f;
				ProgressBounce(0.15f, 8f, 0.2f);
				soundCleared.Play(SemiFunc.MainCamera().transform.position);
			}
			SetTrackPiece(_pieceIndex);
			lastPieceIndex = _pieceIndex;
			lastArrowPos = -1;
			for (int i = 0; i < progressBarLength; i++)
			{
				segmentFlashTimers[i] = 0f;
			}
		}
		int num2 = (int)((_countdownTimer - (float)num) * 100f);
		if (num != lastDisplayedSecond)
		{
			if (lastDisplayedSecond != -1)
			{
				CountdownBounce(0.15f, 8f, 0.2f);
			}
			lastDisplayedSecond = num;
		}
		if (num <= 3)
		{
			isBigTimer = true;
			int num3 = (int)(100f * countdownSizeMultiplier);
			int num4 = (int)(50f * countdownSizeMultiplier);
			secondsText.text = "<color=red><b><size=" + num3 + ">" + num + "</size></b></color>";
			hundredthsText.text = "<color=red><size=" + num4 + ">" + num2.ToString("00") + "</size></color>";
		}
		else
		{
			isBigTimer = false;
			int num5 = (int)(50f * countdownSizeMultiplier);
			int num6 = (int)(25f * countdownSizeMultiplier);
			secondsText.text = "<color=yellow><b><size=" + num5 + ">" + num + "</size></b></color>";
			hundredthsText.text = "<color=yellow><size=" + num6 + ">" + num2.ToString("00") + "</size></color>";
		}
		progressUpdateTimer -= Time.deltaTime;
		if (progressUpdateTimer <= 0f)
		{
			progressUpdateTimer = 0.2f;
			displayedProgress = _progress;
		}
		UpdateProgressBar();
	}

	private void UpdateProgressBar()
	{
		int num = (int)(progressBaseFontSize * progressSizeMultiplier);
		if (progressResetTimer > 0f)
		{
			progressResetTimer -= Time.deltaTime;
			string text = "!@#$%&*?=~";
			string text2 = ((progressResetTimer > 0.3f) ? "#00FF0099" : ((!(progressResetTimer > 0.1f)) ? "#FFA50099" : "#FFFF0099"));
			progressGlitchFrameTimer -= Time.deltaTime;
			if (progressGlitchFrameTimer <= 0f || progressGlitchCachedBar == null)
			{
				progressGlitchFrameTimer = 1f / 15f;
				string text3 = "<size=" + num + "><color=" + text2 + ">[</color>";
				for (int i = 0; i < 15; i++)
				{
					text3 = ((!(progressResetTimer > 0.1f)) ? (text3 + "<color=" + text2 + ">-</color>") : (text3 + "<color=" + text2 + ">" + text[UnityEngine.Random.Range(0, text.Length)] + "</color>"));
				}
				text3 = text3 + "<color=" + text2 + ">]</color></size>";
				progressGlitchCachedBar = text3;
			}
			progressText.text = progressGlitchCachedBar;
			return;
		}
		int num2 = Mathf.RoundToInt(displayedProgress * (float)(progressBarLength - 1));
		if (num2 != lastArrowPos && lastArrowPos >= 0)
		{
			_ = SemiFunc.MainCamera().transform.position;
			if (num2 > lastArrowPos)
			{
				for (int j = lastArrowPos; j < num2 && j < progressBarLength; j++)
				{
					segmentFlashTimers[j] = 0.5f;
				}
			}
		}
		lastArrowPos = num2;
		for (int k = 0; k < progressBarLength; k++)
		{
			if (segmentFlashTimers[k] > 0f)
			{
				segmentFlashTimers[k] -= Time.deltaTime;
			}
		}
		string text4 = "<size=" + num + "><color=#CC660099>[</color>";
		for (int l = 0; l < progressBarLength; l++)
		{
			text4 = ((l != num2) ? ((l < num2 && segmentFlashTimers[l] > 0.45f) ? (text4 + "<color=#FFFF0099><b>+</b></color>") : ((l < num2 && segmentFlashTimers[l] > 0.4f) ? (text4 + "<color=#FFFF0099>+</color>") : ((l < num2 && segmentFlashTimers[l] > 0.35f) ? (text4 + "<color=#FFFF0099><b>~</b></color>") : ((l < num2 && segmentFlashTimers[l] > 0.3f) ? (text4 + "<color=#FFFF0099>~</color>") : ((l < num2 && segmentFlashTimers[l] > 0f) ? (text4 + "<color=#FFA50099><b>-</b></color>") : ((l >= num2) ? (text4 + "<color=#3D1A1A99>-</color>") : (text4 + "<color=#CC660099>-</color>"))))))) : (text4 + "<color=#FFFF0099><b>></b></color>"));
		}
		text4 += "<color=#CC660099>]</color></size>";
		progressText.text = text4;
	}

	private void UpdatePlaceFlash()
	{
		if (placeFlashTimer > 0f)
		{
			placeFlashTimer -= Time.deltaTime;
			placeText.color = Color.Lerp(placeText.color, placeFlashColor, Time.deltaTime * 20f);
			if (placeFlashTimer <= 0f)
			{
				placeText.color = placeFlashColor;
			}
		}
	}

	private static string GetOrdinalSuffix(int _place)
	{
		return _place switch
		{
			1 => "st", 
			2 => "nd", 
			3 => "rd", 
			_ => "th", 
		};
	}

	public void SetPlace(int _place)
	{
		if (_place >= 1)
		{
			if (_place != lastPlace)
			{
				PlaceBounce(0.3f, 8f, 0.25f);
				placeFlashTimer = 0.15f;
				placeText.color = Color.white;
				lastPlace = _place;
			}
			string ordinalSuffix = GetOrdinalSuffix(_place);
			switch (_place)
			{
			case 1:
			{
				placeFlashColor = Color.yellow;
				int num7 = (int)(100f * placeSizeMultiplier);
				int num8 = (int)(80f * placeSizeMultiplier);
				placeText.text = "<b><size=" + num7 + ">" + _place + "</size></b><size=" + num8 + ">" + ordinalSuffix + "</size>";
				break;
			}
			case 2:
			{
				placeFlashColor = Color.yellow;
				int num5 = (int)(100f * placeSizeMultiplier);
				int num6 = (int)(80f * placeSizeMultiplier);
				placeText.text = "<b><size=" + num5 + ">" + _place + "</size></b><size=" + num6 + ">" + ordinalSuffix + "</size>";
				break;
			}
			case 3:
			{
				placeFlashColor = Color.yellow;
				int num3 = (int)(50f * placeSizeMultiplier);
				int num4 = (int)(35f * placeSizeMultiplier);
				placeText.text = "<b><size=" + num3 + ">" + _place + "</size></b><size=" + num4 + ">" + ordinalSuffix + "</size>";
				break;
			}
			default:
			{
				placeFlashColor = new Color(1f, 0.65f, 0f);
				int num = (int)(35f * placeSizeMultiplier);
				int num2 = (int)(25f * placeSizeMultiplier);
				placeText.text = "<b><size=" + num + ">" + _place + "</size></b><size=" + num2 + ">" + ordinalSuffix + "</size>";
				break;
			}
			}
		}
	}

	private void SetTrackPiece(int _pieceIndex)
	{
		currentTrackPiece = _pieceIndex;
		if (trackPieceAnimCoroutine != null)
		{
			StopCoroutine(trackPieceAnimCoroutine);
		}
		trackPieceAnimCoroutine = StartCoroutine(TrackPieceAnimation(_pieceIndex));
	}

	private IEnumerator TrackPieceAnimation(int _pieceIndex)
	{
		string _glitchChars = "!@#$%&*?=~";
		int _size = (int)(trackPieceBaseFontSize * trackPieceSizeMultiplier);
		string _pieceString = _pieceIndex.ToString();
		TrackPieceBounce(0.3f, 8f, 0.3f);
		float _greenTimer = 0f;
		float _greenFrameTimer = 0f;
		while (_greenTimer < 0.2f)
		{
			_greenFrameTimer -= Time.deltaTime;
			if (_greenFrameTimer <= 0f)
			{
				_greenFrameTimer = 1f / 15f;
				string text = "";
				int num = _pieceString.Length + 2;
				for (int i = 0; i < num; i++)
				{
					text += _glitchChars[UnityEngine.Random.Range(0, _glitchChars.Length)];
				}
				trackPieceText.text = "<size=" + _size + "><b>" + text + "</b></size>";
			}
			trackPieceText.color = Color.green;
			_greenTimer += Time.deltaTime;
			yield return null;
		}
		float _yellowTimer = 0f;
		float _yellowFrameTimer = 0f;
		while (_yellowTimer < 0.5f)
		{
			_yellowFrameTimer -= Time.deltaTime;
			if (_yellowFrameTimer <= 0f)
			{
				_yellowFrameTimer = 1f / 15f;
				string text2 = "";
				for (int j = 0; j < _pieceString.Length; j++)
				{
					text2 = ((!(UnityEngine.Random.value < 0.4f)) ? (text2 + _pieceString[j]) : (text2 + _glitchChars[UnityEngine.Random.Range(0, _glitchChars.Length)]));
				}
				trackPieceText.text = "<size=" + _size + ">" + text2 + "</size>";
			}
			float t = _yellowTimer / 0.5f;
			trackPieceText.color = Color.Lerp(Color.yellow, new Color(1f, 0.65f, 0f), t);
			_yellowTimer += Time.deltaTime;
			yield return null;
		}
		trackPieceText.text = "<size=" + _size + ">" + _pieceString + "</size>";
		trackPieceText.color = new Color(1f, 0.65f, 0f, 0.5f);
		trackPieceAnimCoroutine = null;
	}

	private IEnumerator ClearedAnimation()
	{
		clearedAnimationPlaying = true;
		clearedText.enabled = true;
		string _glitchChars = "!@#$%&*?=~";
		Color _lightGreen = new Color(0.7f, 1f, 0.7f);
		int _clearedSize = (int)(clearedBaseFontSize * clearedSizeMultiplier);
		ClearedBounce(0.6f, 8f, 0.3f);
		float _glitchTimer = 0f;
		float _glitchFrameTimer = 0f;
		while (_glitchTimer < 0.2f)
		{
			_glitchFrameTimer -= Time.deltaTime;
			if (_glitchFrameTimer <= 0f)
			{
				_glitchFrameTimer = 1f / 15f;
				string text = "";
				for (int i = 0; i < 7; i++)
				{
					text += _glitchChars[UnityEngine.Random.Range(0, _glitchChars.Length)];
				}
				clearedText.text = "<size=" + _clearedSize + "><b>" + text + "</b></size>";
			}
			clearedText.color = Color.white;
			_glitchTimer += Time.deltaTime;
			yield return null;
		}
		clearedText.text = "<size=" + _clearedSize + "><b>CLEARED</b></size>";
		clearedText.color = _lightGreen;
		ClearedBounce(0.4f, 6f, 0.3f);
		yield return new WaitForSeconds(0.2f);
		clearedText.text = "<size=" + _clearedSize + ">CLEARED</size>";
		clearedText.color = Color.green;
		yield return new WaitForSeconds(0.2f);
		string _word = "CLEARED";
		for (int _i = 0; _i < _word.Length; _i++)
		{
			string text2 = "<size=" + _clearedSize + ">";
			for (int j = 0; j < _word.Length; j++)
			{
				text2 = ((j != _i) ? (text2 + _word[j]) : (text2 + "<color=white>" + _word[j] + "</color>"));
			}
			text2 += "</size>";
			clearedText.text = text2;
			yield return new WaitForSeconds(0.1f);
		}
		clearedText.text = "<size=" + _clearedSize + ">CLEARED</size>";
		clearedText.color = Color.green;
		yield return new WaitForSeconds(0.1f);
		float _shrinkTimer = 0f;
		while (_shrinkTimer < 0.15f)
		{
			_shrinkTimer += Time.deltaTime;
			float num = _shrinkTimer / 0.15f;
			clearedText.transform.localScale = Vector3.Lerp(clearedBaseScale, Vector3.zero, num * num);
			yield return null;
		}
		clearedText.transform.localScale = clearedBaseScale;
		clearedText.enabled = false;
		clearedAnimationPlaying = false;
	}

	public void OnPlacementsUpdated(List<PlayerAvatar> _newOrder)
	{
		if (!allPlacementsText)
		{
			return;
		}
		HashSet<PlayerAvatar> hashSet = new HashSet<PlayerAvatar>();
		for (int i = 0; i < _newOrder.Count; i++)
		{
			PlayerAvatar playerAvatar = _newOrder[i];
			int num = i + 1;
			if (!placementPrevious.ContainsKey(playerAvatar) || placementPrevious[playerAvatar] != num)
			{
				hashSet.Add(playerAvatar);
			}
		}
		placementCurrentOrder = new List<PlayerAvatar>(_newOrder);
		foreach (PlayerAvatar item in deathGlitchActive)
		{
			if (!placementCurrentOrder.Contains(item))
			{
				placementCurrentOrder.Add(item);
			}
		}
		foreach (PlayerAvatar item2 in hashSet)
		{
			if (!deathGlitchActive.Contains(item2))
			{
				if (placementGlitchCoroutines.ContainsKey(item2) && placementGlitchCoroutines[item2] != null)
				{
					StopCoroutine(placementGlitchCoroutines[item2]);
				}
				placementGlitchCoroutines[item2] = StartCoroutine(PlacementGlitchCoroutine(item2));
			}
		}
		placementPrevious.Clear();
		for (int j = 0; j < placementCurrentOrder.Count; j++)
		{
			placementPrevious[placementCurrentOrder[j]] = j + 1;
		}
		RebuildPlacementText();
	}

	public void OnPlayerEliminated(PlayerAvatar _player, int _placementIndex)
	{
		if (!allPlacementsText)
		{
			return;
		}
		if (placementGlitchCoroutines.ContainsKey(_player))
		{
			if (placementGlitchCoroutines[_player] != null)
			{
				StopCoroutine(placementGlitchCoroutines[_player]);
			}
			placementGlitchCoroutines.Remove(_player);
		}
		deathGlitchActive.Add(_player);
		StartCoroutine(DeathGlitchCoroutine(_player, _placementIndex));
	}

	private void RebuildPlacementText()
	{
		string text = "";
		for (int i = 0; i < placementCurrentOrder.Count; i++)
		{
			PlayerAvatar playerAvatar = placementCurrentOrder[i];
			string text2 = ((i < placementSuffixes.Length) ? placementSuffixes[i] : (i + 1 + "th"));
			text = ((!placementGlitchOverrides.ContainsKey(playerAvatar)) ? (text + "<color=#FFFFFF><b>" + text2 + "</b></color> <color=#FFA500>" + playerAvatar.playerName + "</color>") : (text + placementGlitchOverrides[playerAvatar]));
			if (i < placementCurrentOrder.Count - 1)
			{
				text += "\n";
			}
		}
		allPlacementsText.text = text;
	}

	private IEnumerator PlacementGlitchCoroutine(PlayerAvatar _player)
	{
		string _name = _player.playerName;
		int num = placementCurrentOrder.IndexOf(_player);
		string _placeStr = ((num >= 0 && num < placementSuffixes.Length) ? placementSuffixes[num] : (num + 1 + "th"));
		string _mspace = "<mspace=0.3em>";
		string _mspaceEnd = "</mspace>";
		float _whiteTimer = 0f;
		float _frameTimer = 0f;
		while (_whiteTimer < 0.2f)
		{
			_frameTimer -= Time.deltaTime;
			if (_frameTimer <= 0f)
			{
				_frameTimer = 1f / 15f;
				string text = "";
				int num2 = _name.Length + 2;
				for (int i = 0; i < num2; i++)
				{
					text += placementGlitchChars[UnityEngine.Random.Range(0, placementGlitchChars.Length)];
				}
				string text2 = "";
				for (int j = 0; j < _placeStr.Length; j++)
				{
					text2 += placementGlitchChars[UnityEngine.Random.Range(0, placementGlitchChars.Length)];
				}
				placementGlitchOverrides[_player] = "<color=#FFFFFF><b>" + _mspace + text2 + _mspaceEnd + "</b></color> <color=#FFFFFF><b>" + _mspace + text + _mspaceEnd + "</b></color>";
				RebuildPlacementText();
			}
			_whiteTimer += Time.deltaTime;
			yield return null;
		}
		float _yellowTimer = 0f;
		_frameTimer = 0f;
		while (_yellowTimer < 0.5f)
		{
			_frameTimer -= Time.deltaTime;
			if (_frameTimer <= 0f)
			{
				_frameTimer = 1f / 15f;
				float t = _yellowTimer / 0.5f;
				string text3 = ColorUtility.ToHtmlStringRGB(Color.Lerp(Color.yellow, new Color(1f, 0.65f, 0f), t));
				string text4 = "";
				for (int k = 0; k < _name.Length; k++)
				{
					text4 = ((!(UnityEngine.Random.value < 0.4f)) ? (text4 + _name[k]) : (text4 + placementGlitchChars[UnityEngine.Random.Range(0, placementGlitchChars.Length)]));
				}
				placementGlitchOverrides[_player] = "<color=#FFFFFF><b>" + _placeStr + "</b></color> <color=#" + text3 + ">" + _mspace + text4 + _mspaceEnd + "</color>";
				RebuildPlacementText();
			}
			_yellowTimer += Time.deltaTime;
			yield return null;
		}
		placementGlitchOverrides.Remove(_player);
		RebuildPlacementText();
		if (placementGlitchCoroutines.ContainsKey(_player))
		{
			placementGlitchCoroutines[_player] = null;
		}
	}

	private IEnumerator DeathGlitchCoroutine(PlayerAvatar _player, int _placementIndex)
	{
		string _name = _player.playerName;
		int num = placementCurrentOrder.IndexOf(_player);
		string _placeStr = ((num >= 0 && num < placementSuffixes.Length) ? placementSuffixes[num] : (num + 1 + "th"));
		string _mspace = "<mspace=0.3em>";
		string _mspaceEnd = "</mspace>";
		float _whiteTimer = 0f;
		float _frameTimer = 0f;
		while (_whiteTimer < 0.1f)
		{
			_frameTimer -= Time.deltaTime;
			if (_frameTimer <= 0f)
			{
				_frameTimer = 1f / 15f;
				string text = "";
				int num2 = _name.Length + 2;
				for (int i = 0; i < num2; i++)
				{
					text += placementGlitchChars[UnityEngine.Random.Range(0, placementGlitchChars.Length)];
				}
				string text2 = "";
				for (int j = 0; j < _placeStr.Length; j++)
				{
					text2 += placementGlitchChars[UnityEngine.Random.Range(0, placementGlitchChars.Length)];
				}
				placementGlitchOverrides[_player] = "<color=#FFFFFF><b>" + _mspace + text2 + _mspaceEnd + "</b></color> <color=#FFFFFF><b>" + _mspace + text + _mspaceEnd + "</b></color>";
				RebuildPlacementText();
			}
			_whiteTimer += Time.deltaTime;
			yield return null;
		}
		float _redTimer = 0f;
		_frameTimer = 0f;
		while (_redTimer < 0.4f)
		{
			_frameTimer -= Time.deltaTime;
			if (_frameTimer <= 0f)
			{
				_frameTimer = 1f / 15f;
				string text3 = "";
				int num3 = _name.Length + 2;
				for (int k = 0; k < num3; k++)
				{
					text3 += placementGlitchChars[UnityEngine.Random.Range(0, placementGlitchChars.Length)];
				}
				string text4 = "";
				for (int l = 0; l < _placeStr.Length; l++)
				{
					text4 += placementGlitchChars[UnityEngine.Random.Range(0, placementGlitchChars.Length)];
				}
				placementGlitchOverrides[_player] = "<color=#FF0000><b>" + _mspace + text4 + _mspaceEnd + "</b></color> <color=#FF0000><b>" + _mspace + text3 + _mspaceEnd + "</b></color>";
				RebuildPlacementText();
			}
			_redTimer += Time.deltaTime;
			yield return null;
		}
		deathGlitchActive.Remove(_player);
		placementGlitchOverrides.Remove(_player);
		placementCurrentOrder.Remove(_player);
		placementPrevious.Remove(_player);
		RebuildPlacementText();
	}
}
