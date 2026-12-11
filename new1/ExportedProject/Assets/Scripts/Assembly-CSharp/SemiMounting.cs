using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class SemiMounting : MonoBehaviour
{
	[Serializable]
	public class MountSeat
	{
		public Transform seatTransform;

		public Transform[] firstMountTransforms;

		public Transform grabPoint;

		public Transform visualAnchor;

		public Vector3 visualLocalOffset;

		public Vector3 visualLocalEuler;

		public float followForce = 20f;

		public float downSeatForce = 0.2f;

		public float playerMass = 1f;

		[HideInInspector]
		public PlayerAvatar seatedPlayer;

		[HideInInspector]
		public float grabbedTimer;

		[HideInInspector]
		public float takeASeatTimer;

		[NonSerialized]
		public float remountTimer;

		[NonSerialized]
		public float mountFinishTimer;

		[NonSerialized]
		public float mountSettleTimer;

		[HideInInspector]
		public bool reachedFirstMount;

		[HideInInspector]
		public bool settledAtSeat;

		[HideInInspector]
		public Transform chosenFirstMount;
	}

	public Rigidbody rb;

	public PhysGrabObject physGrabObject;

	public PhysGrabObjectGrabArea grabArea;

	public SpectateCameraCollisionIgnore spectateCameraCollisionIgnore;

	public MountSeat[] seats;

	public bool enablePlayerPhysics = true;

	public float ejectionDistance = 2f;

	public float firstMountReachDistance = 0.05f;

	public float remountDistance = 1.5f;

	public float mountUprightMaxAngle = 40f;

	public float grabRenewTime = 0.5f;

	public float takeASeatGraceTime = 1f;

	public bool onlyPlayMotorSoundWhenMoving;

	public bool meshFollowCamera;

	public Transform meshTransform;

	public float meshOffsetSmoothTime = 0.06f;

	public float meshDismountSpeed = 30f;

	public float meshTeleportDistance = 2f;

	public float meshMaxForwardOffset = 0.85f;

	internal bool anyoneSeated;

	internal bool localPlayerSeated;

	internal bool allowInputWhileMounting;

	private PhotonView photonView;

	private Transform meshOriginalParent;

	private Vector3 meshOriginalLocalPosition;

	private Quaternion meshOriginalLocalRotation;

	private bool meshDeparented;

	private int localSeatIndex = -1;

	private bool meshFollowResetPending = true;

	private Vector3 smoothedCameraOffset;

	private Vector3 smoothedCameraOffsetVelocity;

	private bool smoothedCameraOffsetInitialized;

	private float forwardClampExcess;

	private float forwardClampExcessVelocity;

	private Vector3 previousFrameOffset;

	private bool previousFrameOffsetValid;

	private Vector3[] offsetBuffer = new Vector3[12];

	private int offsetBufferIndex;

	private int offsetBufferCount;

	private Quaternion smoothedTargetRotation;

	private bool smoothedTargetRotationValid;

	private float minimumGrabTime;

	private float disableMountingTimer;

	private EnemyRigidbody enemyRigidbody;

	private const float MountImpactCooldownTime = 2f;

	private float mountImpactCooldownTimer;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		enemyRigidbody = GetComponent<EnemyRigidbody>();
		if (!rb)
		{
			rb = GetComponent<Rigidbody>();
		}
		if (!physGrabObject)
		{
			physGrabObject = GetComponent<PhysGrabObject>();
		}
		if (!grabArea)
		{
			grabArea = GetComponentInChildren<PhysGrabObjectGrabArea>();
		}
		if ((bool)meshTransform)
		{
			meshOriginalParent = meshTransform.parent;
			meshOriginalLocalPosition = meshTransform.localPosition;
			meshOriginalLocalRotation = meshTransform.localRotation;
		}
	}

	private void Update()
	{
		if (disableMountingTimer > 0f)
		{
			disableMountingTimer = Mathf.Max(0f, disableMountingTimer - Time.deltaTime);
		}
		MountFinishTick();
		SeatTimersTick();
		MountClaimPoll();
		SeatedPlayersUpdate();
		CacheSeatedState();
		MountImpactCooldownTick();
		MeshFollowLogic();
		SpectateCameraCollisionIgnoreLogic();
	}

	private void FixedUpdate()
	{
		ApplySeatedPlayerForces();
	}

	private void LateUpdate()
	{
		SeatedPlayerVisualsUpdate();
	}

	private void OnDisable()
	{
		SeatedPlayerGrabsRelease();
		ClearSeatsLocal();
		disableMountingTimer = 0f;
	}

	private void OnDestroy()
	{
		MeshDestroyIfDetached();
	}

	private void MountFinishTick()
	{
		MountSeat[] array = seats;
		foreach (MountSeat mountSeat in array)
		{
			PlayerAvatar seatedPlayer = mountSeat.seatedPlayer;
			if (!seatedPlayer || mountSeat.mountFinishTimer <= 0f)
			{
				continue;
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				mountSeat.mountFinishTimer = Mathf.Max(0f, mountSeat.mountFinishTimer - Time.deltaTime);
			}
			if (mountSeat.mountFinishTimer <= 0f && SemiFunc.IsMasterClientOrSingleplayer())
			{
				if ((bool)seatedPlayer.tumble && (bool)seatedPlayer.tumble.rb && (bool)rb)
				{
					seatedPlayer.tumble.rb.linearVelocity = rb.GetPointVelocity(seatedPlayer.tumble.rb.position);
					seatedPlayer.tumble.rb.angularVelocity = rb.angularVelocity;
				}
				seatedPlayer.physGrabber.OverrideGrabRelease(physGrabObject.photonView.ViewID);
				ClearSeat(SeatIndexOfPlayer(seatedPlayer));
			}
			else
			{
				if (seatedPlayer.isDisabled || !MountingAllowed() || !seatedPlayer.tumble || !seatedPlayer.tumble.rb)
				{
					continue;
				}
				PlayerTumble tumble = seatedPlayer.tumble;
				float num = Vector3.Distance(tumble.rb.position, mountSeat.seatTransform.position);
				float magnitude = (tumble.rb.linearVelocity - rb.GetPointVelocity(tumble.rb.position)).magnitude;
				float num2 = Quaternion.Angle(tumble.rb.rotation, mountSeat.seatTransform.rotation);
				if ((mountSeat.reachedFirstMount || !SeatHasFirstMount(mountSeat)) && num <= 0.15f && magnitude <= 1f && num2 <= 15f)
				{
					mountSeat.mountSettleTimer += Time.deltaTime;
					if (mountSeat.mountSettleTimer >= 0.1f && SemiFunc.IsMasterClientOrSingleplayer())
					{
						int num3 = SeatIndexOfPlayer(seatedPlayer);
						if (SemiFunc.IsMultiplayer())
						{
							photonView.RPC("FinishSeatMountRPC", RpcTarget.All, num3, seatedPlayer.photonView.ViewID);
						}
						else
						{
							FinishSeatMountRPC(num3, seatedPlayer.photonView.ViewID);
						}
						continue;
					}
				}
				else
				{
					mountSeat.mountSettleTimer = 0f;
				}
				mountSeat.grabbedTimer = Mathf.Max(mountSeat.grabbedTimer, grabRenewTime);
				mountSeat.takeASeatTimer = Mathf.Max(mountSeat.takeASeatTimer, 0.2f);
				if (seatedPlayer.isLocal)
				{
					PlayerController.instance.tumbleInputDisableTimer = Mathf.Max(PlayerController.instance.tumbleInputDisableTimer, 0.2f);
				}
			}
		}
	}

	private void SeatTimersTick()
	{
		for (int i = 0; i < seats.Length; i++)
		{
			MountSeat mountSeat = seats[i];
			if (mountSeat.remountTimer > 0f)
			{
				mountSeat.remountTimer = Mathf.Max(0f, mountSeat.remountTimer - Time.deltaTime);
			}
			if (allowInputWhileMounting && (bool)mountSeat.seatedPlayer)
			{
				PhysGrabber physGrabber = mountSeat.seatedPlayer.physGrabber;
				if (!physGrabber.grabbed || physGrabber.grabbedPhysGrabObject != physGrabObject)
				{
					if (SemiFunc.IsMasterClientOrSingleplayer())
					{
						ClearSeat(i);
					}
					continue;
				}
			}
			if (mountSeat.grabbedTimer > 0f)
			{
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					mountSeat.grabbedTimer -= Time.deltaTime;
				}
			}
			else if (mountSeat.seatedPlayer != null && SemiFunc.IsMasterClientOrSingleplayer())
			{
				ClearSeat(i);
			}
			if (mountSeat.takeASeatTimer > 0f)
			{
				mountSeat.takeASeatTimer -= Time.deltaTime;
			}
		}
	}

	private void MountClaimPoll()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !MountingAllowed() || !grabArea)
		{
			return;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			if (i >= grabArea.grabAreas.Count)
			{
				continue;
			}
			MountSeat mountSeat = seats[i];
			if (mountSeat.seatedPlayer != null || mountSeat.remountTimer > 0f)
			{
				continue;
			}
			List<PhysGrabber> listOfGrabbers = grabArea.grabAreas[i].listOfGrabbers;
			if (listOfGrabbers.Count == 0)
			{
				continue;
			}
			PhysGrabber physGrabber = listOfGrabbers[listOfGrabbers.Count - 1];
			if ((bool)physGrabber && physGrabber.grabbed && !(physGrabber.grabbedPhysGrabObject != physGrabObject))
			{
				PlayerAvatar playerAvatar = physGrabber.playerAvatar;
				if ((bool)playerAvatar && SeatIndexOfPlayer(playerAvatar) == -1)
				{
					SetSeatGrabber(i, playerAvatar);
				}
			}
		}
	}

	private void SeatedPlayersUpdate()
	{
		for (int i = 0; i < seats.Length; i++)
		{
			MountSeat mountSeat = seats[i];
			PlayerAvatar seatedPlayer = mountSeat.seatedPlayer;
			if (!seatedPlayer)
			{
				continue;
			}
			if (seatedPlayer.isDisabled || !MountingAllowed())
			{
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					ClearSeat(i);
				}
				continue;
			}
			PlayerTumble tumble = seatedPlayer.tumble;
			if (!tumble)
			{
				continue;
			}
			if (seatedPlayer.physGrabber.grabbed && seatedPlayer.physGrabber.grabbedPhysGrabObject == physGrabObject)
			{
				mountSeat.grabbedTimer = Mathf.Max(mountSeat.grabbedTimer, grabRenewTime);
			}
			seatedPlayer.physGrabber.OverrideGrabPoint(mountSeat.grabPoint);
			seatedPlayer.playerAvatarVisuals.DisableTumbleMoveAnimation();
			tumble.OverrideDisableTumbleMoveSound(0.2f);
			if (seatedPlayer.isLocal)
			{
				tumble.OverrideTumbleUIDisable(0.2f);
				PlayerController.instance.CollisionController.OverrideDisableFallLoop(0.2f);
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				tumble.TumbleOverrideTime(0.5f);
				tumble.OverrideDisableLookAtCamera(0.5f);
				seatedPlayer.FallDamageResetSet(0.5f);
				seatedPlayer.physGrabber.OverrideGrabStrength(0f);
				seatedPlayer.physGrabber.OverrideDisableRotationControls();
				tumble.physGrabObject.OverrideIndestructible(0.5f);
				tumble.impactHurtTimer = 0f;
				if (!tumble.isTumbling && SemiFunc.PerSecond(2f, this))
				{
					tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				}
			}
			if (Vector3.Distance(tumble.rb.position, mountSeat.seatTransform.position) > ejectionDistance && mountSeat.takeASeatTimer <= 0f && SemiFunc.IsMasterClientOrSingleplayer())
			{
				seatedPlayer.physGrabber.OverrideGrabRelease(physGrabObject.photonView.ViewID);
				tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				tumble.TumbleOverrideTime(0.5f);
			}
		}
	}

	private void MountImpactProtection()
	{
		if (mountImpactCooldownTimer <= 0f && (bool)physGrabObject && (bool)physGrabObject.impactDetector)
		{
			physGrabObject.impactDetector.ImpactDisable(0.5f);
		}
		mountImpactCooldownTimer = 2f;
	}

	private void MountImpactCooldownTick()
	{
		if (anyoneSeated)
		{
			mountImpactCooldownTimer = 2f;
		}
		else if (mountImpactCooldownTimer > 0f)
		{
			mountImpactCooldownTimer = Mathf.Max(0f, mountImpactCooldownTimer - Time.deltaTime);
		}
	}

	private void CacheSeatedState()
	{
		anyoneSeated = false;
		localPlayerSeated = false;
		for (int i = 0; i < seats.Length; i++)
		{
			if (!(seats[i].seatedPlayer == null))
			{
				anyoneSeated = true;
				if (seats[i].seatedPlayer.isLocal)
				{
					localPlayerSeated = true;
				}
			}
		}
	}

	public void SpectateCameraCollisionIgnoreLogic()
	{
		if (!spectateCameraCollisionIgnore)
		{
			return;
		}
		bool active = false;
		MountSeat[] array = seats;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].grabbedTimer > 0f)
			{
				active = true;
				break;
			}
		}
		spectateCameraCollisionIgnore.active = active;
	}

	private void ApplySeatedPlayerForces()
	{
		if (!enablePlayerPhysics || !MountingAllowed() || !SemiFunc.IsMasterClientOrSingleplayer() || !rb)
		{
			return;
		}
		bool hostUpright = Vector3.Angle(base.transform.up, Vector3.up) <= mountUprightMaxAngle;
		for (int i = 0; i < seats.Length; i++)
		{
			MountSeat mountSeat = seats[i];
			PlayerAvatar seatedPlayer = mountSeat.seatedPlayer;
			if (!seatedPlayer)
			{
				continue;
			}
			PlayerTumble tumble = seatedPlayer.tumble;
			if (!tumble)
			{
				continue;
			}
			tumble.physGrabObject.OverrideMaterial(SemiFunc.PhysicMaterialSlippery());
			tumble.physGrabObject.OverrideZeroGravity(0.2f);
			tumble.physGrabObject.impactDetector.ImpactDisable(0.2f);
			seatedPlayer.physGrabber.OverridePhysGrabForcesDisable(0.2f);
			float num = Vector3.Distance(tumble.rb.position, mountSeat.seatTransform.position);
			if (num > remountDistance && mountSeat.settledAtSeat && SeatHasFirstMount(mountSeat))
			{
				mountSeat.reachedFirstMount = false;
				mountSeat.settledAtSeat = false;
				mountSeat.chosenFirstMount = null;
				mountSeat.mountFinishTimer = (enemyRigidbody ? 0f : 6f);
				mountSeat.mountSettleTimer = 0f;
			}
			if (mountSeat.reachedFirstMount || !SeatHasFirstMount(mountSeat))
			{
				LockPlayerToSeat(mountSeat, tumble);
				if ((bool)enemyRigidbody && num < remountDistance)
				{
					mountSeat.settledAtSeat = true;
				}
			}
			else
			{
				MovePlayerTowardSeat(mountSeat, tumble, hostUpright);
			}
			tumble.physGrabObject.OverrideMass(mountSeat.playerMass);
			ApplyDownSeatForce(mountSeat, tumble);
		}
	}

	private void LockPlayerToSeat(MountSeat _seat, PlayerTumble _playerTumble)
	{
		Vector3 pointVelocity = rb.GetPointVelocity(_playerTumble.rb.position);
		_playerTumble.rb.linearVelocity = pointVelocity;
		Vector3 vector = _seat.seatTransform.position - _playerTumble.rb.position;
		_playerTumble.rb.linearVelocity += vector / Time.fixedDeltaTime * 0.5f;
		_playerTumble.rb.angularVelocity = rb.angularVelocity;
		Vector3 torque = SemiFunc.PhysFollowRotation(_playerTumble.transform, _seat.seatTransform.rotation, _playerTumble.rb, 1f);
		_playerTumble.rb.AddTorque(torque, ForceMode.Impulse);
	}

	private void MovePlayerTowardSeat(MountSeat _seat, PlayerTumble _playerTumble, bool _hostUpright)
	{
		Transform transform = FirstMountTransformGet(_seat, _playerTumble);
		Transform transform2 = _seat.seatTransform;
		if (!_seat.reachedFirstMount && transform != null)
		{
			transform2 = transform;
		}
		float num = Vector3.Distance(_playerTumble.rb.position, transform2.position);
		if (((transform2 == transform) & _hostUpright) && num <= firstMountReachDistance)
		{
			_seat.reachedFirstMount = true;
		}
		Vector3 currentVelocity = _playerTumble.rb.linearVelocity - rb.GetPointVelocity(transform2.position);
		Vector3 vector = SemiFunc.PhysFollowPosition(_playerTumble.rb.position, transform2.position, currentVelocity, _seat.followForce);
		_playerTumble.rb.AddForce(vector * _seat.followForce * Time.fixedDeltaTime, ForceMode.Impulse);
		Vector3 torque = SemiFunc.PhysFollowRotation(_playerTumble.transform, transform2.rotation, _playerTumble.rb, 3f);
		_playerTumble.rb.AddTorque(torque, ForceMode.Impulse);
	}

	private void ApplyDownSeatForce(MountSeat _seat, PlayerTumble _playerTumble)
	{
		if (!(_seat.downSeatForce <= 0f))
		{
			Vector3 vector = -_seat.seatTransform.up;
			_playerTumble.rb.AddForce(vector * _seat.downSeatForce * 2f, ForceMode.Force);
			rb.AddForce(Vector3.up * _seat.downSeatForce * 2f, ForceMode.Force);
		}
	}

	private void SeatedPlayerVisualsUpdate()
	{
		if (seats == null)
		{
			return;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			MountSeat mountSeat = seats[i];
			PlayerAvatar seatedPlayer = mountSeat.seatedPlayer;
			if ((bool)seatedPlayer && !seatedPlayer.isLocal && (bool)mountSeat.visualAnchor && (bool)seatedPlayer.playerAvatarVisuals)
			{
				Quaternion quaternion = mountSeat.visualAnchor.rotation * Quaternion.Euler(mountSeat.visualLocalEuler);
				Vector3 vector = mountSeat.visualAnchor.TransformPoint(mountSeat.visualLocalOffset);
				seatedPlayer.playerAvatarVisuals.MountSeatVisualOverride(vector, quaternion);
				seatedPlayer.playerAvatarVisuals.transform.position = vector;
				seatedPlayer.playerAvatarVisuals.transform.rotation = quaternion;
			}
		}
	}

	private void MeshFollowLogic()
	{
		if (!meshFollowCamera || !meshTransform)
		{
			if (meshDeparented)
			{
				ReparentMesh();
			}
			return;
		}
		LocalSeatIndexRefresh();
		if (localSeatIndex < 0)
		{
			MeshReturnTick(_keepDeparted: false);
			return;
		}
		MountSeat mountSeat = seats[localSeatIndex];
		PlayerAvatar seatedPlayer = mountSeat.seatedPlayer;
		if (Vector3.Distance(seatedPlayer.tumble.rb.position, mountSeat.seatTransform.position) < 2f)
		{
			MeshFollowCameraTick(seatedPlayer);
		}
		else
		{
			MeshReturnTick(_keepDeparted: true);
		}
	}

	private void LocalSeatIndexRefresh()
	{
		localSeatIndex = -1;
		for (int i = 0; i < seats.Length; i++)
		{
			if (seats[i].seatedPlayer != null && seats[i].seatedPlayer.isLocal)
			{
				localSeatIndex = i;
				break;
			}
		}
	}

	private void MeshFollowCameraTick(PlayerAvatar _player)
	{
		if (!meshDeparented)
		{
			DeparentMesh();
		}
		if (meshFollowResetPending)
		{
			Vector3 position = meshOriginalParent.TransformPoint(meshOriginalLocalPosition);
			Quaternion rotation = MeshRestRotation();
			meshTransform.position = position;
			meshTransform.rotation = rotation;
			smoothedCameraOffset = Vector3.zero;
			smoothedCameraOffsetVelocity = Vector3.zero;
			smoothedCameraOffsetInitialized = false;
			forwardClampExcess = 0f;
			forwardClampExcessVelocity = 0f;
			previousFrameOffset = Vector3.zero;
			previousFrameOffsetValid = false;
			offsetBufferCount = 0;
			offsetBufferIndex = 0;
			smoothedTargetRotation = rotation;
			smoothedTargetRotationValid = false;
			meshFollowResetPending = false;
		}
		Transform overrideTransform = _player.localCamera.GetOverrideTransform();
		Vector3 position2 = overrideTransform.position;
		Vector3 vector = meshOriginalParent.TransformPoint(meshOriginalLocalPosition) - position2;
		Vector3 forward = overrideTransform.forward;
		forward.y = 0f;
		forward.Normalize();
		float num = Vector3.Dot(vector, forward);
		float target = Mathf.Max(0f, num - meshMaxForwardOffset);
		forwardClampExcess = Mathf.SmoothDamp(forwardClampExcess, target, ref forwardClampExcessVelocity, 0.02f, float.PositiveInfinity, Time.smoothDeltaTime);
		if (forwardClampExcess > 0.001f)
		{
			vector -= forward * forwardClampExcess;
		}
		Vector3 vector2 = vector;
		if (!previousFrameOffsetValid)
		{
			previousFrameOffset = vector;
			previousFrameOffsetValid = true;
			for (int i = 0; i < offsetBuffer.Length; i++)
			{
				offsetBuffer[i] = vector;
			}
			offsetBufferCount = offsetBuffer.Length;
			offsetBufferIndex = 0;
		}
		else
		{
			float t = 1f - Mathf.Exp(-60f * Time.smoothDeltaTime);
			Vector3 vector3 = Vector3.Lerp(previousFrameOffset, vector, t);
			Vector3 vector4 = vector3 - previousFrameOffset;
			float num2 = 0.15f;
			if (vector4.sqrMagnitude > num2 * num2)
			{
				vector3 = previousFrameOffset + vector4.normalized * num2;
			}
			previousFrameOffset = vector3;
			offsetBuffer[offsetBufferIndex] = previousFrameOffset;
			offsetBufferIndex = (offsetBufferIndex + 1) % offsetBuffer.Length;
			if (offsetBufferCount < offsetBuffer.Length)
			{
				offsetBufferCount++;
			}
			Vector3 zero = Vector3.zero;
			for (int j = 0; j < offsetBufferCount; j++)
			{
				zero += offsetBuffer[j];
			}
			vector2 = zero / offsetBufferCount;
		}
		if (Vector3.Distance(meshTransform.position, position2 + vector2) > meshTeleportDistance)
		{
			smoothedCameraOffset = vector2;
			smoothedCameraOffsetVelocity = Vector3.zero;
			forwardClampExcess = 0f;
			forwardClampExcessVelocity = 0f;
			previousFrameOffset = vector;
			for (int k = 0; k < offsetBuffer.Length; k++)
			{
				offsetBuffer[k] = vector;
			}
			offsetBufferCount = offsetBuffer.Length;
			offsetBufferIndex = 0;
			smoothedTargetRotation = MeshRestRotation();
			smoothedTargetRotationValid = true;
			smoothedCameraOffsetInitialized = true;
		}
		if (!smoothedCameraOffsetInitialized)
		{
			smoothedCameraOffset = vector2;
			smoothedCameraOffsetVelocity = Vector3.zero;
			smoothedCameraOffsetInitialized = true;
		}
		else
		{
			float num3 = meshOffsetSmoothTime;
			float num4 = Mathf.Clamp01(Mathf.Abs((MeshRestRotation() * Vector3.forward).y) / 0.7f);
			float num5 = (rb ? Mathf.Clamp01(rb.linearVelocity.magnitude / 10f) : 0f);
			num3 = Mathf.Lerp(num3, Time.smoothDeltaTime * 2f, num4 * num5);
			smoothedCameraOffset = Vector3.SmoothDamp(smoothedCameraOffset, vector2, ref smoothedCameraOffsetVelocity, num3, float.PositiveInfinity, Time.smoothDeltaTime);
			Vector3 vector5 = vector2 - smoothedCameraOffset;
			if (vector5.sqrMagnitude > 0.0001f)
			{
				Vector3 normalized = vector5.normalized;
				float num6 = Vector3.Dot(smoothedCameraOffsetVelocity, normalized);
				Vector3 vector6 = smoothedCameraOffsetVelocity - num6 * normalized;
				float num7 = 1f - Mathf.Exp(-8f * Time.smoothDeltaTime);
				smoothedCameraOffsetVelocity = num6 * normalized + vector6 * (1f - num7);
			}
			float num8 = 1f - Mathf.Exp(-4f * Time.smoothDeltaTime);
			smoothedCameraOffsetVelocity *= 1f - num8 * 0.3f;
		}
		Vector3 vector7 = position2 + smoothedCameraOffset;
		float num9 = Vector3.Dot(vector7 - position2, forward);
		if (num9 > meshMaxForwardOffset)
		{
			vector7 -= forward * (num9 - meshMaxForwardOffset);
		}
		Quaternion quaternion = MeshRestRotation();
		if (!smoothedTargetRotationValid)
		{
			smoothedTargetRotation = quaternion;
			smoothedTargetRotationValid = true;
		}
		else
		{
			float t2 = 1f - Mathf.Exp(-15f * Time.smoothDeltaTime);
			smoothedTargetRotation = Quaternion.Slerp(smoothedTargetRotation, quaternion, t2);
		}
		Vector3 eulerAngles = meshTransform.rotation.eulerAngles;
		Vector3 eulerAngles2 = smoothedTargetRotation.eulerAngles;
		float t3 = 1f - Mathf.Exp(-120f * Time.smoothDeltaTime);
		float x = Mathf.LerpAngle(eulerAngles.x, eulerAngles2.x, t3);
		float y = Mathf.LerpAngle(eulerAngles.y, eulerAngles2.y, t3);
		float z = Mathf.LerpAngle(eulerAngles.z, eulerAngles2.z, t3);
		meshTransform.position = vector7;
		meshTransform.rotation = Quaternion.Euler(x, y, z);
	}

	private void MeshReturnTick(bool _keepDeparted)
	{
		smoothedCameraOffsetInitialized = false;
		previousFrameOffsetValid = false;
		smoothedTargetRotationValid = false;
		meshFollowResetPending = true;
		if (_keepDeparted && !meshDeparented)
		{
			DeparentMesh();
		}
		if (!meshDeparented)
		{
			return;
		}
		Vector3 vector = meshOriginalParent.TransformPoint(meshOriginalLocalPosition);
		Quaternion quaternion = meshOriginalParent.rotation * meshOriginalLocalRotation;
		float num = Vector3.Distance(meshTransform.position, vector);
		meshTransform.position = Vector3.Lerp(meshTransform.position, vector, 1f - Mathf.Exp((0f - meshDismountSpeed) * Time.deltaTime));
		meshTransform.rotation = Quaternion.Slerp(meshTransform.rotation, quaternion, 1f - Mathf.Exp(-5f * Time.deltaTime));
		if (!_keepDeparted)
		{
			float num2 = Quaternion.Angle(meshTransform.rotation, quaternion);
			if (num < 0.01f && num2 < 1f)
			{
				ReparentMesh();
			}
		}
	}

	private Quaternion MeshRestRotation()
	{
		return meshOriginalParent.rotation * meshOriginalLocalRotation;
	}

	private void MeshDestroyIfDetached()
	{
		if (meshDeparented && (bool)meshTransform)
		{
			UnityEngine.Object.Destroy(meshTransform.gameObject);
		}
	}

	private void DeparentMesh()
	{
		if ((bool)meshTransform && !meshDeparented)
		{
			meshTransform.SetParent(null, worldPositionStays: true);
			meshDeparented = true;
		}
	}

	private void ReparentMesh()
	{
		if ((bool)meshTransform && meshDeparented)
		{
			meshTransform.SetParent(meshOriginalParent, worldPositionStays: true);
			meshTransform.localPosition = meshOriginalLocalPosition;
			meshTransform.localRotation = meshOriginalLocalRotation;
			meshDeparented = false;
		}
	}

	public bool MotorSoundCanPlay()
	{
		if (!onlyPlayMotorSoundWhenMoving)
		{
			return true;
		}
		Vector3 vector = VelocityGet();
		vector.y = 0f;
		return vector.sqrMagnitude > 0.01f;
	}

	public Vector3 VelocityGet()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			return rb.linearVelocity;
		}
		return physGrabObject.rbVelocity;
	}

	public bool AnyoneSeated()
	{
		return anyoneSeated;
	}

	public bool LocalPlayerSeated()
	{
		return localPlayerSeated;
	}

	public PlayerAvatar GetSeatedPlayer(int _seatIndex)
	{
		if (_seatIndex < 0 || _seatIndex >= seats.Length)
		{
			return null;
		}
		return seats[_seatIndex].seatedPlayer;
	}

	public bool SeatFullyMounted(int _seatIndex)
	{
		if (_seatIndex < 0 || _seatIndex >= seats.Length)
		{
			return false;
		}
		MountSeat mountSeat = seats[_seatIndex];
		if (mountSeat.seatedPlayer == null)
		{
			return false;
		}
		if (!enemyRigidbody)
		{
			return mountSeat.settledAtSeat;
		}
		if (!mountSeat.reachedFirstMount)
		{
			return !SeatHasFirstMount(mountSeat);
		}
		return true;
	}

	internal bool VehicleGrabActive(PlayerAvatar player)
	{
		if (MountingAllowed() && (bool)player && !player.isDisabled)
		{
			return SeatIndexOfPlayer(player) >= 0;
		}
		return false;
	}

	internal bool MountingLocksInput(PlayerAvatar player)
	{
		if (allowInputWhileMounting)
		{
			return false;
		}
		int num = SeatIndexOfPlayer(player);
		if (num < 0 || !MountingAllowed() || !player || player.isDisabled)
		{
			return false;
		}
		if (seats[num].mountFinishTimer > 0f)
		{
			return !seats[num].settledAtSeat;
		}
		return false;
	}

	private bool SeatHasFirstMount(MountSeat _seat)
	{
		if (_seat.firstMountTransforms != null)
		{
			return _seat.firstMountTransforms.Length != 0;
		}
		return false;
	}

	private Transform FirstMountTransformGet(MountSeat _seat, PlayerTumble _playerTumble)
	{
		if (!SeatHasFirstMount(_seat))
		{
			return null;
		}
		if (_seat.chosenFirstMount != null)
		{
			return _seat.chosenFirstMount;
		}
		Transform transform = null;
		float num = float.PositiveInfinity;
		for (int i = 0; i < _seat.firstMountTransforms.Length; i++)
		{
			Transform transform2 = _seat.firstMountTransforms[i];
			if ((bool)transform2)
			{
				float num2 = Vector3.Distance(_playerTumble.rb.position, transform2.position);
				if (num2 < num)
				{
					num = num2;
					transform = transform2;
				}
			}
		}
		_seat.chosenFirstMount = transform;
		return transform;
	}

	public PlayerAvatar Driver()
	{
		return GetSeatedPlayer(0);
	}

	private int SeatIndexOfPlayer(PlayerAvatar _player)
	{
		for (int i = 0; i < seats.Length; i++)
		{
			if (seats[i].seatedPlayer == _player)
			{
				return i;
			}
		}
		return -1;
	}

	public void ForceMount(int _seatIndex, PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && MountingAllowed() && (bool)_player && _seatIndex >= 0 && _seatIndex < seats.Length && !(seats[_seatIndex].seatedPlayer == _player))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetSeatGrabberRPC", RpcTarget.All, _seatIndex, _player.photonView.ViewID);
			}
			else
			{
				SetSeatGrabber(_seatIndex, _player);
			}
		}
	}

	public void DismountSeat(int _seatIndex)
	{
		if (_seatIndex >= 0 && _seatIndex < seats.Length && SemiFunc.IsMasterClientOrSingleplayer())
		{
			ClearSeat(_seatIndex);
		}
	}

	public void OverrideDisableMounting(float _time = 0.1f)
	{
		disableMountingTimer = Mathf.Max(disableMountingTimer, _time);
	}

	internal bool MountingAllowed()
	{
		if (!base.isActiveAndEnabled || disableMountingTimer > 0f)
		{
			return false;
		}
		if ((bool)enemyRigidbody && (bool)enemyRigidbody.enemy)
		{
			return !enemyRigidbody.enemy.IsStunned();
		}
		return true;
	}

	public void MinimumGrabTimeSet(float _time)
	{
		minimumGrabTime = Mathf.Max(0f, _time);
	}

	private void SetSeatGrabber(int _seatIndex, PlayerAvatar _playerAvatar)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && MountingAllowed())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetSeatGrabberRPC", RpcTarget.All, _seatIndex, _playerAvatar.photonView.ViewID);
			}
			else
			{
				SetSeatGrabberLocal(_seatIndex, _playerAvatar);
			}
		}
	}

	private void SetSeatGrabberLocal(int _seatIndex, PlayerAvatar _playerAvatar)
	{
		if (MountingAllowed() && _seatIndex >= 0 && _seatIndex < seats.Length)
		{
			MountSeat obj = seats[_seatIndex];
			obj.seatedPlayer = _playerAvatar;
			obj.reachedFirstMount = false;
			obj.settledAtSeat = false;
			obj.chosenFirstMount = null;
			obj.mountFinishTimer = (enemyRigidbody ? 0f : 6f);
			obj.mountSettleTimer = 0f;
			obj.grabbedTimer = Mathf.Max(grabRenewTime, minimumGrabTime);
			obj.takeASeatTimer = Mathf.Max(takeASeatGraceTime, minimumGrabTime);
			if (_playerAvatar.isLocal && (bool)_playerAvatar.physGrabber && (bool)physGrabObject && minimumGrabTime > 0f)
			{
				_playerAvatar.physGrabber.OverrideMinimumGrabTime(physGrabObject, minimumGrabTime);
			}
			if ((bool)enemyRigidbody)
			{
				enemyRigidbody.OverrideMountedGrab();
			}
			if (SemiFunc.IsMasterClientOrSingleplayer() || _playerAvatar.isLocal)
			{
				_playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			if (_playerAvatar.isLocal)
			{
				PlayerController.instance.tumbleInputDisableTimer = 1f;
			}
			_playerAvatar.tumble.physGrabObject.impactDetector.ImpactDisable(0.5f);
			MountImpactProtection();
		}
	}

	private void ClearSeat(int _seatIndex)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ClearSeatRPC", RpcTarget.All, _seatIndex);
		}
		else
		{
			ClearSeatLocal(_seatIndex);
		}
	}

	private void ClearSeatLocal(int _seatIndex)
	{
		if (_seatIndex >= 0 && _seatIndex < seats.Length)
		{
			MountSeat obj = seats[_seatIndex];
			PlayerAvatar seatedPlayer = obj.seatedPlayer;
			if ((bool)seatedPlayer && seatedPlayer.isLocal && (bool)seatedPlayer.physGrabber && (bool)physGrabObject)
			{
				seatedPlayer.physGrabber.OverrideMinimumGrabTime(physGrabObject, 0f);
			}
			if ((bool)seatedPlayer)
			{
				seatedPlayer.playerAvatarVisuals.MountSeatVisualClear();
			}
			obj.seatedPlayer = null;
			obj.reachedFirstMount = false;
			obj.settledAtSeat = false;
			obj.chosenFirstMount = null;
			obj.grabbedTimer = 0f;
			obj.takeASeatTimer = 0f;
			obj.remountTimer = 0.5f;
			obj.mountFinishTimer = 0f;
			obj.mountSettleTimer = 0f;
		}
	}

	private void ClearSeatsLocal()
	{
		if (seats != null)
		{
			for (int i = 0; i < seats.Length; i++)
			{
				ClearSeatLocal(i);
			}
		}
	}

	private void SeatedPlayerGrabsRelease()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || seats == null || !physGrabObject || !physGrabObject.photonView)
		{
			return;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			PlayerAvatar seatedPlayer = seats[i].seatedPlayer;
			if ((bool)seatedPlayer && (bool)seatedPlayer.physGrabber)
			{
				seatedPlayer.physGrabber.OverrideGrabRelease(physGrabObject.photonView.ViewID);
			}
		}
	}

	[PunRPC]
	private void SetSeatGrabberRPC(int _seatIndex, int _playerAvatarPhotonID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerAvatarPhotonID);
			if ((bool)playerAvatar)
			{
				SetSeatGrabberLocal(_seatIndex, playerAvatar);
			}
		}
	}

	[PunRPC]
	private void FinishSeatMountRPC(int seatIndex, int playerPhotonID, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info) && seatIndex >= 0 && seatIndex < seats.Length)
		{
			MountSeat mountSeat = seats[seatIndex];
			if ((bool)mountSeat.seatedPlayer && mountSeat.seatedPlayer.photonView.ViewID == playerPhotonID)
			{
				mountSeat.settledAtSeat = true;
				mountSeat.mountFinishTimer = 0f;
			}
		}
	}

	[PunRPC]
	private void ClearSeatRPC(int _seatIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ClearSeatLocal(_seatIndex);
		}
	}
}
