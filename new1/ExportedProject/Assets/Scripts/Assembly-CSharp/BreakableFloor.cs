using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class BreakableFloor : MonoBehaviour
{
	private enum State
	{
		Idle = 0,
		Breaking = 1,
		Break = 2,
		Broken = 3
	}

	[Serializable]
	public class ObjectSwitch
	{
		public string name;

		public GameObject idle;

		public GameObject broken;
	}

	private State stateCurrent;

	private bool stateImpulse;

	private float stateTimer;

	private bool quickBreak;

	private bool instantBreak;

	private PhotonView photonView;

	private BreakableFloorTrigger breakableFloorTrigger;

	private List<DirtFinderMapFloor> mapFloors = new List<DirtFinderMapFloor>();

	private BreakableFloorCondition[] breakableFloorConditions;

	public GameObject playerCollision;

	public BoxCollider stunCollider;

	public List<PhysGrabObject> physGrabObjects;

	public List<ObjectSwitch> objectSwitches;

	[Space]
	public GameObject breakingParticlesParent;

	public GameObject breakParticlesParent;

	[Space]
	public Sound soundBreaking;

	public Sound soundBreak;

	[Space]
	public List<DirtFinderMapFloor> mapCustomFloorsIdle;

	public List<DirtFinderMapFloor> mapCustomFloorsBroken;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		breakableFloorTrigger = GetComponentInChildren<BreakableFloorTrigger>();
		mapFloors.AddRange(GetComponentsInChildren<DirtFinderMapFloor>());
		breakableFloorConditions = GetComponentsInChildren<BreakableFloorCondition>();
	}

	private void Start()
	{
		if (mapCustomFloorsBroken.Count <= 0)
		{
			return;
		}
		foreach (DirtFinderMapFloor item in mapCustomFloorsBroken)
		{
			if ((bool)item.MapObject)
			{
				item.MapObject.Hide();
			}
		}
	}

	private void Update()
	{
		if (LevelGenerator.Instance.Generated)
		{
			StateMachine(_fixedUpdate: false);
		}
	}

	private void FixedUpdate()
	{
		if (LevelGenerator.Instance.Generated)
		{
			StateMachine(_fixedUpdate: true);
		}
	}

	private void StateIdle(bool _fixedUpdate)
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 2f;
		}
		if (!_fixedUpdate)
		{
			PhysObjectLogic();
			stateTimer -= Time.deltaTime;
		}
	}

	private void StateBreaking(bool _fixedUpdate)
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			if (instantBreak)
			{
				stateTimer = 0.1f;
			}
			else if (quickBreak)
			{
				stateTimer = 0.25f;
			}
			else
			{
				stateTimer = 1f;
			}
			if ((bool)breakableFloorTrigger)
			{
				SemiFunc.CameraShakeDistance(breakableFloorTrigger.transform.position, 1.5f, 0.5f, 5f, 10f);
				SemiFunc.CameraShakeImpactDistance(breakableFloorTrigger.transform.position, 1.5f, 0.1f, 5f, 10f);
			}
			ParticleSystem[] componentsInChildren = breakingParticlesParent.GetComponentsInChildren<ParticleSystem>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].Play();
			}
			soundBreaking.Play(breakingParticlesParent.transform.position);
		}
		if (_fixedUpdate)
		{
			return;
		}
		stateTimer -= Time.deltaTime;
		PhysObjectLogic();
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !(stateTimer <= 0f))
		{
			return;
		}
		bool flag = true;
		BreakableFloorCondition[] array = breakableFloorConditions;
		foreach (BreakableFloorCondition breakableFloorCondition in array)
		{
			if ((bool)breakableFloorCondition && !breakableFloorCondition.ConditionCheck())
			{
				flag = false;
				break;
			}
		}
		if (!flag)
		{
			StateSet(State.Idle);
		}
		else if (instantBreak || UnityEngine.Random.Range(0f, 1f) < 0.5f)
		{
			StateSet(State.Break);
		}
		else
		{
			StateSet(State.Idle);
		}
	}

	private void StateBreak(bool _fixedUpdate)
	{
		if (stateImpulse)
		{
			if ((bool)breakableFloorTrigger)
			{
				SemiFunc.CameraShakeDistance(breakableFloorTrigger.transform.position, 5f, 0.5f, 5f, 10f);
				SemiFunc.CameraShakeImpactDistance(breakableFloorTrigger.transform.position, 5f, 0.25f, 5f, 10f);
			}
			if (mapCustomFloorsIdle.Count > 0 && mapCustomFloorsBroken.Count > 0)
			{
				foreach (DirtFinderMapFloor item in mapCustomFloorsIdle)
				{
					if ((bool)item.MapObject)
					{
						item.MapObject.Hide();
					}
				}
				foreach (DirtFinderMapFloor item2 in mapCustomFloorsBroken)
				{
					if ((bool)item2.MapObject)
					{
						item2.MapObject.Show();
					}
				}
			}
			else
			{
				foreach (DirtFinderMapFloor mapFloor in mapFloors)
				{
					if ((bool)mapFloor.MapObject)
					{
						mapFloor.MapObject.Hide();
					}
				}
			}
			if ((bool)playerCollision)
			{
				UnityEngine.Object.Destroy(playerCollision);
			}
			if ((bool)breakableFloorTrigger)
			{
				UnityEngine.Object.Destroy(breakableFloorTrigger.gameObject);
			}
			foreach (ObjectSwitch objectSwitch in objectSwitches)
			{
				objectSwitch.idle.SetActive(value: false);
				objectSwitch.broken.SetActive(value: true);
			}
			BreakableFloorCondition[] array = breakableFloorConditions;
			foreach (BreakableFloorCondition breakableFloorCondition in array)
			{
				if ((bool)breakableFloorCondition)
				{
					breakableFloorCondition.BreakImpulse();
				}
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				foreach (PhysGrabObject physGrabObject in physGrabObjects)
				{
					physGrabObject.OverrideKinematic(0f);
					physGrabObject.PhysRidingDisabledSet(_state: false);
					physGrabObject.rb.AddRelativeTorque(-Vector3.left * 3f, ForceMode.Impulse);
					physGrabObject.rb.AddTorque(UnityEngine.Random.insideUnitSphere.normalized * 0.25f, ForceMode.Impulse);
					physGrabObject.rb.AddForce(Vector3.down * 5f, ForceMode.Impulse);
				}
				StunColliderLogic();
			}
			ParticleSystem[] componentsInChildren = breakParticlesParent.GetComponentsInChildren<ParticleSystem>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].Play();
			}
			soundBreak.Play(breakParticlesParent.transform.position);
			stateImpulse = false;
			stateTimer = 1f;
		}
		if (!_fixedUpdate)
		{
			stateTimer -= Time.deltaTime;
			if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer <= 0f)
			{
				StateSet(State.Broken);
			}
		}
	}

	private void StateBroken(bool _fixedUpdate)
	{
		if (stateImpulse)
		{
			stateImpulse = false;
		}
	}

	private void StateMachine(bool _fixedUpdate)
	{
		switch (stateCurrent)
		{
		case State.Idle:
			StateIdle(_fixedUpdate);
			break;
		case State.Breaking:
			StateBreaking(_fixedUpdate);
			break;
		case State.Break:
			StateBreak(_fixedUpdate);
			break;
		case State.Broken:
			StateBroken(_fixedUpdate);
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

	private void PhysObjectLogic()
	{
		bool flag = SemiFunc.IsMasterClientOrSingleplayer();
		foreach (PhysGrabObject physGrabObject in physGrabObjects)
		{
			if (flag)
			{
				if (!physGrabObject.physRidingDisabled)
				{
					physGrabObject.PhysRidingDisabledSet(_state: true);
				}
				physGrabObject.OverrideKinematic();
				physGrabObject.OverrideIndestructible();
			}
			physGrabObject.OverrideGrabDisable();
			physGrabObject.OverrideDroneTargetDisable();
		}
	}

	public void TriggerImpulse(bool _quickBreak, bool _instantBreak)
	{
		if (stateCurrent == State.Idle && stateTimer <= 0f)
		{
			quickBreak = _quickBreak;
			instantBreak = _instantBreak;
			StateSet(State.Breaking);
		}
	}

	private void StunColliderLogic()
	{
		Collider[] array = Physics.OverlapBox(halfExtents: new Vector3(stunCollider.transform.lossyScale.x * stunCollider.size.x, stunCollider.transform.lossyScale.y * stunCollider.size.y, stunCollider.transform.lossyScale.z * stunCollider.size.z) / 2f, center: stunCollider.transform.TransformPoint(stunCollider.center), orientation: stunCollider.transform.rotation, layerMask: SemiFunc.LayerMaskGetPlayersAndPhysObjects());
		foreach (Collider collider in array)
		{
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
					PlayerTumble componentInParent2 = collider.GetComponentInParent<PlayerTumble>();
					if ((bool)componentInParent2)
					{
						playerAvatar = componentInParent2.playerAvatar;
					}
				}
			}
			if ((bool)playerAvatar)
			{
				playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				playerAvatar.tumble.TumbleForce(Vector3.down * 10f);
				playerAvatar.tumble.TumbleTorque(-playerAvatar.transform.right * 45f);
				playerAvatar.tumble.TumbleOverrideTime(1.5f);
				playerAvatar.tumble.ImpactHurtSet(3f, 10);
				playerAvatar.tumble.breakableFloorTimer = 2f;
			}
			EnemyRigidbody componentInParent3 = collider.GetComponentInParent<EnemyRigidbody>();
			if (!componentInParent3)
			{
				continue;
			}
			if (componentInParent3.enemy.HasStateStunned)
			{
				float time = 0f;
				switch (componentInParent3.enemy.EnemyParent.difficulty)
				{
				case EnemyParent.Difficulty.Difficulty1:
					time = 6f;
					break;
				case EnemyParent.Difficulty.Difficulty2:
					time = 5f;
					break;
				case EnemyParent.Difficulty.Difficulty3:
					time = 4f;
					break;
				}
				componentInParent3.enemy.StateStunned.Set(time);
			}
			componentInParent3.rb.AddForce(Vector3.down * 10f, ForceMode.Impulse);
		}
	}

	[PunRPC]
	private void StateSetRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			stateCurrent = _state;
			stateImpulse = true;
			stateTimer = 0f;
			if (breakableFloorConditions != null)
			{
				StateMachine(_fixedUpdate: false);
			}
		}
	}
}
