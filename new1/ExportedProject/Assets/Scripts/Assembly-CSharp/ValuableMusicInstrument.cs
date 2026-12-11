using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ValuableMusicInstrument : MonoBehaviour
{
	public enum Instrument
	{
		Harmonica = 0,
		PanFlute = 1,
		MouthHarp = 2,
		Ocarina = 3
	}

	public enum State
	{
		Idle = 0,
		Grabbed = 1,
		Attached = 2,
		Detaching = 3
	}

	private bool debug;

	public Instrument instrument;

	public float alignmentDistance = 0.35f;

	public bool useCustomAlignmentPoint;

	public Transform customAlignmentPoint;

	public Sound sfxAttach;

	public Sound sfxDetach;

	public List<Sound> sfxLoops;

	public Sound sfxOneShots;

	public float loudnessReleaseSpeed = 2f;

	public float loudnessThreshold = 0.1f;

	private float semitone = 0.041666f;

	public Sound sfxHarmonicaLoop01;

	public Sound sfxHarmonicaLoop02;

	public Sound sfxHarmonicaLoop03;

	public Sound sfxHarmonicaFillIntro;

	public Sound sfxHarmonicaFillLoop;

	private float harmonicaFillPitch = 0.5f;

	private bool harmonicaFillImpulse;

	private AudioSource harmonicaFillIntroSource;

	public Sound sfxMouthHarpLoudShort;

	public Sound sfxMouthHarpLoudLong;

	public Sound sfxMouthHarpQuiet;

	public Transform mouthHarpSpringTransform;

	private float mouthHarpSpringAmplitude = 8f;

	private float mouthHarpSpringFrequency = 10f;

	private float mouthHarpSpringTimerMax = 0.6f;

	private float mouthHarpSpringTimer;

	private bool mouthHarpSpringPlaying;

	private int mouthHarpGrabbersPrevious;

	private float mouthHarpToneInterval = 0.33f;

	private float mouthHarpToneTimer;

	private bool mouthHarpPlayLongNext;

	public List<Sound> sfxPanFluteLoops;

	public Transform panFluteLoopPosition;

	public float panFluteLoudnessBoost = 4f;

	private float panFluteLookRange = 90f;

	private Vector3 panFluteForwardReference;

	private Vector3 panFluteUpReference;

	private float panFlutePitchOffset;

	private float panFluteOneShotInterval = 0.1f;

	private float panFluteOneShotTimer;

	private int panFluteLoopIndexPrevious = -1;

	private State currentState;

	private float stateTimer;

	private bool stateImpulse;

	private float detachCooldown = 1f;

	private Rigidbody rb;

	private PhysGrabObject physGrabObject;

	private PlayerAvatar attachedPlayer;

	private PhotonView photonView;

	private float attachDistance = 1f;

	private float attachTimer;

	private bool active;

	private int activeLoopIndex;

	private float currentLoudness;

	private float investigationRadius = 7.5f;

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		physGrabObject = GetComponent<PhysGrabObject>();
		photonView = GetComponent<PhotonView>();
		sfxHarmonicaLoop01.StartTimeOverride = 0f;
		sfxHarmonicaLoop02.StartTimeOverride = 0f;
		sfxHarmonicaLoop03.StartTimeOverride = 0f;
		sfxHarmonicaFillLoop.StartTimeOverride = 0f;
		foreach (Sound sfxPanFluteLoop in sfxPanFluteLoops)
		{
			sfxPanFluteLoop.StartTimeOverride = 0f;
		}
		if (!useCustomAlignmentPoint)
		{
			GameObject gameObject = new GameObject("Custom Alignment Point");
			gameObject.transform.SetParent(physGrabObject.transform);
			customAlignmentPoint = gameObject.transform;
			customAlignmentPoint.localRotation = Quaternion.identity;
		}
		if (instrument != Instrument.PanFlute)
		{
			return;
		}
		float volumeRandom = UnityEngine.Random.Range(0f, 0.5f);
		foreach (Sound sfxPanFluteLoop2 in sfxPanFluteLoops)
		{
			sfxPanFluteLoop2.PitchRandom = 0f;
			sfxPanFluteLoop2.VolumeRandom = volumeRandom;
		}
	}

	private void Update()
	{
		DebugRuben();
		StateMachine(isFixedUpdate: false);
		SoundUpdate();
		VisualsUpdate();
	}

	private void FixedUpdate()
	{
		StateMachine(isFixedUpdate: true);
	}

	private void StateMachine(bool isFixedUpdate)
	{
		switch (currentState)
		{
		case State.Idle:
			StateIdle(isFixedUpdate);
			break;
		case State.Grabbed:
			StateGrabbed(isFixedUpdate);
			break;
		case State.Attached:
			StateAttached(isFixedUpdate);
			break;
		case State.Detaching:
			StateDetaching(isFixedUpdate);
			break;
		}
	}

	private void SetState(State newState)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState != newState)
		{
			int num = -1;
			if ((bool)attachedPlayer && SemiFunc.IsMultiplayer())
			{
				num = attachedPlayer.photonView.ViewID;
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetStateRPC", RpcTarget.All, newState, num);
			}
			else
			{
				SetStateRPC(newState, num);
			}
		}
	}

	private void StateIdle(bool isFixedUpdate)
	{
		if (IsGrabbed())
		{
			SetState(State.Grabbed);
		}
	}

	private void StateGrabbed(bool isFixedUpdate)
	{
		if (isFixedUpdate)
		{
			return;
		}
		if (!IsGrabbed())
		{
			SetState(State.Idle);
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerGetNearestPlayerAvatarWithinRange(attachDistance, base.transform.position);
		if ((bool)playerAvatar)
		{
			attachedPlayer = playerAvatar;
			SetState(State.Attached);
		}
	}

	private void StateAttached(bool isFixedUpdate)
	{
		if (stateImpulse)
		{
			attachTimer = 1f;
			sfxAttach.Play(base.transform);
			if (!useCustomAlignmentPoint)
			{
				customAlignmentPoint.position = physGrabObject.centerPoint;
			}
			if (instrument == Instrument.PanFlute)
			{
				panFluteForwardReference = attachedPlayer.transform.forward;
				panFluteUpReference = attachedPlayer.transform.up;
			}
			EnemySetInvestigate();
			stateImpulse = false;
		}
		if (SemiFunc.PerSecond(5f, this))
		{
			foreach (PhysGrabber item in physGrabObject.playerGrabbing)
			{
				if (item.isLocal)
				{
					item.OverrideGrabDistance(Vector3.Distance(item.playerAvatar.localCamera.GetOverrideTransform().position, item.physGrabPointPullerPosition));
				}
			}
		}
		if (!isFixedUpdate && attachTimer > 0f)
		{
			attachTimer -= Time.deltaTime;
		}
		if (!IsGrabbed() || !attachedPlayer || attachedPlayer.isDisabled || AnyGrabbingPlayerPushingOrPulling())
		{
			SetState(State.Detaching);
			return;
		}
		if (SemiFunc.IsMultiplayer() && attachedPlayer.voiceChatFetched)
		{
			attachedPlayer.voiceChat.OverrideVolumeMute();
		}
		Vector3 vector = attachedPlayer.playerAvatarVisuals.headUpTransform.forward * alignmentDistance;
		if (!attachedPlayer.isCrawling)
		{
			float num = 0.81f;
			float num2 = Vector3.Dot(attachedPlayer.playerAvatarVisuals.headUpTransform.forward, Vector3.up);
			vector *= 1f + Mathf.Max(num2 * num, 0f);
		}
		Vector3 vector2 = attachedPlayer.playerAvatarVisuals.headUpTransform.up * 0.05f;
		Vector3 vector3 = vector + vector2;
		Vector3 vector4 = attachedPlayer.playerAvatarVisuals.headUpTransform.position + vector3;
		Quaternion quaternion = Quaternion.LookRotation(attachedPlayer.playerAvatarVisuals.headUpTransform.position - customAlignmentPoint.position, attachedPlayer.playerAvatarVisuals.headUpTransform.up);
		active = currentState == State.Attached;
		if (debug)
		{
			Debug.DrawLine(customAlignmentPoint.position, vector4, Color.magenta);
			Debug.DrawRay(vector4, Vector3.up, Color.green, 0.2f);
			Debug.DrawRay(attachedPlayer.playerAvatarVisuals.headUpTransform.position, attachedPlayer.playerAvatarVisuals.headUpTransform.forward, Color.red, 0.2f);
			Debug.DrawRay(physGrabObject.centerPoint, Vector3.up, Color.yellow, 0.2f);
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!isFixedUpdate)
		{
			if (!physGrabObject.isRotating)
			{
				physGrabObject.OverrideTorqueStrength(0f);
				physGrabObject.OverrideAngularDrag(20f);
			}
		}
		else
		{
			Vector3 vector5 = SemiFunc.PhysFollowPosition(customAlignmentPoint.transform.position, vector4, rb.linearVelocity, 8f);
			rb.AddForce(vector5 * 10f * rb.mass * Time.fixedDeltaTime, ForceMode.Impulse);
			physGrabObject.OverrideZeroGravity();
			Quaternion rotation = Quaternion.Inverse(rb.transform.rotation) * customAlignmentPoint.rotation;
			Quaternion targetRotation = quaternion * Quaternion.Inverse(rotation);
			Vector3 vector6 = SemiFunc.PhysFollowRotation(rb.transform, targetRotation, rb, 5f);
			rb.AddTorque(vector6 * 10f * rb.mass * Time.fixedDeltaTime, ForceMode.Impulse);
		}
	}

	private void StateDetaching(bool isFixedUpdate)
	{
		if (stateImpulse)
		{
			attachedPlayer = null;
			active = false;
			stateTimer = detachCooldown;
			sfxDetach.Play(base.transform);
			EnemyDirector.instance.SetInvestigate(base.transform.position, investigationRadius);
			stateImpulse = false;
		}
		if (isFixedUpdate)
		{
			return;
		}
		stateTimer -= Time.deltaTime;
		if (!(stateTimer > 0f))
		{
			if (IsGrabbed())
			{
				SetState(State.Grabbed);
				return;
			}
			SetState(State.Idle);
			activeLoopIndex = -1;
		}
	}

	private bool IsGrabbed()
	{
		return physGrabObject.playerGrabbing.Count != 0;
	}

	private bool IsLouderThan(float threshold)
	{
		return currentLoudness > threshold;
	}

	private bool AnyGrabbingPlayerPushingOrPulling()
	{
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if ((item.isPushing || item.isPulling) && attachTimer <= 0f)
			{
				return true;
			}
		}
		return false;
	}

	private float GetAttachedPlayerLoudness()
	{
		float num = 0f;
		if (!attachedPlayer)
		{
			return num;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			return 1f;
		}
		if (attachedPlayer.voiceChatFetched && attachedPlayer.voiceChat.clipLoudness > 0.005f)
		{
			num += attachedPlayer.voiceChat.clipLoudness;
		}
		return Mathf.Clamp(num * 8f, 0f, 1f);
	}

	private void EnemySetInvestigate()
	{
		EnemyDirector.instance.SetInvestigate(base.transform.position, investigationRadius);
	}

	private void SoundUpdate()
	{
		LoudnessUpdate();
		switch (instrument)
		{
		case Instrument.Harmonica:
			SoundHarmonica();
			break;
		case Instrument.PanFlute:
			SoundPanFlute();
			break;
		case Instrument.MouthHarp:
			SoundMouthHarp();
			break;
		}
	}

	private void LoopInvestigate(float threshold)
	{
		if (active && IsLouderThan(threshold) && SemiFunc.PerSecond(2f, this))
		{
			EnemySetInvestigate();
		}
	}

	private void LoudnessUpdate()
	{
		float num = Mathf.Max(0f, GetAttachedPlayerLoudness());
		if (num >= currentLoudness)
		{
			currentLoudness = num;
			return;
		}
		loudnessReleaseSpeed = 1.5f;
		currentLoudness = Mathf.MoveTowards(currentLoudness, num, loudnessReleaseSpeed * Time.deltaTime);
	}

	private void SoundHarmonica()
	{
		LoopInvestigate(loudnessThreshold);
		sfxHarmonicaLoop01.PlayLoop(active, 3f, 1f, 1f, ActiveLoopVolume(0));
		sfxHarmonicaLoop02.PlayLoop(active, 3f, 1f, 1f, ActiveLoopVolume(1));
		sfxHarmonicaLoop03.PlayLoop(active, 3f, 1f, 1f, ActiveLoopVolume(2));
		sfxHarmonicaFillLoop.PlayLoop(active, 0.5f, 1f, harmonicaFillPitch, ActiveLoopVolume(3));
		if (activeLoopIndex == 3)
		{
			if (!harmonicaFillImpulse)
			{
				harmonicaFillIntroSource = sfxHarmonicaFillIntro.Play(base.transform.position);
				harmonicaFillImpulse = true;
			}
			if ((bool)harmonicaFillIntroSource)
			{
				harmonicaFillIntroSource.pitch = harmonicaFillPitch;
			}
		}
		else
		{
			harmonicaFillImpulse = false;
		}
		if (!attachedPlayer)
		{
			activeLoopIndex = -1;
			return;
		}
		float num = Vector3.Dot(attachedPlayer.localCamera.transform.forward, Vector3.up);
		if (num < 0.55f)
		{
			if (!(num < -0.3f))
			{
				if (num < 0.2f)
				{
					activeLoopIndex = 1;
				}
				else
				{
					activeLoopIndex = 2;
				}
			}
			else
			{
				activeLoopIndex = 0;
			}
		}
		else if (num >= 0.55f)
		{
			activeLoopIndex = 3;
			harmonicaFillPitch = Mathf.Lerp(1f - semitone * 4f, 1f, Mathf.InverseLerp(0.55f, 0.94f, num));
		}
		else
		{
			activeLoopIndex = -1;
		}
		float ActiveLoopVolume(int _loopIndex)
		{
			if (activeLoopIndex == _loopIndex)
			{
				return currentLoudness;
			}
			return 0f;
		}
	}

	private void SoundMouthHarp()
	{
		if (!active)
		{
			mouthHarpToneTimer = 0f;
		}
		else if (mouthHarpToneTimer > 0f)
		{
			mouthHarpToneTimer -= Time.deltaTime;
		}
		else if (IsLouderThan(loudnessThreshold) || !SemiFunc.IsMultiplayer())
		{
			MouthHarpPlayTone();
			mouthHarpToneTimer = mouthHarpToneInterval;
		}
	}

	private void SoundPanFlute()
	{
		LoopInvestigate(loudnessThreshold);
		if (panFluteOneShotTimer > 0f)
		{
			panFluteOneShotTimer -= Time.deltaTime;
		}
		for (int i = 0; i < sfxPanFluteLoops.Count; i++)
		{
			sfxPanFluteLoops[i].PlayLoop(active, 3f, 1f, 1f + panFlutePitchOffset, ActiveLoopVolume(i));
		}
		if (!attachedPlayer)
		{
			activeLoopIndex = -1;
			panFluteLoopIndexPrevious = -1;
			return;
		}
		Vector3 to = Vector3.ProjectOnPlane(attachedPlayer.playerAvatarVisuals.headUpTransform.forward, panFluteUpReference);
		float num = Vector3.SignedAngle(panFluteForwardReference, to, panFluteUpReference);
		float num2 = Mathf.Clamp(num, 0f - panFluteLookRange, panFluteLookRange);
		float num3 = num - num2;
		if (num3 != 0f)
		{
			panFluteForwardReference = Quaternion.AngleAxis(num3, panFluteUpReference) * panFluteForwardReference;
		}
		float num4 = Mathf.InverseLerp(0f - panFluteLookRange, panFluteLookRange, num2) * (float)sfxPanFluteLoops.Count;
		activeLoopIndex = Mathf.Clamp(Mathf.FloorToInt(num4), 0, sfxPanFluteLoops.Count - 1);
		if (activeLoopIndex != panFluteLoopIndexPrevious && panFluteOneShotTimer <= 0f && IsLouderThan(loudnessThreshold))
		{
			panFluteOneShotTimer = panFluteOneShotInterval;
		}
		panFluteLoopIndexPrevious = activeLoopIndex;
		float t = num4 - (float)activeLoopIndex;
		float num5 = semitone / 2f;
		panFlutePitchOffset = Mathf.Lerp(0f - num5, num5, t);
		float ActiveLoopVolume(int _loopIndex)
		{
			if (activeLoopIndex == _loopIndex)
			{
				return Mathf.Clamp01(currentLoudness * panFluteLoudnessBoost);
			}
			return 0f;
		}
	}

	private void MouthHarpPlayTone()
	{
		Sound sound = sfxMouthHarpLoudShort;
		if (mouthHarpPlayLongNext)
		{
			sound = sfxMouthHarpLoudLong;
		}
		mouthHarpPlayLongNext = !mouthHarpPlayLongNext;
		sound.Play(base.transform);
		EnemySetInvestigate();
		MouthHarpTriggerSpring();
	}

	private void MouthHarpPluck()
	{
		Sound sound = sfxMouthHarpQuiet;
		if (currentState == State.Attached)
		{
			sound = sfxMouthHarpLoudLong;
		}
		sound.Play(base.transform);
		EnemyDirector.instance.SetInvestigate(base.transform.position, investigationRadius);
		MouthHarpTriggerSpring();
	}

	private void VisualsUpdate()
	{
		switch (instrument)
		{
		case Instrument.Harmonica:
			VisualsHarmonica();
			break;
		case Instrument.MouthHarp:
			VisualsMouthHarp();
			break;
		case Instrument.PanFlute:
			VisualsPanFlute();
			break;
		}
	}

	private void VisualsHarmonica()
	{
	}

	private void VisualsMouthHarp()
	{
		int count = physGrabObject.playerGrabbing.Count;
		if (count > mouthHarpGrabbersPrevious)
		{
			MouthHarpPluck();
		}
		mouthHarpGrabbersPrevious = count;
		MouthHarpSpringAnimUpdate();
	}

	private void VisualsPanFlute()
	{
	}

	private void MouthHarpTriggerSpring()
	{
		mouthHarpSpringTimer = 0f;
		mouthHarpSpringPlaying = true;
	}

	private void MouthHarpSpringAnimUpdate()
	{
		if (mouthHarpSpringPlaying)
		{
			mouthHarpSpringTimer += Time.deltaTime;
			float num = mouthHarpSpringTimer / mouthHarpSpringTimerMax;
			if (num >= 1f)
			{
				mouthHarpSpringPlaying = false;
				mouthHarpSpringTransform.localRotation = Quaternion.identity;
			}
			else
			{
				float x = mouthHarpSpringAmplitude * Mathf.Sin(MathF.PI * 2f * mouthHarpSpringFrequency * num) * (1f - num);
				mouthHarpSpringTransform.localRotation = Quaternion.Euler(x, 0f, 0f);
			}
		}
	}

	[PunRPC]
	private void SetStateRPC(State state, int attachedPlayerViewID, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			currentState = state;
			stateTimer = 0f;
			stateImpulse = true;
			if (SemiFunc.IsMultiplayer())
			{
				attachedPlayer = SemiFunc.PlayerAvatarGetFromPhotonID(attachedPlayerViewID);
			}
		}
	}

	private void DebugRuben()
	{
		if (SemiFunc.KeyDownRuben(KeyCode.O))
		{
			debug = !debug;
			SemiLogger.LogRuben("Debug: " + debug);
		}
		if (SemiFunc.KeyDownRuben(KeyCode.E) && debug)
		{
			int index = 2;
			SemiFunc.DebugSoundIndex(sfxDetach, index, base.transform);
		}
	}
}
