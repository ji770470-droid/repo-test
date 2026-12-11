using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class PlayerTumble : MonoBehaviour
{
	internal bool setup;

	internal EnemySnatcher cocoonOwner;

	public PlayerAvatar playerAvatar;

	public Transform followPosition;

	public ParticleSystem impactParticle;

	public Sound impactSound;

	[Space]
	public Collider[] colliders;

	public HurtCollider hurtCollider;

	[Space]
	public float customGravity = 10f;

	private float customGravityOverrideTimer;

	internal Rigidbody rb;

	internal PhysGrabObject physGrabObject;

	internal PhotonView photonView;

	internal bool isTumbling;

	private bool isTumblingPrevious = true;

	internal float tumbleSetTimer;

	private int tumbleStateRevision;

	private float tumbleRequestTimer;

	private bool tumbleRequestIsTumbling;

	private bool tumbleRequestPlayerInput;

	internal float notMovingTimer;

	private Vector3 notMovingPositionLast;

	private Vector3 tumbleForce;

	private Vector3 tumbleTorque;

	private float tumbleForceTimer;

	private float tumbleOverrideTimer;

	private float tumbleStunTimer;

	internal bool tumbleOverride;

	private bool tumbleOverridePrevious;

	private float lookAtLerp;

	[Space]
	public Sound tumbleMoveSound;

	public Sound tumbleLaunchSound;

	private float tumbleMoveSoundTimer;

	private float tumbleMoveSoundSpeed;

	internal int tumbleLaunch;

	private float overrideEnemyHurtTimer;

	private float overrideLookAtCameraTimer;

	private float overrideTumbleUIDisableTimer;

	private float tumbleMoveSoundDisableTimer;

	internal bool tumbleUIDisabled;

	private float overrideLookAtCameraSpeed = 5f;

	private float overrideLookAtCameraDampen = 3f;

	private float overrideDisableLookAtCamera;

	internal float impactHurtTimer;

	internal int impactHurtDamage;

	private float hurtColliderPauseTimer;

	private float breakFreeCooldown;

	internal bool isPlayerInputTriggered;

	private float breakFreeLastTime;

	internal float breakableFloorTimer;

	private void Awake()
	{
		rb = GetComponent<Rigidbody>();
		physGrabObject = GetComponent<PhysGrabObject>();
		photonView = GetComponent<PhotonView>();
	}

	private void OnDisable()
	{
		tumbleRequestTimer = 0f;
		tumbleStunTimer = 0f;
		TumbleMotionReset();
	}

	private void Start()
	{
		if (!SemiFunc.RunIsLobbyMenu())
		{
			StartCoroutine(Setup());
		}
	}

	private IEnumerator Setup()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (GameManager.Multiplayer())
			{
				photonView.RPC("SetupRPC", RpcTarget.OthersBuffered, playerAvatar.photonView.ViewID);
			}
			SetupDone();
		}
	}

	private void SetupDone()
	{
		Collider[] array = colliders;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].enabled = false;
		}
		SoundsSetup();
		base.transform.parent = playerAvatar.transform.parent;
		setup = true;
		if ((bool)hurtCollider)
		{
			hurtCollider.playerCausingHurtOverride = playerAvatar;
		}
		StartCoroutine(TumbleLaunchFetch());
		physGrabObject.impactDetector.destroyDisableTeleport = false;
	}

	private IEnumerator TumbleLaunchFetch()
	{
		while ((bool)playerAvatar && string.IsNullOrEmpty(playerAvatar.steamID))
		{
			yield return null;
		}
		if ((bool)playerAvatar)
		{
			tumbleLaunch = StatsManager.instance.playerUpgradeLaunch.GetValueOrDefault(playerAvatar.steamID, 0);
		}
	}

	[PunRPC]
	public void SetupRPC(int _playerViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		playerAvatar = PhotonView.Find(_playerViewID)?.GetComponent<PlayerAvatar>();
		if ((bool)playerAvatar)
		{
			playerAvatar.tumble = this;
		}
		if (!playerAvatar)
		{
			base.gameObject.SetActive(value: false);
			return;
		}
		if (GameManager.Multiplayer())
		{
			Room currentRoom = PhotonNetwork.CurrentRoom;
			if (currentRoom == null || currentRoom.GetPlayer(playerAvatar.photonView.OwnerActorNr) == null)
			{
				base.gameObject.SetActive(value: false);
				return;
			}
		}
		SetupDone();
	}

	private void Update()
	{
		if (SemiFunc.RunIsLobbyMenu() || !physGrabObject.spawned)
		{
			return;
		}
		if (isTumbling)
		{
			rb.isKinematic = false;
		}
		else
		{
			rb.isKinematic = true;
		}
		if (!isTumbling && (bool)playerAvatar)
		{
			Vector3 position = playerAvatar.transform.position + Vector3.up * 0.3f;
			Quaternion rotation = playerAvatar.transform.rotation;
			rb.MovePosition(position);
			rb.MoveRotation(rotation);
		}
		if (tumbleSetTimer > 0f)
		{
			tumbleSetTimer -= Time.deltaTime;
		}
		TumbleRequestTick();
		if (tumbleMoveSoundDisableTimer > 0f)
		{
			tumbleMoveSoundDisableTimer -= Time.deltaTime;
			tumbleMoveSoundTimer = 0f;
		}
		if (tumbleMoveSoundTimer > 0f)
		{
			tumbleMoveSoundTimer -= Time.deltaTime;
			tumbleMoveSound.PlayLoop(playing: true, 1f, 1f, tumbleMoveSoundSpeed);
		}
		else
		{
			tumbleMoveSound.PlayLoop(playing: false, 1f, 1f, tumbleMoveSoundSpeed);
		}
		if (overrideTumbleUIDisableTimer > 0f)
		{
			overrideTumbleUIDisableTimer -= Time.deltaTime;
			tumbleUIDisabled = true;
		}
		else
		{
			tumbleUIDisabled = false;
		}
		if (isTumbling && playerAvatar.isLocal && playerAvatar.playerAvatarVisuals.showSelfOverrideTimer <= 0f && !tumbleUIDisabled)
		{
			CameraZoom.Instance.OverrideZoomSet(55f, 0.1f, 1f, 1f, base.gameObject, 150);
			PostProcessing.Instance.VignetteOverride(Color.black, 0.6f, 0.2f, 2f, 2f, 0.1f, base.gameObject);
		}
		bool flag = false;
		if (isTumbling)
		{
			Vector3 rbVelocity = physGrabObject.rbVelocity;
			if (rbVelocity.magnitude > 4f && !physGrabObject.impactDetector.inCart)
			{
				flag = true;
				hurtCollider.transform.LookAt(hurtCollider.transform.position + rbVelocity);
				if (physGrabObject.playerGrabbing.Count == 0 && overrideEnemyHurtTimer <= 0f)
				{
					hurtCollider.enemyLogic = true;
				}
				else
				{
					hurtCollider.enemyLogic = false;
				}
				if (playerAvatar.isLocal)
				{
					hurtCollider.playerLogic = false;
				}
			}
		}
		if (hurtColliderPauseTimer > 0f)
		{
			flag = false;
			hurtColliderPauseTimer -= Time.deltaTime;
		}
		if (flag)
		{
			if (!hurtCollider.gameObject.activeSelf)
			{
				hurtCollider.gameObject.SetActive(value: true);
			}
		}
		else if (hurtCollider.gameObject.activeSelf)
		{
			hurtCollider.gameObject.SetActive(value: false);
		}
		if (overrideEnemyHurtTimer > 0f)
		{
			overrideEnemyHurtTimer -= Time.deltaTime;
		}
		if (isTumbling)
		{
			if ((Vector3.Distance(notMovingPositionLast, base.transform.position) <= 0.5f || physGrabObject.impactDetector.inCart) && physGrabObject.playerGrabbing.Count <= 0 && playerAvatar.physGrabber.grabState != PhysGrabber.GrabState.Climb)
			{
				notMovingTimer += Time.deltaTime;
			}
			else
			{
				notMovingTimer = 0f;
				notMovingPositionLast = base.transform.position;
			}
		}
		else
		{
			notMovingTimer = 0f;
			notMovingPositionLast = base.transform.position;
		}
		if (breakFreeCooldown <= 0f)
		{
			if (physGrabObject.playerGrabbing.Count > 0 && playerAvatar.isLocal && SemiFunc.InputDown(InputKey.Jump))
			{
				breakFreeCooldown = 0.5f;
				TumbleForce(playerAvatar.localCamera.GetOverrideTransform().forward * 15f);
				TumbleTorque(base.transform.right * 10f);
				foreach (PhysGrabber item in physGrabObject.playerGrabbing)
				{
					if ((bool)item && (bool)item.playerAvatar && item.playerAvatar != playerAvatar)
					{
						SemiFunc.PlayerCarryThrust(item.playerAvatar, playerAvatar);
					}
				}
				BreakFree(playerAvatar.localCamera.GetOverrideTransform().forward);
			}
		}
		else
		{
			breakFreeCooldown -= Time.deltaTime;
		}
		if (impactHurtTimer > 0f)
		{
			impactHurtTimer -= Time.deltaTime;
		}
		if (GameManager.Multiplayer() && !PhotonNetwork.IsMasterClient)
		{
			return;
		}
		if (physGrabObject.playerGrabbing.Count > 0)
		{
			TumbleOverrideTime(1f);
		}
		if (tumbleOverrideTimer > 0f || tumbleStunTimer > 0f)
		{
			tumbleOverride = true;
		}
		else
		{
			tumbleOverride = false;
		}
		if (tumbleOverrideTimer > 0f)
		{
			tumbleOverrideTimer -= Time.deltaTime;
		}
		if (tumbleStunTimer > 0f)
		{
			tumbleStunTimer = Mathf.Max(0f, tumbleStunTimer - Time.deltaTime);
		}
		if (tumbleOverride != tumbleOverridePrevious)
		{
			if (tumbleOverride)
			{
				TumbleOverride(_active: true);
			}
			else
			{
				TumbleOverride(_active: false);
			}
			tumbleOverridePrevious = tumbleOverride;
		}
		if (isTumbling && playerAvatar.isDisabled)
		{
			TumbleRequest(_isTumbling: false, _playerInput: false);
		}
		if (isTumbling != isTumblingPrevious)
		{
			if (isTumbling)
			{
				SetPosition();
				Vector3 rbVelocityRaw = playerAvatar.rbVelocityRaw;
				rb.AddForce(rbVelocityRaw, ForceMode.VelocityChange);
				Vector3 vector = Vector3.Cross(Vector3.up, rbVelocityRaw);
				if (vector.magnitude <= 0f)
				{
					vector = Random.insideUnitSphere.normalized * 1f;
				}
				rb.AddTorque(vector * 2f, ForceMode.VelocityChange);
			}
			isTumblingPrevious = isTumbling;
		}
		if (breakableFloorTimer > 0f)
		{
			breakableFloorTimer -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		if (!isTumbling || (GameManager.Multiplayer() && !PhotonNetwork.IsMasterClient))
		{
			return;
		}
		if (isTumbling && (bool)playerAvatar && playerAvatar.playerHealth.hurtFreeze && playerAvatar.deadSet)
		{
			physGrabObject.FreezeForces(0.1f, Vector3.zero, Vector3.zero);
			return;
		}
		if (customGravityOverrideTimer > 0f)
		{
			customGravityOverrideTimer -= Time.fixedDeltaTime;
		}
		if (rb.useGravity && physGrabObject.playerGrabbing.Count <= 0 && customGravityOverrideTimer <= 0f)
		{
			rb.AddForce(-Vector3.up * customGravity, ForceMode.Force);
		}
		if (tumbleForceTimer > 0f)
		{
			tumbleForceTimer -= Time.fixedDeltaTime;
		}
		if (tumbleForceTimer <= 0f && (bool)playerAvatar && !playerAvatar.playerHealth.hurtFreeze)
		{
			if (tumbleForce.magnitude > 0f)
			{
				rb.AddForce(tumbleForce, ForceMode.Impulse);
				tumbleForce = Vector3.zero;
			}
			if (tumbleTorque.magnitude > 0f)
			{
				rb.AddTorque(tumbleTorque, ForceMode.Impulse);
				tumbleTorque = Vector3.zero;
			}
		}
		if ((notMovingTimer > 2f || overrideLookAtCameraTimer > 0f) && overrideDisableLookAtCamera <= 0f && (bool)playerAvatar && !playerAvatar.rotationDisabled)
		{
			float maxSpeed = 5f;
			float num = 3f;
			if (overrideLookAtCameraTimer > 0f)
			{
				maxSpeed = overrideLookAtCameraSpeed;
				num = overrideLookAtCameraDampen;
			}
			lookAtLerp += 0.5f * Time.fixedDeltaTime;
			lookAtLerp = Mathf.Clamp01(lookAtLerp);
			Quaternion quaternion = playerAvatar.localCamera.GetOverrideTransform().rotation;
			if ((bool)playerAvatar.physGrabber)
			{
				quaternion = playerAvatar.physGrabber.ClimbOrbitRotationGet(quaternion);
			}
			Vector3 vector = SemiFunc.PhysFollowRotation(base.transform, quaternion, rb, maxSpeed);
			vector = Vector3.Lerp(Vector3.zero, vector, num * Time.fixedDeltaTime);
			vector = Vector3.Lerp(Vector3.zero, vector, lookAtLerp);
			rb.AddTorque(vector, ForceMode.Impulse);
		}
		else
		{
			lookAtLerp = 0f;
		}
		if (overrideLookAtCameraTimer > 0f)
		{
			overrideLookAtCameraTimer -= Time.fixedDeltaTime;
		}
		if (overrideDisableLookAtCamera > 0f)
		{
			overrideDisableLookAtCamera -= Time.fixedDeltaTime;
		}
	}

	public void DisableCustomGravity(float _time)
	{
		customGravityOverrideTimer = _time;
	}

	internal Vector3 GravityAccelerationGet()
	{
		if (!rb.useGravity)
		{
			return Vector3.zero;
		}
		Vector3 gravity = Physics.gravity;
		if (physGrabObject.playerGrabbing.Count <= 0 && customGravityOverrideTimer <= 0f)
		{
			gravity -= Vector3.up * (customGravity / rb.mass);
		}
		return gravity;
	}

	private void TumbleMotionReset()
	{
		tumbleForce = Vector3.zero;
		tumbleTorque = Vector3.zero;
		tumbleForceTimer = 0f;
		if ((bool)physGrabObject)
		{
			physGrabObject.FreezeForcesReset();
		}
	}

	private void SetPosition()
	{
		rb.isKinematic = false;
		tumbleForceTimer = 0.1f;
		rb.linearVelocity = Vector3.zero;
		rb.angularVelocity = Vector3.zero;
	}

	public void OverrideEnemyHurt(float _time)
	{
		overrideEnemyHurtTimer = _time;
	}

	public void OverrideLookAtCamera(float _time, float _speed = 5f, float _dampen = 3f)
	{
		overrideLookAtCameraTimer = _time;
		overrideLookAtCameraSpeed = _speed;
		overrideLookAtCameraDampen = _dampen;
	}

	public void OverrideDisableLookAtCamera(float _time)
	{
		overrideDisableLookAtCamera = _time;
	}

	public void OverrideTumbleUIDisable(float _time)
	{
		overrideTumbleUIDisableTimer = _time;
		if ((bool)playerAvatar && playerAvatar.isLocal)
		{
			TumbleUI.instance.HideOverride(_time);
		}
	}

	public void HitEnemy()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)playerAvatar)
		{
			if (playerAvatar.isLocal)
			{
				playerAvatar.playerHealth.Hurt(5, savingGrace: true);
			}
			else
			{
				playerAvatar.playerHealth.HurtOther(5, base.transform.position, savingGrace: true);
			}
		}
	}

	public void TumbleImpact()
	{
		if ((bool)playerAvatar && playerAvatar.isLocal)
		{
			PlayerController.instance.CollisionController.StopFallLoop();
		}
		if (!(hurtColliderPauseTimer > 0f) && (!SemiFunc.IsMultiplayer() || hurtCollider.onImpactPlayerAvatar.photonView.IsMine))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("TumbleImpactRPC", RpcTarget.All, hurtCollider.onImpactPlayerAvatar.photonView.ViewID);
			}
			else
			{
				TumbleImpactRPC(hurtCollider.onImpactPlayerAvatar.photonView.ViewID);
			}
		}
	}

	[PunRPC]
	public void TumbleImpactRPC(int _playerID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerID);
		if (!playerAvatar || !SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView))
		{
			return;
		}
		float time = 0.15f;
		hurtColliderPauseTimer = 0.5f;
		Vector3 vector = Vector3.zero;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (item.photonView.ViewID != _playerID)
			{
				continue;
			}
			item.playerHealth.HurtFreezeOverride(time);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				vector = (item.transform.position - base.transform.position).normalized;
				item.tumble.physGrabObject.FreezeForces(time, vector * 5f, Vector3.zero);
				if (!SemiFunc.IsMultiplayer())
				{
					item.physGrabber.ReleaseObjectRPC(_physGrabEnded: true, 1f, -1);
				}
				else
				{
					item.physGrabber.OverrideGrabRelease(-1, 1f);
				}
			}
			break;
		}
		impactParticle.gameObject.SetActive(value: true);
		impactParticle.transform.position = Vector3.Lerp(base.transform.position, base.transform.position + vector, 0.5f);
		impactSound.Play(impactParticle.transform.position);
		GameDirector.instance.CameraImpact.ShakeDistance(5f, 5f, 15f, base.transform.position, 0.1f);
		GameDirector.instance.CameraShake.ShakeDistance(3f, 5f, 15f, base.transform.position, 0.5f);
		if ((bool)this.playerAvatar)
		{
			this.playerAvatar.playerHealth.HurtFreezeOverride(time);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.FreezeForces(time, vector * -5f, Vector3.zero);
		}
	}

	public void TumbleOverride(bool _active)
	{
		if (!GameManager.Multiplayer())
		{
			TumbleOverrideRPC(_active);
			return;
		}
		photonView.RPC("TumbleOverrideRPC", RpcTarget.All, _active);
	}

	[PunRPC]
	public void TumbleOverrideRPC(bool _active, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView))
		{
			if (_active && playerAvatar.isLocal)
			{
				playerAvatar.physGrabber.OverrideDisableSpecialGrabPowers();
			}
			tumbleOverride = _active;
		}
	}

	internal void OverrideTumbleHold(float _time)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && float.IsFinite(_time) && !(_time <= 0f))
		{
			tumbleOverrideTimer = Mathf.Max(tumbleOverrideTimer, _time);
		}
	}

	public void TumbleOverrideTime(float _time)
	{
		if (!GameManager.Multiplayer())
		{
			TumbleOverrideTimeRPC(_time);
			return;
		}
		photonView.RPC("TumbleOverrideTimeRPC", RpcTarget.MasterClient, _time);
	}

	[PunRPC]
	public void TumbleOverrideTimeRPC(float _time, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView))
		{
			tumbleOverrideTimer = _time;
		}
	}

	public void TumbleStunTime(float _time)
	{
		if (float.IsFinite(_time) && !(_time <= 0f) && (SemiFunc.IsMasterClientOrSingleplayer() || ((bool)playerAvatar && playerAvatar.isLocal)))
		{
			if (!GameManager.Multiplayer())
			{
				TumbleStunTimeRPC(_time);
				return;
			}
			photonView.RPC("TumbleStunTimeRPC", RpcTarget.MasterClient, _time);
		}
	}

	[PunRPC]
	public void TumbleStunTimeRPC(float _time, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView) && float.IsFinite(_time) && !(_time <= 0f))
		{
			tumbleStunTimer = Mathf.Max(tumbleStunTimer, _time);
		}
	}

	public void TumbleForce(Vector3 _force)
	{
		if (!GameManager.Multiplayer())
		{
			TumbleForceRPC(_force);
			return;
		}
		photonView.RPC("TumbleForceRPC", RpcTarget.MasterClient, _force);
	}

	[PunRPC]
	public void TumbleForceRPC(Vector3 _force, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView) && isTumbling)
		{
			tumbleForce += _force;
		}
	}

	public void TumbleTorque(Vector3 _torque)
	{
		if (!GameManager.Multiplayer())
		{
			TumbleTorqueRPC(_torque);
			return;
		}
		photonView.RPC("TumbleTorqueRPC", RpcTarget.MasterClient, _torque);
	}

	[PunRPC]
	public void TumbleTorqueRPC(Vector3 _torque, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView) && isTumbling)
		{
			tumbleTorque += _torque;
		}
	}

	private void TumbleRequestTick()
	{
		if (tumbleRequestTimer > 0f)
		{
			tumbleRequestTimer = Mathf.Max(0f, tumbleRequestTimer - Time.unscaledDeltaTime);
		}
	}

	public void TumbleRequest(bool _isTumbling, bool _playerInput)
	{
		if ((PlayerController.instance.DebugNoTumble && !_playerInput) || SemiFunc.MenuLevel() || isTumbling == _isTumbling)
		{
			return;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (!playerAvatar || !playerAvatar.isLocal || (tumbleRequestTimer > 0f && tumbleRequestIsTumbling == _isTumbling && tumbleRequestPlayerInput == _playerInput))
			{
				return;
			}
			tumbleRequestTimer = 0.5f;
			tumbleRequestIsTumbling = _isTumbling;
			tumbleRequestPlayerInput = _playerInput;
		}
		if (!GameManager.Multiplayer())
		{
			TumbleRequestRPC(_isTumbling, _playerInput, tumbleStateRevision);
			return;
		}
		photonView.RPC("TumbleRequestRPC", RpcTarget.MasterClient, _isTumbling, _playerInput, tumbleStateRevision);
	}

	[PunRPC]
	public void TumbleRequestRPC(bool _isTumbling, bool _playerInput, int _stateRevision, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView) && !SemiFunc.MenuLevel() && isTumbling != _isTumbling && (!_playerInput || (_stateRevision == tumbleStateRevision && (_isTumbling || (!(tumbleOverrideTimer > 0f) && !(tumbleStunTimer > 0f) && !tumbleOverride && physGrabObject.playerGrabbing.Count <= 0)))))
		{
			TumbleSet(_isTumbling, _playerInput);
		}
	}

	public void TumbleSet(bool _isTumbling, bool _playerInput, bool _reset = false)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!_isTumbling)
		{
			tumbleStunTimer = 0f;
		}
		if (!_reset && isTumbling == _isTumbling && (bool)playerAvatar && playerAvatar.isTumbling == _isTumbling && isPlayerInputTriggered == _playerInput)
		{
			return;
		}
		tumbleStateRevision++;
		isTumbling = _isTumbling;
		SetPosition();
		isPlayerInputTriggered = _playerInput;
		if (isTumbling)
		{
			rb.isKinematic = false;
			if (((tumbleLaunch > 0) & _playerInput) && (bool)playerAvatar)
			{
				Vector3 vector = playerAvatar.localCamera.GetOverrideTransform().forward * (3f * (float)tumbleLaunch);
				tumbleForce += vector;
			}
		}
		else
		{
			TumbleMotionReset();
			rb.isKinematic = true;
		}
		if (!GameManager.Multiplayer())
		{
			TumbleSetRPC(isTumbling, _playerInput, tumbleStateRevision);
			return;
		}
		photonView.RPC("TumbleSetRPC", RpcTarget.All, isTumbling, _playerInput, tumbleStateRevision);
	}

	[PunRPC]
	public void TumbleSetRPC(bool _isTumbling, bool _playerInput, int _stateRevision, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || !playerAvatar)
		{
			return;
		}
		tumbleStateRevision = _stateRevision;
		tumbleRequestTimer = 0f;
		if (playerAvatar.isLocal && _isTumbling && !_playerInput)
		{
			ChatManager.instance.TumbleInterruption();
		}
		isTumbling = _isTumbling;
		if (!isTumbling)
		{
			tumbleStunTimer = 0f;
			TumbleMotionReset();
		}
		playerAvatar.isTumbling = isTumbling;
		playerAvatar.EnemyVisionFreezeTimerSet(0.5f);
		Vector3 position = playerAvatar.transform.position + Vector3.up * 0.3f;
		Quaternion rotation = playerAvatar.transform.rotation;
		SemiFunc.AwakeRigidbodySphere(position, 1.5f);
		if (!rb.isKinematic)
		{
			rb.linearVelocity = Vector3.zero;
			rb.angularVelocity = Vector3.zero;
		}
		if (SemiFunc.IsMultiplayer())
		{
			physGrabObject.photonTransformView.Teleport(position, rotation);
		}
		else
		{
			physGrabObject.rb.position = position;
			physGrabObject.rb.rotation = rotation;
		}
		if (playerAvatar.isLocal)
		{
			PlayerController.instance.tumbleInputDisableTimer = 1f;
			GameDirector.instance.CameraImpact.Shake(1f, 0.1f);
			GameDirector.instance.CameraShake.Shake(2f, 0.5f);
			CameraPosition.instance.TumbleSet();
		}
		if (isTumbling)
		{
			if ((tumbleLaunch > 0) & _playerInput)
			{
				tumbleLaunchSound.Play(base.transform.position);
				playerAvatar.playerAvatarVisuals.PowerupJumpEffect();
			}
			if (!_playerInput && playerAvatar.isLocal)
			{
				playerAvatar.physGrabber.OverrideDisableSpecialGrabPowers();
			}
			playerAvatar.TumbleStart();
			tumbleSetTimer = 0.1f;
			if (playerAvatar.isLocal)
			{
				PlayerController.instance.col.enabled = false;
			}
			else
			{
				playerAvatar.playerAvatarCollision.Collider.enabled = false;
			}
			Collider[] array = colliders;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].enabled = true;
			}
		}
		else
		{
			impactHurtTimer = 0f;
			impactHurtDamage = 0;
			playerAvatar.TumbleStop();
			if (playerAvatar.isLocal)
			{
				PlayerController.instance.col.enabled = true;
			}
			else
			{
				playerAvatar.playerAvatarCollision.Collider.enabled = true;
			}
			Collider[] array = colliders;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].enabled = false;
			}
		}
	}

	internal bool CocoonHeld()
	{
		if ((bool)cocoonOwner)
		{
			return cocoonOwner.PlayerCocoonHeld(playerAvatar);
		}
		return false;
	}

	public void BreakImpact()
	{
		if ((!SemiFunc.IsMultiplayer() || ((bool)playerAvatar && playerAvatar.isLocal)) && impactHurtTimer > 0f && !CocoonHeld())
		{
			PlayerController.instance.CollisionController.ResetFalling();
			playerAvatar.playerHealth.Hurt(impactHurtDamage, savingGrace: true);
			impactHurtTimer = 0f;
		}
	}

	public void ImpactHurtSet(float _time, int _damage)
	{
		if (!GameManager.Multiplayer())
		{
			ImpactHurtSetRPC(_time, _damage);
			return;
		}
		Player player = (((bool)playerAvatar && (bool)playerAvatar.photonView) ? playerAvatar.photonView.Owner : null);
		if (player != null)
		{
			photonView.RPC("ImpactHurtSetRPC", player, _time, _damage);
		}
	}

	[PunRPC]
	public void ImpactHurtSetRPC(float _time, int _damage, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView) && (impactHurtTimer <= 0f || (impactHurtTimer <= _time && _damage == impactHurtDamage) || _damage > impactHurtDamage))
		{
			impactHurtTimer = _time;
			impactHurtDamage = _damage;
		}
	}

	private void BreakFree(Vector3 _direction)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("BreakFreeRPC", RpcTarget.All, _direction);
		}
	}

	[PunRPC]
	private void BreakFreeRPC(Vector3 _direction, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!playerAvatar || !SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView) || Time.time - breakFreeLastTime < 0.5f)
		{
			return;
		}
		breakFreeLastTime = Time.time;
		GameDirector.instance.CameraImpact.ShakeDistance(2f, 2f, 5f, base.transform.position, 0.1f);
		GameDirector.instance.CameraShake.ShakeDistance(2f, 2f, 5f, base.transform.position, 0.25f);
		playerAvatar.TumbleBreakFree();
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if ((bool)item.playerAvatar && item.playerAvatar.isLocal && Vector3.Dot((item.playerAvatar.PlayerVisionTarget.VisionTransform.position - base.transform.position).normalized, _direction) > 0.5f)
			{
				item.OverridePullDistanceIncrement(-1f);
			}
		}
	}

	public void TumbleMoveSoundSet(bool _active, float _speed)
	{
		_speed = 1f - _speed;
		_speed = 1f + _speed * 0.25f;
		tumbleMoveSoundSpeed = _speed;
		tumbleMoveSoundTimer = 0.1f;
	}

	public void OverrideDisableTumbleMoveSound(float _time)
	{
		if (_time > tumbleMoveSoundDisableTimer)
		{
			tumbleMoveSoundDisableTimer = _time;
		}
	}

	private void OnDrawGizmos()
	{
		if (isTumbling)
		{
			float num = 0.1f;
			Gizmos.color = new Color(1f, 0.93f, 0.99f, 0.8f);
			Gizmos.matrix = base.transform.localToWorldMatrix;
			Gizmos.DrawWireCube(Vector3.zero, Vector3.one * num);
			Gizmos.color = new Color(0.28f, 1f, 0f, 0.5f);
			Gizmos.DrawCube(Vector3.zero, Vector3.one * num);
		}
	}

	public void SoundsSetup()
	{
		if ((bool)playerAvatar)
		{
			playerAvatar.SoundSetup(tumbleLaunchSound);
		}
	}
}
