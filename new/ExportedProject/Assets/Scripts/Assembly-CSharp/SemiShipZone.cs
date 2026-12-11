using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class SemiShipZone : MonoBehaviour
{
	private class CarryZone
	{
		public BoxCollider collider;

		public Transform zoneTransform;

		public Vector3 velocity;

		public Vector3 angularVelocity;

		public float movingTimer;

		public float motionElapsed;

		public Vector3 updatePositionPrevious;

		public Quaternion updateRotationPrevious = Quaternion.identity;

		public float updateYawPrevious;

		public float updateYawDelta;
	}

	private class Rider
	{
		public PhysGrabObject physGrabObject;

		public EnemyRigidbody enemyRigidbody;

		public CarryZone carryZone;

		public Vector3 pointVelocity;

		public bool hasPointVelocity;

		public bool anchorLocked;

		public bool anchorCaughtUp;

		public Vector3 anchorLocalPosition;

		public float anchorRelativeYaw;

		public float timer;
	}

	private class InsidePlayer
	{
		public PlayerAvatar playerAvatar;

		public float timer;
	}

	public List<BoxCollider> zones = new List<BoxCollider>();

	[Tooltip("extra reach around each zone box in meters... catches stuff resting right on a thin zone surface")]
	public float zonePadding = 0.1f;

	[Tooltip("only carry stuff whose center point is over a zone footprint or right above the ship itself.. turn on for moving platforms so side clips don't snag riders")]
	public bool requireOnTop;

	[Tooltip("how far below a center point the ship can be and still count as on top... covers zone gaps when boxes only roughly tile the surface")]
	public float requireOnTopRayLength = 3f;

	[Tooltip("how long stuff keeps getting carried after it stops overlapping the zone")]
	public float riderMemoryTime = 0.25f;

	[Tooltip("1 = riders match the ship velocity fully, lower = they slide")]
	public float carryStrength = 1f;

	[Tooltip("how fast riders' velocity catches up to the ship, like friction.. gets stuff moving that's placed on an already-moving ship")]
	public float carryCatchUpStrength = 5f;

	[Tooltip("point velocities above this count as a teleport and get ignored so riders don't get flung")]
	public float teleportSpeed = 30f;

	[Tooltip("spin riders to match the ship's rotation, for turntables and such")]
	public bool carrySpin = true;

	[Tooltip("how fast riders' spin catches up to the ship's rotation, like friction")]
	public float spinCarryStrength = 5f;

	[Tooltip("ship spin above this (rad/s) counts as a rotation snap and spin carry skips it")]
	public float teleportSpinSpeed = 15f;

	[Tooltip("turn the local player's aim with the zone's yaw spin, like standing on a turntable")]
	public bool carrySpinLocalPlayer = true;

	[Tooltip("lock settled riders to their spot on the zone... sets their velocity straight so weight and friction can't make them drift or lag")]
	public bool anchor = true;

	[Tooltip("riders moving slower than this (m/s) relative to the zone OR the world snap into the locked follow")]
	public float anchorLockSpeed = 0.3f;

	[Tooltip("correction velocity per meter of drift from the anchored spot.... moderate on purpose, cranking it turns frame-quantized platform motion into jitter")]
	public float anchorStrength = 15f;

	[Tooltip("correction velocity cap (m/s) so snap-backs never get violent")]
	public float anchorCorrectionMax = 3f;

	[Tooltip("locked riders accelerate at most this fast (m/s2)... a freshly locked rider ramps up to zone speed instead of snapping")]
	public float anchorAccelerationMax = 30f;

	[Tooltip("yaw correction spin cap (rad/s)")]
	public float anchorSpinCorrectionMax = 1.5f;

	[Tooltip("drift past this means something moved the rider on purpose.. re-anchor instead of dragging it back")]
	public float anchorBreakDistance = 0.5f;

	[Tooltip("riders moving this fast (m/s) relative to the zone are rolling/thrown/pushed... re-anchor")]
	public float anchorBreakSpeed = 1.5f;

	[Tooltip("riders spinning this fast (rad/s) relative to the zone re-anchor")]
	public float anchorBreakSpinSpeed = 3f;

	[Tooltip("yaw drift past this (degrees) re-anchors")]
	public float anchorBreakAngle = 60f;

	[Tooltip("editor only.. logs zone motion, rider carry state and lock transitions to the console")]
	public bool debugLogs;

	private Rigidbody shipRigidbody;

	private PhysGrabObject shipPhysGrabObject;

	private Transform shipRoot;

	private RaycastHit[] onTopRaycastBuffer = new RaycastHit[16];

	private readonly List<CarryZone> carryZones = new List<CarryZone>();

	private readonly List<Rider> riders = new List<Rider>();

	private readonly List<InsidePlayer> insidePlayers = new List<InsidePlayer>();

	private Collider[] overlapBuffer = new Collider[64];

	private int riderLayerMask;

	private CarryZone playerAnchorZone;

	private Vector3 playerAnchorLocalPosition;

	private CarryZone playerSpinZone;

	private float playerSpinTimer;

	private const float zoneMotionHoldTime = 0.05f;

	private void Awake()
	{
		shipRigidbody = GetComponentInParent<Rigidbody>();
		shipPhysGrabObject = GetComponentInParent<PhysGrabObject>();
		ShipRootSet();
		CarryZonesBuild();
		riderLayerMask = (int)SemiFunc.LayerMaskGetPlayersAndPhysObjects() | LayerMask.GetMask("Enemy");
	}

	private void ShipRootSet()
	{
		shipRoot = base.transform;
		if ((bool)shipRigidbody)
		{
			shipRoot = shipRigidbody.transform;
		}
		if ((bool)shipPhysGrabObject)
		{
			shipRoot = shipPhysGrabObject.transform;
		}
	}

	private void CarryZonesBuild()
	{
		foreach (BoxCollider zone in zones)
		{
			if ((bool)zone)
			{
				CarryZone carryZone = new CarryZone();
				carryZone.collider = zone;
				carryZone.zoneTransform = zone.transform;
				carryZone.updatePositionPrevious = carryZone.zoneTransform.position;
				carryZone.updateRotationPrevious = carryZone.zoneTransform.rotation;
				carryZone.updateYawPrevious = FlatYaw(carryZone.zoneTransform.rotation);
				carryZones.Add(carryZone);
			}
		}
	}

	private void Update()
	{
		ZoneMotionTick();
		CarryLocalPlayerSpinTick();
		DebugZoneLog();
	}

	private void FixedUpdate()
	{
		DetectRiders();
		RiderTimerTick();
		InsidePlayerTimerTick();
		CarryRiders();
	}

	private void ZoneMotionTick()
	{
		foreach (CarryZone carryZone in carryZones)
		{
			Transform zoneTransform = carryZone.zoneTransform;
			carryZone.motionElapsed += Time.deltaTime;
			Vector3 vector = zoneTransform.position - carryZone.updatePositionPrevious;
			(zoneTransform.rotation * Quaternion.Inverse(carryZone.updateRotationPrevious)).ToAngleAxis(out var angle, out var axis);
			if (angle > 180f)
			{
				angle -= 360f;
			}
			if ((vector.sqrMagnitude > 1E-07f || Mathf.Abs(angle) > 0.001f) && carryZone.motionElapsed > 0.0001f)
			{
				carryZone.velocity = vector / carryZone.motionElapsed;
				carryZone.angularVelocity = axis * (angle * (MathF.PI / 180f) / carryZone.motionElapsed);
				carryZone.motionElapsed = 0f;
				carryZone.movingTimer = 0.05f;
				carryZone.updatePositionPrevious = zoneTransform.position;
				carryZone.updateRotationPrevious = zoneTransform.rotation;
			}
			if (carryZone.movingTimer <= 0f)
			{
				carryZone.velocity = Vector3.zero;
				carryZone.angularVelocity = Vector3.zero;
			}
			if (carryZone.movingTimer > 0f)
			{
				carryZone.movingTimer -= Time.deltaTime;
			}
			float num = FlatYaw(zoneTransform.rotation);
			carryZone.updateYawDelta = Mathf.DeltaAngle(carryZone.updateYawPrevious, num);
			carryZone.updateYawPrevious = num;
		}
	}

	private Vector3 ZonePointVelocity(CarryZone _carryZone, Vector3 _worldPoint)
	{
		return _carryZone.velocity + Vector3.Cross(_carryZone.angularVelocity, _worldPoint - _carryZone.zoneTransform.position);
	}

	private bool TeleportCheck(Vector3 _pointVelocity)
	{
		return _pointVelocity.sqrMagnitude > teleportSpeed * teleportSpeed;
	}

	private bool ZoneMoving(CarryZone _carryZone)
	{
		if (!(_carryZone.velocity.sqrMagnitude > 0.01f))
		{
			return _carryZone.angularVelocity.sqrMagnitude > 0.01f;
		}
		return true;
	}

	private float FlatYaw(Quaternion _rotation)
	{
		Vector3 vector = _rotation * Vector3.forward;
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.01f)
		{
			vector = _rotation * Vector3.right;
			vector.y = 0f;
		}
		return Mathf.Atan2(vector.x, vector.z) * 57.29578f;
	}

	private float ZoneRelativeYaw(CarryZone _carryZone, Rigidbody _rb)
	{
		return Mathf.DeltaAngle(FlatYaw(_carryZone.zoneTransform.rotation), FlatYaw(_rb.rotation));
	}

	private void DetectRiders()
	{
		foreach (CarryZone carryZone in carryZones)
		{
			DetectRidersInZone(carryZone);
		}
	}

	private void ZoneWorldBox(BoxCollider _zone, out Vector3 _center, out Vector3 _size, out Quaternion _rotation)
	{
		Transform transform = _zone.transform;
		_center = transform.TransformPoint(_zone.center);
		_rotation = transform.rotation;
		Vector3 lossyScale = transform.lossyScale;
		_size = Vector3.Scale(_zone.size, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
	}

	private bool OnTopCheck(Vector3 _worldPoint)
	{
		if (!requireOnTop)
		{
			return true;
		}
		foreach (CarryZone carryZone in carryZones)
		{
			if (ZoneFootprintCheck(carryZone, _worldPoint))
			{
				return true;
			}
		}
		return ShipBelowCheck(_worldPoint);
	}

	private bool ZoneFootprintCheck(CarryZone _carryZone, Vector3 _worldPoint)
	{
		Vector3 vector = _carryZone.zoneTransform.InverseTransformPoint(_worldPoint) - _carryZone.collider.center;
		Vector3 vector2 = _carryZone.collider.size * 0.5f;
		if (Mathf.Abs(vector.x) > vector2.x)
		{
			return false;
		}
		if (Mathf.Abs(vector.z) > vector2.z)
		{
			return false;
		}
		if ((vector.y + vector2.y) * Mathf.Abs(_carryZone.zoneTransform.lossyScale.y) < 0f - zonePadding)
		{
			return false;
		}
		return true;
	}

	private bool ShipBelowCheck(Vector3 _worldPoint)
	{
		int num = Physics.RaycastNonAlloc(_worldPoint, Vector3.down, onTopRaycastBuffer, requireOnTopRayLength, -5, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			if (onTopRaycastBuffer[i].transform.IsChildOf(shipRoot))
			{
				return true;
			}
		}
		return false;
	}

	private void DetectRidersInZone(CarryZone _carryZone)
	{
		ZoneWorldBox(_carryZone.collider, out var _center, out var _size, out var _rotation);
		Vector3 halfExtents = _size * 0.5f + Vector3.one * zonePadding;
		int num;
		for (num = Physics.OverlapBoxNonAlloc(_center, halfExtents, overlapBuffer, _rotation, riderLayerMask, QueryTriggerInteraction.Ignore); num == overlapBuffer.Length; num = Physics.OverlapBoxNonAlloc(_center, halfExtents, overlapBuffer, _rotation, riderLayerMask, QueryTriggerInteraction.Ignore))
		{
			overlapBuffer = new Collider[overlapBuffer.Length * 2];
		}
		for (int i = 0; i < num; i++)
		{
			Collider collider = overlapBuffer[i];
			PlayerController componentInParent = collider.GetComponentInParent<PlayerController>();
			if ((bool)componentInParent)
			{
				if (OnTopCheck(componentInParent.rb.position))
				{
					CarryLocalPlayer(componentInParent, _carryZone);
					InsidePlayerRenew(componentInParent.playerAvatarScript);
				}
				continue;
			}
			PlayerPhysPusher componentInParent2 = collider.GetComponentInParent<PlayerPhysPusher>();
			if ((bool)componentInParent2)
			{
				if (OnTopCheck(componentInParent2.Player.transform.position))
				{
					InsidePlayerRenew(componentInParent2.Player);
				}
				continue;
			}
			PlayerAvatar componentInParent3 = collider.GetComponentInParent<PlayerAvatar>();
			if ((bool)componentInParent3)
			{
				if (OnTopCheck(componentInParent3.transform.position))
				{
					InsidePlayerRenew(componentInParent3);
				}
			}
			else if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				PhysGrabObject componentInParent4 = collider.GetComponentInParent<PhysGrabObject>();
				if ((bool)componentInParent4 && (!shipPhysGrabObject || !componentInParent4.transform.IsChildOf(shipPhysGrabObject.transform)) && OnTopCheck(componentInParent4.midPoint))
				{
					RiderRenew(componentInParent4, _carryZone);
				}
			}
		}
	}

	private void RiderRenew(PhysGrabObject _physGrabObject, CarryZone _carryZone)
	{
		foreach (Rider rider2 in riders)
		{
			if (rider2.physGrabObject == _physGrabObject)
			{
				if (rider2.carryZone != _carryZone)
				{
					RiderAnchorZoneTransfer(rider2, _carryZone);
					rider2.carryZone = _carryZone;
				}
				rider2.timer = riderMemoryTime;
				return;
			}
		}
		Rider rider = new Rider();
		rider.physGrabObject = _physGrabObject;
		rider.enemyRigidbody = _physGrabObject.GetComponent<EnemyRigidbody>();
		rider.carryZone = _carryZone;
		rider.timer = riderMemoryTime;
		riders.Add(rider);
		DebugLog("riding: " + _physGrabObject.name);
	}

	private void RiderTimerTick()
	{
		for (int i = 0; i < riders.Count; i++)
		{
			Rider rider = riders[i];
			if (rider.timer <= 0f || !rider.physGrabObject)
			{
				if ((bool)rider.physGrabObject)
				{
					DebugLog("dropped: " + rider.physGrabObject.name);
				}
				riders.RemoveAt(i);
				i--;
			}
			else
			{
				rider.timer -= Time.fixedDeltaTime;
			}
		}
	}

	private void InsidePlayerRenew(PlayerAvatar _playerAvatar)
	{
		foreach (InsidePlayer insidePlayer2 in insidePlayers)
		{
			if (insidePlayer2.playerAvatar == _playerAvatar)
			{
				insidePlayer2.timer = riderMemoryTime;
				return;
			}
		}
		InsidePlayer insidePlayer = new InsidePlayer();
		insidePlayer.playerAvatar = _playerAvatar;
		insidePlayer.timer = riderMemoryTime;
		insidePlayers.Add(insidePlayer);
	}

	private void InsidePlayerTimerTick()
	{
		for (int i = 0; i < insidePlayers.Count; i++)
		{
			InsidePlayer insidePlayer = insidePlayers[i];
			if (insidePlayer.timer <= 0f || !insidePlayer.playerAvatar)
			{
				insidePlayers.RemoveAt(i);
				i--;
			}
			else
			{
				insidePlayer.timer -= Time.fixedDeltaTime;
			}
		}
	}

	private bool InsidePlayerCheck(PlayerAvatar _playerAvatar)
	{
		foreach (InsidePlayer insidePlayer in insidePlayers)
		{
			if (insidePlayer.playerAvatar == _playerAvatar)
			{
				return true;
			}
		}
		return false;
	}

	public void ShipCollision(Collision _collision)
	{
		if ((bool)shipRigidbody && SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = PlayerAvatarFromCollision(_collision);
			if ((bool)playerAvatar && InsidePlayerCheck(playerAvatar))
			{
				PlayerPushCancel(_collision);
			}
		}
	}

	private PlayerAvatar PlayerAvatarFromCollision(Collision _collision)
	{
		PlayerPhysPusher componentInParent = _collision.collider.GetComponentInParent<PlayerPhysPusher>();
		if ((bool)componentInParent)
		{
			return componentInParent.Player;
		}
		PlayerController componentInParent2 = _collision.collider.GetComponentInParent<PlayerController>();
		if ((bool)componentInParent2)
		{
			return componentInParent2.playerAvatarScript;
		}
		return null;
	}

	private void PlayerPushCancel(Collision _collision)
	{
		if (_collision.contactCount == 0)
		{
			return;
		}
		Vector3 vector = _collision.impulse;
		if (!(vector == Vector3.zero))
		{
			if (Vector3.Dot(vector, _collision.GetContact(0).normal) < 0f)
			{
				vector = -vector;
			}
			Vector3 zero = Vector3.zero;
			for (int i = 0; i < _collision.contactCount; i++)
			{
				zero += _collision.GetContact(i).point;
			}
			shipRigidbody.AddForceAtPosition(-vector, zero / _collision.contactCount, ForceMode.Impulse);
		}
	}

	private void CarryLocalPlayer(PlayerController _controller, CarryZone _carryZone)
	{
		if (_controller.playerAvatarScript.isTumbling)
		{
			playerAnchorZone = null;
			return;
		}
		_controller.CollisionController.OverrideDisableFalling();
		Vector3 vector = ZonePointVelocity(_carryZone, _controller.rb.position);
		if (TeleportCheck(vector))
		{
			playerAnchorZone = null;
			DebugLog("player carry skipped, teleport speed " + vector.magnitude.ToString("F1"));
			return;
		}
		vector += PlayerAnchorCorrection(_controller, _carryZone);
		_controller.OverridePlatformVelocity(vector);
		PlayerSpinRenew(_carryZone);
		if ((bool)shipPhysGrabObject)
		{
			_controller.CollisionGrounded.OverridePhysRiding(shipPhysGrabObject);
		}
		DebugPlayerLog(_controller, _carryZone, vector);
	}

	private void PlayerSpinRenew(CarryZone _carryZone)
	{
		if (carrySpinLocalPlayer)
		{
			playerSpinZone = _carryZone;
			playerSpinTimer = riderMemoryTime;
		}
	}

	private void CarryLocalPlayerSpinTick()
	{
		if (!(playerSpinTimer <= 0f))
		{
			playerSpinTimer -= Time.deltaTime;
			float updateYawDelta = playerSpinZone.updateYawDelta;
			if (updateYawDelta != 0f && !(Mathf.Abs(updateYawDelta) > teleportSpinSpeed * 57.29578f * Time.deltaTime))
			{
				CameraAim.Instance.AdditiveAimX(updateYawDelta);
			}
		}
	}

	private void CarryRiders()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (Rider rider in riders)
		{
			Rigidbody rb = rider.physGrabObject.rb;
			if (!rb)
			{
				continue;
			}
			RiderWake(rider, rb);
			Vector3 vector = ZonePointVelocity(rider.carryZone, rb.worldCenterOfMass);
			if (TeleportCheck(vector))
			{
				rider.hasPointVelocity = false;
				rider.anchorLocked = false;
				DebugLog("carry skipped on " + rb.name + ", teleport speed " + vector.magnitude.ToString("F1"));
				continue;
			}
			if ((bool)rider.enemyRigidbody)
			{
				rider.enemyRigidbody.OverrideShipVelocity(vector);
			}
			if (rider.hasPointVelocity)
			{
				rb.AddForce((vector - rider.pointVelocity) * carryStrength, ForceMode.VelocityChange);
			}
			rider.pointVelocity = vector;
			rider.hasPointVelocity = true;
			RiderAnchorLogic(rider, rb, vector);
			CarrySpin(rider, rb);
			if (rider.anchorLocked)
			{
				CarryAnchorLock(rider, rb, vector);
			}
			else
			{
				CarryCatchUp(rider, rb, vector);
			}
			DebugRiderLog(rider, rb, vector);
		}
	}

	private void RiderWake(Rider _rider, Rigidbody _rb)
	{
		if (ZoneMoving(_rider.carryZone))
		{
			_rb.WakeUp();
		}
	}

	private void CarryCatchUp(Rider _rider, Rigidbody _rb, Vector3 _pointVelocity)
	{
		if (!(carryCatchUpStrength <= 0f) && !_rider.enemyRigidbody && !_rider.physGrabObject.grabbed)
		{
			Vector3 vector = _pointVelocity - _rb.linearVelocity;
			vector.y = 0f;
			if (!(vector.sqrMagnitude < 0.001f))
			{
				float num = Mathf.Min(1f, carryCatchUpStrength * Time.fixedDeltaTime);
				_rb.AddForce(vector * num, ForceMode.VelocityChange);
			}
		}
	}

	private void CarrySpin(Rider _rider, Rigidbody _rb)
	{
		if (!carrySpin || spinCarryStrength <= 0f || (bool)_rider.enemyRigidbody || _rider.physGrabObject.grabbed)
		{
			return;
		}
		Vector3 angularVelocity = _rider.carryZone.angularVelocity;
		if (!(angularVelocity.sqrMagnitude > teleportSpinSpeed * teleportSpinSpeed))
		{
			Vector3 vector = angularVelocity - _rb.angularVelocity;
			if (!(vector.sqrMagnitude < 0.001f))
			{
				float num = Mathf.Min(1f, spinCarryStrength * Time.fixedDeltaTime);
				_rb.AddTorque(vector * num, ForceMode.VelocityChange);
			}
		}
	}

	private void RiderAnchorLogic(Rider _rider, Rigidbody _rb, Vector3 _pointVelocity)
	{
		if (!anchor || (bool)_rider.enemyRigidbody || _rider.physGrabObject.grabbed || _rb.isKinematic || !ZoneMoving(_rider.carryZone))
		{
			if (_rider.anchorLocked)
			{
				DebugLog("lock off on " + _rb.name + " (grabbed/kinematic/zone still)");
			}
			_rider.anchorLocked = false;
		}
		else if (_rider.anchorLocked)
		{
			RiderAnchorCaughtUpCheck(_rider, _rb, _pointVelocity);
			string text = RiderAnchorBreakReason(_rider, _rb, _pointVelocity);
			if (text != null)
			{
				_rider.anchorLocked = false;
				DebugLog("lock broke on " + _rb.name + ": " + text);
			}
		}
		else if (RiderSettledCheck(_rider, _rb, _pointVelocity))
		{
			RiderAnchorSet(_rider, _rb);
			DebugLog("locked " + _rb.name + " to " + _rider.carryZone.zoneTransform.name);
		}
	}

	private bool RiderSettledCheck(Rider _rider, Rigidbody _rb, Vector3 _pointVelocity)
	{
		Vector3 vector = _rb.linearVelocity - _pointVelocity;
		vector.y = 0f;
		Vector3 linearVelocity = _rb.linearVelocity;
		linearVelocity.y = 0f;
		if (Mathf.Min(vector.magnitude, linearVelocity.magnitude) > anchorLockSpeed)
		{
			return false;
		}
		if ((_rb.angularVelocity - _rider.carryZone.angularVelocity).magnitude > anchorBreakSpinSpeed)
		{
			return false;
		}
		return true;
	}

	private void RiderAnchorSet(Rider _rider, Rigidbody _rb)
	{
		_rider.anchorLocalPosition = _rider.carryZone.zoneTransform.InverseTransformPoint(_rb.worldCenterOfMass);
		_rider.anchorRelativeYaw = ZoneRelativeYaw(_rider.carryZone, _rb);
		_rider.anchorLocked = true;
		_rider.anchorCaughtUp = false;
	}

	private void RiderAnchorZoneTransfer(Rider _rider, CarryZone _newZone)
	{
		if (_rider.anchorLocked)
		{
			Vector3 position = _rider.carryZone.zoneTransform.TransformPoint(_rider.anchorLocalPosition);
			_rider.anchorLocalPosition = _newZone.zoneTransform.InverseTransformPoint(position);
			float target = FlatYaw(_rider.carryZone.zoneTransform.rotation) + _rider.anchorRelativeYaw;
			_rider.anchorRelativeYaw = Mathf.DeltaAngle(FlatYaw(_newZone.zoneTransform.rotation), target);
		}
	}

	private void RiderAnchorCaughtUpCheck(Rider _rider, Rigidbody _rb, Vector3 _pointVelocity)
	{
		if (!_rider.anchorCaughtUp)
		{
			Vector3 vector = _rb.linearVelocity - _pointVelocity;
			vector.y = 0f;
			if (vector.magnitude < anchorLockSpeed)
			{
				_rider.anchorCaughtUp = true;
			}
		}
	}

	private string RiderAnchorBreakReason(Rider _rider, Rigidbody _rb, Vector3 _pointVelocity)
	{
		if (_rider.anchorCaughtUp)
		{
			Vector3 vector = _rb.linearVelocity - _pointVelocity;
			vector.y = 0f;
			if (vector.magnitude > anchorBreakSpeed)
			{
				return "rel speed " + vector.magnitude.ToString("F2");
			}
			Vector3 vector2 = _rb.angularVelocity - _rider.carryZone.angularVelocity;
			if (vector2.magnitude > anchorBreakSpinSpeed)
			{
				return "rel spin " + vector2.magnitude.ToString("F2");
			}
			if (RiderAnchorDrift(_rider, _rb).magnitude > anchorBreakDistance)
			{
				return "drift " + RiderAnchorDrift(_rider, _rb).magnitude.ToString("F2");
			}
		}
		else if (RiderAnchorDrift(_rider, _rb).magnitude > anchorBreakDistance * 2f)
		{
			return "catch up drift " + RiderAnchorDrift(_rider, _rb).magnitude.ToString("F2");
		}
		if (Mathf.Abs(RiderAnchorYawError(_rider, _rb)) > anchorBreakAngle)
		{
			return "yaw error " + RiderAnchorYawError(_rider, _rb).ToString("F1");
		}
		return null;
	}

	private void CarryAnchorLock(Rider _rider, Rigidbody _rb, Vector3 _pointVelocity)
	{
		Vector3 vector = Vector3.ClampMagnitude(RiderAnchorDrift(_rider, _rb) * anchorStrength, anchorCorrectionMax);
		Vector3 vector2 = _pointVelocity + vector;
		Vector3 linearVelocity = _rb.linearVelocity;
		Vector3 current = new Vector3(linearVelocity.x, 0f, linearVelocity.z);
		Vector3 target = new Vector3(vector2.x, 0f, vector2.z);
		current = Vector3.MoveTowards(current, target, anchorAccelerationMax * Time.fixedDeltaTime);
		_rb.linearVelocity = new Vector3(current.x, linearVelocity.y, current.z);
		float num = Mathf.Clamp(RiderAnchorYawError(_rider, _rb) * (MathF.PI / 180f) * anchorStrength, 0f - anchorSpinCorrectionMax, anchorSpinCorrectionMax);
		float num2 = Vector3.Dot(_rider.carryZone.angularVelocity, Vector3.up) + num;
		Vector3 angularVelocity = _rb.angularVelocity;
		angularVelocity += Vector3.up * (num2 - Vector3.Dot(angularVelocity, Vector3.up));
		_rb.angularVelocity = angularVelocity;
	}

	private Vector3 RiderAnchorDrift(Rider _rider, Rigidbody _rb)
	{
		Vector3 result = _rider.carryZone.zoneTransform.TransformPoint(_rider.anchorLocalPosition) - _rb.worldCenterOfMass;
		result.y = 0f;
		return result;
	}

	private float RiderAnchorYawError(Rider _rider, Rigidbody _rb)
	{
		return Mathf.DeltaAngle(ZoneRelativeYaw(_rider.carryZone, _rb), _rider.anchorRelativeYaw);
	}

	private Vector3 PlayerAnchorCorrection(PlayerController _controller, CarryZone _carryZone)
	{
		if (!anchor)
		{
			return Vector3.zero;
		}
		if (_controller.moving || playerAnchorZone == null || !ZoneMoving(_carryZone))
		{
			PlayerAnchorSet(_controller, _carryZone);
			return Vector3.zero;
		}
		if (playerAnchorZone != _carryZone)
		{
			playerAnchorLocalPosition = _carryZone.zoneTransform.InverseTransformPoint(playerAnchorZone.zoneTransform.TransformPoint(playerAnchorLocalPosition));
			playerAnchorZone = _carryZone;
		}
		Vector3 vector = _carryZone.zoneTransform.TransformPoint(playerAnchorLocalPosition) - _controller.rb.position;
		vector.y = 0f;
		if (vector.magnitude > anchorBreakDistance)
		{
			PlayerAnchorSet(_controller, _carryZone);
			return Vector3.zero;
		}
		return Vector3.ClampMagnitude(vector * anchorStrength, anchorCorrectionMax);
	}

	private void PlayerAnchorSet(PlayerController _controller, CarryZone _carryZone)
	{
		playerAnchorZone = _carryZone;
		playerAnchorLocalPosition = _carryZone.zoneTransform.InverseTransformPoint(_controller.rb.position);
	}

	private void DebugLog(string _message)
	{
	}

	private void DebugZoneLog()
	{
	}

	private void DebugRiderLog(Rider _rider, Rigidbody _rb, Vector3 _pointVelocity)
	{
	}

	private void DebugPlayerLog(PlayerController _controller, CarryZone _carryZone, Vector3 _platformVelocity)
	{
	}
}
