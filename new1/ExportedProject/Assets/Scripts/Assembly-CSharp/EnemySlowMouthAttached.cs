using System.Collections.Generic;
using UnityEngine;

public class EnemySlowMouthAttached : MonoBehaviour
{
	public enum State
	{
		Intro = 0,
		Idle = 1,
		Puke = 2,
		Outro = 3
	}

	internal bool debug;

	internal EnemySlowMouth enemySlowMouth;

	internal State state;

	internal State statePrev;

	private bool stateStart = true;

	private float stateTimer;

	internal PlayerAvatar playerTarget;

	internal bool showDebug;

	public Transform localParentTransform;

	public SemiPuke semiPuke;

	public AnimationCurve curveIntroOutro;

	public Transform pukeCapsuleTransform;

	public MeshRenderer pukeCapsuleRenderer;

	public Transform topJawTransform;

	public Transform botJawTransform;

	private Quaternion topJawStartRotation;

	private Quaternion botJawStartRotation;

	private Quaternion topJawTargetRotation;

	private Quaternion botJawTargetRotation;

	private Vector3 jawStartPosition;

	private Vector3 jawTargetPosition;

	private SpringQuaternion topJawSpring;

	private SpringQuaternion botJawSpring;

	private SpringVector3 jawPositionSpring;

	private float openAngleTarget = 125f;

	private float pukeTimer;

	public List<ParticleSystem> pukeParticles;

	public SemiPuke otherSemiPuke;

	public Transform otherTopJawTransform;

	public Transform otherBotJawTransform;

	public Transform particles;

	private SpringFloat springFloatScale;

	private float scaleTarget = 1f;

	public List<Transform> eyeTransforms;

	private float loudnessAdd;

	private SpringFloat loudnessSpring;

	private float loudnessTarget;

	private void Start()
	{
		jawPositionSpring = new SpringVector3();
		jawPositionSpring.damping = 0.5f;
		jawPositionSpring.speed = 20f;
		topJawSpring = new SpringQuaternion();
		topJawSpring.damping = 0.5f;
		topJawSpring.speed = 20f;
		botJawSpring = new SpringQuaternion();
		botJawSpring.damping = 0.5f;
		botJawSpring.speed = 20f;
		topJawStartRotation = topJawTransform.localRotation;
		botJawStartRotation = botJawTransform.localRotation;
		topJawTargetRotation = topJawStartRotation;
		botJawTargetRotation = topJawStartRotation;
		jawStartPosition = localParentTransform.localPosition;
		loudnessSpring = new SpringFloat();
		loudnessSpring.damping = 0.5f;
		loudnessSpring.speed = 20f;
		springFloatScale = new SpringFloat();
		springFloatScale.damping = 0.35f;
		springFloatScale.speed = 10f;
		otherTopJawTransform.localScale = Vector3.one * 2f;
		springFloatScale.lastPosition = 2f;
	}

