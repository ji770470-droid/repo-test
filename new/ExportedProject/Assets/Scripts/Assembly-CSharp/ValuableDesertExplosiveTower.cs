using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ValuableDesertExplosiveTower : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Trigger = 1,
		Reset = 2,
		Explode = 3,
		Destroy = 4
	}

	[Serializable]
	public class BoxParticles
	{
		public List<ParticleSystem> particles;
	}

	private State stateCurrent;

	private bool stateImpulse;

	private float stateTimer;

	private PhotonView photonView;

	private PhysGrabObject physGrabObject;

	private PhysGrabObjectGrabArea physGrabArea;

	private ParticleScriptExplosion particleScriptExplosion;

	private bool triggeredByGrabber;

	private float grabberTriggerTimer;

	private float grabberResetTimer;

	public BoxCollider triggerCollider;

	public BoxCollider triggerColliderFree;

	public Transform handleGrabPoint;

	[Space]
	public BoxCollider colliderHandle;

	public BoxCollider colliderHandleUpTarget;

	public BoxCollider colliderHandleDownTarget;

	[Space]
	public Transform handleAnimationTransform;

	public Transform shakeAnimationTransform;

	[Space]
	public Transform dynamitePositionParent;

	public PrefabRef dynamitePrefabRef;

	public AnimationCurve handleCurve;

	private float handleCurveLerp;

	private bool handleState;

	[Space]
	public ShakeAnimation shakeAnimationX;

	public ShakeAnimation shakeAnimationY;

	public ShakeAnimation shakeAnimationRotation;

	[Space]
	public List<BoxParticles> boxParticles;

	private int boxParticlesIndex;

	public Sound triggerPush;

	public Sound triggerPull;

	[Space]
	public List<Sound> triggerBuildup;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		physGrabObject = GetComponent<PhysGrabObject>();
		physGrabArea = GetComponent<PhysGrabObjectGrabArea>();
		particleScriptExplosion = GetComponent<ParticleScriptExplosion>();
		SetHandleCollider(_down: false);
	}

	private void Update()
	{
		if (LevelGenerator.Instance.Generated)
		{
			StateMachine();
			HandleAnimationLogic();
			HandleGrabberOverrideLogic();
			ShakeAnimationLogic();
		}
	}

	private void StateIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0.5f;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			if (GrabberTriggerCheck())
			{
				triggeredByGrabber = true;
				StateSet(State.Trigger);
			}
			else if (CollisionTriggerCheck())
			{
				triggeredByGrabber = false;
				StateSet(State.Trigger);
			}
		}
	}

	private void StateTrigger()
	{
		if (stateImpulse)
		{
			SetHandleCollider(_down: true);
			ShakeAnimationImpulse(0.5f);
			SemiFunc.CameraShakeDistance(physGrabObject.centerPoint, 1.5f, 0.5f, 3f, 8f);
			SemiFunc.CameraShakeImpactDistance(physGrabObject.centerPoint, 1.5f, 0.1f, 3f, 8f);
			triggerPush.Play(handleAnimationTransform.position);
			stateImpulse = false;
			stateTimer = 0f;
			boxParticlesIndex = 0;
		}
		stateTimer += Time.deltaTime;
		bool flag = false;
		switch (boxParticlesIndex)
		{
		case 0:
			if (!(stateTimer > 0.5f))
			{
				break;
			}
			foreach (ParticleSystem particle in boxParticles[boxParticlesIndex].particles)
			{
				particle.Play();
			}
			boxParticlesIndex++;
			flag = true;
			break;
		case 1:
			if (!(stateTimer > 1f))
			{
				break;
			}
			foreach (ParticleSystem particle2 in boxParticles[boxParticlesIndex].particles)
			{
				particle2.Play();
			}
			boxParticlesIndex++;
			flag = true;
			break;
		case 2:
			if (!(stateTimer > 1.5f))
			{
				break;
			}
			foreach (ParticleSystem particle3 in boxParticles[boxParticlesIndex].particles)
			{
				particle3.Play();
			}
			boxParticlesIndex++;
			flag = true;
			break;
		case 3:
			if (!(stateTimer > 2.5f))
			{
				break;
			}
			foreach (BoxParticles boxParticle in boxParticles)
			{
				foreach (ParticleSystem particle4 in boxParticle.particles)
				{
					particle4.Play();
				}
			}
			boxParticlesIndex++;
			flag = true;
			break;
		}
		if (flag)
		{
			triggerBuildup[boxParticlesIndex - 1].Play(physGrabObject.centerPoint);
			ShakeAnimationImpulse(1f);
			SemiFunc.CameraShakeDistance(physGrabObject.centerPoint, 1f, 0.5f, 3f, 8f);
			SemiFunc.CameraShakeImpactDistance(physGrabObject.centerPoint, 1f, 0.1f, 3f, 8f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (stateTimer > 0.5f && (GrabberResetCheck() || CollisionResetCheck()))
			{
				StateSet(State.Reset);
			}
			else if (stateTimer > 3f)
			{
				StateSet(State.Explode);
			}
		}
	}

	private void StateReset()
	{
		if (stateImpulse)
		{
			SetHandleCollider(_down: false);
			ShakeAnimationImpulse(0.5f);
			SemiFunc.CameraShakeDistance(physGrabObject.centerPoint, 1.5f, 0.5f, 3f, 8f);
			SemiFunc.CameraShakeImpactDistance(physGrabObject.centerPoint, 1.5f, 0.1f, 3f, 8f);
			triggerPull.Play(handleAnimationTransform.position);
			stateImpulse = false;
			stateTimer = 0.2f;
		}
		stateTimer -= Time.deltaTime;
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer <= 0f)
		{
			StateSet(State.Idle);
		}
	}

	private void StateExplode()
	{
		if (stateImpulse)
		{
			ShakeAnimationImpulse(2f);
			particleScriptExplosion.Spawn(dynamitePositionParent.position, 1f, 20, 50);
			stateImpulse = false;
			stateTimer = 0.1f;
		}
		stateTimer -= Time.deltaTime;
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !(stateTimer <= 0f))
		{
			return;
		}
		physGrabObject.impactDetector.DestroyObject();
		foreach (Transform item in dynamitePositionParent.transform)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				UnityEngine.Object.Instantiate(dynamitePrefabRef.Prefab, item.position, Quaternion.identity);
			}
			else
			{
				PhotonNetwork.InstantiateRoomObject(dynamitePrefabRef.ResourcePath, item.position, Quaternion.identity, 0);
			}
			StateSet(State.Destroy);
		}
	}

	private void StateMachine()
	{
		switch (stateCurrent)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Trigger:
			StateTrigger();
			break;
		case State.Reset:
			StateReset();
			break;
		case State.Explode:
			StateExplode();
			break;
		}
	}

	private void StateSet(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != stateCurrent)
		{
			if (GameManager.Multiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, _state);
			}
			else
			{
				StateSetRPC(_state);
			}
		}
	}

	private bool GrabberTriggerCheck()
	{
		if (physGrabArea.listOfAllGrabbers.Count == 0)
		{
			grabberTriggerTimer = 0f;
			return false;
		}
		bool flag = false;
		foreach (PhysGrabber listOfAllGrabber in physGrabArea.listOfAllGrabbers)
		{
			if (Vector3.Dot(listOfAllGrabber.currentGrabForce.normalized, -triggerCollider.transform.up) > 0.5f)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			grabberTriggerTimer += Time.deltaTime;
		}
		else
		{
			grabberTriggerTimer = 0f;
		}
		return grabberTriggerTimer > 0.25f;
	}

	private bool CollisionTriggerCheck()
	{
		if (!SemiFunc.PerSecond(5f, this))
		{
			return false;
		}
		Collider[] array = Physics.OverlapBox(halfExtents: new Vector3(triggerCollider.transform.lossyScale.x * triggerCollider.size.x, triggerCollider.transform.lossyScale.y * triggerCollider.size.y, triggerCollider.transform.lossyScale.z * triggerCollider.size.z) / 2f, center: triggerCollider.transform.TransformPoint(triggerCollider.center), orientation: triggerCollider.transform.rotation, layerMask: (int)SemiFunc.LayerMaskGetPlayersAndPhysObjects() + LayerMask.GetMask("Default") + LayerMask.GetMask("PhysGrabAvoider"));
		foreach (Collider collider in array)
		{
			PlayerPhysPusher playerPhysPusher = null;
			PlayerController componentInParent = collider.GetComponentInParent<PlayerController>();
			PlayerAvatar playerAvatar;
			if ((bool)componentInParent)
			{
				playerAvatar = componentInParent.playerAvatarScript;
			}
			else
			{
				playerAvatar = collider.GetComponentInParent<PlayerAvatar>();
				if (!playerAvatar)
				{
					playerPhysPusher = collider.GetComponentInParent<PlayerPhysPusher>();
					if ((bool)playerPhysPusher)
					{
						playerAvatar = playerPhysPusher.Player;
					}
				}
			}
			if ((bool)playerAvatar)
			{
				Vector3 normalized = playerAvatar.rbVelocityRaw.normalized;
				if ((bool)playerPhysPusher)
				{
					normalized = playerPhysPusher.Rigidbody.linearVelocity.normalized;
				}
				if (Vector3.Dot(normalized, -triggerCollider.transform.up) > 0.5f)
				{
					return true;
				}
			}
			PhysGrabObject componentInParent2 = collider.GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent2)
			{
				if (componentInParent2 == physGrabObject)
				{
					continue;
				}
				if (Vector3.Dot(physGrabObject.rbVelocityBeforeImpact.normalized, -triggerCollider.transform.up) > 0.5f)
				{
					return true;
				}
			}
			if (collider.gameObject.layer == LayerMask.NameToLayer("Default") && Vector3.Dot(physGrabObject.rbVelocityBeforeImpact.normalized, triggerCollider.transform.up) > 0.5f)
			{
				return true;
			}
		}
		return false;
	}

	private bool GrabberResetCheck()
	{
		if (physGrabArea.listOfAllGrabbers.Count == 0)
		{
			grabberResetTimer = 0f;
			return false;
		}
		bool flag = false;
		foreach (PhysGrabber listOfAllGrabber in physGrabArea.listOfAllGrabbers)
		{
			if (Vector3.Dot(listOfAllGrabber.currentGrabForce.normalized, triggerCollider.transform.up) > 0.5f)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			grabberResetTimer += Time.deltaTime;
		}
		else
		{
			grabberResetTimer = 0f;
		}
		if (grabberResetTimer > 0.25f && CollisionResetCheck(_forceCheck: true))
		{
			return true;
		}
		return false;
	}

	private bool CollisionResetCheck(bool _forceCheck = false)
	{
		if (!SemiFunc.PerSecond(5f, this))
		{
			return false;
		}
		if (!_forceCheck && triggeredByGrabber)
		{
			return false;
		}
		Collider[] obj = Physics.OverlapBox(halfExtents: new Vector3(triggerColliderFree.transform.lossyScale.x * triggerColliderFree.size.x, triggerColliderFree.transform.lossyScale.y * triggerColliderFree.size.y, triggerColliderFree.transform.lossyScale.z * triggerColliderFree.size.z) / 2f, center: triggerColliderFree.transform.TransformPoint(triggerColliderFree.center), orientation: triggerColliderFree.transform.rotation, layerMask: (int)SemiFunc.LayerMaskGetPlayersAndPhysObjects() + LayerMask.GetMask("Default"));
		bool result = true;
		Collider[] array = obj;
		for (int i = 0; i < array.Length; i++)
		{
			if (!(array[i].GetComponentInParent<ValuableDesertExplosiveTower>() == this))
			{
				result = false;
			}
		}
		return result;
	}

	private void SetHandleCollider(bool _down)
	{
		BoxCollider boxCollider = colliderHandleUpTarget;
		if (_down)
		{
			boxCollider = colliderHandleDownTarget;
		}
		colliderHandle.transform.localPosition = boxCollider.transform.localPosition;
		colliderHandle.transform.localRotation = boxCollider.transform.localRotation;
		colliderHandle.transform.localScale = boxCollider.transform.localScale;
		colliderHandle.center = boxCollider.center;
		colliderHandle.size = boxCollider.size;
	}

	private void HandleAnimationLogic()
	{
		if (stateCurrent == State.Idle || stateCurrent == State.Reset)
		{
			if (!handleState)
			{
				handleState = true;
				handleCurveLerp = 0f;
			}
			if (handleCurveLerp < 1f)
			{
				handleCurveLerp += 2f * Time.deltaTime;
				handleAnimationTransform.localPosition = new Vector3(0f, Mathf.LerpUnclamped(-0.33f, 0f, handleCurve.Evaluate(handleCurveLerp)), 0f);
			}
		}
		else
		{
			if (handleState)
			{
				handleState = false;
				handleCurveLerp = 0f;
			}
			if (handleCurveLerp < 1f)
			{
				handleCurveLerp += 2f * Time.deltaTime;
				handleAnimationTransform.localPosition = new Vector3(0f, Mathf.LerpUnclamped(0f, -0.33f, handleCurve.Evaluate(handleCurveLerp)), 0f);
			}
		}
	}

	private void HandleGrabberOverrideLogic()
	{
		foreach (PhysGrabber listOfAllGrabber in physGrabArea.listOfAllGrabbers)
		{
			listOfAllGrabber.OverrideGrabPoint(handleGrabPoint.transform);
		}
	}

	private void ShakeAnimationImpulse(float _multiplier)
	{
		shakeAnimationX.Set(0.02f * _multiplier, 0.0025f * _multiplier);
		shakeAnimationY.Set(0.02f * _multiplier, 0.0025f * _multiplier);
		shakeAnimationRotation.Set(1f * _multiplier, 0.3f * _multiplier);
	}

	private void ShakeAnimationLogic()
	{
		shakeAnimationX.UpdateShake();
		shakeAnimationY.UpdateShake();
		shakeAnimationRotation.UpdateShake();
		shakeAnimationTransform.localPosition = new Vector2(shakeAnimationX.Get(), shakeAnimationY.Get());
		shakeAnimationTransform.localRotation = Quaternion.Euler(shakeAnimationRotation.Get(), 0f, 0f);
	}

	[PunRPC]
	private void StateSetRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			stateCurrent = _state;
			stateImpulse = true;
			stateTimer = 0f;
			StateMachine();
		}
	}
}
