using System;
using UnityEngine;

public class ExtractionHalloweenAudio : MonoBehaviour
{
	internal enum Loop
	{
		None = 0,
		ScanFirst = 1,
		ScanSecond = 2,
		Summon = 3,
		Deny = 4,
		Idle = 5
	}

	private enum MoonVoiceState
	{
		None = 0,
		Judging = 1,
		Approved = 2,
		Disapproved = 3
	}

	public Sound denyLoop = new Sound();

	public Sound idleLoop = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.1f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound scanFirstLoop = new Sound();

	public Sound scanSecondLoop = new Sound();

	public Sound summonLoop = new Sound();

	public Sound scanElectricityLoop = new Sound();

	public Sound scanAccepted = new Sound();

	public Sound flashImpact = new Sound();

	public Sound approvalImpact = new Sound();

	public Sound judgingVoice = new Sound();

	public Sound judgingStinger = new Sound();

	public Sound approvedVoice = new Sound();

	public Sound judgingVoiceGlobal = new Sound();

	public Sound approvedVoiceGlobal = new Sound();

	public Sound disapprovedVoice = new Sound();

	public Sound disapprovedVoiceGlobal = new Sound();

	public Sound disapprovedStinger = new Sound();

	private MoonVoiceState moonVoiceState;

	private AudioSource moonVoiceSource;

	private AudioSource moonVoiceGlobalSource;

	private AudioSource moonStingerSource;

	private const float crossfadeTime = 0.3f;

	private float loopOverrideTimer;

	private Loop requestedLoop;

	private Vector3 crossingPoint;

	private Vector3 electricityPoint;

	private float electricityOverrideTimer;

	private float summonRiseProgress;

	private float scanProgress;

	private float scanBuildup;

	private float scanResetStart;