	private void StateIntro()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 1f;
			if ((bool)playerTarget && playerTarget.isLocal)
			{
				float num = 125f;
				topJawTransform.localRotation = Quaternion.Euler(num, 0f, 0f);
				botJawTransform.localRotation = Quaternion.Euler(0f - num, 0f, 0f);
				topJawSpring.lastRotation = topJawTransform.localRotation;
				botJawSpring.lastRotation = botJawTransform.localRotation;
				jawTargetPosition = jawStartPosition;
				localParentTransform.localPosition = jawTargetPosition + new Vector3(0f, -1f, -1f);
				jawPositionSpring.lastPosition = localParentTransform.localPosition;
			}
		}
		loudnessTarget = 0f;
		scaleTarget = 1f;
		if ((bool)playerTarget && playerTarget.isLocal)
		{
			float t = curveIntroOutro.Evaluate(1f - stateTimer);
			openAngleTarget = Mathf.LerpUnclamped(125f, 0f, t);
			topJawTargetRotation = topJawStartRotation * Quaternion.Euler(openAngleTarget, 0f, 0f);
			botJawTargetRotation = botJawStartRotation * Quaternion.Euler(0f - openAngleTarget, 0f, 0f);
		}
		if (stateTimer < 0f)
		{
			StateSet(State.Idle);
		}
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateStart = false;
			if ((bool)playerTarget && playerTarget.isLocal)
			{
				botJawTargetRotation = botJawStartRotation;
				topJawTargetRotation = topJawStartRotation;
				jawTargetPosition = jawStartPosition;
				if (statePrev == State.Puke)
				{
					GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 8f, localParentTransform.position, 0.1f);
					GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, localParentTransform.position, 0.1f);
				}
			}
		}
		loudnessTarget = 0f;
		scaleTarget = 1f;
		if ((bool)playerTarget && playerTarget.isLocal)
		{
			botJawTargetRotation = botJawStartRotation * Quaternion.Euler(-2f * Mathf.Sin(Time.time * 2f), 0f, 0f);
			topJawTargetRotation = topJawStartRotation * Quaternion.Euler(2f * Mathf.Sin(Time.time * 2f), 0f, 0f);
			float value = 10f;
			botJawSpring.speed = 20f;
			topJawSpring.speed = 20f;
			if ((bool)playerTarget.voiceChat)
			{
				value = playerTarget.voiceChat.clipLoudness * 100f;
			}
			value = Mathf.Clamp(value, 0f, 10f);
			topJawTargetRotation *= Quaternion.Euler(topJawStartRotation.x + value, topJawStartRotation.y, topJawStartRotation.z);
			botJawTargetRotation *= Quaternion.Euler(botJawStartRotation.x - value, botJawStartRotation.y, botJawStartRotation.z);
			if (SemiFunc.PerSecond(15f, this))
			{
				topJawSpring.springVelocity = Random.insideUnitSphere * 0.2f;
				botJawSpring.springVelocity = Random.insideUnitSphere * 0.2f;
			}
		}
	}

	private void StatePuke()
	{
		if (!playerTarget)
		{
			return;
		}
		if (stateStart)
		{
			stateStart = false;
			if (playerTarget.isLocal)
			{
				Vector3 localScale = pukeCapsuleTransform.localScale;
				localScale.x = 0f;
				GameDirector.instance.CameraShake.ShakeDistance(4f, 3f, 8f, localParentTransform.position, 0.1f);
				GameDirector.instance.CameraImpact.ShakeDistance(6f, 3f, 8f, localParentTransform.position, 0.1f);
				pukeCapsuleTransform.localScale = localScale;
			}
		}
		float num = Mathf.Sin(Time.time * 40f) * 0.05f;
		loudnessTarget = 0.2f + num;
		scaleTarget = 1f;
		if (playerTarget.isLocal)
		{
			GameDirector.instance.CameraShake.ShakeDistance(4f, 3f, 8f, localParentTransform.position, 0.1f);
		}
		if (semiPuke.gameObject.activeInHierarchy)
		{
			semiPuke.PukeActive(semiPuke.transform.position, playerTarget.localCamera.transform.rotation);
		}
		else
		{
			otherSemiPuke.PukeActive(otherSemiPuke.transform.position, playerTarget.localCamera.GetOverrideTransform().rotation);
		}
		pukeTimer = 0.2f;
		if (playerTarget.isLocal)
		{
			botJawTargetRotation = botJawStartRotation * Quaternion.Euler(-25f, 0f, 0f);
			topJawTargetRotation = topJawStartRotation * Quaternion.Euler(25f, 0f, 0f);
			if (SemiFunc.PerSecond(15f, this))
			{
				topJawSpring.springVelocity = Random.insideUnitSphere * 5f;
				botJawSpring.springVelocity = Random.insideUnitSphere * 5f;
			}
		}
	}

	private void StateOutro()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 1f;
			particles.gameObject.SetActive(value: true);
			if ((bool)playerTarget && playerTarget.isLocal)
			{
				GameDirector.instance.CameraShake.Shake(1f, 0.1f);
				GameDirector.instance.CameraImpact.Shake(2f, 0.05f);
			}
		}
		loudnessTarget = 0f;
		scaleTarget = 0f;
		if ((bool)playerTarget && playerTarget.isLocal)
		{
			float t = curveIntroOutro.Evaluate(1f - stateTimer);
			openAngleTarget = Mathf.LerpUnclamped(0f, 125f, t);
			topJawTargetRotation = topJawStartRotation * Quaternion.Euler(openAngleTarget, 0f, 0f);
			botJawTargetRotation = botJawStartRotation * Quaternion.Euler(0f - openAngleTarget, 0f, 0f);
			jawTargetPosition = Vector3.LerpUnclamped(jawStartPosition, jawStartPosition + new Vector3(0f, 0.2f, -0.4f), t);
		}
		if (stateTimer < 0f)
		{
			if ((bool)enemySlowMouth && enemySlowMouth.currentState != EnemySlowMouth.State.Detach && enemySlowMouth.currentState != EnemySlowMouth.State.Leave)
			{
				enemySlowMouth.UpdateState(EnemySlowMouth.State.Detach);
			}
			Object.Destroy(otherTopJawTransform.gameObject);
			Object.Destroy(otherBotJawTransform.gameObject);
			Object.Destroy(localParentTransform.gameObject);
			Object.Destroy(base.gameObject);
		}
	}

	private void StateSynchingWithParentEnemy()
	{
		if (!enemySlowMouth && !debug)
		{
			StateSet(State.Outro);
			return;
		}
		bool flag = (bool)enemySlowMouth && enemySlowMouth.currentState == EnemySlowMouth.State.Puke;
		bool flag2 = (bool)enemySlowMouth && (enemySlowMouth.currentState == EnemySlowMouth.State.Attached || enemySlowMouth.currentState == EnemySlowMouth.State.Puke || enemySlowMouth.currentState == EnemySlowMouth.State.Detach);
		if (debug | flag2)
		{
			if (flag)
			{
				StateSet(State.Puke);
			}
			else if (state != State.Intro)
			{
				StateSet(State.Idle);
			}
		}
		else
		{
			StateSet(State.Outro);
		}
	}

	private void StateMachine()
	{
		if (stateTimer > 0f)
		{
			stateTimer -= Time.deltaTime;
		}
		switch (state)
		{
		case State.Intro:
			StateIntro();
			break;
		case State.Idle:
			StateIdle();
			break;
		case State.Puke:
			StatePuke();
			break;
		case State.Outro:
			StateOutro();
			break;
		}
	}

	public void StateSet(State newState)
	{
		if (state != newState)
		{
			statePrev = state;
			state = newState;
			stateStart = true;
			stateTimer = 0f;
		}
	}

	private void PukeParticles(bool _play)
	{
		foreach (ParticleSystem pukeParticle in pukeParticles)
		{
			if (_play)
			{
				if (!pukeParticle.isPlaying)
				{
					pukeParticle.Play();
				}
			}
			else if (pukeParticle.isPlaying)
			{
				pukeParticle.Stop();
			}
		}
	}

	private void Update()
	{
		if ((bool)playerTarget && (bool)playerTarget.voiceChat)
		{
			playerTarget.voiceChat.OverrideClipLoudnessAnimationValue(loudnessAdd);
		}
		loudnessAdd = SemiFunc.SpringFloatGet(loudnessSpring, loudnessTarget);
		if ((bool)playerTarget)
		{
			Quaternion rotation = playerTarget.playerAvatarVisuals.playerEyes.eyeLeft.rotation;
			Quaternion rotation2 = playerTarget.playerAvatarVisuals.playerEyes.eyeRight.rotation;
			eyeTransforms[0].rotation = rotation;
			eyeTransforms[1].rotation = rotation2;
		}
		StateSynchingWithParentEnemy();
		StateMachine();
		otherTopJawTransform.localScale = Vector3.one * SemiFunc.SpringFloatGet(springFloatScale, scaleTarget);
		otherBotJawTransform.localScale = Vector3.one * SemiFunc.SpringFloatGet(springFloatScale, scaleTarget);
		if ((bool)playerTarget && playerTarget.isLocal)
		{
			if (pukeTimer > 0f && localParentTransform.gameObject.activeInHierarchy)
			{
				PukeParticles(_play: true);
				pukeTimer -= Time.deltaTime;
				pukeCapsuleTransform.localScale = Vector3.Lerp(pukeCapsuleTransform.localScale, Vector3.one, Time.deltaTime * 5f);
				pukeCapsuleTransform.localScale += Vector3.one * Mathf.Sin(Time.time * 30f) * 0.01f;
				pukeCapsuleTransform.localScale += Vector3.one * Mathf.Sin(Time.time * 60f) * 0.01f;
				Vector2 textureOffset = pukeCapsuleRenderer.material.GetTextureOffset("_MainTex");
				textureOffset.x -= Time.deltaTime * 1.5f;
				pukeCapsuleRenderer.material.SetTextureOffset("_MainTex", textureOffset);
				if (!pukeCapsuleTransform.gameObject.activeSelf)
				{
					pukeCapsuleTransform.localScale = Vector3.zero;
					pukeCapsuleTransform.gameObject.SetActive(value: true);
				}
			}
			else
			{
				PukeParticles(_play: false);
				pukeCapsuleTransform.localScale = Vector3.Lerp(pukeCapsuleTransform.localScale, Vector3.zero, Time.deltaTime * 5f);
				if (pukeCapsuleTransform.localScale.x < 0.01f && pukeCapsuleTransform.gameObject.activeSelf)
				{
					pukeCapsuleTransform.localScale = Vector3.zero;
					pukeCapsuleTransform.gameObject.SetActive(value: false);
				}
			}
			localParentTransform.localPosition = SemiFunc.SpringVector3Get(jawPositionSpring, jawTargetPosition);
			topJawTransform.localRotation = SemiFunc.SpringQuaternionGet(topJawSpring, topJawTargetRotation);
			botJawTransform.localRotation = SemiFunc.SpringQuaternionGet(botJawSpring, botJawTargetRotation);
		}
		if ((bool)playerTarget && playerTarget.isLocal)
		{
			bool flag = showDebug || playerTarget.localCamera.GetOverrideActive() || playerTarget.playerAvatarVisuals.showSelfOverrideTimer > 0f;
			localParentTransform.gameObject.SetActive(!flag);
			otherTopJawTransform.gameObject.SetActive(flag);
			otherBotJawTransform.gameObject.SetActive(flag);
		}
	}

	private void OnDisable()
	{
		if ((bool)playerTarget && playerTarget.isDisabled)
		{
			if ((bool)enemySlowMouth)
			{
				enemySlowMouth.UpdateState(EnemySlowMouth.State.Detach);
				Transform overrideTransform = playerTarget.localCamera.GetOverrideTransform();
				enemySlowMouth.detachPosition = overrideTransform.position;
				enemySlowMouth.detachRotation = overrideTransform.rotation;
			}
			Object.Destroy(otherTopJawTransform.gameObject);
			Object.Destroy(otherBotJawTransform.gameObject);
			Object.Destroy(localParentTransform.gameObject);
			Object.Destroy(base.gameObject);
		}
	}
}