	private void Update()
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel())
		{
			SoundsClear();
			return;
		}
		if (loopOverrideTimer <= 0f)
		{
			requestedLoop = Loop.None;
		}
		if (requestedLoop == Loop.ScanFirst || requestedLoop == Loop.ScanSecond)
		{
			SemiFunc.CameraShakeDistance(crossingPoint, Mathf.Lerp(0.35f, 0.9f, scanBuildup), 0.1f, 3f, 12f);
		}
		if (requestedLoop == Loop.Summon)
		{
			SemiFunc.CameraShakeDistance(crossingPoint, Mathf.Lerp(0.6f, 1.5f, summonRiseProgress), 0.1f, 3f, 12f);
		}
		LoopTick(denyLoop, requestedLoop == Loop.Deny);
		LoopTick(idleLoop, requestedLoop == Loop.Idle);
		LoopTick(scanFirstLoop, requestedLoop == Loop.ScanFirst);
		LoopTick(scanSecondLoop, requestedLoop == Loop.ScanSecond);
		LoopTick(summonLoop, requestedLoop == Loop.Summon);
		LoopTick(scanElectricityLoop, electricityOverrideTimer > 0f, electricityPoint);
		if (electricityOverrideTimer > 0f)
		{
			electricityOverrideTimer = Mathf.Max(0f, electricityOverrideTimer - Time.deltaTime);
		}
		if (loopOverrideTimer > 0f)
		{
			loopOverrideTimer = Mathf.Max(0f, loopOverrideTimer - Time.deltaTime);
		}
	}

	private void OnDisable()
	{
		SoundsClear();
	}

	internal void OverrideLoop(Loop _loop, Vector3 _position, float _time = 0.1f, float _summonRiseProgress = 0f, float _scanProgress = 0f, float _scanDuration = 0.55f)
	{
		if (base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			if (_loop == Loop.ScanFirst || _loop == Loop.ScanSecond)
			{
				ScanLoopProgressSet(_scanProgress, _scanDuration);
			}
			requestedLoop = _loop;
			if (_loop == Loop.Summon)
			{
				summonRiseProgress = Mathf.Clamp01(_summonRiseProgress);
			}
			crossingPoint = _position;
			if ((bool)denyLoop.Source)
			{
				denyLoop.Source.transform.position = crossingPoint;
			}
			if ((bool)idleLoop.Source)
			{
				idleLoop.Source.transform.position = crossingPoint;
			}
			if ((bool)scanFirstLoop.Source)
			{
				scanFirstLoop.Source.transform.position = crossingPoint;
			}
			if ((bool)scanSecondLoop.Source)
			{
				scanSecondLoop.Source.transform.position = crossingPoint;
			}
			if ((bool)summonLoop.Source)
			{
				summonLoop.Source.transform.position = crossingPoint;
			}
			loopOverrideTimer = Mathf.Clamp(_time, 0f, 0.1f);
		}
	}

	private void ScanLoopProgressSet(float _progress, float _duration)
	{
		_progress = Mathf.Clamp01(_progress);
		if (requestedLoop != Loop.ScanFirst && requestedLoop != Loop.ScanSecond)
		{
			scanResetStart = 0f;
		}
		else if (_progress < scanProgress)
		{
			scanResetStart = scanBuildup;
		}
		scanProgress = _progress;
		float num = Mathf.Min(0.25f, 0.08f / Mathf.Max(0.01f, _duration));
		if (_progress < num)
		{
			scanBuildup = Mathf.Lerp(scanResetStart, 0f, Mathf.SmoothStep(0f, 1f, _progress / num));
		}
		else
		{
			scanBuildup = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num, 0.9f, _progress));
		}
	}

	internal void OverrideElectricity(bool _active, Vector3 _position, float _time = 0.1f)
	{
		if (base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			electricityPoint = _position;
			if ((bool)scanElectricityLoop.Source)
			{
				scanElectricityLoop.Source.transform.position = electricityPoint;
			}
			electricityOverrideTimer = (_active ? Mathf.Clamp(_time, 0f, 0.1f) : 0f);
		}
	}

	internal void ScanAccepted(Vector3 _position, float _pitch)
	{
		if (base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			scanAccepted.Pitch = Mathf.Clamp(_pitch, 1f, 2f);
			scanAccepted.Play(_position);
			SemiFunc.CameraShakeImpactDistance(_position, Mathf.Lerp(1f, 1.5f, scanAccepted.Pitch - 1f), 0.1f, 3f, 12f);
		}
	}

	internal void SummonFlash(Vector3 _position)
	{
		if (base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			flashImpact.Play(_position);
			SemiFunc.CameraShakeImpactDistance(_position, 6f, 0.15f, 3f, 12f);
			SemiFunc.CameraShakeDistance(_position, 4f, 0.2f, 3f, 12f);
		}
	}

	internal void Approve(Vector3 _position)
	{
		if (base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			requestedLoop = Loop.None;
			loopOverrideTimer = 0f;
			approvalImpact.Play(_position);
			SemiFunc.CameraShakeImpactDistance(_position, 2f, 0.1f, 3f, 12f);
		}
	}

	internal void MoonVoiceUpdate(bool _active, bool _approved, Transform _point, bool _disapproved = false)
	{
		MoonVoiceState moonVoiceState = MoonVoiceState.None;
		if (_active && base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			moonVoiceState = ((!_approved) ? MoonVoiceState.Judging : MoonVoiceState.Approved);
			if (_disapproved)
			{
				moonVoiceState = MoonVoiceState.Disapproved;
			}
		}
		if (this.moonVoiceState == moonVoiceState)
		{
			return;
		}
		if (moonVoiceState == MoonVoiceState.None && this.moonVoiceState == MoonVoiceState.Approved)
		{
			this.moonVoiceState = MoonVoiceState.None;
			return;
		}
		MoonVoiceClear();
		this.moonVoiceState = moonVoiceState;
		switch (moonVoiceState)
		{
		case MoonVoiceState.Judging:
			moonVoiceSource = judgingVoice.Play(_point);
			moonVoiceGlobalSource = judgingVoiceGlobal.Play(_point);
			moonStingerSource = judgingStinger.Play(_point);
			SemiFunc.CameraShakeImpactDistance(_point.position, 2.5f, 0.15f, 3f, 12f);
			break;
		case MoonVoiceState.Approved:
			moonVoiceSource = approvedVoice.Play(_point);
			moonVoiceGlobalSource = approvedVoiceGlobal.Play(_point);
			SemiFunc.CameraShakeImpactDistance(_point.position, 3f, 0.15f, 3f, 12f);
			break;
		case MoonVoiceState.Disapproved:
			moonVoiceSource = disapprovedVoice.Play(_point);
			moonVoiceGlobalSource = disapprovedVoiceGlobal.Play(_point);
			moonStingerSource = disapprovedStinger.Play(_point);
			SemiFunc.CameraShakeImpactDistance(_point.position, 4f, 0.15f, 3f, 12f);
			break;
		}
	}

	private void MoonVoiceClear()
	{
		moonVoiceState = MoonVoiceState.None;
		if ((bool)moonStingerSource)
		{
			moonStingerSource.Stop();
			UnityEngine.Object.Destroy(moonStingerSource.gameObject);
			moonStingerSource = null;
		}
		if ((bool)moonVoiceSource)
		{
			moonVoiceSource.Stop();
			UnityEngine.Object.Destroy(moonVoiceSource.gameObject);
			moonVoiceSource = null;
		}
		if ((bool)moonVoiceGlobalSource)
		{
			moonVoiceGlobalSource.Stop();
			UnityEngine.Object.Destroy(moonVoiceGlobalSource.gameObject);
			moonVoiceGlobalSource = null;
		}
	}

	private void LoopTick(Sound _sound, bool _playing)
	{
		LoopTick(_sound, _playing, crossingPoint);
	}

	private void LoopTick(Sound _sound, bool _playing, Vector3 _position)
	{
		if (!_sound.Source)
		{
			if (!_playing)
			{
				return;
			}
			AudioSource audioSource = _sound.LoopSourceCreate(_position);
			if (!audioSource)
			{
				return;
			}
			audioSource.transform.SetParent(base.transform, worldPositionStays: true);
			_sound.StartTimeOverride = 0f;
		}
		_sound.Source.transform.position = _position;
		float num = _sound.Volume / 0.3f;
		float pitchMultiplier = 1f;
		float volumeMultiplier = 1f;
		if (_sound == scanElectricityLoop)
		{
			pitchMultiplier = Mathf.Lerp(1f, 1.5f, scanBuildup);
			volumeMultiplier = Mathf.Lerp(1f, 1.2f, scanBuildup);
		}
		if (_sound == summonLoop)
		{
			pitchMultiplier = Mathf.Lerp(1f, 1.25f, summonRiseProgress);
			volumeMultiplier = Mathf.Lerp(1f, 0.65f / Mathf.Max(0.001f, _sound.Volume), summonRiseProgress);
		}
		_sound.PlayLoop(_playing, num, num, pitchMultiplier, volumeMultiplier);
	}

	internal void SoundsClear()
	{
		electricityOverrideTimer = 0f;
		summonRiseProgress = 0f;
		scanProgress = 0f;
		scanBuildup = 0f;
		scanResetStart = 0f;
		requestedLoop = Loop.None;
		loopOverrideTimer = 0f;
		LoopClear(denyLoop);
		LoopClear(idleLoop);
		LoopClear(scanFirstLoop);
		LoopClear(scanSecondLoop);
		LoopClear(summonLoop);
		LoopClear(scanElectricityLoop);
		MoonVoiceClear();
	}

	private void LoopClear(Sound _sound)
	{
		if (_sound != null && (bool)_sound.Source)
		{
			_sound.Source.Stop();
			UnityEngine.Object.Destroy(_sound.Source.gameObject);
			_sound.LoopSourceSet(null);
		}
	}
}
