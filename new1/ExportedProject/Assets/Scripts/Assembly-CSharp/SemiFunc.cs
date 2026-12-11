using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using Platforms;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Localization.Settings;
using UnityEngine.Serialization;
using UnityEngine.UI;

public static class SemiFunc
{
	public enum emojiIcon
	{
		drone_heal = 0,
		drone_zero_gravity = 1,
		drone_indestructible = 2,
		drone_feather = 3,
		drone_torque = 4,
		drone_battery = 5,
		orb_heal = 6,
		orb_zero_gravity = 7,
		orb_indestructible = 8,
		orb_feather = 9,
		orb_torque = 10,
		orb_battery = 11,
		orb_magnet = 12,
		grenade_explosive = 13,
		grenade_stun = 14,
		weapon_baseball_bat = 15,
		weapon_sledgehammer = 16,
		weapon_frying_pan = 17,
		weapon_sword = 18,
		weapon_inflatable_hammer = 19,
		item_health_pack_S = 20,
		item_health_pack_M = 21,
		item_health_pack_L = 22,
		item_gun_handgun = 23,
		item_gun_shotgun = 24,
		item_gun_tranq = 25,
		item_valuable_tracker = 26,
		item_extraction_tracker = 27,
		item_grenade_human = 28,
		item_grenade_duct_taped = 29,
		item_rubber_duck = 30,
		item_mine_explosive = 31,
		item_grenade_shockwave = 32,
		item_mine_shockwave = 33,
		item_mine_stun = 34
	}

	public enum itemVolume
	{
		small = 0,
		medium = 1,
		large = 2,
		large_wide = 3,
		power_crystal = 4,
		large_high = 5,
		upgrade = 6,
		healthPack = 7,
		large_plus = 8,
		vehicle = 9
	}

	public enum itemType
	{
		drone = 0,
		orb = 1,
		cart = 2,
		item_upgrade = 3,
		player_upgrade = 4,
		power_crystal = 5,
		grenade = 6,
		melee = 7,
		healthPack = 8,
		gun = 9,
		tracker = 10,
		mine = 11,
		pocket_cart = 12,
		tool = 13,
		vehicle = 14,
		launcher = 15
	}

	public enum itemSecretShopType
	{
		none = 0,
		shop_attic = 1
	}

	public enum User
	{
		None = -1,
		Walter = 0,
		Axel = 1,
		Robin = 2,
		Jannek = 3,
		Ruben = 4,
		Builder = 5,
		Monika = 6,
		Jenson = 7,
		Danny = 8,
		SharedUser = 9,
		Sanna = 10,
		Pontus = 11,
		Sandra = 12,
		Cat = 13,
		Savannah = 14,
		John = 15,
		Zack = 16
	}

	public enum Rarity
	{
		Common = 0,
		Uncommon = 1,
		Rare = 2,
		UltraRare = 3
	}

	public enum CosmeticType
	{
		Hat = 0,
		ArmRight = 1,
		ArmLeft = 2,
		LegRight = 3,
		LegLeft = 4,
		HeadTopMesh = 5,
		HeadBottomMesh = 6,
		BodyTopMesh = 7,
		BodyBottomMesh = 8,
		ArmRightMesh = 9,
		ArmLeftMesh = 10,
		LegRightMesh = 11,
		LegLeftMesh = 12,
		GrabberMesh = 13,
		EyeLidRightMesh = 14,
		EyeLidLeftMesh = 15,
		BodyTopOverlay = 16,
		Ears = 17,
		Eyewear = 18,
		FootRight = 19,
		BodyTop = 20,
		BodyBottom = 21,
		FootLeft = 22,
		BodyBottomOverlay = 23,
		HeadTopOverlay = 24,
		HeadBottomOverlay = 25,
		ArmRightOverlay = 26,
		ArmLeftOverlay = 27,
		LegRightOverlay = 28,
		LegLeftOverlay = 29,
		HeadBottom = 30,
		FaceTop = 31,
		FaceBottom = 32
	}

	[Serializable]
	public class DevFlags
	{
		public bool debug_console;

		public bool debug_keybinds;

		public bool debug_logs;

		public bool debug_overlay;

		public bool debug_script;

		public string debug_user;
	}

	[Serializable]
	public class Developer
	{
		public string name;

		public PlatformManager.PlatformType platformType;

		[FormerlySerializedAs("steamID")]
		public string platformUserID;
	}

	private struct NetworkThrottleCamera
	{
		public Vector3 position;

		public float visibilityDistance;

		public NetworkThrottleCamera(Vector3 _position, float _visibilityDistance)
		{
			position = _position;
			visibilityDistance = _visibilityDistance;
		}
	}

	private struct PlayerCameraTransitionView
	{
		public PlayerAvatar player;

		public Vector3 position;

		public float expireTime;

		public byte cameraTeleportSequence;

		public byte fallbackCameraTeleportSequence;

		public Vector3 acknowledgedPosition;

		public float acknowledgedVisibilityDistance;

		public int transitionSource;

		public int transitionRevision;

		public int startFrame;

		public bool acknowledged;
	}

	private struct PlayerCameraTransitionReadyView
	{
		public PlayerAvatar player;

		public Vector3 position;

		public float visibilityDistance;

		public float expireTime;

		public int transitionSource;

		public int transitionRevision;
	}

	private static float playerCausingRuckusLastTime = -999f;

	private static readonly Vector3[] s_RectCorners = new Vector3[4];

	private static readonly Vector3[] s_ViewportCorners = new Vector3[4];

	private static readonly List<Vector3> networkThrottleViewpoints = new List<Vector3>();

	private static readonly List<NetworkThrottleCamera> networkThrottleCameras = new List<NetworkThrottleCamera>();

	private static readonly HashSet<int> networkThrottleOwners = new HashSet<int>();

	private static readonly Vector3[] networkThrottleFrustumCorners = new Vector3[4];

	private static readonly List<NetworkThrottleCamera> playerCameraRemoteViews = new List<NetworkThrottleCamera>();

	private static readonly HashSet<int> playerCameraRemoteOwners = new HashSet<int>();

	private static readonly Dictionary<int, PlayerCameraTransitionView> playerCameraTransitionViews = new Dictionary<int, PlayerCameraTransitionView>();

	private static readonly List<int> playerCameraTransitionRemove = new List<int>();

	private static readonly List<int> playerCameraTransitionReady = new List<int>();

	private static readonly List<PlayerCameraTransitionReadyView> playerCameraTransitionReadyViews = new List<PlayerCameraTransitionReadyView>();

	private static readonly List<NetworkThrottleCamera> playerCameraTransitionCameras = new List<NetworkThrottleCamera>();

	private static int playerCameraTransitionRefreshFrame = -1;

	private static int playerCameraTransitionStateFrame = -1;

	private static bool playerCameraTransitionPending;

	private const float playerCameraTransitionMatchDistance = 5f;

	private const float playerCameraTransitionReadyFreshTime = 3f;

	private const float playerCameraDeathPotentialVisibilityDistance = 200f;

	private static Camera playerCameraLocal;

	private static Matrix4x4 playerCameraLocalProjection;

	private static float playerCameraLocalVisibilityDistance;

	private static float playerCameraLocalVisibilityShrinkTime;

	private static float playerCameraLocalRefreshTime;

	private static int playerCameraLocalRefreshFrame;

	private static float playerCameraRemoteRefreshTime;

	private static int playerCameraRevision;

	private static bool playerCameraLocalStateValid;

	private static bool playerCameraRemoteStateValid;

	private static bool playerCameraLocalFog;

	private static FogMode playerCameraLocalFogMode;

	private static float playerCameraLocalFogEndDistance;

	private const float playerCameraVisibilityExpansionReserve = 5f;

	private const float playerCameraVisibilityShrinkDelay = 0.5f;

	private const float playerCameraRefreshTime = 0.1f;

	private const float playerCameraRemoteFreshTime = 1f;

	private const float playerNetworkMovementReserve = 40f;

	private const float networkThrottleNearDistance = 10f;

	private static int networkThrottleSendFrame = -1;

	private static bool networkThrottleCameraStateValid;

	private static bool networkThrottleEnabled = true;

	private static bool networkTrafficStatsEnabled;

	private static float networkTrafficStatsTimer;

	private static long networkTrafficPacketBytes;

	private static long networkTrafficPacketCount;

	private static long networkTrafficOperationBytes;

	private static string networkTrafficStatsText;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		playerCausingRuckusLastTime = -999f;
		networkThrottleEnabled = true;
		networkTrafficStatsEnabled = false;
		networkTrafficStatsTimer = 0f;
		networkTrafficPacketBytes = 0L;
		networkTrafficPacketCount = 0L;
		networkTrafficOperationBytes = 0L;
		networkTrafficStatsText = null;
		networkThrottleViewpoints.Clear();
		networkThrottleCameras.Clear();
		networkThrottleOwners.Clear();
		networkThrottleCameraStateValid = false;
		networkThrottleSendFrame = -1;
		playerCameraTransitionViews.Clear();
		playerCameraTransitionRemove.Clear();
		playerCameraTransitionReady.Clear();
		playerCameraTransitionReadyViews.Clear();
		playerCameraTransitionCameras.Clear();
		playerCameraTransitionRefreshFrame = -1;
		playerCameraTransitionStateFrame = -1;
		playerCameraTransitionPending = false;
		playerCameraLocal = null;
		playerCameraLocalProjection = Matrix4x4.zero;
		playerCameraLocalVisibilityDistance = 0f;
		playerCameraLocalVisibilityShrinkTime = 0f;
		playerCameraLocalRefreshTime = 0f;
		playerCameraLocalRefreshFrame = -1;
		playerCameraLocalStateValid = false;
		playerCameraLocalFog = false;
		playerCameraLocalFogMode = FogMode.Linear;
		playerCameraLocalFogEndDistance = 0f;
		playerCameraRemoteViews.Clear();
		playerCameraRemoteOwners.Clear();
		playerCameraRemoteRefreshTime = 0f;
		playerCameraRemoteStateValid = false;
		playerCameraRevision = 1;
		PhotonTransformView.networkHeartbeatTime = 2f;
		PhotonTransformView.networkThrottleSafe = false;
	}

	public static void EnemyCartJumpReset(Enemy enemy)
	{
		if (enemy.HasJump)
		{
			enemy.Jump.CartJump(0f);
		}
	}

	public static void EnemyCartJump(Enemy enemy)
	{
		if (enemy.HasJump)
		{
			enemy.Jump.CartJump(0.1f);
		}
	}

	public static Vector3 EnemyGetNearestPhysObject(Enemy enemy)
	{
		PhysGrabObject physGrabObject = null;
		float num = 9999f;
		Collider[] array = Physics.OverlapSphere(enemy.CenterTransform.position, 3f, LayerMask.GetMask("PhysGrabObject"));
		for (int i = 0; i < array.Length; i++)
		{
			PhysGrabObject componentInParent = array[i].GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent && !componentInParent.GetComponent<EnemyRigidbody>())
			{
				float num2 = Vector3.Distance(enemy.CenterTransform.position, componentInParent.centerPoint);
				if (num2 < num)
				{
					num = num2;
					physGrabObject = componentInParent;
				}
			}
		}
		if ((bool)physGrabObject)
		{
			return physGrabObject.centerPoint;
		}
		return Vector3.zero;
	}

	public static bool EnemySpawn(Enemy enemy)
	{
		float minDistance = 18f;
		float maxDistance = 35f;
		if (EnemyDirector.instance.debugSpawnClose)
		{
			minDistance = 0f;
			maxDistance = 999f;
		}
		LevelPoint levelPoint = enemy.TeleportToPoint(minDistance, maxDistance);
		if ((bool)levelPoint)
		{
			if ((!enemy.HasRigidbody) ? (!EnemyPhysObjectSphereCheck(levelPoint.transform.position, 1f)) : (!EnemyPhysObjectBoundingBoxCheck(enemy.transform.position, levelPoint.transform.position, enemy.Rigidbody.rb)))
			{
				enemy.EnemyParent.firstSpawnPointUsed = true;
				return true;
			}
			EnemyDirector.instance.FirstSpawnPointAdd(enemy.EnemyParent);
		}
		enemy.EnemyParent.Despawn();
		enemy.EnemyParent.DespawnedTimerSet(UnityEngine.Random.Range(2f, 3f), _min: true);
		return false;
	}

	public static bool EnemyLookUnderCondition(Enemy _enemy, float _stateTimer, float _stateTimerThreshold, PlayerAvatar _targetPlayer)
	{
		if (_stateTimer > _stateTimerThreshold && _targetPlayer.isCrawling && !_targetPlayer.isTumbling && Vector3.Distance(_enemy.NavMeshAgent.GetPoint(), _targetPlayer.transform.position) > 0.5f && Vector3.Distance(_targetPlayer.transform.position, _targetPlayer.LastNavmeshPosition) < 3f && Mathf.Abs(_targetPlayer.transform.position.y - _enemy.transform.position.y) <= 1f)
		{
			return true;
		}
		return false;
	}

	public static void EnemyLeaveStart(Enemy enemy)
	{
		if (enemy.HasVision)
		{
			enemy.Vision.DisableVision(5f);
		}
	}

	public static bool EnemyRoamPoint(Enemy enemy, out Vector3 _destination)
	{
		bool result = false;
		_destination = Vector3.zero;
		LevelPoint levelPoint = LevelPointGet(enemy.transform.position, 10f, 25f);
		if (!levelPoint)
		{
			levelPoint = LevelPointGet(enemy.transform.position, 0f, 999f);
		}
		if ((bool)levelPoint && NavMesh.SamplePosition(levelPoint.transform.position + UnityEngine.Random.insideUnitSphere * 3f, out var hit, 5f, -1) && Physics.Raycast(hit.position, Vector3.down, 5f, LayerMask.GetMask("Default")))
		{
			_destination = hit.position;
			result = true;
		}
		return result;
	}

	public static bool EnemyLeavePoint(Enemy enemy, out Vector3 _destination)
	{
		bool result = false;
		_destination = Vector3.zero;
		LevelPoint levelPoint = LevelPointGetPlayerDistance(enemy.transform.position, 30f, 50f);
		if (!levelPoint)
		{
			levelPoint = LevelPointGetFurthestFromPlayer(enemy.transform.position, 5f);
		}
		if ((bool)levelPoint && NavMesh.SamplePosition(levelPoint.transform.position + UnityEngine.Random.insideUnitSphere * 3f, out var hit, 5f, -1) && Physics.Raycast(hit.position, Vector3.down, 5f, LayerMask.GetMask("Default")))
		{
			_destination = hit.position;
			result = true;
		}
		return result;
	}

	public static Camera MainCamera()
	{
		return GameDirector.instance.MainCamera;
	}

	public static bool EnemySpawnIdlePause()
	{
		if (EnemyDirector.instance.spawnIdlePauseTimer > 0f)
		{
			return true;
		}
		return false;
	}

	public static bool EnemyForceLeave(Enemy enemy)
	{
		if (enemy.EnemyParent.forceLeave)
		{
			enemy.EnemyParent.forceLeave = false;
			return true;
		}
		return false;
	}

	public static bool EnemyDirectorEndingHeadToTruck()
	{
		if (RoundDirector.instance.allExtractionPointsCompleted && EnemyDirector.instance.extractionsDoneState == EnemyDirector.ExtractionsDoneState.StartRoom)
		{
			return true;
		}
		return false;
	}

	public static bool EnemyDirectorEndingHeadToPlayers()
	{
		if (RoundDirector.instance.allExtractionPointsCompleted && EnemyDirector.instance.extractionsDoneState == EnemyDirector.ExtractionsDoneState.PlayerRoom)
		{
			return true;
		}
		return false;
	}

	public static void EnemyOvercharge(PhysGrabObject _physGrabObject, EnemyParent.Difficulty _enemyDifficulty, float _multiplier)
	{
		float num = Mathf.Max(1f, _physGrabObject.playerGrabbing.Count);
		if (num > 1f)
		{
			num *= 2f;
		}
		int num2 = (int)(_enemyDifficulty + 1);
		float num3 = 0.08f * _multiplier;
		if (_physGrabObject.grabbedLocal)
		{
			float amount = num3 * (float)num2 / num;
			PhysGrabber.instance.PhysGrabOverCharge(amount, _multiplier);
		}
	}

	public static bool OnGroundCheck(Vector3 _position, float _distance, PhysGrabObject _notMe = null)
	{
		RaycastHit[] array = Physics.RaycastAll(_position, Vector3.down, _distance, LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "Enemy", "Player"), QueryTriggerInteraction.Ignore);
		foreach (RaycastHit raycastHit in array)
		{
			if (!_notMe)
			{
				return true;
			}
			PhysGrabObject componentInParent = raycastHit.collider.GetComponentInParent<PhysGrabObject>();
			if (!componentInParent || componentInParent != _notMe)
			{
				return true;
			}
		}
		return false;
	}

	public static PlayerAvatar PlayerGetFromSteamID(string _steamID)
	{
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (player.steamID == _steamID)
			{
				return player;
			}
		}
		return null;
	}

	public static Transform PlayerGetFaceEyeTransform(PlayerAvatar _player)
	{
		if (!_player.isLocal)
		{
			return _player.playerAvatarVisuals.headLookAtTransform;
		}
		return _player.localCamera.GetOverrideTransform();
	}

	public static Vector3 PlayerGetObservedPosition()
	{
		return AudioListenerFollow.instance.TargetPositionTransform.position;
	}

	public static PlayerAvatar PlayerGetFromName(string _name)
	{
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (player.playerName == _name)
			{
				return player;
			}
		}
		return null;
	}

	public static Color PlayerGetColorMain(PlayerAvatar _player)
	{
		if (!_player || !_player.playerCosmetics || _player.playerCosmetics.colorsEquipped == null)
		{
			return MetaManager.instance.colors[0].color;
		}
		int num = _player.playerCosmetics.colorsEquipped[5];
		if (num < 0 || num >= MetaManager.instance.colors.Count)
		{
			num = 0;
		}
		return MetaManager.instance.colors[num].color;
	}

	public static void ItemAffectEnemyBatteryDrain(EnemyParent _enemyParent, ItemBattery _itemBattery, float tumbleEnemyTimer, float _deltaTime, float _multiplier = 1f)
	{
		if (!_enemyParent || !_itemBattery)
		{
			return;
		}
		Rigidbody componentInChildren = _enemyParent.GetComponentInChildren<Rigidbody>();
		if (!componentInChildren)
		{
			return;
		}
		Enemy componentInChildren2 = _enemyParent.GetComponentInChildren<Enemy>();
		if (!componentInChildren2)
		{
			return;
		}
		switch ((int)_enemyParent.difficulty)
		{
		case 0:
		{
			float value3 = componentInChildren.mass * 0.5f;
			value3 = Mathf.Clamp(value3, 1f, 2f) * _multiplier;
			_itemBattery.DrainContinuous(value3, _deltaTime);
			if (tumbleEnemyTimer > 1.5f && componentInChildren2.HasStateStunned)
			{
				componentInChildren2.StateStunned.Set(1f);
			}
			break;
		}
		case 1:
		{
			float value2 = componentInChildren.mass * 0.85f;
			value2 = Mathf.Clamp(value2, 1f, 2f) * _multiplier;
			_itemBattery.DrainContinuous(value2, _deltaTime);
			if (tumbleEnemyTimer > 3f && componentInChildren2.HasStateStunned)
			{
				componentInChildren2.StateStunned.Set(1f);
			}
			break;
		}
		case 2:
		{
			float value = componentInChildren.mass * 1f;
			value = Mathf.Clamp(value, 1f, 2f) * _multiplier;
			_itemBattery.DrainContinuous(value, _deltaTime);
			if (tumbleEnemyTimer > 4f && componentInChildren2.HasStateStunned)
			{
				componentInChildren2.StateStunned.Set(1f);
			}
			break;
		}
		}
	}

	public static void PlayerDronesDeactivate(PlayerAvatar _player)
	{
		if (!_player || !IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (ItemDrone activeDrone in ItemDrone.activeDrones)
		{
			if ((bool)activeDrone && activeDrone.IsConnectedToPlayer(_player))
			{
				activeDrone.DeactivateDrone();
			}
		}
	}

	public static void EnemyInvestigate(Vector3 position, float range, bool pathfindOnly = false)
	{
		EnemyDirector.instance.SetInvestigate(position, range, pathfindOnly);
	}

	public static int EnemyGetIndex(Enemy _enemy)
	{
		int result = -1;
		if ((bool)_enemy)
		{
			foreach (EnemyParent item in EnemyDirector.instance.enemiesSpawned)
			{
				if ((bool)item && item.Enemy == _enemy)
				{
					result = EnemyDirector.instance.enemiesSpawned.IndexOf(item);
					break;
				}
			}
		}
		return result;
	}

	public static Enemy EnemyGetFromIndex(int _enemyIndex)
	{
		Enemy result = null;
		if (_enemyIndex == -1)
		{
			return result;
		}
		foreach (EnemyParent item in EnemyDirector.instance.enemiesSpawned)
		{
			if (EnemyDirector.instance.enemiesSpawned.IndexOf(item) == _enemyIndex)
			{
				result = item.Enemy;
				break;
			}
		}
		return result;
	}

	public static Enemy EnemyGetNearest(Vector3 _position, float _maxDistance, bool _raycast)
	{
		Enemy result = null;
		float num = _maxDistance;
		foreach (EnemyParent item in EnemyDirector.instance.enemiesSpawned)
		{
			if (!item || item.DespawnedTimer > 0f)
			{
				continue;
			}
			Vector3 direction = item.Enemy.CenterTransform.position - _position;
			if (!(direction.magnitude < num))
			{
				continue;
			}
			if (_raycast)
			{
				bool flag = false;
				RaycastHit[] array = Physics.RaycastAll(_position, direction, direction.magnitude, LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
				foreach (RaycastHit raycastHit in array)
				{
					if (raycastHit.collider.gameObject.CompareTag("Wall"))
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					continue;
				}
			}
			num = direction.magnitude;
			result = item.Enemy;
		}
		return result;
	}

	public static bool EnemyPhysObjectSphereCheck(Vector3 _position, float _radius)
	{
		if (Physics.OverlapSphere(_position, _radius, LayerMaskGetPhysGrabObject()).Length != 0)
		{
			return true;
		}
		return false;
	}

	public static bool EnemyPhysObjectBoundingBoxCheck(Vector3 _currentPosition, Vector3 _checkPosition, Rigidbody _rigidbody, bool _checkDefault = false, float _boundsScale = 1.2f)
	{
		Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
		Collider[] componentsInChildren = _rigidbody.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger)
			{
				if (bounds.size == Vector3.zero)
				{
					bounds = collider.bounds;
				}
				else
				{
					bounds.Encapsulate(collider.bounds);
				}
			}
		}
		Vector3 vector = _currentPosition - _rigidbody.transform.position;
		Vector3 vector2 = bounds.center - _rigidbody.transform.position;
		bounds.center = _checkPosition - vector + vector2;
		bounds.size *= _boundsScale;
		LayerMask layerMask = LayerMaskGetPhysGrabObject();
		if (_checkDefault)
		{
			layerMask = (int)layerMask + LayerMask.GetMask("Default");
		}
		componentsInChildren = Physics.OverlapBox(bounds.center, bounds.extents, Quaternion.identity, layerMask);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (componentsInChildren[i].GetComponentInParent<Rigidbody>() != _rigidbody)
			{
				return true;
			}
		}
		return false;
	}

	public static Bounds CalculateBounds(GameObject go, bool useColliders = false)
	{
		Bounds result = new Bounds(Vector3.zero, Vector3.zero);
		if (useColliders)
		{
			Collider[] componentsInChildren = go.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren)
			{
				if (!collider.isTrigger)
				{
					if (result.size == Vector3.zero)
					{
						result = collider.bounds;
					}
					else
					{
						result.Encapsulate(collider.bounds);
					}
				}
			}
			if (result.size != Vector3.zero)
			{
				return result;
			}
		}
		Renderer[] componentsInChildren2 = go.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren2)
		{
			if (result.size == Vector3.zero)
			{
				result = renderer.bounds;
			}
			else
			{
				result.Encapsulate(renderer.bounds);
			}
		}
		if (!(result.size != Vector3.zero))
		{
			return new Bounds(go.transform.position, Vector3.one);
		}
		return result;
	}

	public static void DebugDrawBounds(Bounds _bounds, Color _color, float _time)
	{
		Vector3 vector = new Vector3(_bounds.min.x, _bounds.min.y, _bounds.min.z);
		Vector3 vector2 = new Vector3(_bounds.max.x, _bounds.min.y, _bounds.min.z);
		Vector3 vector3 = new Vector3(_bounds.max.x, _bounds.min.y, _bounds.max.z);
		Vector3 vector4 = new Vector3(_bounds.min.x, _bounds.min.y, _bounds.max.z);
		UnityEngine.Debug.DrawLine(vector, vector2, _color, _time);
		UnityEngine.Debug.DrawLine(vector2, vector3, _color, _time);
		UnityEngine.Debug.DrawLine(vector3, vector4, _color, _time);
		UnityEngine.Debug.DrawLine(vector4, vector, _color, _time);
		Vector3 vector5 = new Vector3(_bounds.min.x, _bounds.max.y, _bounds.min.z);
		Vector3 vector6 = new Vector3(_bounds.max.x, _bounds.max.y, _bounds.min.z);
		Vector3 vector7 = new Vector3(_bounds.max.x, _bounds.max.y, _bounds.max.z);
		Vector3 vector8 = new Vector3(_bounds.min.x, _bounds.max.y, _bounds.max.z);
		UnityEngine.Debug.DrawLine(vector5, vector6, _color, _time);
		UnityEngine.Debug.DrawLine(vector6, vector7, _color, _time);
		UnityEngine.Debug.DrawLine(vector7, vector8, _color, _time);
		UnityEngine.Debug.DrawLine(vector8, vector5, _color, _time);
		UnityEngine.Debug.DrawLine(vector, vector5, _color, _time);
		UnityEngine.Debug.DrawLine(vector2, vector6, _color, _time);
		UnityEngine.Debug.DrawLine(vector3, vector7, _color, _time);
		UnityEngine.Debug.DrawLine(vector4, vector8, _color, _time);
	}

	[HideInCallstack]
	public static bool DebugUser(User _user, bool editorOnly = true, bool debugOnly = true)
	{
		if ((_user == User.None || ((bool)PlatformManager.instance && _user == PlatformManager.instance.developerUser)) && (!editorOnly || Application.isEditor))
		{
			if (debugOnly)
			{
				return UnityEngine.Debug.isDebugBuild;
			}
			return true;
		}
		return false;
	}

	public static bool Axel()
	{
		return DebugUser(User.Axel);
	}

	public static bool Jannek()
	{
		return DebugUser(User.Jannek);
	}

	public static bool Robin()
	{
		return DebugUser(User.Robin);
	}

	public static bool Ruben()
	{
		return DebugUser(User.Ruben);
	}

	public static bool Walter()
	{
		return DebugUser(User.Walter);
	}

	public static bool Monika()
	{
		return DebugUser(User.Monika);
	}

	public static bool Jenson()
	{
		return DebugUser(User.Jenson);
	}

	public static bool Danny()
	{
		return DebugUser(User.Danny);
	}

	public static bool SharedUser()
	{
		return DebugUser(User.SharedUser);
	}

	public static bool Sanna()
	{
		return DebugUser(User.Sanna);
	}

	public static bool Pontus()
	{
		return DebugUser(User.Pontus);
	}

	public static bool Sandra()
	{
		return DebugUser(User.Sandra);
	}

	public static bool Cat()
	{
		return DebugUser(User.Cat);
	}

	public static bool Savannah()
	{
		return DebugUser(User.Savannah);
	}

	public static bool John()
	{
		return DebugUser(User.John);
	}

	public static bool Zack()
	{
		return DebugUser(User.Zack);
	}

	public static bool DebugKeyDown(User _user, KeyCode _input)
	{
		if ((bool)PlatformManager.instance && PlatformManager.instance.developerFlags.debug_keybinds && DebugUser(_user, editorOnly: false, debugOnly: false))
		{
			return Input.GetKeyDown(_input);
		}
		return false;
	}

	public static bool KeyDownAxel(KeyCode _input)
	{
		return DebugKeyDown(User.Axel, _input);
	}

	public static bool KeyDownJannek(KeyCode _input)
	{
		return DebugKeyDown(User.Jannek, _input);
	}

	public static bool KeyDownRobin(KeyCode _input)
	{
		return DebugKeyDown(User.Robin, _input);
	}

	public static bool KeyDownRuben(KeyCode _input)
	{
		return DebugKeyDown(User.Ruben, _input);
	}

	public static bool KeyDownWalter(KeyCode _input)
	{
		return DebugKeyDown(User.Walter, _input);
	}

	public static bool KeyDownMonika(KeyCode _input)
	{
		return DebugKeyDown(User.Monika, _input);
	}

	public static bool KeyDownJenson(KeyCode _input)
	{
		return DebugKeyDown(User.Jenson, _input);
	}

	public static bool KeyDownDanny(KeyCode _input)
	{
		return DebugKeyDown(User.Danny, _input);
	}

	public static bool KeyDownSharedUser(KeyCode _input)
	{
		return DebugKeyDown(User.SharedUser, _input);
	}

	public static bool KeyDownSanna(KeyCode _input)
	{
		return DebugKeyDown(User.Sanna, _input);
	}

	public static bool KeyDownPontus(KeyCode _input)
	{
		return DebugKeyDown(User.Pontus, _input);
	}

	public static bool KeyDownSandra(KeyCode _input)
	{
		return DebugKeyDown(User.Sandra, _input);
	}

	public static bool KeyDownCat(KeyCode _input)
	{
		return DebugKeyDown(User.Cat, _input);
	}

	public static bool KeyDownSavannah(KeyCode _input)
	{
		return DebugKeyDown(User.Savannah, _input);
	}

	public static bool KeyDownJohn(KeyCode _input)
	{
		return DebugKeyDown(User.John, _input);
	}

	public static bool KeyDownZack(KeyCode _input)
	{
		return DebugKeyDown(User.Zack, _input);
	}

	public static bool DebugKey(User _user, KeyCode _input)
	{
		if ((bool)PlatformManager.instance && PlatformManager.instance.developerFlags.debug_keybinds && DebugUser(_user))
		{
			return Input.GetKey(_input);
		}
		return false;
	}

	public static bool KeyAxel(KeyCode _input)
	{
		return DebugKey(User.Axel, _input);
	}

	public static bool KeyJannek(KeyCode _input)
	{
		return DebugKey(User.Jannek, _input);
	}

	public static bool KeyRobin(KeyCode _input)
	{
		return DebugKey(User.Robin, _input);
	}

	public static bool KeyRuben(KeyCode _input)
	{
		return DebugKey(User.Ruben, _input);
	}

	public static bool KeyWalter(KeyCode _input)
	{
		return DebugKey(User.Walter, _input);
	}

	public static bool KeyMonika(KeyCode _input)
	{
		return DebugKey(User.Monika, _input);
	}

	public static bool KeyJenson(KeyCode _input)
	{
		return DebugKey(User.Jenson, _input);
	}

	public static bool KeyDanny(KeyCode _input)
	{
		return DebugKey(User.Danny, _input);
	}

	public static bool KeySharedUser(KeyCode _input)
	{
		return DebugKey(User.SharedUser, _input);
	}

	public static bool KeySanna(KeyCode _input)
	{
		return DebugKey(User.Sanna, _input);
	}

	public static bool KeyPontus(KeyCode _input)
	{
		return DebugKey(User.Pontus, _input);
	}

	public static bool KeySandra(KeyCode _input)
	{
		return DebugKey(User.Sandra, _input);
	}

	public static bool KeyCat(KeyCode _input)
	{
		return DebugKey(User.Cat, _input);
	}

	public static bool KeySavannah(KeyCode _input)
	{
		return DebugKey(User.Savannah, _input);
	}

	public static bool KeyJohn(KeyCode _input)
	{
		return DebugKey(User.John, _input);
	}

	public static bool KeyZack(KeyCode _input)
	{
		return DebugKey(User.Zack, _input);
	}

	public static bool DebugTester()
	{
		return UnityEngine.Debug.isDebugBuild;
	}

	public static void DebugCube(Vector3 _position, Vector3 _scale, Quaternion _rotation, Color _color, float _time, Vector3 _pivotOffset)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(AssetManager.instance.debugCube, _position, _rotation);
		gameObject.transform.localScale = _scale;
		DebugCube component = gameObject.GetComponent<DebugCube>();
		component.color = _color;
		component.gizmoTransform.localPosition = _pivotOffset;
		UnityEngine.Object.Destroy(gameObject, _time);
	}

	public static void DebugSphere(Vector3 _position, float _radius, Color _color, float _time)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(AssetManager.instance.debugSphere, _position, Quaternion.identity);
		gameObject.transform.localScale = new Vector3(_radius, _radius, _radius);
		gameObject.GetComponent<DebugSphere>().color = _color;
		UnityEngine.Object.Destroy(gameObject, _time);
	}

	public static void DebugSoundIndex(Sound _sound, int _index, Transform _transform)
	{
		AudioClip[] sounds = _sound.Sounds;
		_sound.Sounds = new AudioClip[1] { sounds[_index] };
		_sound.Play(_transform);
		_sound.Sounds = sounds;
	}

	public static float UIMulti()
	{
		return HUDCanvas.instance.rect.sizeDelta.y;
	}

	public static string MessageGeneratedGetLeftBehind()
	{
		List<string> list = new List<string> { "You", "They", "My team", "Everyone", "My friends", "The squad", "The group", "All of them", "Those I trusted", "My companions" };
		List<string> list2 = new List<string> { "left", "abandoned", "betrayed", "forgot", "doomed", "deserted", "ditched", "dissed", "discarded", "forgot" };
		List<string> list3 = new List<string>
		{
			"me", "lil old me", "this lil robot", "my life", "my only hope", "my chance", "this poor robot", "my feelings", "our friendship", "my heart",
			"my trust"
		};
		List<string> list4 = new List<string> { "behind", "alone", "in the dark", "without a word", "without warning", "in silence", "without looking back", "with no remorse" };
		List<string> list5 = new List<string> { "I feel lost.", "Why didn't they wait?", "What did I do wrong?", "I can't believe it.", "How could they?", "This can't be happening.", "I'm on my own now.", "They were my only hope.", "I should have known.", "It's so unfair." };
		List<string> list6 = new List<string> { "{subject} {verb} {object}.", "{additional_phrase} {subject} {verb} {object}...", "{subject} {verb} lil me {adverb}.", "{additional_phrase}", "They {verb} me {adverb}...", "Now, {subject} {verb} {object}.", "In the end, {subject} {verb} {object}.", "I can't believe {subject} {verb} {object}...", "{subject} {verb} {object}. {additional_phrase}", "{additional_phrase} {subject} {verb} {object}." };
		int index = UnityEngine.Random.Range(0, list6.Count);
		return list6[index].Replace("{subject}", list[UnityEngine.Random.Range(0, list.Count)]).Replace("{verb}", list2[UnityEngine.Random.Range(0, list2.Count)]).Replace("{object}", list3[UnityEngine.Random.Range(0, list3.Count)])
			.Replace("{adverb}", list4[UnityEngine.Random.Range(0, list4.Count)])
			.Replace("{additional_phrase}", list5[UnityEngine.Random.Range(0, list5.Count)]);
	}

	public static bool MainMenuIsSingleplayer()
	{
		if (!MainMenuOpen.instance)
		{
			return false;
		}
		if (MainMenuOpen.instance.MainMenuGetState() == MainMenuOpen.MainMenuGameModeState.SinglePlayer)
		{
			return true;
		}
		return false;
	}

	public static void MenuActionSingleplayerGame(string saveFileName = null, List<string> saveFileBackups = null)
	{
		RunManager.instance.ResetProgress();
		GameManager.instance.SetConnectRandom(_connectRandom: false);
		GameManager.instance.SetLobbyType(GameManager.LobbyTypes.Private);
		if (saveFileName != null)
		{
			UnityEngine.Debug.Log("Loading save");
			SaveFileLoad(saveFileName, saveFileBackups);
		}
		else
		{
			SaveFileCreate();
		}
		DataDirector.instance.RunsPlayedAdd();
		if (RunManager.instance.loadLevel == 1)
		{
			RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false, RunManager.ChangeLevelType.Shop);
		}
		else if (RunManager.instance.loadLevel == 2)
		{
			RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false);
		}
		else
		{
			RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false, RunManager.ChangeLevelType.RunLevel);
		}
	}

	public static void MenuActionHostGame(string saveFileName = null, List<string> saveFileBackups = null)
	{
		GameManager.instance.localTest = false;
		RunManager.instance.ResetProgress();
		GameManager.instance.SetConnectRandom(_connectRandom: false);
		GameManager.instance.SetLobbyType(GameManager.LobbyTypes.Private);
		if (saveFileName != null)
		{
			SaveFileLoad(saveFileName, saveFileBackups);
		}
		else
		{
			SaveFileCreate();
		}
		RunManager.instance.waitToChangeScene = true;
		RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false, RunManager.ChangeLevelType.LobbyMenu);
		if ((bool)MainMenuOpen.instance)
		{
			MainMenuOpen.instance.NetworkConnect();
		}
	}

	public static void MenuActionRandomMatchmaking(string saveFileName = null, List<string> saveFileBackups = null)
	{
		GameManager.instance.localTest = false;
		RunManager.instance.ResetProgress();
		GameManager.instance.SetConnectRandom(_connectRandom: true);
		GameManager.instance.SetLobbyType(GameManager.LobbyTypes.Matchmaking);
		if (saveFileName != null)
		{
			SaveFileLoad(saveFileName, saveFileBackups);
		}
		else
		{
			SaveFileCreate();
		}
		RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false, RunManager.ChangeLevelType.LobbyMenu);
		RunManager.instance.lobbyJoin = true;
	}

	public static void SaveFileLoad(string saveFileName, List<string> saveFileBackups)
	{
		StatsManager.instance.LoadGame(saveFileName, saveFileBackups);
	}

	public static void SaveFileDelete(string saveFileName)
	{
		if (!string.IsNullOrEmpty(saveFileName))
		{
			StatsManager.instance.SaveFileDelete(saveFileName);
		}
	}

	public static void SaveFileCreate()
	{
		StatsManager.instance.SaveFileCreate();
	}

	public static void SaveFileSave()
	{
		StatsManager.instance.SaveFileSave();
	}

	public static bool MainMenuIsMultiplayer()
	{
		if (!MainMenuOpen.instance)
		{
			return false;
		}
		if (MainMenuOpen.instance.MainMenuGetState() == MainMenuOpen.MainMenuGameModeState.MultiPlayer)
		{
			return true;
		}
		return false;
	}

	public static void MainMenuSetSingleplayer()
	{
		if ((bool)MainMenuOpen.instance)
		{
			MainMenuOpen.instance.MainMenuSetState(0);
		}
	}

	public static void MainMenuSetMultiplayer()
	{
		if ((bool)MainMenuOpen.instance)
		{
			MainMenuOpen.instance.MainMenuSetState(1);
		}
	}

	public static List<PhysGrabObject> PhysGrabObjectAllValuablesWithinRange(float range, Vector3 position, bool doRaycastCheck = false, LayerMask layerMask = default(LayerMask))
	{
		List<PhysGrabObject> list = new List<PhysGrabObject>();
		Collider[] array = Physics.OverlapSphere(position, range, LayerMask.GetMask("PhysGrabObject"));
		for (int i = 0; i < array.Length; i++)
		{
			PhysGrabObject componentInParent = array[i].GetComponentInParent<PhysGrabObject>();
			if (!componentInParent || !componentInParent.isValuable)
			{
				continue;
			}
			Vector3 centerPoint = componentInParent.centerPoint;
			float num = Vector3.Distance(position, centerPoint);
			if (num > range)
			{
				continue;
			}
			Vector3 direction = centerPoint - position;
			bool flag = false;
			if (doRaycastCheck)
			{
				RaycastHit[] array2 = Physics.RaycastAll(position, direction, num, layerMask, QueryTriggerInteraction.Ignore);
				foreach (RaycastHit raycastHit in array2)
				{
					if (raycastHit.collider.transform.CompareTag("Wall"))
					{
						flag = true;
					}
				}
			}
			if (!flag)
			{
				list.Add(componentInParent);
			}
		}
		return list;
	}

	public static float PhysGrabObjectValuableGrabbedLineDistanceToNearest(Vector3 lineStart, Vector3 lineEnd, float _maxDistance, PhysGrabObject _skipThisPhysGrabObject = null)
	{
		LayerMask layerMask = LayerMaskGetPhysGrabObject();
		RaycastHit[] array = Physics.SphereCastAll(lineStart, _maxDistance, (lineEnd - lineStart).normalized, Vector3.Distance(lineStart, lineEnd), layerMask);
		float num = _maxDistance;
		float num2 = 9f;
		RaycastHit[] array2 = array;
		foreach (RaycastHit raycastHit in array2)
		{
			PhysGrabObject componentInParent = raycastHit.transform.GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent && componentInParent.isValuable && componentInParent != _skipThisPhysGrabObject && componentInParent.playerGrabbing.Count > 0)
			{
				float num3 = DistanceToLine(lineStart, lineEnd, componentInParent.centerPoint);
				if (num3 < num)
				{
					num = num3;
					num2 = num;
				}
			}
		}
		if (num2 == 9f)
		{
			return _maxDistance;
		}
		return num2;
	}

	public static List<PlayerAvatar> PlayerGetAllPlayerAvatarWithinRange(float range, Vector3 position, bool doRaycastCheck = false, LayerMask layerMask = default(LayerMask))
	{
		List<PlayerAvatar> list = new List<PlayerAvatar>();
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (!player || player.isDisabled)
			{
				continue;
			}
			Vector3 position2 = player.PlayerVisionTarget.VisionTransform.position;
			float num = Vector3.Distance(position, position2);
			if (num > range)
			{
				continue;
			}
			Vector3 direction = position2 - position;
			bool flag = false;
			if (doRaycastCheck)
			{
				RaycastHit[] array = Physics.RaycastAll(position, direction, num, layerMask, QueryTriggerInteraction.Ignore);
				foreach (RaycastHit raycastHit in array)
				{
					if (raycastHit.collider.transform.CompareTag("Wall"))
					{
						flag = true;
					}
				}
			}
			if (!flag)
			{
				list.Add(player);
			}
		}
		return list;
	}

	public static List<PlayerAvatar> PlayerGetAllPlayerAvatarWithinRangeAndVision(float range, Vector3 position, PhysGrabObject _thisPhysGrabObject = null)
	{
		LayerMask layerMask = LayerMaskGetVisionObstruct();
		List<PlayerAvatar> list = new List<PlayerAvatar>();
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (player.isDisabled)
			{
				continue;
			}
			Vector3 position2 = player.PlayerVisionTarget.VisionTransform.position;
			float num = Vector3.Distance(position, position2);
			if (num > range)
			{
				continue;
			}
			Vector3 direction = position2 - position;
			bool flag = false;
			RaycastHit[] array = Physics.RaycastAll(position, direction, num, layerMask, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < array.Length; i++)
			{
				RaycastHit raycastHit = array[i];
				if (!(raycastHit.transform.GetComponentInParent<PhysGrabObject>() == _thisPhysGrabObject) && !raycastHit.transform.GetComponentInParent<PlayerController>())
				{
					flag = true;
				}
			}
			if (!flag)
			{
				list.Add(player);
			}
		}
		return list;
	}

	public static PlayerAvatar PlayerGetNearestPlayerAvatarWithinRange(float range, Vector3 position, bool doRaycastCheck = false, LayerMask layerMask = default(LayerMask))
	{
		float num = range;
		PlayerAvatar result = null;
		List<PlayerAvatar> list = PlayerGetAllPlayerAvatarWithinRange(range, position, doRaycastCheck, layerMask);
		if (list.Count > 0)
		{
			foreach (PlayerAvatar item in list)
			{
				Vector3 position2 = item.PlayerVisionTarget.VisionTransform.position;
				float num2 = Vector3.Distance(position, position2);
				if (num2 < num)
				{
					num = num2;
					result = item;
				}
			}
		}
		return result;
	}

	public static PlayerAvatar PlayerGetLocal()
	{
		return PlayerController.instance.playerAvatarScript;
	}

	public static float PlayerLocalDistance(Vector3 position)
	{
		Vector3 position2 = PlayerController.instance.transform.position;
		return Vector3.Distance(position, position2);
	}

	public static float PlayerNearestDistance(Vector3 position)
	{
		float num = 999f;
		float result = 9f;
		if (GameDirector.instance.PlayerList.Count > 0)
		{
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if ((bool)player && !player.isDisabled)
				{
					Vector3 position2 = player.PlayerVisionTarget.VisionTransform.position;
					float num2 = Vector3.Distance(position, position2);
					if (num2 < num)
					{
						num = num2;
						result = num;
					}
				}
			}
		}
		return result;
	}

	public static float PlayerNearestLineDistance(Vector3 lineStart, Vector3 lineEnd)
	{
		float num = 999f;
		float result = 9f;
		List<PlayerAvatar> playerList = GameDirector.instance.PlayerList;
		if (playerList.Count > 0)
		{
			foreach (PlayerAvatar item in playerList)
			{
				Vector3 position = item.PlayerVisionTarget.VisionTransform.position;
				float num2 = DistanceToLine(lineStart, lineEnd, position);
				if (num2 < num)
				{
					num = num2;
					result = num;
				}
			}
		}
		return result;
	}

	public static PlayerAvatar PlayerGetNearestLineDistance(Vector3 lineStart, Vector3 lineEnd)
	{
		float num = 999f;
		PlayerAvatar result = null;
		List<PlayerAvatar> playerList = GameDirector.instance.PlayerList;
		if (playerList.Count > 0)
		{
			foreach (PlayerAvatar item in playerList)
			{
				if (!item.isDisabled)
				{
					Vector3 position = item.PlayerVisionTarget.VisionTransform.position;
					float num2 = DistanceToLine(lineStart, lineEnd, position);
					if (num2 < num)
					{
						num = num2;
						result = item;
					}
				}
			}
		}
		return result;
	}

	internal static IEnumerable<CosmeticType> CosmeticGetTypes()
	{
		return from CosmeticType cosmeticType in Enum.GetValues(typeof(CosmeticType))
			orderby cosmeticType.ToString()
			select cosmeticType;
	}

	public static float DistanceToLine(Vector3 lineStart, Vector3 lineEnd, Vector3 point)
	{
		Vector3 normalized = (lineEnd - lineStart).normalized;
		Vector3 normalized2 = (point - lineStart).normalized;
		float num = Vector3.Angle(normalized, normalized2);
		return Vector3.Distance(lineStart, point) * Mathf.Sin(num * (MathF.PI / 180f));
	}

	public static bool PlayerVisionCheck(Vector3 _position, float _range, PlayerAvatar _player, bool _previouslySeen)
	{
		Vector3 endPosition = _player.PlayerVisionTarget.VisionTransform.position;
		if (_player.isTumbling)
		{
			endPosition = _player.tumble.physGrabObject.centerPoint;
		}
		return PlayerVisionCheckPosition(_position, endPosition, _range, _player, _previouslySeen);
	}

	public static bool PlayerVisionCheckPosition(Vector3 _startPosition, Vector3 _endPosition, float _range, PlayerAvatar _player, bool _previouslySeen)
	{
		if (_player.enemyVisionFreezeTimer > 0f)
		{
			return _previouslySeen;
		}
		LayerMask layerMask = LayerMaskGetVisionObstruct();
		Vector3 direction = _endPosition - _startPosition;
		if (direction.magnitude > _range)
		{
			return false;
		}
		if (direction.magnitude < _range)
		{
			_range = direction.magnitude;
		}
		RaycastHit[] array = Physics.RaycastAll(_startPosition, direction, _range, layerMask, QueryTriggerInteraction.Ignore);
		PlayerAvatar playerAvatar = null;
		Transform transform = null;
		Transform transform2 = null;
		float num = 1000f;
		RaycastHit[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			float num2 = Vector3.Distance(_startPosition, raycastHit.point);
			if (!(num2 < num))
			{
				continue;
			}
			num = num2;
			transform2 = raycastHit.transform;
			PlayerAvatar playerAvatar2 = null;
			if (raycastHit.transform.CompareTag("Player"))
			{
				playerAvatar2 = raycastHit.transform.GetComponentInParent<PlayerAvatar>();
				if (!playerAvatar2)
				{
					PlayerController componentInParent = raycastHit.transform.GetComponentInParent<PlayerController>();
					if ((bool)componentInParent)
					{
						playerAvatar2 = componentInParent.playerAvatarScript;
					}
				}
			}
			else
			{
				PlayerTumble componentInParent2 = raycastHit.transform.GetComponentInParent<PlayerTumble>();
				if ((bool)componentInParent2)
				{
					playerAvatar2 = componentInParent2.playerAvatar;
				}
			}
			if ((bool)playerAvatar2 && playerAvatar2 == _player)
			{
				playerAvatar = playerAvatar2;
				transform = raycastHit.transform;
			}
		}
		if ((bool)playerAvatar && transform == transform2)
		{
			return true;
		}
		return false;
	}

	public static void PlayerEyesOverride(PlayerAvatar _player, Vector3 _position, float _time, GameObject _obj)
	{
		if (_player.isDisabled && (bool)_player.playerDeathHead && _player.playerDeathHead.spectated)
		{
			_player.playerDeathHead.playerEyes.Override(_position, _time, _obj);
		}
		else
		{
			_player.playerAvatarVisuals.playerEyes.Override(_position, _time, _obj);
		}
	}

	public static void PlayerEyesOverrideSoft(Vector3 _position, float _time, GameObject _obj, float _radius)
	{
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			Vector3 vector = player.PlayerVisionTarget.VisionTransform.position;
			bool flag = false;
			if (player.isDisabled && (bool)player.playerDeathHead && player.playerDeathHead.spectated)
			{
				vector = player.playerDeathHead.physGrabObject.centerPoint;
				flag = true;
			}
			if (Vector3.Distance(_position, vector) < _radius && Vector3.Distance(_position, vector) > 0.5f)
			{
				if (flag)
				{
					player.playerDeathHead.playerEyes.OverrideSoft(_position, _time, _obj);
				}
				else
				{
					player.playerAvatarVisuals.playerEyes.OverrideSoft(_position, _time, _obj);
				}
			}
		}
	}

	public static Transform PlayerGetNearestTransformWithinRange(float range, Vector3 position, bool doRaycastCheck = false, LayerMask layerMask = default(LayerMask))
	{
		float num = range;
		Transform result = null;
		List<PlayerAvatar> list = PlayerGetAllPlayerAvatarWithinRange(range, position, doRaycastCheck, layerMask);
		if (list.Count > 0)
		{
			foreach (PlayerAvatar item in list)
			{
				Vector3 position2 = item.PlayerVisionTarget.VisionTransform.position;
				float num2 = Vector3.Distance(position, position2);
				if (num2 < num)
				{
					num = num2;
					result = item.PlayerVisionTarget.VisionTransform;
				}
			}
		}
		return result;
	}

	public static List<PlayerAvatar> PlayerGetAll()
	{
		return GameDirector.instance.PlayerList;
	}

	public static bool PlayersAllInTruck()
	{
		foreach (PlayerAvatar item in PlayerGetList())
		{
			if (!item.isDisabled && !item.RoomVolumeCheck.inTruck)
			{
				return false;
			}
		}
		return true;
	}

	public static void CursorUnlock(float _time)
	{
		CursorManager.instance.Unlock(_time);
	}

	public static bool OnValidateCheck()
	{
		return false;
	}

	public static void LightAdd(PropLight propLight)
	{
		if (!LightManager.instance.propLights.Contains(propLight))
		{
			LightManager.instance.propLights.Add(propLight);
		}
	}

	public static void LightRemove(PropLight propLight)
	{
		if (LightManager.instance.propLights.Contains(propLight))
		{
			LightManager.instance.propLights.Remove(propLight);
		}
	}

	public static Vector3 EnemyRoamFindPoint(Vector3 _position)
	{
		Vector3 result = Vector3.zero;
		LevelPoint levelPoint = LevelPointGet(_position, 10f, 25f);
		if (!levelPoint)
		{
			levelPoint = LevelPointGet(_position, 0f, 999f);
		}
		if ((bool)levelPoint && NavMesh.SamplePosition(levelPoint.transform.position + UnityEngine.Random.insideUnitSphere * 3f, out var hit, 5f, -1) && Physics.Raycast(hit.position, Vector3.down, 5f, LayerMask.GetMask("Default")))
		{
			result = hit.position;
		}
		return result;
	}

	public static List<LevelPoint> LevelPointGetWithinDistance(Vector3 pos, float minDist, float maxDist)
	{
		List<LevelPoint> list = new List<LevelPoint>();
		foreach (LevelPoint levelPathPoint in LevelGenerator.Instance.LevelPathPoints)
		{
			float num = Vector3.Distance(levelPathPoint.transform.position, pos);
			if (num >= minDist && num <= maxDist)
			{
				list.Add(levelPathPoint);
			}
		}
		return list;
	}

	public static List<LevelPoint> LevelPointsGetAll()
	{
		return LevelGenerator.Instance.LevelPathPoints;
	}

	public static void CapsuleColliderGetWorldPoints(CapsuleCollider _capsuleCollider, Vector3 _position, out Vector3 _point0, out Vector3 _point1, out float _radius)
	{
		Vector3 lossyScale = _capsuleCollider.transform.lossyScale;
		_radius = _capsuleCollider.radius * Mathf.Max(lossyScale.x, lossyScale.z);
		float num = Mathf.Max(_capsuleCollider.height * lossyScale.y * 0.5f - _capsuleCollider.radius, 0f);
		Vector3 vector = _position + _capsuleCollider.transform.TransformVector(_capsuleCollider.center);
		_point0 = vector + Vector3.up * num;
		_point1 = vector - Vector3.up * num;
	}

	public static List<LevelPoint> LevelPointListPurgeObstructed(List<LevelPoint> _levelPoints, CapsuleCollider _capsuleCollider)
	{
		List<LevelPoint> list = new List<LevelPoint>();
		foreach (LevelPoint _levelPoint in _levelPoints)
		{
			CapsuleColliderGetWorldPoints(_capsuleCollider, _levelPoint.transform.position, out var _point, out var _point2, out var _radius);
			if (!Physics.CheckCapsule(_point, _point2, _radius + 0.1f, LayerMaskGetPlayersAndPhysObjects(), QueryTriggerInteraction.Ignore))
			{
				list.Add(_levelPoint);
			}
		}
		return list;
	}

	public static LevelPoint LevelPointsGetClosestToPlayer()
	{
		List<PlayerAvatar> list = PlayerGetList();
		List<LevelPoint> list2 = LevelPointsGetAll();
		float num = 999f;
		LevelPoint result = null;
		foreach (PlayerAvatar item in list)
		{
			if (item.isDisabled)
			{
				continue;
			}
			Vector3 position = item.transform.position;
			foreach (LevelPoint item2 in list2)
			{
				float num2 = Vector3.Distance(position, item2.transform.position);
				if (num2 < num)
				{
					num = num2;
					result = item2;
				}
			}
		}
		return result;
	}

	public static LevelPoint LevelPointsGetClosestToLocalPlayer()
	{
		PlayerAvatar playerAvatar = ((!IsSpectating() || !SpectateCamera.instance.player) ? PlayerAvatar.instance : SpectateCamera.instance.player);
		if ((bool)playerAvatar)
		{
			List<LevelPoint> list = LevelPointsGetAll();
			float num = 999f;
			LevelPoint result = null;
			Vector3 position = playerAvatar.transform.position;
			{
				foreach (LevelPoint item in list)
				{
					float num2 = Vector3.Distance(position, item.transform.position);
					if (num2 < num)
					{
						num = num2;
						result = item;
					}
				}
				return result;
			}
		}
		return LevelPointsGetClosestToPlayer();
	}

	public static List<LevelPoint> LevelPointsGetVisiblePointsBehindPlayers(float _eyeHeight, float _maxDistance = 10f, float _behindDotThreshold = 0.5f, PlayerAvatar _specificPlayer = null)
	{
		List<LevelPoint> list = new List<LevelPoint>();
		float num = _maxDistance * _maxDistance;
		List<PlayerAvatar> list2 = PlayerGetList();
		List<LevelPoint> list3 = LevelPointsGetAll();
		foreach (PlayerAvatar item in list2)
		{
			if (item.isDisabled || ((bool)_specificPlayer && item != _specificPlayer))
			{
				continue;
			}
			Transform overrideTransform = item.localCamera.GetOverrideTransform();
			Vector3 vector = overrideTransform.position + Vector3.up * _eyeHeight;
			Vector3 forward = overrideTransform.forward;
			foreach (LevelPoint item2 in list3)
			{
				Vector3 vector2 = item2.transform.position - vector;
				float sqrMagnitude = vector2.sqrMagnitude;
				if (!(sqrMagnitude > num) && !(Vector3.Dot(forward, vector2.normalized) > _behindDotThreshold) && !Physics.Raycast(vector, vector2.normalized, Mathf.Sqrt(sqrMagnitude), LayerMaskGetVisionObstruct()))
				{
					list.Add(item2);
				}
			}
		}
		return list;
	}

	public static List<LevelPoint> LevelPointsGetAllCloseToPlayers()
	{
		List<PlayerAvatar> list = PlayerGetList();
		List<LevelPoint> list2 = LevelPointsGetAll();
		List<LevelPoint> list3 = new List<LevelPoint>();
		foreach (PlayerAvatar item2 in list)
		{
			float num = 999f;
			LevelPoint item = null;
			if (item2.isDisabled)
			{
				continue;
			}
			Vector3 position = item2.transform.position;
			foreach (LevelPoint item3 in list2)
			{
				float num2 = Vector3.Distance(position, item3.transform.position);
				if (num2 < num)
				{
					num = num2;
					item = item3;
				}
			}
			list3.Add(item);
		}
		return list3;
	}

	public static List<LevelPoint> LevelPointsGetInPlayerRooms()
	{
		List<PlayerAvatar> list = PlayerGetList();
		List<LevelPoint> list2 = LevelPointsGetAll();
		List<LevelPoint> list3 = new List<LevelPoint>();
		foreach (PlayerAvatar item in list)
		{
			if (item.isDisabled)
			{
				continue;
			}
			foreach (RoomVolume currentRoom in item.RoomVolumeCheck.CurrentRooms)
			{
				foreach (LevelPoint item2 in list2)
				{
					if (item2.Room == currentRoom)
					{
						list3.Add(item2);
					}
				}
			}
		}
		return list3;
	}

	public static List<LevelPoint> LevelPointsGetInStartRoom()
	{
		List<LevelPoint> list = LevelPointsGetAll();
		List<LevelPoint> list2 = new List<LevelPoint>();
		foreach (LevelPoint item in list)
		{
			if (item.inStartRoom)
			{
				list2.Add(item);
			}
		}
		return list2;
	}

	public static List<LevelPoint> LevelPointsGetPlayerDistance(Vector3 _position, float _minDistance, float _maxDistance, bool _startRoomOnly = false)
	{
		List<LevelPoint> list = new List<LevelPoint>();
		foreach (LevelPoint levelPathPoint in LevelGenerator.Instance.LevelPathPoints)
		{
			if ((_startRoomOnly && !levelPathPoint.inStartRoom) || ((bool)levelPathPoint.Room && levelPathPoint.Room.Truck))
			{
				continue;
			}
			float num = 999f;
			bool flag = false;
			Vector3 position = levelPathPoint.transform.position;
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if (!player.isDisabled)
				{
					float num2 = Vector3.Distance(position, player.transform.position);
					if (num2 < num)
					{
						num = num2;
					}
					if (num2 < _maxDistance)
					{
						flag = true;
					}
				}
			}
			if ((num > _minDistance) & flag)
			{
				list.Add(levelPathPoint);
			}
		}
		return list;
	}

	public static LevelPoint LevelPointGetPlayerDistance(Vector3 _position, float _minDistance, float _maxDistance, bool _startRoomOnly = false)
	{
		List<LevelPoint> list = LevelPointsGetPlayerDistance(_position, _minDistance, _maxDistance, _startRoomOnly);
		if (list.Count > 0)
		{
			return list[UnityEngine.Random.Range(0, list.Count)];
		}
		return null;
	}

	public static LevelPoint LevelPointGetFurthestFromPlayer(Vector3 _position, float _minDistance)
	{
		float num = 0f;
		LevelPoint result = null;
		foreach (LevelPoint levelPathPoint in LevelGenerator.Instance.LevelPathPoints)
		{
			if ((bool)levelPathPoint.Room && levelPathPoint.Room.Truck)
			{
				continue;
			}
			float num2 = 999f;
			float num3 = 0f;
			Vector3 position = levelPathPoint.transform.position;
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if (!player.isDisabled)
				{
					float num4 = Vector3.Distance(position, player.transform.position);
					if (num4 < num2)
					{
						num2 = num4;
					}
					if (num4 > num3)
					{
						num3 = num4;
					}
				}
			}
			if (num2 > _minDistance && num3 > num)
			{
				num = num3;
				result = levelPathPoint;
			}
		}
		return result;
	}

	public static void PhysLookAtPositionWithForce(Rigidbody rb, Transform transform, Vector3 position, float forceMultiplier)
	{
		Vector3 normalized = (position - transform.position).normalized;
		Vector3 vector = Vector3.Cross(transform.forward, normalized);
		float magnitude = vector.magnitude;
		vector.Normalize();
		rb.AddTorque(vector * magnitude * forceMultiplier);
	}

	public static bool IsNotMasterClient()
	{
		if (GameManager.Multiplayer())
		{
			return !PhotonNetwork.IsMasterClient;
		}
		return false;
	}

	public static bool IsMasterClientOrSingleplayer()
	{
		if (!GameManager.Multiplayer() || !PhotonNetwork.IsMasterClient)
		{
			return !GameManager.Multiplayer();
		}
		return true;
	}

	public static bool IsMasterClient()
	{
		if (GameManager.Multiplayer())
		{
			return PhotonNetwork.IsMasterClient;
		}
		return false;
	}

	public static bool IsMainMenu()
	{
		return IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelMainMenu);
	}

	public static bool IsMultiplayer()
	{
		return GameManager.instance.gameMode == 1;
	}

	public static bool GameEventIsHalloween()
	{
		return GameManager.instance.currentGameEvent == GameManager.GameEvents.Halloween;
	}

	public static bool MenuLevel()
	{
		if (!IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelMainMenu) && !IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelLobbyMenu))
		{
			return IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelSplashScreen);
		}
		return true;
	}

	public static bool IsSplashScreen()
	{
		return IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelSplashScreen);
	}

	public static bool RunIsArena()
	{
		return IsLevelArena(RunManager.instance.levelCurrent);
	}

	public static void CameraShake(float strength, float duration)
	{
		GameDirector.instance.CameraShake.Shake(strength, duration);
	}

	public static void CameraShakeDistance(Vector3 position, float strength, float duration, float distanceMin, float distanceMax)
	{
		GameDirector.instance.CameraShake.ShakeDistance(strength, distanceMin, distanceMax, position, duration);
	}

	public static void CameraShakeImpact(float strength, float duration)
	{
		GameDirector.instance.CameraImpact.Shake(strength, duration);
	}

	public static void CameraShakeImpactDistance(Vector3 position, float strength, float duration, float distanceMin, float distanceMax)
	{
		GameDirector.instance.CameraImpact.ShakeDistance(strength, distanceMin, distanceMax, position, duration);
	}

	public static Color ColorDifficultyGet(float minValue, float maxValue, float _currentValue)
	{
		Color[] array = new Color[4]
		{
			new Color(0f, 1f, 0f),
			new Color(1f, 1f, 0f),
			new Color(1f, 0.5f, 0f),
			new Color(1f, 0f, 0f)
		};
		int num = Mathf.FloorToInt(Mathf.Lerp(0f, array.Length - 1, Mathf.InverseLerp(minValue, maxValue, _currentValue)));
		float t = Mathf.InverseLerp(minValue, maxValue, _currentValue) * (float)(array.Length - 1) - (float)num;
		Color color = array[Mathf.Clamp(num, 0, array.Length - 1)];
		Color color2 = array[Mathf.Clamp(num + 1, 0, array.Length - 1)];
		return Color.Lerp(color, color2, t);
	}

	public static string TimeToString(float time, LocalizedAsset localizedFormat, bool fancy = false, Color numberColor = default(Color), Color unitColor = default(Color))
	{
		int num = (int)(time / 3600f);
		int num2 = (int)(time % 3600f / 60f);
		int num3 = (int)(time % 60f);
		string hours = null;
		string minutes = null;
		string seconds = null;
		if (num > 0)
		{
			hours = (fancy ? $"<color=#{ColorUtility.ToHtmlStringRGBA(numberColor)}><b>{num}</b></color>" : num.ToString());
		}
		if (num2 > 0 || num > 0)
		{
			minutes = (fancy ? $"<color=#{ColorUtility.ToHtmlStringRGBA(numberColor)}><b>{num2}</b></color>" : num2.ToString());
		}
		if ((num == 0 && num2 == 0) | fancy)
		{
			seconds = (fancy ? $"<color=#{ColorUtility.ToHtmlStringRGBA(numberColor)}><b>{num3}</b></color>" : num3.ToString());
		}
		string localizedString = localizedFormat.GetLocalizedString(new object[1]
		{
			new { hours, minutes, seconds }
		});
		if (!fancy)
		{
			return localizedString;
		}
		return "<color=#" + ColorUtility.ToHtmlStringRGBA(unitColor) + ">" + localizedString + "</color>";
	}

	public static List<PhysGrabObject> PhysGrabObjectGetAllWithinRange(float range, Vector3 position, bool doRaycastCheck = false, LayerMask layerMask = default(LayerMask), PhysGrabObject _thisPhysGrabObject = null)
	{
		List<PhysGrabObject> list = new List<PhysGrabObject>();
		Collider[] array = Physics.OverlapSphere(position, range, LayerMask.GetMask("PhysGrabObject"));
		for (int i = 0; i < array.Length; i++)
		{
			PhysGrabObject componentInParent = array[i].GetComponentInParent<PhysGrabObject>();
			if (!(componentInParent != null))
			{
				continue;
			}
			bool flag = false;
			if (doRaycastCheck)
			{
				Vector3 normalized = (componentInParent.midPoint - position).normalized;
				RaycastHit[] array2 = Physics.RaycastAll(position, normalized, range, layerMask);
				foreach (RaycastHit raycastHit in array2)
				{
					PhysGrabObject componentInParent2 = raycastHit.collider.GetComponentInParent<PhysGrabObject>();
					if (!(componentInParent2 == _thisPhysGrabObject) && !(componentInParent2 == componentInParent) && (componentInParent2 == null || (componentInParent2 != null && componentInParent2 != componentInParent)))
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				list.Add(componentInParent);
			}
		}
		return list;
	}

	public static bool LocalPlayerOverlapCheck(float range, Vector3 position, bool doRaycastCheck = false)
	{
		Collider[] array = Physics.OverlapSphere(position, range, LayerMaskGetVisionObstruct());
		foreach (Collider collider in array)
		{
			PlayerController playerController = null;
			if (collider.transform.CompareTag("Player"))
			{
				playerController = collider.GetComponentInParent<PlayerController>();
			}
			else
			{
				PlayerTumble componentInParent = collider.GetComponentInParent<PlayerTumble>();
				if ((bool)componentInParent && componentInParent.playerAvatar.isLocal)
				{
					playerController = PlayerController.instance;
				}
			}
			if (!playerController)
			{
				continue;
			}
			bool flag = false;
			if (doRaycastCheck)
			{
				Vector3 normalized = (collider.transform.position - position).normalized;
				RaycastHit[] array2 = Physics.RaycastAll(position, normalized, range, LayerMask.GetMask("Default"));
				foreach (RaycastHit raycastHit in array2)
				{
					if (raycastHit.transform.CompareTag("Wall"))
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				return true;
			}
		}
		return false;
	}

	public static Vector3 PhysFollowPosition(Vector3 _currentPosition, Vector3 _targetPosition, Vector3 _currentVelocity, float _maxSpeed)
	{
		return Vector3.ClampMagnitude((_targetPosition - _currentPosition) / Time.fixedDeltaTime, _maxSpeed) - _currentVelocity;
	}

	public static Vector3 PhysFollowYPosition(Vector3 _currentPosition, Vector3 _targetPosition, Vector3 _currentVelocity, float _maxSpeed)
	{
		float value = (_targetPosition.y - _currentPosition.y) / Time.fixedDeltaTime;
		value = Mathf.Clamp(value, 0f - _maxSpeed, _maxSpeed);
		return new Vector3(0f, value - _currentVelocity.y, 0f);
	}

	public static Vector3 PhysFollowPositionWithDamping(Vector3 _currentPosition, Vector3 _targetPosition, Vector3 _currentVelocity, float _maxSpeed, float _damping)
	{
		return Vector3.ClampMagnitude((_targetPosition - _currentPosition) / Time.fixedDeltaTime, _maxSpeed) - _currentVelocity * (1f + _damping);
	}

	public static Vector3 PhysFollowRotation(Transform _transform, Quaternion _targetRotation, Rigidbody _rigidbody, float _maxSpeed)
	{
		_transform.rotation = Quaternion.RotateTowards(_targetRotation, _transform.rotation, 360f);
		(_targetRotation * Quaternion.Inverse(_transform.rotation)).ToAngleAxis(out var angle, out var axis);
		axis.Normalize();
		Vector3 direction = axis * angle * (MathF.PI / 180f) / Time.fixedDeltaTime;
		direction -= _rigidbody.angularVelocity;
		Vector3 vector = _transform.InverseTransformDirection(direction);
		vector = _rigidbody.inertiaTensorRotation * vector;
		vector.Scale(_rigidbody.inertiaTensor);
		Vector3 direction2 = Quaternion.Inverse(_rigidbody.inertiaTensorRotation) * vector;
		return Vector3.ClampMagnitude(_transform.TransformDirection(direction2), _maxSpeed);
	}

	public static Vector3 PhysFollowDirection(Transform _transform, Vector3 _targetDirection, Rigidbody _rigidbody, float _maxSpeed)
	{
		Vector3 normalized = Vector3.Cross(Vector3.up, _targetDirection).normalized;
		Quaternion rotation = _transform.rotation;
		_transform.Rotate(normalized * 100f, Space.World);
		Quaternion rotation2 = _transform.rotation;
		_transform.rotation = rotation;
		return PhysFollowRotation(_transform.transform, rotation2, _rigidbody, _maxSpeed);
	}

	public static LevelPoint LevelPointGet(Vector3 _position, float _minDistance, float _maxDistance)
	{
		LevelPoint result = null;
		List<LevelPoint> list = new List<LevelPoint>();
		foreach (LevelPoint levelPathPoint in LevelGenerator.Instance.LevelPathPoints)
		{
			if (!levelPathPoint.Room || !levelPathPoint.Room.Truck)
			{
				float num = Vector3.Distance(levelPathPoint.transform.position, _position);
				if (num >= _minDistance && num <= _maxDistance)
				{
					list.Add(levelPathPoint);
				}
			}
		}
		if (list.Count > 0)
		{
			result = list[UnityEngine.Random.Range(0, list.Count)];
		}
		return result;
	}

	public static LevelPoint LevelPointInTargetRoomGet(RoomVolumeCheck _target, float _minDistance, float _maxDistance, LevelPoint ignorePoint = null)
	{
		LevelPoint result = null;
		List<LevelPoint> list = new List<LevelPoint>();
		foreach (LevelPoint levelPathPoint in LevelGenerator.Instance.LevelPathPoints)
		{
			foreach (RoomVolume currentRoom in _target.CurrentRooms)
			{
				if (!(levelPathPoint == ignorePoint) && levelPathPoint.Room == currentRoom)
				{
					float num = Vector3.Distance(levelPathPoint.transform.position, _target.CheckPosition);
					if (num >= _minDistance && num <= _maxDistance)
					{
						list.Add(levelPathPoint);
					}
				}
			}
		}
		if (list.Count > 0)
		{
			result = list[UnityEngine.Random.Range(0, list.Count)];
		}
		return result;
	}

	public static bool OnScreen(Vector3 position, float paddWidth, float paddHeight)
	{
		paddWidth = (float)Screen.width * paddWidth;
		paddHeight = (float)Screen.height * paddHeight;
		Vector3 vector = CameraUtils.Instance.MainCamera.WorldToScreenPoint(position);
		vector.x *= (float)Screen.width / RenderTextureMain.instance.textureWidth;
		vector.y *= (float)Screen.height / RenderTextureMain.instance.textureHeight;
		if (vector.z > 0f && vector.x > 0f - paddWidth && vector.x < (float)Screen.width + paddWidth && vector.y > 0f - paddHeight && vector.y < (float)Screen.height + paddHeight)
		{
			return true;
		}
		return false;
	}

	public static Quaternion ClampRotation(Quaternion _quaternion, Vector3 _bounds)
	{
		_quaternion.x /= _quaternion.w;
		_quaternion.y /= _quaternion.w;
		_quaternion.z /= _quaternion.w;
		_quaternion.w = 1f;
		float value = 114.59156f * Mathf.Atan(_quaternion.x);
		value = Mathf.Clamp(value, 0f - _bounds.x, _bounds.x);
		_quaternion.x = Mathf.Tan(MathF.PI / 360f * value);
		float value2 = 114.59156f * Mathf.Atan(_quaternion.y);
		value2 = Mathf.Clamp(value2, 0f - _bounds.y, _bounds.y);
		_quaternion.y = Mathf.Tan(MathF.PI / 360f * value2);
		float value3 = 114.59156f * Mathf.Atan(_quaternion.z);
		value3 = Mathf.Clamp(value3, 0f - _bounds.z, _bounds.z);
		_quaternion.z = Mathf.Tan(MathF.PI / 360f * value3);
		return _quaternion.normalized;
	}

	public static Vector3 ClampDirection(Vector3 _direction, Vector3 _forward, float _maxAngle)
	{
		Vector3 result = _direction;
		if (Vector3.Angle(_direction, _forward) > _maxAngle)
		{
			Vector3 axis = Vector3.Cross(_forward, _direction);
			result = Quaternion.AngleAxis(_maxAngle, axis) * _forward;
		}
		return result;
	}

	public static List<PlayerAvatar> PlayerGetList()
	{
		return GameDirector.instance.PlayerList;
	}

	public static int PhotonViewIDPlayerAvatarLocal()
	{
		return PlayerAvatar.instance.GetComponent<PhotonView>().ViewID;
	}

	public static string EmojiText(string inputText)
	{
		inputText = inputText.Replace("{", "<sprite name=");
		inputText = inputText.Replace("}", ">");
		return inputText;
	}

	public static string LocaleGetCode()
	{
		string result = "en-US";
		if ((bool)LocalizationSettings.SelectedLocale)
		{
			result = LocalizationSettings.SelectedLocale.Identifier.Code;
		}
		return result;
	}

	public static string DollarGetString(int value)
	{
		string name = "en-US";
		if ((bool)LocalizationSettings.SelectedLocale)
		{
			name = LocalizationSettings.SelectedLocale.Identifier.Code;
		}
		return value.ToString("#,0", new CultureInfo(name));
	}

	public static string WeightGetString(float _value, int _decimalPlaces)
	{
		string text = new string('#', _decimalPlaces);
		string name = "en-US";
		if ((bool)LocalizationSettings.SelectedLocale)
		{
			name = LocalizationSettings.SelectedLocale.Identifier.Code;
		}
		return _value.ToString("#,##0." + text, new CultureInfo(name));
	}

	public static PhysicsMaterial PhysicMaterialSticky()
	{
		return AssetManager.instance.physicMaterialStickyExtreme;
	}

	public static PhysicsMaterial PhysicMaterialSlippery()
	{
		return AssetManager.instance.physicMaterialSlipperyExtreme;
	}

	public static PhysicsMaterial PhysicMaterialSlipperyPlus()
	{
		return AssetManager.instance.physicMaterialSlipperyPlus;
	}

	public static PhysicsMaterial PhysicMaterialDefault()
	{
		return AssetManager.instance.physicMaterialDefault;
	}

	public static PhysicsMaterial PhysicMaterialPhysGrabObject()
	{
		return AssetManager.instance.physicMaterialPhysGrabObject;
	}

	public static int RunGetLevelsCompleted()
	{
		return RunManager.instance.levelsCompleted;
	}

	public static int MoonLevel()
	{
		return RunManager.instance.moonLevel;
	}

	public static float RunGetDifficultyMultiplier1()
	{
		return Mathf.Clamp01((float)RunManager.instance.levelsCompleted / 9f);
	}

	public static float RunGetDifficultyMultiplier2()
	{
		return Mathf.Clamp01((float)(RunManager.instance.levelsCompleted - 9) / 10f);
	}

	public static float RunGetDifficultyMultiplier3()
	{
		return Mathf.Clamp01((float)(RunManager.instance.levelsCompleted - 19) / 10f);
	}

	public static bool PhysGrabObjectIsGrabbed(PhysGrabObject physGrabObject)
	{
		return physGrabObject.grabbed;
	}

	public static List<PhysGrabber> PhysGrabObjectGetPhysGrabbersGrabbing(PhysGrabObject physGrabObject)
	{
		return physGrabObject.playerGrabbing;
	}

	public static List<PlayerAvatar> PhysGrabObjectGetPlayerAvatarsGrabbing(PhysGrabObject physGrabObject)
	{
		List<PlayerAvatar> list = new List<PlayerAvatar>();
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			list.Add(item.playerAvatar);
		}
		return list;
	}

	public static bool PhysGrabberLocalIsGrabbing()
	{
		return PhysGrabber.instance.grabbed;
	}

	public static void PhysGrabberLocalForceGrab(PhysGrabObject physGrabObject)
	{
		PhysGrabber.instance.OverrideGrab(physGrabObject);
	}

	public static PhysGrabObject PhysGrabberLocalGetGrabbedPhysGrabObject()
	{
		if (!PhysGrabber.instance.grabbed)
		{
			return null;
		}
		return PhysGrabber.instance.grabbedObject.GetComponent<PhysGrabObject>();
	}

	public static bool PhysGrabberIsGrabbing(PhysGrabber physGrabber)
	{
		return physGrabber.grabbed;
	}

	public static PhysGrabObject PhysGrabberGetGrabbedPhysGrabObject(PhysGrabber physGrabber)
	{
		if (!physGrabber.grabbed)
		{
			return null;
		}
		return physGrabber.grabbedObject.GetComponent<PhysGrabObject>();
	}

	public static void PhysGrabberForceGrab(PhysGrabber physGrabber, PhysGrabObject physGrabObject)
	{
		physGrabber.OverrideGrab(physGrabObject);
	}

	public static void PhysGrabberLocalChangeAlpha(float alpha)
	{
		PhysGrabber.instance.ChangeBeamAlpha(alpha);
	}

	public static void AwakeRigidbodySphere(Vector3 _position, float _radius)
	{
		Collider[] array = Physics.OverlapSphere(_position, _radius, LayerMaskGetPhysGrabObject());
		for (int i = 0; i < array.Length; i++)
		{
			PhysGrabObject componentInParent = array[i].GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent)
			{
				componentInParent.rb.WakeUp();
			}
		}
	}

	public static void AwakeRigidbodyBox(Vector3 _position, Quaternion _rotation, Vector3 _size)
	{
		Collider[] array = Physics.OverlapBox(_position, _size * 0.5f, _rotation, LayerMaskGetPhysGrabObject());
		for (int i = 0; i < array.Length; i++)
		{
			PhysGrabObject componentInParent = array[i].GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent)
			{
				componentInParent.rb.WakeUp();
			}
		}
	}

	public static void LightManagerSetCullTargetTransform(Transform target)
	{
		LightManager.instance.lightCullTarget = target;
		LightManager.instance.UpdateInstant();
	}

	public static string MenuGetSelectableID(GameObject gameObject)
	{
		return "" + gameObject.GetInstanceID();
	}

	public static void MenuNavigationBlock(MenuButton _button, Vector2 _direction)
	{
		if ((bool)_button && (bool)_button.menuSelectableElement)
		{
			MenuSelectableElement menuSelectableElement = _button.menuSelectableElement;
			Navigation navigation = menuSelectableElement.navigation;
			if (_direction.x < 0f)
			{
				navigation.selectOnLeft = menuSelectableElement;
			}
			else if (_direction.x > 0f)
			{
				navigation.selectOnRight = menuSelectableElement;
			}
			else if (_direction.y > 0f)
			{
				navigation.selectOnUp = menuSelectableElement;
			}
			else if (_direction.y < 0f)
			{
				navigation.selectOnDown = menuSelectableElement;
			}
			menuSelectableElement.navigation = navigation;
		}
	}

	public static void MenuSelectionBoxTargetSet(MenuPage parentPage, RectTransform rectTransform, Vector2 customOffset = default(Vector2), Vector2 customScale = default(Vector2))
	{
		MenuSelectableElement component = rectTransform.GetComponent<MenuSelectableElement>();
		MenuSelectionBox menuSelectionBox = parentPage.selectionBox;
		bool isInScrollBox = false;
		if ((bool)component && component.isInScrollBox)
		{
			isInScrollBox = true;
			menuSelectionBox = (component.menuScrollBox ? component.menuScrollBox.menuSelectionBox : component.categoryScroll.menuSelectionBox);
		}
		RectTransform rectTransform2 = menuSelectionBox.rectTransform.parent as RectTransform;
		if (!rectTransform2)
		{
			rectTransform2 = parentPage.GetComponent<RectTransform>();
		}
		Vector3[] array = new Vector3[4];
		rectTransform.GetWorldCorners(array);
		for (int i = 0; i < 4; i++)
		{
			array[i] = rectTransform2.InverseTransformPoint(array[i]);
		}
		float x = array[0].x;
		float x2 = array[2].x;
		float y = array[0].y;
		float y2 = array[2].y;
		Vector3 pos = new Vector3((x + x2) * 0.5f, (y + y2) * 0.5f, 0f);
		Vector3 scale = new Vector3(x2 - x, y2 - y, 0f);
		pos += (Vector3)customOffset;
		menuSelectionBox.MenuSelectionBoxSetTarget(pos, scale, component.parentPage, isInScrollBox, component.menuScrollBox, component.categoryScroll, customScale, rectTransform.GetComponentInParent<MenuSelectionBoxColor>());
	}

	public static float MenuGetPitchFromYPos(RectTransform rectTransform)
	{
		return Mathf.Lerp(0.5f, 2f, rectTransform.localPosition.y / (float)Screen.height);
	}

	public static Vector2 UIPositionToUIPosition(Vector3 position)
	{
		Vector3 vector = CameraOverlay.instance.overlayCamera.ScreenToViewportPoint(position) * UIMulti();
		vector.x *= 1.015f;
		vector.y *= 1.015f;
		vector.x /= Screen.width;
		vector.y /= Screen.height;
		float num = HUDCanvas.instance.rect.sizeDelta.x / HUDCanvas.instance.rect.sizeDelta.y;
		float num2 = HUDCanvas.instance.rect.sizeDelta.x * num / HUDCanvas.instance.rect.sizeDelta.y;
		vector.x *= HUDCanvas.instance.rect.sizeDelta.x * num2;
		vector.y *= HUDCanvas.instance.rect.sizeDelta.y * num;
		vector.x -= 18f;
		vector.y -= 15f;
		return new Vector2(vector.x, vector.y);
	}

	public static Vector2 UIMousePosToUIPos()
	{
		return UIMousePosToUIPos(Input.mousePosition);
	}

	public static Vector2 UIMousePosToUIPos(Vector2 position)
	{
		Vector3[] array = new Vector3[4];
		RenderTextureMain.instance.overlayRawImage.rectTransform.GetWorldCorners(array);
		Vector3 position2 = new Vector3((position.x - array[0].x) / (array[2].x - array[0].x), (position.y - array[0].y) / (array[2].y - array[0].y), 0f);
		Vector3 position3 = CameraOverlay.instance.overlayCamera.ViewportToWorldPoint(position2);
		RectTransform rect = HUDCanvas.instance.rect;
		return (Vector2)rect.InverseTransformPoint(position3) - rect.rect.min;
	}

	public static Vector2 UIPositionToMousePosition(Vector2 position)
	{
		Vector2 position2 = new Vector2(Screen.width, Screen.height);
		Vector2 vector = UIMousePosToUIPos(Vector2.zero);
		Vector2 vector2 = UIMousePosToUIPos(position2) - vector;
		Vector2 vector3 = position - vector;
		return new Vector2(vector3.x / vector2.x * position2.x, vector3.y / vector2.y * position2.y);
	}

	public static Vector2 UIGetRectTransformPositionOnScreen(RectTransform rectTransform, bool withScreenMultiplier = true)
	{
		int num = 1;
		int num2 = 1;
		Vector3 position = rectTransform.position;
		MenuPage componentInParent = rectTransform.GetComponentInParent<MenuPage>();
		if (componentInParent == null || componentInParent.rectTransform == null)
		{
			return Vector2.zero;
		}
		Vector3 position2 = componentInParent.rectTransform.position;
		Vector3 vector = position - position2;
		vector -= new Vector3(rectTransform.rect.width * rectTransform.pivot.x, rectTransform.rect.height * rectTransform.pivot.y, 0f);
		if (withScreenMultiplier)
		{
			vector = new Vector2(vector.x * (float)num, vector.y * (float)num2);
		}
		return vector;
	}

	public static Vector2 UIMouseGetLocalPositionWithinRectTransform(RectTransform rectTransform)
	{
		return UIMouseGetLocalPositionWithinRectTransform(rectTransform, UIMousePosToUIPos());
	}

	public static Vector2 UIMouseGetLocalPositionWithinRectTransform(RectTransform rectTransform, Vector2 mousePos)
	{
		Vector2 vector = UIGetRectTransformPositionOnScreen(rectTransform, withScreenMultiplier: false);
		Vector2 vector2 = new Vector2(mousePos.x - vector.x, mousePos.y - vector.y);
		float num = rectTransform.rect.width * rectTransform.pivot.x;
		float num2 = rectTransform.rect.height * rectTransform.pivot.y;
		Vector3 lossyScale = rectTransform.lossyScale;
		float num3 = 1f;
		if (lossyScale.y < 1f)
		{
			num3 = 1f + (1f - lossyScale.y);
		}
		if (lossyScale.y > 1f)
		{
			num3 = 1f + (lossyScale.y - 1f);
		}
		return new Vector2((vector2.x + num) * num3, (vector2.y + num2) * num3);
	}

	public static bool UIMouseHover(MenuPage parentPage, RectTransform rectTransform, string menuID, float xPadding = 0f, float yPadding = 0f, MenuScrollBox scrollBox = null, ScrollRect scrollRect = null)
	{
		if (!Application.isFocused)
		{
			return false;
		}
		if (!parentPage)
		{
			return false;
		}
		if (!parentPage.isInteractable)
		{
			return false;
		}
		if ((bool)parentPage.parentPage && !parentPage.parentPage.pageActive)
		{
			return false;
		}
		Vector2 screenPoint = UIMousePosToUIPos();
		if (MenuManager.instance.mouseHoldPosition != Vector2.zero)
		{
			screenPoint = MenuManager.instance.mouseHoldPosition;
		}
		int num = 1;
		int num2 = 1;
		if ((bool)scrollBox)
		{
			float num3 = (scrollBox.transform.position.y - 10f) * (float)num2;
			float num4 = (scrollBox.scrollerEndPosition + 32f) * (float)num2;
			if (screenPoint.y > num4 || screenPoint.y < num3)
			{
				return false;
			}
		}
		if ((bool)scrollRect)
		{
			RectTransform rectTransform2 = scrollRect.viewport ?? scrollRect.GetComponent<RectTransform>();
			if ((bool)rectTransform2)
			{
				rectTransform.GetWorldCorners(s_RectCorners);
				rectTransform2.GetWorldCorners(s_ViewportCorners);
				Vector3 vector = s_RectCorners[0];
				Vector3 vector2 = s_RectCorners[2];
				Vector3 vector3 = s_ViewportCorners[0];
				Vector3 vector4 = s_ViewportCorners[2];
				if (vector2.y < vector3.y || vector.y > vector4.y || vector2.x < vector3.x || vector.x > vector4.x)
				{
					return false;
				}
				if (!RectTransformUtility.RectangleContainsScreenPoint(rectTransform2, screenPoint, null))
				{
					return false;
				}
			}
		}
		Vector2 vector5 = UIGetRectTransformPositionOnScreen(rectTransform, withScreenMultiplier: false);
		float num5 = (vector5.x - xPadding) * (float)num;
		float num6 = (vector5.x + rectTransform.rect.width * rectTransform.lossyScale.x + xPadding) * (float)num;
		float num7 = (vector5.y - yPadding) * (float)num2;
		float num8 = (vector5.y + rectTransform.rect.height * rectTransform.lossyScale.y + yPadding) * (float)num2;
		bool result;
		if (screenPoint.x >= num5 && screenPoint.x <= num6 && screenPoint.y >= num7 && screenPoint.y <= num8)
		{
			result = true;
			if (!string.IsNullOrEmpty(menuID) && menuID != "-1")
			{
				if (MenuManager.instance.currentMenuID == "")
				{
					MenuManager.instance.currentMenuID = menuID;
					MenuManager.instance.currentMenuIDTransform = rectTransform;
				}
				else if (MenuManager.instance.currentMenuID != menuID && UIIsRenderedOnTop(rectTransform, MenuManager.instance.currentMenuIDTransform))
				{
					MenuManager.instance.currentMenuID = menuID;
					MenuManager.instance.currentMenuIDTransform = rectTransform;
				}
			}
		}
		else
		{
			result = false;
		}
		if (!string.IsNullOrEmpty(menuID) && menuID != "-1")
		{
			if (menuID == MenuManager.instance.currentMenuID)
			{
				return true;
			}
			return false;
		}
		return result;
	}

	private static bool UIIsRenderedOnTop(Transform a, Transform b)
	{
		if (!b)
		{
			return true;
		}
		int num = 0;
		Transform transform = a;
		while ((bool)transform.parent)
		{
			num++;
			transform = transform.parent;
		}
		int num2 = 0;
		Transform transform2 = b;
		while ((bool)transform2.parent)
		{
			num2++;
			transform2 = transform2.parent;
		}
		Transform transform3 = a;
		for (int num3 = num; num3 > num2; num3--)
		{
			transform3 = transform3.parent;
		}
		Transform transform4 = b;
		for (int num4 = num2; num4 > num; num4--)
		{
			transform4 = transform4.parent;
		}
		if (transform3 == transform4)
		{
			return num > num2;
		}
		while (transform3.parent != null && transform3.parent != transform4.parent)
		{
			transform3 = transform3.parent;
			transform4 = transform4.parent;
		}
		return transform3.GetSiblingIndex() > transform4.GetSiblingIndex();
	}

	public static void UIHideAim()
	{
		Aim.instance.SetState(Aim.State.Hidden);
	}

	public static void UIHideTumble()
	{
		TumbleUI.instance.Hide();
	}

	public static void UIHideWorldSpace()
	{
		WorldSpaceUIParent.instance.Hide();
	}

	public static void UIHideValuableDiscover()
	{
		ValuableDiscover.instance.Hide();
	}

	public static void UIShowArrow(Vector3 startPosition, Vector3 endPosition, float rotation)
	{
		ArrowUI.instance.ArrowShow(startPosition, endPosition, rotation);
	}

	public static void UIShowArrowWorldPosition(Vector3 startPosition, Vector3 endPosition, float rotation)
	{
		ArrowUI.instance.ArrowShowWorldPos(startPosition, endPosition, rotation);
	}

	public static void UIBigMessage(string message, string emoji, float size, Color colorMain, Color colorFlash)
	{
		BigMessageUI.instance.BigMessage(message, emoji, size, colorMain, colorFlash);
	}

	public static void UIFocusText(string message, Color colorMain, Color colorFlash, float time = 3f)
	{
		MissionUI.instance.MissionText(message, colorMain, colorFlash, time);
	}

	public static string InputDisplayReplaceTags(string _text, string _prefix = "<u><b>", string _suffix = "</b></u>")
	{
		return InputGlyphs.ReplaceTags(_text, _prefix, _suffix);
	}

	public static void UIItemInfoText(ItemAttributes itemAttributes, string message)
	{
		ItemInfoUI.instance.ItemInfoText(itemAttributes, message);
	}

	public static void UIHideHealth()
	{
		HealthUI.instance.Hide();
	}

	public static void UIHideOvercharge()
	{
	}

	public static void UIHideEnergy()
	{
		EnergyUI.instance.Hide();
	}

	public static void UIHideInventory()
	{
		InventoryUI.instance.Hide();
	}

	public static void UIHideHaul()
	{
		HaulUI.instance.Hide();
	}

	public static void UIHideGoal()
	{
		GoalUI.instance.Hide();
	}

	public static void UIHideCurrency()
	{
		CurrencyUI.instance.Hide();
	}

	public static void UIHideShopCost()
	{
		ShopCostUI.instance.Hide();
	}

	public static void UIShowSpectate()
	{
		if (IsMultiplayer() && (bool)SpectateCamera.instance && SpectateCamera.instance.CheckState(SpectateCamera.State.Normal) && SpectateNameUI.instance.Text.text != "" && (!Arena.instance || Arena.instance.currentState != Arena.States.GameOver))
		{
			SpectateNameUI.instance.Show();
		}
	}

	public static Vector3 UIWorldToCanvasPosition(Vector3 _worldPosition)
	{
		RectTransform rect = HUDCanvas.instance.rect;
		if (OnScreen(_worldPosition, 0.5f, 0.5f))
		{
			Vector3 vector = CameraUtils.Instance.MainCamera.WorldToViewportPoint(_worldPosition);
			return new Vector3(vector.x * rect.sizeDelta.x - rect.sizeDelta.x * 0.5f, vector.y * rect.sizeDelta.y - rect.sizeDelta.y * 0.5f, vector.z);
		}
		return new Vector3((0f - rect.sizeDelta.x) * 2f, (0f - rect.sizeDelta.y) * 2f, 0f);
	}

	public static Vector2 PreferredAutoscaledTextSize(TextMeshProUGUI _text, float _maxWidth, float _maxHeight, int _iterations = 5)
	{
		if (!_text.enableAutoSizing)
		{
			return _text.GetPreferredValues(_maxWidth, _maxHeight);
		}
		_text.enableAutoSizing = false;
		_text.fontSize = _text.fontSizeMax;
		Vector2 preferredValues = _text.GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity);
		if (preferredValues.x <= _maxWidth)
		{
			_text.enableAutoSizing = true;
			return preferredValues;
		}
		_text.fontSize = _text.fontSizeMin;
		preferredValues = _text.GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity);
		if (preferredValues.x >= _maxWidth)
		{
			_text.enableAutoSizing = true;
			return _text.GetPreferredValues(_maxWidth, _maxHeight);
		}
		float num = _text.fontSizeMin;
		float num2 = _text.fontSizeMax;
		for (int i = 0; i < _iterations; i++)
		{
			_text.fontSize = (num + num2) * 0.5f;
			Vector2 preferredValues2 = _text.GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity);
			if (preferredValues2.x < _maxWidth)
			{
				num = _text.fontSize;
				preferredValues = preferredValues2;
			}
			else
			{
				num2 = _text.fontSize;
			}
		}
		_text.fontSize = num;
		_text.enableAutoSizing = true;
		return preferredValues;
	}

	private static void PlayerCameraRevisionAdvance()
	{
		playerCameraRevision++;
		if (playerCameraRevision == 0)
		{
			playerCameraRevision = 1;
		}
		playerCameraRemoteRefreshTime = 0f;
		playerCameraTransitionStateFrame = -1;
		networkThrottleCameraStateValid = false;
		PhotonTransformView.networkThrottleSafe = false;
	}

	public static void PlayerCameraRevisionImpulse()
	{
		PlayerCameraRevisionAdvance();
		playerCameraLocalRefreshTime = 0f;
		playerCameraLocalRefreshFrame = -1;
	}

	public static void PlayerCameraStateReceive(PlayerAvatar _player, PhotonMessageInfo _info, Vector3 _position)
	{
		int num = PhotonNetwork.ServerTimestamp - _info.SentServerTimestamp;
		float num2 = ((num >= 0) ? ((float)num * 0.001f) : float.PositiveInfinity);
		float num3 = Time.unscaledTime - _player.clientCameraStateReceiveTime + _player.clientCameraStatePacketAge - num2;
		float num4 = ((_player.clientCameraStateValid && float.IsFinite(_player.clientCameraStateSpeed)) ? Mathf.Max(40f, _player.clientCameraStateSpeed) : 40f);
		if (_player.clientCameraStateValid && float.IsFinite(num3) && num3 > 0f && num3 <= 1f)
		{
			num4 = Mathf.Max(40f, Vector3.Distance(_position, _player.clientCameraViewPosition) / num3);
		}
		_player.clientCameraStateReceiveTime = Time.unscaledTime;
		_player.clientCameraStatePacketAge = num2;
		_player.clientCameraStateSpeed = num4;
		if (!float.IsFinite(num2) || num2 > 1f || !float.IsFinite(num4))
		{
			PlayerCameraRemoteRevisionImpulse();
		}
	}

	public static bool PlayerCameraStateAgeGet(PlayerAvatar _player, out float _age)
	{
		_age = float.PositiveInfinity;
		if (!_player || !_player.clientCameraStateValid)
		{
			return false;
		}
		float num = Time.unscaledTime - _player.clientCameraStateReceiveTime;
		float clientCameraStatePacketAge = _player.clientCameraStatePacketAge;
		if (!float.IsFinite(num) || num < 0f || !float.IsFinite(clientCameraStatePacketAge) || clientCameraStatePacketAge < 0f)
		{
			return false;
		}
		_age = num + clientCameraStatePacketAge;
		if (float.IsFinite(_age))
		{
			return _age <= 1f;
		}
		return false;
	}

	public static bool PlayerNetworkMovementSpeedGet(PlayerAvatar _player, out float _speed)
	{
		_speed = 40f;
		if (!_player)
		{
			return false;
		}
		float magnitude = _player.rbVelocity.magnitude;
		float magnitude2 = _player.rbVelocityRaw.magnitude;
		float clientCameraStateSpeed = _player.clientCameraStateSpeed;
		if (!float.IsFinite(magnitude) || !float.IsFinite(magnitude2) || !float.IsFinite(clientCameraStateSpeed))
		{
			return false;
		}
		_speed = Mathf.Max(_speed, Mathf.Max(magnitude, Mathf.Max(magnitude2, clientCameraStateSpeed)));
		return true;
	}

	private static bool PlayerCameraInterestMarginGet(PlayerAvatar _player, out float _margin)
	{
		_margin = 0f;
		if (!PlayerCameraStateAgeGet(_player, out var _age) || !PlayerNetworkMovementSpeedGet(_player, out var _speed))
		{
			return false;
		}
		int ping = PhotonNetwork.GetPing();
		if (ping <= 0 || _player.playerPing <= 0 || PhotonNetwork.SerializationRate <= 0 || PhotonNetwork.SendRate <= 0)
		{
			return false;
		}
		float num = Mathf.Max(_player.clientCameraStatePacketAge, ((float)ping + (float)_player.playerPing) * 0.0005f);
		float num2 = 0.1f + Time.unscaledDeltaTime + 1f / (float)PhotonNetwork.SerializationRate + 1f / (float)PhotonNetwork.SendRate;
		_margin = _speed * (_age + num + num2);
		if (float.IsFinite(_margin))
		{
			return _margin >= 0f;
		}
		return false;
	}

	public static void PlayerCameraRemoteRevisionImpulse()
	{
		PlayerCameraRevisionAdvance();
	}

	public static bool PlayerCameraRevisionChanged(ref int _revision)
	{
		if (_revision == playerCameraRevision)
		{
			return false;
		}
		_revision = playerCameraRevision;
		return true;
	}

	public static void PlayerCameraPositionOverride(Transform _cameraPosition, float _time = 0.1f)
	{
		if ((bool)_cameraPosition && (bool)CameraPosition.instance)
		{
			CameraPosition.instance.OverridePosition(_cameraPosition.position, _time);
		}
	}

	public static void PlayerCameraAnyTransitionStart(PlayerAvatar _player, UnityEngine.Object _owner, Vector3 _position, float _time = 0.5f, int _transitionSource = 0, int _transitionRevision = 0)
	{
		PlayerCameraAnyTransitionSet(_player, _owner, _position, _time, _transitionSource, _transitionRevision);
	}

	private static void PlayerCameraAnyTransitionSet(PlayerAvatar _player, UnityEngine.Object _owner, Vector3 _position, float _time, int _transitionSource, int _transitionRevision)
	{
		if (!_player || !_owner || !float.IsFinite(_position.x) || !float.IsFinite(_position.y) || !float.IsFinite(_position.z) || _position.sqrMagnitude > 1000000f || !float.IsFinite(_time) || _time <= 0f)
		{
			return;
		}
		int instanceID = _owner.GetInstanceID();
		float unscaledTime = Time.unscaledTime;
		playerCameraTransitionViews.TryGetValue(instanceID, out var value);
		value.cameraTeleportSequence = _player.CameraCullingTeleportSequence;
		value.fallbackCameraTeleportSequence = (byte)(_player.localCamera ? _player.localCamera.CameraCullingTeleportSequence : 0);
		value.startFrame = Time.frameCount;
		value.acknowledged = false;
		if (_transitionSource != 0)
		{
			foreach (PlayerCameraTransitionReadyView playerCameraTransitionReadyView in playerCameraTransitionReadyViews)
			{
				if (!(playerCameraTransitionReadyView.player != _player) && playerCameraTransitionReadyView.transitionSource == _transitionSource && playerCameraTransitionReadyView.transitionRevision == _transitionRevision && !(playerCameraTransitionReadyView.expireTime <= unscaledTime))
				{
					value.acknowledged = true;
					value.acknowledgedPosition = playerCameraTransitionReadyView.position;
					value.acknowledgedVisibilityDistance = playerCameraTransitionReadyView.visibilityDistance;
					break;
				}
			}
		}
		value.player = _player;
		value.position = _position;
		value.expireTime = unscaledTime + _time;
		value.transitionSource = _transitionSource;
		value.transitionRevision = _transitionRevision;
		playerCameraTransitionViews[instanceID] = value;
		PlayerVoiceChat.VoiceTargetPlayersInvalidate();
		PlayerCameraRevisionAdvance();
	}

	public static void PlayerCameraAnyTransitionReady(PlayerAvatar _player, int _transitionSource, int _transitionRevision, Vector3 _position, float _visibilityDistance)
	{
		if (!_player || _transitionSource == 0 || _transitionRevision == 0 || !PlayerCameraViewValid(_position, _visibilityDistance) || _visibilityDistance > 6553.5f)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		PlayerCameraTransitionReadyView playerCameraTransitionReadyView = new PlayerCameraTransitionReadyView
		{
			player = _player,
			position = _position,
			visibilityDistance = _visibilityDistance,
			expireTime = unscaledTime + 3f,
			transitionSource = _transitionSource,
			transitionRevision = _transitionRevision
		};
		int num = -1;
		for (int i = 0; i < playerCameraTransitionReadyViews.Count; i++)
		{
			PlayerCameraTransitionReadyView playerCameraTransitionReadyView2 = playerCameraTransitionReadyViews[i];
			if (!(playerCameraTransitionReadyView2.player != _player) && playerCameraTransitionReadyView2.transitionSource == _transitionSource && playerCameraTransitionReadyView2.transitionRevision == _transitionRevision)
			{
				num = i;
				break;
			}
		}
		if (num >= 0)
		{
			playerCameraTransitionReadyViews[num] = playerCameraTransitionReadyView;
		}
		else
		{
			playerCameraTransitionReadyViews.Add(playerCameraTransitionReadyView);
		}
		playerCameraTransitionReady.Clear();
		foreach (KeyValuePair<int, PlayerCameraTransitionView> playerCameraTransitionView in playerCameraTransitionViews)
		{
			PlayerCameraTransitionView value = playerCameraTransitionView.Value;
			if (!(value.player != _player) && value.transitionSource == _transitionSource && value.transitionRevision == _transitionRevision)
			{
				playerCameraTransitionReady.Add(playerCameraTransitionView.Key);
			}
		}
		foreach (int item in playerCameraTransitionReady)
		{
			PlayerCameraTransitionView value2 = playerCameraTransitionViews[item];
			value2.acknowledged = true;
			value2.acknowledgedPosition = _position;
			value2.acknowledgedVisibilityDistance = _visibilityDistance;
			playerCameraTransitionViews[item] = value2;
		}
		PlayerVoiceChat.VoiceTargetPlayersInvalidate();
		PlayerCameraRevisionAdvance();
	}

	private static void PlayerCameraTransitionRefresh()
	{
		int frameCount = Time.frameCount;
		if (playerCameraTransitionRefreshFrame == frameCount)
		{
			return;
		}
		playerCameraTransitionRefreshFrame = frameCount;
		float unscaledTime = Time.unscaledTime;
		playerCameraTransitionRemove.Clear();
		foreach (KeyValuePair<int, PlayerCameraTransitionView> playerCameraTransitionView in playerCameraTransitionViews)
		{
			if (!playerCameraTransitionView.Value.player || playerCameraTransitionView.Value.expireTime <= unscaledTime)
			{
				playerCameraTransitionRemove.Add(playerCameraTransitionView.Key);
			}
		}
		foreach (int item in playerCameraTransitionRemove)
		{
			playerCameraTransitionViews.Remove(item);
		}
		for (int num = playerCameraTransitionReadyViews.Count - 1; num >= 0; num--)
		{
			PlayerCameraTransitionReadyView playerCameraTransitionReadyView = playerCameraTransitionReadyViews[num];
			if (!playerCameraTransitionReadyView.player || !(playerCameraTransitionReadyView.expireTime > unscaledTime))
			{
				playerCameraTransitionReadyViews.RemoveAt(num);
			}
		}
	}

	private static bool PlayerCameraTransitionReady(PlayerCameraTransitionView _view)
	{
		if (!_view.player)
		{
			return false;
		}
		Vector3 _position = Vector3.zero;
		byte cameraCullingTeleportSequence = _view.player.CameraCullingTeleportSequence;
		byte b2 = (byte)(_view.player.localCamera ? _view.player.localCamera.CameraCullingTeleportSequence : 0);
		float _age;
		if (_view.player.isLocal)
		{
			if (!PlayerCameraLocalViewGet(out _position, out _age))
			{
				return false;
			}
		}
		else
		{
			if (!PlayerCameraStateAgeGet(_view.player, out _age))
			{
				return false;
			}
			_position = _view.player.clientCameraViewPosition;
		}
		if (Time.frameCount <= _view.startFrame)
		{
			return false;
		}
		if (_view.transitionSource != 0)
		{
			if (!_view.acknowledged)
			{
				return false;
			}
		}
		else if (IsMultiplayer() && cameraCullingTeleportSequence == _view.cameraTeleportSequence && b2 == _view.fallbackCameraTeleportSequence)
		{
			return false;
		}
		float num = 5f;
		return (_position - _view.position).sqrMagnitude <= num * num;
	}

	public static bool PlayerCameraTransitionActive()
	{
		return PlayerCameraTransitionPending();
	}

	private static bool PlayerCameraTransitionPending()
	{
		if (playerCameraTransitionStateFrame == Time.frameCount)
		{
			return playerCameraTransitionPending;
		}
		PlayerCameraTransitionRefresh();
		playerCameraTransitionPending = false;
		playerCameraTransitionCameras.Clear();
		foreach (PlayerCameraTransitionView value in playerCameraTransitionViews.Values)
		{
			if (value.acknowledged && PlayerCameraViewValid(value.acknowledgedPosition, value.acknowledgedVisibilityDistance))
			{
				playerCameraTransitionCameras.Add(new NetworkThrottleCamera(value.acknowledgedPosition, value.acknowledgedVisibilityDistance));
			}
			if (!PlayerCameraTransitionReady(value))
			{
				playerCameraTransitionPending = true;
			}
		}
		playerCameraTransitionStateFrame = Time.frameCount;
		return playerCameraTransitionPending;
	}

	public static bool NetworkThrottleReady()
	{
		if (networkThrottleEnabled && networkThrottleCameraStateValid)
		{
			return networkThrottleCameras.Count > 0;
		}
		return false;
	}

	public static bool NetworkThrottleToggle()
	{
		networkThrottleEnabled = !networkThrottleEnabled;
		PhotonTransformView.networkThrottleSafe = false;
		return networkThrottleEnabled;
	}

	public static bool NetworkTrafficStatsToggle()
	{
		if (!IsMultiplayer())
		{
			return false;
		}
		networkTrafficStatsEnabled = !networkTrafficStatsEnabled;
		LoadBalancingPeer loadBalancingPeer = PhotonNetwork.NetworkingClient.LoadBalancingPeer;
		loadBalancingPeer.TrafficStatsEnabled = networkTrafficStatsEnabled;
		networkTrafficStatsText = null;
		if (networkTrafficStatsEnabled)
		{
			TrafficStats trafficStatsOutgoing = loadBalancingPeer.TrafficStatsOutgoing;
			networkTrafficPacketBytes = trafficStatsOutgoing.TotalPacketBytes;
			networkTrafficPacketCount = trafficStatsOutgoing.TotalPacketCount;
			networkTrafficOperationBytes = loadBalancingPeer.TrafficStatsGameLevel.OperationByteCount;
			networkTrafficStatsTimer = 10f;
			networkTrafficStatsText = "pun out... measuring 10s";
		}
		return networkTrafficStatsEnabled;
	}

	public static void NetworkTrafficStatsTick()
	{
		if (networkTrafficStatsEnabled && IsMultiplayer())
		{
			LoadBalancingPeer loadBalancingPeer = PhotonNetwork.NetworkingClient.LoadBalancingPeer;
			if (!loadBalancingPeer.TrafficStatsEnabled)
			{
				loadBalancingPeer.TrafficStatsEnabled = true;
			}
			if (networkTrafficStatsTimer > 0f)
			{
				networkTrafficStatsTimer -= Time.unscaledDeltaTime;
				return;
			}
			TrafficStats trafficStatsOutgoing = loadBalancingPeer.TrafficStatsOutgoing;
			int totalPacketBytes = trafficStatsOutgoing.TotalPacketBytes;
			int totalPacketCount = trafficStatsOutgoing.TotalPacketCount;
			int operationByteCount = loadBalancingPeer.TrafficStatsGameLevel.OperationByteCount;
			networkTrafficStatsText = $"pun out 10s\n{totalPacketBytes - networkTrafficPacketBytes} bytes / {totalPacketCount - networkTrafficPacketCount} packets\nops: {operationByteCount - networkTrafficOperationBytes} bytes";
			networkTrafficPacketBytes = totalPacketBytes;
			networkTrafficPacketCount = totalPacketCount;
			networkTrafficOperationBytes = operationByteCount;
			networkTrafficStatsTimer = 10f;
		}
	}

	public static string NetworkTrafficStatsTextGet()
	{
		if (!networkTrafficStatsEnabled)
		{
			return null;
		}
		return networkTrafficStatsText + "\nthrottle: " + (networkThrottleEnabled ? "on" : "off");
	}

	public static bool NetworkInterestExtractionExempt(Vector3 _position)
	{
		if (!RoundDirector.instance || !RoundDirector.instance.extractionPointCurrent)
		{
			return false;
		}
		ExtractionPoint extractionPointCurrent = RoundDirector.instance.extractionPointCurrent;
		if (extractionPointCurrent.currentState == ExtractionPoint.State.Idle)
		{
			return false;
		}
		return (extractionPointCurrent.transform.position - _position).sqrMagnitude < 5625f;
	}

	public static float NetworkCameraVisibilityDistance(Camera _camera)
	{
		if (!_camera || !_camera.enabled || !_camera.gameObject.activeInHierarchy)
		{
			return 0f;
		}
		float num = _camera.farClipPlane;
		if (RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogEndDistance > 0f)
		{
			num = Mathf.Min(num, RenderSettings.fogEndDistance);
		}
		if (!float.IsFinite(num) || num <= 0f)
		{
			return 0f;
		}
		_camera.CalculateFrustumCorners(new Rect(0f, 0f, 1f, 1f), num, Camera.MonoOrStereoscopicEye.Mono, networkThrottleFrustumCorners);
		float num2 = 0f;
		Vector3[] array = networkThrottleFrustumCorners;
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			if (!float.IsFinite(vector.x) || !float.IsFinite(vector.y) || !float.IsFinite(vector.z))
			{
				return 0f;
			}
			num2 = Mathf.Max(num2, vector.sqrMagnitude);
		}
		if (!float.IsFinite(num2) || num2 <= 0f)
		{
			return 0f;
		}
		return Mathf.Sqrt(num2);
	}

	private static bool PlayerCameraViewValid(Vector3 _position, float _visibilityDistance)
	{
		if (float.IsFinite(_position.x) && float.IsFinite(_position.y) && float.IsFinite(_position.z) && _position.sqrMagnitude <= 1000000f && float.IsFinite(_visibilityDistance))
		{
			return _visibilityDistance > 0f;
		}
		return false;
	}

	private static bool PlayerCameraDeathPotentialViewGet(PlayerAvatar _player, out Vector3 _position, out float _visibilityDistance)
	{
		_position = Vector3.zero;
		_visibilityDistance = 0f;
		if (!_player || !_player.deadSet || !_player.playerDeathHead || !_player.playerDeathHead.physGrabObject)
		{
			return false;
		}
		if ((bool)_player.localCamera && _player.localCamera.CameraFallbackReady)
		{
			return false;
		}
		_position = _player.playerDeathHead.physGrabObject.centerPoint;
		_visibilityDistance = 200f;
		return PlayerCameraViewValid(_position, _visibilityDistance);
	}

	private static bool PlayerCameraDeathPotentialViewContains(PlayerAvatar _player, Vector3 _position, float _margin)
	{
		if (!PlayerCameraDeathPotentialViewGet(_player, out var _position2, out var _visibilityDistance))
		{
			return false;
		}
		return PlayerCameraViewContains(_position, _position2, _visibilityDistance, _margin);
	}

	private static void PlayerCameraLocalRefresh(bool _force = false)
	{
		int frameCount = Time.frameCount;
		if (!_force && playerCameraLocalRefreshFrame == frameCount)
		{
			return;
		}
		playerCameraLocalRefreshFrame = frameCount;
		float unscaledTime = Time.unscaledTime;
		bool flag = unscaledTime >= playerCameraLocalRefreshTime || !playerCameraLocal;
		Camera camera = (flag ? Camera.main : playerCameraLocal);
		Matrix4x4 matrix4x = (camera ? camera.projectionMatrix : Matrix4x4.zero);
		bool flag2 = camera != playerCameraLocal;
		bool flag3 = flag2 || matrix4x != playerCameraLocalProjection;
		bool flag4 = RenderSettings.fog != playerCameraLocalFog || RenderSettings.fogMode != playerCameraLocalFogMode || RenderSettings.fogEndDistance != playerCameraLocalFogEndDistance;
		if (!flag && !flag3 && !flag4)
		{
			return;
		}
		if (flag)
		{
			playerCameraLocalRefreshTime = unscaledTime + 0.1f;
		}
		bool flag5 = playerCameraLocalStateValid;
		float num = playerCameraLocalVisibilityDistance;
		float num2 = NetworkCameraVisibilityDistance(camera);
		bool flag6 = (bool)camera && PlayerCameraViewValid(camera.transform.position, num2);
		bool flag7 = false;
		if (flag6)
		{
			if (flag2 || !flag5 || num <= 0f)
			{
				playerCameraLocalVisibilityDistance = num2 + 5f;
				playerCameraLocalVisibilityShrinkTime = unscaledTime + 0.5f;
				flag7 = true;
			}
			else if (num2 > num)
			{
				playerCameraLocalVisibilityDistance = num2 + 5f;
				playerCameraLocalVisibilityShrinkTime = unscaledTime + 0.5f;
				flag7 = true;
			}
			else if (num2 < num - 10f && unscaledTime >= playerCameraLocalVisibilityShrinkTime)
			{
				playerCameraLocalVisibilityDistance = num2 + 5f;
				playerCameraLocalVisibilityShrinkTime = unscaledTime + 0.5f;
			}
		}
		else
		{
			playerCameraLocalVisibilityDistance = 0f;
			playerCameraLocalVisibilityShrinkTime = unscaledTime + 0.5f;
		}
		playerCameraLocal = camera;
		playerCameraLocalProjection = matrix4x;
		playerCameraLocalFog = RenderSettings.fog;
		playerCameraLocalFogMode = RenderSettings.fogMode;
		playerCameraLocalFogEndDistance = RenderSettings.fogEndDistance;
		playerCameraLocalStateValid = flag6;
		if ((flag2 || flag5 != flag6) | flag7)
		{
			PlayerCameraRevisionAdvance();
		}
	}

	public static void PlayerCameraVisibilityRefresh()
	{
		PlayerCameraLocalRefresh(_force: true);
	}

	public static void PlayerCameraVisibilityOverride(float _fieldOfView, float _depth = -1f)
	{
		if (!float.IsFinite(_fieldOfView) || !float.IsFinite(_depth))
		{
			return;
		}
		PlayerCameraLocalRefresh();
		if (!playerCameraLocalStateValid || !playerCameraLocal || !playerCameraLocal.enabled || !playerCameraLocal.gameObject.activeInHierarchy)
		{
			return;
		}
		Camera camera = playerCameraLocal;
		if (_depth <= 0f)
		{
			_depth = camera.farClipPlane;
			if (RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogEndDistance > 0f)
			{
				_depth = Mathf.Min(_depth, RenderSettings.fogEndDistance);
			}
		}
		if (!float.IsFinite(_depth) || _depth <= 0f)
		{
			return;
		}
		float aspect = camera.aspect;
		if (!float.IsFinite(aspect) || aspect <= 0f)
		{
			return;
		}
		float num = (camera.orthographic ? camera.orthographicSize : (Mathf.Tan(Mathf.Clamp(_fieldOfView, 1f, 179f) * 0.5f * (MathF.PI / 180f)) * _depth));
		float num2 = num * aspect;
		float num3 = Mathf.Sqrt(_depth * _depth + num * num + num2 * num2);
		if (float.IsFinite(num3) && !(num3 <= 0f))
		{
			if (num3 >= playerCameraLocalVisibilityDistance - 5f - 0.1f)
			{
				playerCameraLocalVisibilityShrinkTime = Time.unscaledTime + 0.5f;
			}
			if (!(num3 <= playerCameraLocalVisibilityDistance))
			{
				num3 += 5f;
				playerCameraLocalVisibilityDistance = num3;
				playerCameraLocalVisibilityShrinkTime = Time.unscaledTime + 0.5f;
				PlayerCameraRevisionAdvance();
			}
		}
	}

	private static void PlayerCameraRemoteRefresh()
	{
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime < playerCameraRemoteRefreshTime)
		{
			return;
		}
		playerCameraRemoteRefreshTime = unscaledTime + 0.1f;
		playerCameraRemoteViews.Clear();
		playerCameraRemoteOwners.Clear();
		playerCameraRemoteStateValid = true;
		if (!IsMultiplayer())
		{
			return;
		}
		if (!GameDirector.instance || GameDirector.instance.PlayerList == null)
		{
			playerCameraRemoteStateValid = false;
			return;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (!player)
			{
				continue;
			}
			if (!player.photonView || player.photonView.Owner == null)
			{
				playerCameraRemoteStateValid = false;
				return;
			}
			Player owner = player.photonView.Owner;
			if (owner.IsInactive)
			{
				continue;
			}
			if (!playerCameraRemoteOwners.Add(owner.ActorNumber))
			{
				playerCameraRemoteStateValid = false;
				return;
			}
			if (!player.photonView.IsMine && PlayerCameraDeathPotentialViewGet(player, out var _position, out var _visibilityDistance))
			{
				playerCameraRemoteViews.Add(new NetworkThrottleCamera(_position, _visibilityDistance));
			}
			if (!player.photonView.IsMine)
			{
				if ((player.deadSet || player.isDisabled || player.spectating) && (!player.localCamera || !player.localCamera.CameraFallbackReady))
				{
					playerCameraRemoteStateValid = false;
					return;
				}
				if (!PlayerCameraInterestMarginGet(player, out var _margin) || !PlayerCameraViewValid(player.clientCameraViewPosition, player.clientCameraVisibilityDistance))
				{
					playerCameraRemoteStateValid = false;
					return;
				}
				playerCameraRemoteViews.Add(new NetworkThrottleCamera(player.clientCameraViewPosition, player.clientCameraVisibilityDistance + _margin));
			}
		}
		playerCameraRemoteStateValid = PlayerCameraOwnersComplete(playerCameraRemoteOwners);
	}

	private static bool PlayerCameraOwnersComplete(HashSet<int> _owners)
	{
		Dictionary<int, Player> dictionary = PhotonNetwork.CurrentRoom?.Players;
		if (dictionary == null || dictionary.Count == 0)
		{
			return false;
		}
		foreach (Player value in dictionary.Values)
		{
			if (value != null && !value.IsInactive && !_owners.Contains(value.ActorNumber))
			{
				return false;
			}
		}
		return true;
	}

	private static bool PlayerCameraViewContains(Vector3 _position, Vector3 _cameraPosition, float _visibilityDistance, float _margin)
	{
		float num = _visibilityDistance + _margin;
		if (!float.IsFinite(num) || num <= 0f)
		{
			return true;
		}
		return (_cameraPosition - _position).sqrMagnitude <= num * num;
	}

	public static bool PlayerCameraLocalGet(out Camera _camera)
	{
		_camera = null;
		PlayerCameraLocalRefresh();
		if (!playerCameraLocalStateValid || !playerCameraLocal || !playerCameraLocal.enabled || !playerCameraLocal.gameObject.activeInHierarchy)
		{
			return false;
		}
		_camera = playerCameraLocal;
		return true;
	}

	public static bool InPlayerCameraLocalFrustum(Camera _camera, Vector3 _position, float _maxDistance)
	{
		if (!_camera || !_camera.enabled || !_camera.gameObject.activeInHierarchy || !float.IsFinite(_position.x) || !float.IsFinite(_position.y) || !float.IsFinite(_position.z) || !float.IsFinite(_maxDistance) || _maxDistance <= 0f)
		{
			return false;
		}
		if ((_position - _camera.transform.position).sqrMagnitude > _maxDistance * _maxDistance)
		{
			return false;
		}
		Vector3 vector = _camera.WorldToViewportPoint(_position);
		if (!float.IsFinite(vector.x) || !float.IsFinite(vector.y) || !float.IsFinite(vector.z))
		{
			return false;
		}
		if (vector.z < _camera.nearClipPlane || vector.z > _maxDistance)
		{
			return false;
		}
		if (vector.x < 0f || vector.x > 1f)
		{
			return false;
		}
		if (vector.y < 0f || vector.y > 1f)
		{
			return false;
		}
		return true;
	}

	public static bool PlayerCameraLocalViewGet(out Vector3 _position, out float _visibilityDistance)
	{
		_position = Vector3.zero;
		_visibilityDistance = 0f;
		if (!PlayerCameraLocalGet(out var _camera))
		{
			return false;
		}
		_position = _camera.transform.position;
		_visibilityDistance = playerCameraLocalVisibilityDistance;
		if (PlayerCameraViewValid(_position, _visibilityDistance))
		{
			return true;
		}
		_position = Vector3.zero;
		_visibilityDistance = 0f;
		return false;
	}

	public static bool InPlayerCameraLocal(Vector3 _position, float _margin = 5f)
	{
		if (!float.IsFinite(_position.x) || !float.IsFinite(_position.y) || !float.IsFinite(_position.z) || !float.IsFinite(_margin))
		{
			return true;
		}
		PlayerAvatar instance = PlayerAvatar.instance;
		if ((bool)instance && (instance.deadSet || instance.isDisabled || instance.spectating) && (!instance.localCamera || !instance.localCamera.CameraFallbackReady))
		{
			return true;
		}
		if (!PlayerCameraLocalViewGet(out var _position2, out var _visibilityDistance))
		{
			return true;
		}
		return PlayerCameraViewContains(_position, _position2, _visibilityDistance, Mathf.Max(0f, _margin));
	}

	public static bool InPlayerCameraAny(Vector3 _position, float _margin = 5f)
	{
		if (PlayerCameraTransitionPending())
		{
			return true;
		}
		if (InPlayerCameraLocal(_position, _margin))
		{
			return true;
		}
		_margin = Mathf.Max(0f, _margin);
		foreach (NetworkThrottleCamera playerCameraTransitionCamera in playerCameraTransitionCameras)
		{
			if (PlayerCameraViewContains(_position, playerCameraTransitionCamera.position, playerCameraTransitionCamera.visibilityDistance, _margin))
			{
				return true;
			}
		}
		if (PlayerCameraDeathPotentialViewContains(PlayerAvatar.instance, _position, _margin))
		{
			return true;
		}
		PlayerCameraRemoteRefresh();
		if (!playerCameraRemoteStateValid)
		{
			return true;
		}
		foreach (NetworkThrottleCamera playerCameraRemoteView in playerCameraRemoteViews)
		{
			if (PlayerCameraViewContains(_position, playerCameraRemoteView.position, playerCameraRemoteView.visibilityDistance, _margin))
			{
				return true;
			}
		}
		return false;
	}

	private static bool NetworkThrottleCameraAdd(Vector3 _position, float _visibilityDistance)
	{
		if (!float.IsFinite(_position.x) || !float.IsFinite(_position.y) || !float.IsFinite(_position.z) || !float.IsFinite(_visibilityDistance) || _visibilityDistance <= 0f)
		{
			return false;
		}
		networkThrottleCameras.Add(new NetworkThrottleCamera(_position, _visibilityDistance + 5.1f));
		networkThrottleViewpoints.Add(_position);
		return true;
	}

	public static void NetworkThrottleSendViewpointsTick()
	{
		if (IsMultiplayer() && PhotonNetwork.IsMasterClient && networkThrottleSendFrame != Time.frameCount)
		{
			networkThrottleSendFrame = Time.frameCount;
			PlayerCameraLocalRefresh(_force: true);
			NetworkThrottleViewpointsTick();
		}
	}

	public static void NetworkThrottleViewpointsTick()
	{
		PhotonTransformView.networkThrottleSafe = false;
		if (!IsMultiplayer() || !PhotonNetwork.IsMasterClient)
		{
			return;
		}
		networkThrottleViewpoints.Clear();
		networkThrottleCameras.Clear();
		networkThrottleOwners.Clear();
		networkThrottleCameraStateValid = true;
		if (!GameDirector.instance)
		{
			networkThrottleCameraStateValid = false;
			return;
		}
		if (PlayerCameraTransitionPending())
		{
			networkThrottleCameraStateValid = false;
		}
		foreach (NetworkThrottleCamera playerCameraTransitionCamera in playerCameraTransitionCameras)
		{
			NetworkThrottleCameraAdd(playerCameraTransitionCamera.position, playerCameraTransitionCamera.visibilityDistance);
		}
		foreach (PlayerAvatar player3 in GameDirector.instance.PlayerList)
		{
			if (!player3)
			{
				continue;
			}
			Player player = (player3.photonView ? player3.photonView.Owner : null);
			if (player != null && !player.IsInactive)
			{
				networkThrottleOwners.Add(player.ActorNumber);
			}
			if (player3.isLocal)
			{
				if (((player3.deadSet || player3.isDisabled || player3.spectating) && (!player3.localCamera || !player3.localCamera.CameraFallbackReady)) || !PlayerCameraLocalViewGet(out var _position, out var _visibilityDistance) || !NetworkThrottleCameraAdd(_position, _visibilityDistance))
				{
					networkThrottleCameraStateValid = false;
				}
			}
			else
			{
				Player player2 = (player3.photonView ? player3.photonView.Owner : null);
				if (((player3.deadSet || player3.isDisabled || player3.spectating) && (!player3.localCamera || !player3.localCamera.CameraFallbackReady)) || !PlayerCameraInterestMarginGet(player3, out var _margin) || player2 == null || player2.IsInactive || !NetworkThrottleCameraAdd(player3.clientCameraViewPosition, player3.clientCameraVisibilityDistance + _margin))
				{
					networkThrottleCameraStateValid = false;
				}
			}
			if (PlayerCameraDeathPotentialViewGet(player3, out var _position2, out var _visibilityDistance2))
			{
				NetworkThrottleCameraAdd(_position2, _visibilityDistance2);
			}
			if (!player3.isDisabled)
			{
				networkThrottleViewpoints.Add(player3.transform.position);
			}
			if ((bool)player3.playerDeathHead && player3.playerDeathHead.triggered)
			{
				networkThrottleViewpoints.Add(player3.playerDeathHead.transform.position);
			}
			if ((bool)player3.tumble && player3.tumble.isTumbling)
			{
				networkThrottleViewpoints.Add(player3.tumble.transform.position);
			}
		}
		if ((bool)RoundDirector.instance && (bool)RoundDirector.instance.extractionPointCurrent && RoundDirector.instance.extractionPointCurrent.currentState != ExtractionPoint.State.Idle)
		{
			networkThrottleViewpoints.Add(RoundDirector.instance.extractionPointCurrent.transform.position);
		}
		foreach (PlayerDeathSpot playerDeathSpot in GameDirector.instance.PlayerDeathSpots)
		{
			if ((bool)playerDeathSpot)
			{
				networkThrottleViewpoints.Add(playerDeathSpot.transform.position);
			}
		}
		if (!PlayerCameraOwnersComplete(networkThrottleOwners))
		{
			networkThrottleCameraStateValid = false;
		}
		PhotonTransformView.networkThrottleSafe = NetworkThrottleReady();
	}

	private static float NetworkThrottleClosestDistanceSquared(Vector3 _position)
	{
		float result = float.MaxValue;
		foreach (Vector3 networkThrottleViewpoint in networkThrottleViewpoints)
		{
			result = Mathf.Min(result, (networkThrottleViewpoint - _position).sqrMagnitude);
		}
		return result;
	}

	public static float NetworkThrottleClosestDistance(Vector3 _position)
	{
		float num = NetworkThrottleClosestDistanceSquared(_position);
		if (num == float.MaxValue)
		{
			return float.MaxValue;
		}
		return Mathf.Sqrt(num);
	}

	public static int NetworkThrottleDivisor(Vector3 _position, bool _physObject = false, float _visibilityRadius = 0f)
	{
		if (!networkThrottleEnabled || !networkThrottleCameraStateValid || networkThrottleCameras.Count == 0)
		{
			return 1;
		}
		float num = 10f + Mathf.Max(0f, _visibilityRadius);
		if (NetworkThrottleClosestDistanceSquared(_position) <= num * num)
		{
			return 1;
		}
		foreach (NetworkThrottleCamera networkThrottleCamera in networkThrottleCameras)
		{
			float sqrMagnitude = (networkThrottleCamera.position - _position).sqrMagnitude;
			float num2 = networkThrottleCamera.visibilityDistance + Mathf.Max(0f, _visibilityRadius);
			if (sqrMagnitude <= num2 * num2)
			{
				return 1;
			}
		}
		if (!_physObject)
		{
			return 5;
		}
		return 50;
	}

	public static bool PerSecond(float _frequency, UnityEngine.Object _obj)
	{
		float num = 1f / _frequency;
		float num2 = (float)(_obj.GetInstanceID() & 0x3FF) * (1f / 1024f);
		float num3 = Time.time + num2;
		int num4 = (int)((num3 - Time.deltaTime) / num);
		return (int)(num3 / num) > num4;
	}

	public static bool MasterOnlyRPC(PhotonMessageInfo _info)
	{
		if (!IsMultiplayer() || _info.Sender == PhotonNetwork.MasterClient)
		{
			return true;
		}
		if (UnityEngine.Debug.isDebugBuild || ((bool)PlatformManager.instance && PlatformManager.instance.developerFlags.debug_logs && DebugUser(User.Jenson, editorOnly: false, debugOnly: false)))
		{
			string text = "RPC Security Check Failed: MasterOnlyRPC: ";
			text = text + "\n     Method Name: " + new StackTrace().GetFrame(1).GetMethod().Name;
			PlayerAvatar playerAvatar = PlayerAvatarGetFromPhotonPlayer(_info.Sender);
			text = ((!playerAvatar) ? (text + "\n     Player Name: N/A") : (text + "\n     Player Name: " + playerAvatar.playerName));
			UnityEngine.Debug.LogError(text + "\n");
		}
		return false;
	}

	public static bool OwnerOnlyRPC(PhotonMessageInfo _info, PhotonView _photonView)
	{
		if (!IsMultiplayer() || _info.Sender == _photonView.Owner)
		{
			return true;
		}
		if (UnityEngine.Debug.isDebugBuild || ((bool)PlatformManager.instance && PlatformManager.instance.developerFlags.debug_logs && DebugUser(User.Jenson, editorOnly: false, debugOnly: false)))
		{
			string text = "RPC Security Check Failed: OwnerOnlyRPC: ";
			text = text + "\n     Method Name: " + new StackTrace().GetFrame(1).GetMethod().Name;
			PlayerAvatar playerAvatar = PlayerAvatarGetFromPhotonPlayer(_info.Sender);
			text = ((!playerAvatar) ? (text + "\n     Player Name: N/A") : (text + "\n     Player Name: " + playerAvatar.playerName));
			UnityEngine.Debug.LogError(text + "\n");
		}
		return false;
	}

	public static bool MasterAndOwnerOnlyRPC(PhotonMessageInfo _info, PhotonView _photonView)
	{
		if (!IsMultiplayer() || _info.Sender == PhotonNetwork.MasterClient || _info.Sender == _photonView.Owner)
		{
			return true;
		}
		if (UnityEngine.Debug.isDebugBuild || ((bool)PlatformManager.instance && PlatformManager.instance.developerFlags.debug_logs && DebugUser(User.Jenson, editorOnly: false, debugOnly: false)))
		{
			string text = "RPC Security Check Failed: MasterAndOwnerOnlyRPC: ";
			text = text + "\n     Method Name: " + new StackTrace().GetFrame(1).GetMethod().Name;
			PlayerAvatar playerAvatar = PlayerAvatarGetFromPhotonPlayer(_info.Sender);
			text = ((!playerAvatar) ? (text + "\n     Player Name: N/A") : (text + "\n     Player Name: " + playerAvatar.playerName));
			UnityEngine.Debug.LogError(text + "\n");
		}
		return false;
	}

	public static void LocalPlayerOverrideEnergyUnlimited()
	{
		PlayerController.instance.EnergyCurrent = 100f;
	}

	public static void HUDSpectateSetName(string name)
	{
		SpectateNameUI.instance.SetName(name);
	}

	public static int ValuableGetTotalNumber()
	{
		return ValuableDirector.instance.valuableSpawnAmount;
	}

	public static bool ValuableTrapActivatedDiceRoll(int rarityLevel)
	{
		if (rarityLevel == 1)
		{
			return UnityEngine.Random.Range(1, 3) == 1;
		}
		if (rarityLevel == 2)
		{
			return UnityEngine.Random.Range(1, 5) == 1;
		}
		if (rarityLevel > 2)
		{
			return UnityEngine.Random.Range(1, 10) == 1;
		}
		return false;
	}

	public static LayerMask LayerMaskGetVisionObstruct()
	{
		return LayerMask.GetMask("Default", "Player", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject");
	}

	public static LayerMask LayerMaskGetShouldHits()
	{
		return LayerMask.GetMask("Default", "Player", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject", "Enemy");
	}

	public static LayerMask LayerMaskGetPlayersAndPhysObjects()
	{
		return LayerMask.GetMask("Player", "PhysGrabObject", "PhysGrabObjectHinge", "PhysGrabObjectCart");
	}

	public static LayerMask LayerMaskGetPhysGrabObject()
	{
		return LayerMask.GetMask("PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject");
	}

	public static float BatteryGetChargeRate(int chargeLevel)
	{
		if (chargeLevel == 1)
		{
			return 1f;
		}
		if (chargeLevel == 2)
		{
			return 2f;
		}
		if (chargeLevel >= 3)
		{
			return 5f;
		}
		return 0f;
	}

	public static bool BatteryChargeCondition(ItemBattery battery)
	{
		if ((bool)battery && battery.batteryLife < 100f)
		{
			return !battery.isUnchargable;
		}
		return false;
	}

	public static bool InventoryAnyEquipButton()
	{
		if (!InputHold(InputKey.Inventory1) && !InputHold(InputKey.Inventory2))
		{
			return InputHold(InputKey.Inventory3);
		}
		return true;
	}

	public static bool InventoryAnyEquipButtonUp()
	{
		if (!InputUp(InputKey.Inventory1) && !InputUp(InputKey.Inventory2))
		{
			return InputUp(InputKey.Inventory3);
		}
		return true;
	}

	public static bool InventoryAnyEquipButtonDown()
	{
		if (!InputDown(InputKey.Inventory1) && !InputDown(InputKey.Inventory2))
		{
			return InputDown(InputKey.Inventory3);
		}
		return true;
	}

	public static bool LevelGenDone()
	{
		return LevelGenerator.Instance.Generated;
	}

	public static bool RunIsLobbyMenu()
	{
		return IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelLobbyMenu);
	}

	public static bool RunIsShop()
	{
		return IsLevelShop(RunManager.instance.levelCurrent);
	}

	public static bool RunIsLobby()
	{
		return IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelLobby);
	}

	public static bool RunIsTutorial()
	{
		return IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelTutorial);
	}

	public static bool RunIsRecording()
	{
		return IsCurrentLevel(RunManager.instance.levelCurrent, RunManager.instance.levelRecording);
	}

	public static bool RunIsLevel()
	{
		return RunIsLevel(RunManager.instance.levelCurrent);
	}

	public static bool RunIsLevel(Level _level)
	{
		if (!IsLevelShop(_level) && !IsCurrentLevel(_level, RunManager.instance.levelLobby) && !IsCurrentLevel(_level, RunManager.instance.levelLobbyMenu) && !IsCurrentLevel(_level, RunManager.instance.levelMainMenu) && !IsCurrentLevel(_level, RunManager.instance.levelSplashScreen) && !IsCurrentLevel(_level, RunManager.instance.levelTutorial))
		{
			return !IsLevelArena(_level);
		}
		return false;
	}

	public static bool Photosensitivity()
	{
		return GameplayManager.instance.photosensitivity;
	}

	public static bool Arachnophobia()
	{
		return GameplayManager.instance.arachnophobia;
	}

	public static bool IsSpectating()
	{
		return SpectateCamera.instance;
	}

	public static T Singleton<T>(ref T instance, GameObject gameObject) where T : Component
	{
		UnityEngine.Debug.Log("Singleton called for type " + typeof(T).Name + " on GameObject " + gameObject.name);
		if (instance == null)
		{
			UnityEngine.Debug.Log("No existing instance found, setting up new instance of " + typeof(T).Name);
			instance = gameObject.GetComponent<T>() ?? gameObject.AddComponent<T>();
			UnityEngine.Debug.Log("DontDestroyOnLoad called for " + gameObject.name);
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
		}
		else if (instance.gameObject != gameObject)
		{
			UnityEngine.Debug.Log("Instance already exists for type " + typeof(T).Name + ", destroying game object " + gameObject.name);
			UnityEngine.Object.Destroy(gameObject);
		}
		else
		{
			UnityEngine.Debug.Log("Instance matches the current gameObject " + gameObject.name + ", no action needed");
		}
		UnityEngine.Debug.Log("Singleton setup completed for type " + typeof(T).Name + " on GameObject " + gameObject.name);
		return instance;
	}

	public static void StatSetBattery(string itemName, int value)
	{
		if (!RunIsShop() && !RunIsArena())
		{
			StatsManager.instance.ItemUpdateStatBattery(itemName, value);
		}
	}

	public static int StatSetRunLives(int value)
	{
		return PunManager.instance.SetRunStatSet("lives", value);
	}

	public static int StatSetRunCurrency(int value)
	{
		return PunManager.instance.SetRunStatSet("currency", value);
	}

	public static int StatSetRunTotalHaul(int value)
	{
		return PunManager.instance.SetRunStatSet("totalHaul", value);
	}

	public static int StatSetRunLevel(int value)
	{
		return PunManager.instance.SetRunStatSet("level", value);
	}

	public static int StatSetSaveLevel(int value)
	{
		return PunManager.instance.SetRunStatSet("save level", value);
	}

	public static int StatSetRunFailures(int value)
	{
		return PunManager.instance.SetRunStatSet("failures", value);
	}

	public static int StatGetItemBattery(string itemName)
	{
		return StatsManager.instance.itemStatBattery.GetValueOrDefault(itemName, 100);
	}

	public static int StatGetItemsPurchased(string itemName)
	{
		return StatsManager.instance.itemsPurchased.GetValueOrDefault(itemName, 0);
	}

	public static int StatGetRunCurrency()
	{
		return StatsManager.instance.GetRunStatCurrency();
	}

	public static int StatGetRunTotalHaul()
	{
		return StatsManager.instance.GetRunStatTotalHaul();
	}

	public static int StatUpgradeItemBattery(string itemName)
	{
		return PunManager.instance.UpgradeItemBattery(itemName);
	}

	public static void StatSyncAll()
	{
		PunManager.instance.SyncAllDictionariesDelta();
	}

	public static bool StatsSynced()
	{
		return StatsManager.instance.statsSynced;
	}

	public static void ShopPopulateItemVolumes()
	{
		PunManager.instance.ShopPopulateItemVolumes();
	}

	public static int ShopGetTotalCost()
	{
		return ShopManager.instance.totalCost;
	}

	public static void ShopUpdateCost()
	{
		PunManager.instance.ShopUpdateCost();
	}

	public static void OnLevelGenDone()
	{
		ItemManager.instance.TurnOffIconLightsAgain();
		if (RunIsLobby())
		{
			TutorialDirector.instance.TipsShow();
		}
	}

	public static void OnSceneSwitch(bool _gameOver, bool _leaveGame)
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleReset();
		}
		ItemManager.instance.itemIconLights.SetActive(value: true);
		if (IsMultiplayer())
		{
			ChatManager.instance.ClearAllChatBatches();
		}
		if (RunIsLobby())
		{
			TutorialDirector instance = TutorialDirector.instance;
			if ((bool)instance)
			{
				instance.UpdateRoundEnd();
				instance.TipsStore();
			}
		}
		StatsManager.instance.StuffNeedingResetAtTheEndOfAScene();
		if ((bool)TutorialDirector.instance)
		{
			TutorialDirector.instance.TipCancel();
			TutorialDirector.instance.ExtractionReminderSetup();
		}
		ItemManager.instance.FetchLocalPlayersInventory();
		ItemManager.instance.powerCrystals.Clear();
		if ((bool)ChargingStation.instance && !_gameOver && !RunManager.instance.levelIsShop)
		{
			PunManager.instance.SetRunStatSet("chargingStationChargeTotal", ChargingStation.instance.chargeTotal);
		}
		if (IsMasterClientOrSingleplayer() && (!_leaveGame || RunManager.instance.levelPrevious == RunManager.instance.levelLobby) && !_gameOver && RunManager.instance.levelPrevious != RunManager.instance.levelMainMenu && RunManager.instance.levelPrevious != RunManager.instance.levelLobbyMenu && RunManager.instance.levelPrevious != RunManager.instance.levelRecording)
		{
			SaveFileSave();
		}
		if (_leaveGame)
		{
			OnSessionLeave();
			return;
		}
		DataDirector.instance.SaveDeleteCheck(_leaveGame: false);
		StatSyncAll();
		if (!_gameOver)
		{
			RunManager.instance.UpdateMoonLevel();
		}
		RunManager.instance.SceneSwitchCompleted();
	}

	public static void OnSessionLeave()
	{
		DataDirector.instance.SaveDeleteCheck(_leaveGame: true);
		SessionManager.instance.Reset();
	}

	public static PlayerAvatar PlayerAvatarGetFromPhotonID(int photonID)
	{
		PlayerAvatar result = null;
		if (IsMultiplayer())
		{
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if ((bool)player && player.photonView.ViewID == photonID)
				{
					result = player;
					break;
				}
			}
		}
		else if (photonID != -1)
		{
			result = PlayerAvatar.instance;
		}
		return result;
	}

	public static PlayerAvatar PlayerAvatarGetFromPhotonPlayer(Player photonPlayer)
	{
		PlayerAvatar result = null;
		if (IsMultiplayer())
		{
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if ((bool)player && player.photonView.Owner == photonPlayer)
				{
					result = player;
					break;
				}
			}
		}
		else
		{
			result = PlayerAvatar.instance;
		}
		return result;
	}

	public static PlayerVoiceChat PlayerVoiceChatGetFromPhotonPlayer(Player photonPlayer)
	{
		PlayerVoiceChat result = null;
		if (IsMultiplayer())
		{
			foreach (PlayerVoiceChat voiceChat in RunManager.instance.voiceChats)
			{
				if ((bool)voiceChat && voiceChat.photonView.Owner == photonPlayer)
				{
					result = voiceChat;
					break;
				}
			}
		}
		else
		{
			result = PlayerVoiceChat.instance;
		}
		return result;
	}

	public static PlayerAvatar PlayerAvatarGetFromSteamID(string _steamID)
	{
		PlayerAvatar result = null;
		if (IsMultiplayer())
		{
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if (player.steamID == _steamID)
				{
					result = player;
					break;
				}
			}
		}
		else
		{
			result = PlayerAvatar.instance;
		}
		return result;
	}

	public static PlayerAvatar PlayerAvatarGetFromSteamIDshort(int _steamIDshort)
	{
		PlayerAvatar result = null;
		if (IsMultiplayer())
		{
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if (player.steamIDshort == _steamIDshort)
				{
					result = player;
					break;
				}
			}
		}
		else
		{
			result = PlayerAvatar.instance;
		}
		return result;
	}

	public static PlayerAvatar PlayerAvatarLocal()
	{
		return PlayerAvatar.instance;
	}

	public static string PlayerGetName(PlayerAvatar player)
	{
		if (IsMultiplayer())
		{
			return player.photonView.Owner.NickName;
		}
		if (PlatformManager.instance.IsInitialised())
		{
			return PlatformManager.instance.GetUsername();
		}
		return Environment.MachineName;
	}

	public static string PlayerGetSteamID(PlayerAvatar player)
	{
		return player.steamID;
	}

	public static void TruckPopulateItemVolumes()
	{
		PunManager.instance.TruckPopulateItemVolumes();
	}

	public static void LevelSuccessful()
	{
	}

	public static Quaternion ClampTwist(Quaternion q, Vector3 twistAxis, float min, float max, out bool wasClamped)
	{
		Vector3 lhs = Vector3.Dot(new Vector3(q.x, q.y, q.z), twistAxis) * twistAxis;
		Quaternion rotation = new Quaternion(lhs.x, lhs.y, lhs.z, q.w);
		float num = Mathf.Sqrt(lhs.sqrMagnitude + q.w * q.w);
		if (num < 0.0001f)
		{
			wasClamped = false;
			return q;
		}
		rotation.x /= num;
		rotation.y /= num;
		rotation.z /= num;
		rotation.w /= num;
		float num2 = 2f * Mathf.Acos(Mathf.Clamp(rotation.w, -1f, 1f)) * 57.29578f;
		if (Vector3.Dot(lhs, twistAxis) < 0f)
		{
			num2 = 0f - num2;
		}
		float angle = Mathf.Clamp(num2, min, max);
		wasClamped = num2 < min || num2 > max;
		return q * Quaternion.Inverse(rotation) * Quaternion.AngleAxis(angle, twistAxis);
	}

	public static Quaternion SpringQuaternionGet(SpringQuaternion _attributes, Quaternion _targetRotation, float _deltaTime = -1f)
	{
		if (_deltaTime == -1f)
		{
			_deltaTime = Time.deltaTime;
		}
		if (!_attributes.setup)
		{
			_attributes.lastRotation = _targetRotation;
			_attributes.setup = true;
		}
		if (float.IsNaN(_attributes.springVelocity.x))
		{
			_attributes.springVelocity = Vector3.zero;
			_attributes.lastRotation = _targetRotation;
		}
		_targetRotation = Quaternion.RotateTowards(_attributes.lastRotation, _targetRotation, 360f);
		Quaternion quaternion = _targetRotation;
		Quaternion currentX = _attributes.lastRotation * Conjugate(quaternion);
		Vector3 zero = Vector3.zero;
		DampedSpringGeneralSolution(out var _newX, out var _newV, currentX, _attributes.springVelocity - zero, _deltaTime, _attributes.damping, _attributes.speed);
		float magnitude = _newV.magnitude;
		if (magnitude * Time.deltaTime > MathF.PI)
		{
			_newV *= MathF.PI / magnitude;
		}
		_attributes.springVelocity = _newV + zero;
		_attributes.lastRotation = _newX * quaternion;
		if (_attributes.clamp && Quaternion.Angle(_attributes.lastRotation, _targetRotation) > _attributes.maxAngle)
		{
			_attributes.lastRotation = Quaternion.RotateTowards(_targetRotation, _attributes.lastRotation, _attributes.maxAngle);
		}
		if (_attributes.clampAdvanced)
		{
			Quaternion quaternion2 = Quaternion.Inverse(_targetRotation) * _attributes.lastRotation;
			bool wasClamped = false;
			bool wasClamped2 = false;
			bool wasClamped3 = false;
			if (_attributes.clampX)
			{
				quaternion2 = ClampTwist(quaternion2, Vector3.right, _attributes.minAngleX, _attributes.maxAngleX, out wasClamped);
			}
			if (_attributes.clampY)
			{
				quaternion2 = ClampTwist(quaternion2, Vector3.up, _attributes.minAngleY, _attributes.maxAngleY, out wasClamped2);
			}
			if (_attributes.clampZ)
			{
				quaternion2 = ClampTwist(quaternion2, Vector3.forward, _attributes.minAngleZ, _attributes.maxAngleZ, out wasClamped3);
			}
			_attributes.lastRotation = _targetRotation * quaternion2;
			if (_attributes.bounce > 0f)
			{
				if (wasClamped)
				{
					BounceAxis(Vector3.right, _targetRotation, _attributes);
				}
				if (wasClamped2)
				{
					BounceAxis(Vector3.up, _targetRotation, _attributes);
				}
				if (wasClamped3)
				{
					BounceAxis(Vector3.forward, _targetRotation, _attributes);
				}
			}
		}
		return _attributes.lastRotation;
	}

	public static float SpringFloatGet(SpringFloat _attributes, float _targetFloat, float _deltaTime = -1f)
	{
		if (_deltaTime == -1f)
		{
			_deltaTime = Time.deltaTime;
		}
		float currentX = _attributes.lastPosition - _targetFloat;
		DampedSpringGeneralSolution(out var _newX, out var _newV, currentX, _attributes.springVelocity, _deltaTime, _attributes.damping, _attributes.speed);
		float num = _newX;
		_attributes.springVelocity = _newV;
		_attributes.lastPosition = _targetFloat + num;
		if (_attributes.clamp)
		{
			float lastPosition = _attributes.lastPosition;
			_attributes.lastPosition = Mathf.Clamp(_attributes.lastPosition, _attributes.min, _attributes.max);
			if (lastPosition != _attributes.lastPosition)
			{
				_attributes.springVelocity *= -1f;
			}
		}
		return _attributes.lastPosition;
	}

	public static Vector3 SpringVector3Get(SpringVector3 _attributes, Vector3 _targetPosition, float _deltaTime = -1f)
	{
		if (_deltaTime == -1f)
		{
			_deltaTime = Time.deltaTime;
		}
		Vector3 vector = _attributes.lastPosition - _targetPosition;
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < 3; i++)
		{
			DampedSpringGeneralSolution(out var _newX, out var _newV, vector[i], _attributes.springVelocity[i], _deltaTime, _attributes.damping, _attributes.speed);
			zero[i] = _newX;
			_attributes.springVelocity[i] = _newV;
		}
		_attributes.lastPosition = _targetPosition + zero;
		if (_attributes.clamp && Vector3.Distance(_attributes.lastPosition, _targetPosition) > _attributes.maxDistance)
		{
			_attributes.lastPosition = _targetPosition + (_attributes.lastPosition - _targetPosition).normalized * _attributes.maxDistance;
		}
		return _targetPosition + zero;
	}

	public static void DampedSpringGeneralSolution(out float _newX, out float _newV, float _currentX, float _currentV, float _time, float _criticality, float _naturalFrequency)
	{
		if (_criticality < 0f)
		{
			_criticality = 0f;
		}
		if (_naturalFrequency <= 0f)
		{
			_naturalFrequency = 1f;
		}
		if (_criticality == 1f)
		{
			float num = _naturalFrequency * _time;
			float num2 = Mathf.Exp(0f - num);
			float num3 = _currentV + _naturalFrequency * _currentX;
			_newX = num2 * (_currentX + num3 * _time);
			_newV = num2 * (num3 * (1f - num) - _naturalFrequency * _currentX);
		}
		else if (_criticality < 1f)
		{
			float num4 = _naturalFrequency * Mathf.Sqrt(1f - _criticality * _criticality);
			float num5 = _criticality * _naturalFrequency;
			float num6 = 1f / num4 * (num5 * _currentX + _currentV);
			float num7 = Mathf.Exp((0f - num5) * _time);
			float f = num4 * _time;
			float num8 = Mathf.Cos(f);
			float num9 = Mathf.Sin(f);
			_newX = num7 * (_currentX * num8 + num6 * num9);
			_newV = num7 * (num8 * (num6 * num4 - num5 * _currentX) - num9 * (_currentX * num4 + num6 * num5));
		}
		else
		{
			float num10 = Mathf.Sqrt(_criticality * _criticality - 1f);
			float num11 = _naturalFrequency * (num10 - _criticality);
			float num12 = (0f - _naturalFrequency) * (num10 + _criticality);
			float num13 = (num11 * _currentX - _currentV) / (num11 - num12);
			float num14 = _currentX - num13;
			float num15 = Mathf.Exp(num11 * _time);
			float num16 = Mathf.Exp(num12 * _time);
			float num17 = num14 * num15;
			float num18 = num13 * num16;
			_newX = num17 + num18;
			_newV = num11 * num17 + num12 * num18;
		}
	}

	public static void DampedSpringGeneralSolution(out Quaternion _newX, out Vector3 _newV, Quaternion _currentX, Vector3 _currentV, float _time, float _criticality, float _naturalFrequency)
	{
		if (_criticality < 0f)
		{
			_criticality = 0f;
		}
		if (_naturalFrequency <= 0f)
		{
			_naturalFrequency = 1f;
		}
		if (_criticality == 1f)
		{
			float num = _naturalFrequency * _time;
			float num2 = Mathf.Exp(0f - num);
			Vector3 vector = _currentV + ToAngularVelocity(_currentX, 1f / _naturalFrequency);
			_newX = QuaternionScale(ToQuaternionFromAngularVelocityAndTime(vector, _time) * _currentX, num2);
			_newV = num2 * (vector * (1f - num) - ToAngularVelocity(_currentX, 1f / _naturalFrequency));
		}
		else if (_criticality < 1f)
		{
			float num3 = _naturalFrequency * Mathf.Sqrt(1f - _criticality * _criticality);
			float num4 = _criticality * _naturalFrequency;
			Vector3 vector2 = 1f / num3 * (ToAngularVelocity(_currentX, 1f / num4) + _currentV);
			float num5 = Mathf.Exp((0f - num4) * _time);
			float f = num3 * _time;
			float num6 = Mathf.Cos(f);
			float num7 = Mathf.Sin(f);
			_newX = QuaternionScale(ToQuaternionFromAngularVelocityAndTime(vector2, num7) * QuaternionScale(_currentX, num6), num5);
			_newV = num5 * (num6 * (vector2 * num3 - ToAngularVelocity(_currentX, 1f / num4)) - num7 * (ToAngularVelocity(_currentX, 1f / num3) + vector2 * num4));
		}
		else
		{
			float num8 = Mathf.Sqrt(_criticality * _criticality - 1f);
			float num9 = _naturalFrequency * (num8 - _criticality);
			float num10 = (0f - _naturalFrequency) * (num8 + _criticality);
			Vector3 vector3 = (ToAngularVelocity(_currentX, 1f / num9) - _currentV) / (num9 - num10);
			Quaternion quaternion = _currentX * Conjugate(ToQuaternionFromAngularVelocityAndTime(vector3, 1f));
			float num11 = Mathf.Exp(num9 * _time);
			float num12 = Mathf.Exp(num10 * _time);
			Quaternion quaternion2 = QuaternionScale(quaternion, num11);
			Vector3 vector4 = ToAngularVelocity(quaternion, 1f / num11);
			Vector3 vector5 = vector3 * num12;
			Quaternion quaternion3 = ToQuaternionFromAngularVelocityAndTime(vector3, num12);
			_newX = quaternion3 * quaternion2;
			_newV = num9 * vector4 + num10 * vector5;
		}
	}

	public static Vector3 ToAngularVelocity(Quaternion _dQ, float _dT)
	{
		ToAngleAndAxis(out var _angleRadians, out var _axis, _dQ);
		return _angleRadians / _dT * _axis;
	}

	public static void ToAngleAndAxis(out float _angleRadians, out Vector3 _axis, Quaternion _Q)
	{
		float num = Mathf.Sqrt(Quaternion.Dot(_Q, _Q));
		_Q.x /= num;
		_Q.y /= num;
		_Q.z /= num;
		_Q.w /= num;
		_axis = new Vector3(_Q.x, _Q.y, _Q.z);
		float magnitude = _axis.magnitude;
		if (Mathf.Abs(_Q.w) > 0.99f)
		{
			_angleRadians = 2f * Mathf.Asin(magnitude);
			if (magnitude == 0f)
			{
				_axis = new Vector3(1f, 0f, 0f);
			}
			else
			{
				_axis /= magnitude;
			}
		}
		else
		{
			_angleRadians = 2f * Mathf.Acos(_Q.w);
			_axis /= magnitude;
		}
	}

	public static Quaternion Conjugate(Quaternion q)
	{
		return new Quaternion(0f - q.x, 0f - q.y, 0f - q.z, q.w);
	}

	public static Quaternion QuaternionScale(Quaternion _Q, float _power)
	{
		ToAngleAndAxis(out var _angleRadians, out var _axis, _Q);
		return ToQuaternion(_angleRadians * _power, _axis);
	}

	public static Quaternion ToQuaternion(float _angleRadians, Vector3 _axis)
	{
		Vector3 normalized = _axis.normalized;
		float num = Mathf.Sin(_angleRadians * 0.5f);
		return new Quaternion(normalized.x * num, normalized.y * num, normalized.z * num, Mathf.Cos(_angleRadians * 0.5f));
	}

	public static Quaternion ToQuaternionFromAngularVelocityAndTime(Vector3 _omega, float _time)
	{
		float num = _omega.magnitude * _time;
		if (Mathf.Abs(num) > 1E-15f)
		{
			Vector3 normalized = _omega.normalized;
			float num2 = Mathf.Sin(num * 0.5f);
			return new Quaternion(normalized.x * num2, normalized.y * num2, normalized.z * num2, Mathf.Cos(num * 0.5f));
		}
		return Quaternion.identity;
	}

	public static void BounceAxis(Vector3 localAxis, Quaternion _targetRotation, SpringQuaternion _attributes)
	{
		Vector3 vector = _targetRotation * localAxis;
		float num = Vector3.Dot(_attributes.springVelocity, vector);
		_attributes.springVelocity -= (1f + _attributes.bounce) * num * vector;
	}

	public static void Log(object message, GameObject gameObject, Color? color = null)
	{
		StackFrame frame = new StackTrace(1, fNeedFileInfo: true).GetFrame(0);
		MethodBase method = frame.GetMethod();
		int fileLineNumber = frame.GetFileLineNumber();
		string text = ColorUtility.ToHtmlStringRGB(color ?? Color.white);
		UnityEngine.Debug.Log($"{method.DeclaringType.Name}: {fileLineNumber} <color=#{text}>[{message}]</color>", gameObject);
	}

	public static Vector3 CalculateBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
	{
		return Mathf.Pow(1f - t, 2f) * p0 + 2f * (1f - t) * t * p1 + Mathf.Pow(t, 2f) * p2;
	}

	public static void DoNotLookEffect(GameObject _gameObject, bool _vignette = true, bool _zoom = true, bool _saturation = true, bool _contrast = true, bool _shake = true, bool _glitch = true)
	{
		float speedIn = 3f;
		float speedOut = 1f;
		if (_vignette)
		{
			PostProcessing.Instance.VignetteOverride(new Color(0.16f, 0.2f, 0.26f), 0.5f, 1f, speedIn, speedOut, 0.1f, _gameObject);
		}
		if (_zoom)
		{
			CameraZoom.Instance.OverrideZoomSet(65f, 0.1f, speedIn, speedOut, _gameObject, 150);
		}
		if (_saturation)
		{
			PostProcessing.Instance.SaturationOverride(-25f, speedIn, speedOut, 0.1f, _gameObject);
		}
		if (_contrast)
		{
			PostProcessing.Instance.ContrastOverride(10f, speedIn, speedOut, 0.1f, _gameObject);
		}
		if (_shake)
		{
			GameDirector.instance.CameraImpact.Shake(15f * Time.deltaTime, 0.1f);
			GameDirector.instance.CameraShake.Shake(15f * Time.deltaTime, 1f);
		}
		if (_glitch)
		{
			CameraGlitch.Instance.DoNotLookEffectSet();
		}
	}

	public static bool BlindingLightBloomEffect(bool _blindingPrevious, Transform _source, GameObject _obj, float _maxDistance = 6f, bool _lineOfSight = true)
	{
		if (!PerSecond(30f, _obj))
		{
			return _blindingPrevious;
		}
		if (Photosensitivity())
		{
			return false;
		}
		if ((_source.position - PlayerController.instance.playerAvatarScript.transform.position).sqrMagnitude > _maxDistance * _maxDistance)
		{
			return false;
		}
		if (OnScreen(_source.position, 0f, 0.333f))
		{
			Vector3 vector = CameraUtils.Instance.MainCamera.WorldToScreenPoint(_source.position);
			vector.x *= (float)Screen.width / RenderTextureMain.instance.textureWidth;
			vector.y *= (float)Screen.height / RenderTextureMain.instance.textureHeight;
			float num = Vector2.Distance(b: new Vector2((float)Screen.width * 0.5f, (float)Screen.height * 0.5f), a: new Vector2(vector.x, vector.y));
			float num2 = Mathf.Sqrt((float)Screen.width * 0.5f * ((float)Screen.width * 0.5f) + (float)Screen.height * 0.5f * ((float)Screen.height * 0.5f));
			float num3 = Mathf.Clamp01(1f - num / num2);
			if (num3 <= 0f)
			{
				return false;
			}
			float num4 = Vector3.Distance(CameraUtils.Instance.MainCamera.transform.position, _source.position);
			float num5 = Mathf.Clamp01(1f - (num4 - 1f) / 10f);
			if (num5 <= 0f)
			{
				return false;
			}
			Vector3 normalized = (CameraUtils.Instance.MainCamera.transform.position - _source.position).normalized;
			float value = Vector3.Dot(_source.forward, normalized);
			float num6 = Mathf.Clamp01(Mathf.InverseLerp(0.8f, 1f, value));
			if (num6 <= 0f)
			{
				return false;
			}
			if (_lineOfSight)
			{
				float t = num3 * num5 * num6;
				float intensity = Mathf.Lerp(10f, 30f, t);
				float threshold = Mathf.Lerp(0.9f, 0.15f, t);
				PostProcessing.Instance.BloomOverride(intensity, threshold, 20f, 10f, 0.1f, _obj);
			}
			return true;
		}
		return false;
	}

	public static void CameraOverrideStopAim()
	{
		CameraAim.Instance.OverrideAimStop();
	}

	public static ExtractionPoint ExtractionPointGetNearest(Vector3 position)
	{
		ExtractionPoint result = null;
		float num = float.PositiveInfinity;
		foreach (GameObject extractionPoint in RoundDirector.instance.extractionPointList)
		{
			float num2 = Vector3.Distance(position, extractionPoint.transform.position);
			if (num2 < num)
			{
				num = num2;
				result = extractionPoint.GetComponent<ExtractionPoint>();
			}
		}
		return result;
	}

	public static ExtractionPoint ExtractionPointGetNearestNotActivated(Vector3 position)
	{
		ExtractionPoint result = null;
		float num = float.PositiveInfinity;
		foreach (GameObject extractionPoint in RoundDirector.instance.extractionPointList)
		{
			if (extractionPoint.GetComponent<ExtractionPoint>().currentState == ExtractionPoint.State.Idle)
			{
				float num2 = Vector3.Distance(position, extractionPoint.transform.position);
				if (num2 < num)
				{
					num = num2;
					result = extractionPoint.GetComponent<ExtractionPoint>();
				}
			}
		}
		return result;
	}

	public static float Remap(float origFrom, float origTo, float targetFrom, float targetTo, float value)
	{
		float t = Mathf.InverseLerp(origFrom, origTo, value);
		return Mathf.Lerp(targetFrom, targetTo, t);
	}

	public static void GamepadRumbleOverride(float _strength, float _time)
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleOverride(_strength, _time);
		}
	}

	public static void GamepadRumbleThockLetterTap()
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleThock(InputManager.RumbleThockType.LetterTap);
		}
	}

	public static void GamepadRumbleThockConfirmTap()
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleThock(InputManager.RumbleThockType.ConfirmTap);
		}
	}

	public static void GamepadRumbleThockDeny()
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleThock(InputManager.RumbleThockType.Deny);
		}
	}

	public static void GamepadRumbleThockBigButton()
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleThock(InputManager.RumbleThockType.BigButton);
		}
	}

	public static void GamepadRumbleThockMenuDown()
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleThock(InputManager.RumbleThockType.MenuDown);
		}
	}

	public static void GamepadRumbleThockMenuUp()
	{
		if ((bool)InputManager.instance)
		{
			InputManager.instance.GamepadRumbleThock(InputManager.RumbleThockType.MenuUp);
		}
	}

	public static InputModes InputMode()
	{
		return InputManager.instance.CurrentMode;
	}

	public static Vector2 InputUINavigate()
	{
		return InputManager.instance.GetUINavigate();
	}

	public static bool InputUIClick()
	{
		if (!NoExternalTextInputActive() || InputManager.instance.externalTextInputActivePrevFrame)
		{
			return false;
		}
		if (!InputDown(InputKey.UIClick))
		{
			return false;
		}
		if (!InputManager.instance.IsUIClickFromKeyboardThisFrame())
		{
			return true;
		}
		if (!NoTextInputsActive() || InputManager.instance.textInputsActivePrevFrame)
		{
			return false;
		}
		if ((bool)MenuManager.instance)
		{
			return MenuManager.instance.isKeyboardNavigating;
		}
		return false;
	}

	public static bool InputDown(InputKey key)
	{
		if (Application.isEditor && (key == InputKey.Back || key == InputKey.Menu) && InputMode() == InputModes.MouseAndKeyboard)
		{
			if (InputManager.instance.KeyDown(InputKey.BackEditor))
			{
				return true;
			}
			if (InputManager.instance.IsActionTriggeredByEscapeThisFrame(key))
			{
				return false;
			}
		}
		return InputManager.instance.KeyDown(key);
	}

	public static bool InputUp(InputKey key)
	{
		return InputManager.instance.KeyUp(key);
	}

	public static bool InputHold(InputKey key)
	{
		return InputManager.instance.KeyHold(key);
	}

	public static Vector2 InputMousePosition()
	{
		return InputManager.instance.GetMousePosition();
	}

	public static Vector2 InputMovement()
	{
		return InputManager.instance.GetMovement();
	}

	public static float InputMovementX()
	{
		return InputManager.instance.GetMovementX();
	}

	public static float InputMovementY()
	{
		return InputManager.instance.GetMovementY();
	}

	public static float InputScrollY()
	{
		return InputManager.instance.GetScrollY();
	}

	public static float InputMouseX()
	{
		return InputManager.instance.GetMouseX();
	}

	public static float InputMouseY()
	{
		return InputManager.instance.GetMouseY();
	}

	public static void InputDisableMovement()
	{
		InputManager.instance.DisableMovement();
	}

	public static void InputDisableAiming()
	{
		InputManager.instance.DisableAiming();
	}

	public static bool NoTextInputsActive()
	{
		if ((!ChatManager.instance || !ChatManager.instance.StateIsActive()) && (!MenuManager.instance || !MenuManager.instance.textInputActive))
		{
			if ((bool)DebugConsoleUI.instance)
			{
				return !DebugConsoleUI.instance.chatActive;
			}
			return true;
		}
		return false;
	}

	public static bool NoExternalTextInputActive()
	{
		if (!ChatManager.instance || !ChatManager.instance.StateIsActive())
		{
			if ((bool)DebugConsoleUI.instance)
			{
				return !DebugConsoleUI.instance.chatActive;
			}
			return true;
		}
		return false;
	}

	public static void OpenFile(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return;
		}
		path = Path.GetFullPath(path);
		if (!Directory.Exists(path) && !File.Exists(path))
		{
			return;
		}
		try
		{
			Application.OpenURL("file:///" + path.Replace("\\", "/"));
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogError("Failed to open file: " + ex);
		}
	}

	public static List<int> DeleteDirectoriesRecursive(string path)
	{
		int num = 0;
		int num2 = 0;
		if (!Directory.Exists(path))
		{
			return new List<int> { num, num2 };
		}
		string[] files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
		foreach (string text in files)
		{
			num2++;
			try
			{
				File.Delete(text);
				num++;
			}
			catch (Exception ex)
			{
				UnityEngine.Debug.LogWarning("Could not delete file " + text + ": " + ex.Message);
			}
		}
		foreach (string item in from text2 in Directory.GetDirectories(path, "*", SearchOption.AllDirectories)
			orderby text2.Length descending
			select text2)
		{
			num2++;
			try
			{
				Directory.Delete(item, recursive: false);
				num++;
			}
			catch (Exception ex2)
			{
				UnityEngine.Debug.LogWarning("Could not delete dir " + item + ": " + ex2.Message);
			}
		}
		num2++;
		try
		{
			Directory.Delete(path, recursive: false);
			num++;
		}
		catch (Exception ex3)
		{
			UnityEngine.Debug.LogWarning("Could not delete root dir " + path + ": " + ex3.Message);
		}
		return new List<int> { num, num2 };
	}

	public static int GetBackupNumber(string _fileName)
	{
		Match match = Regex.Match(_fileName, "_BACKUP(\\d+)(?:\\.es3)?$");
		if (!match.Success)
		{
			return 0;
		}
		return int.Parse(match.Groups[1].Value);
	}

	public static void DeleteFileSafe(string _path)
	{
		try
		{
			File.Delete(_path);
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("Could not delete " + _path + ": " + ex.Message);
		}
	}

	public static bool GetRoomVolumeAtPosition(Vector3 worldPosition, out RoomVolume room, out Vector3 localPosition)
	{
		room = null;
		localPosition = default;
		RoomVolume roomVolume = null;
		Collider[] array = Physics.OverlapSphere(worldPosition, 0.1f, LayerMask.GetMask("RoomVolume"), QueryTriggerInteraction.Collide);
		if (array != null && array.Length != 0)
		{
			Collider[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				RoomVolume componentInParent = array2[i].GetComponentInParent<RoomVolume>();
				if ((bool)componentInParent)
				{
					roomVolume = componentInParent;
					break;
				}
			}
		}
		if (!roomVolume)
		{
			return false;
		}
		room = roomVolume;
		Transform transform = (room.Module ? room.Module.transform : room.transform);
		localPosition = transform.InverseTransformPoint(worldPosition);
		return true;
	}

	public static bool GetModuleAtPosition(Vector3 worldPosition, out Module module, out Vector3 localPosition)
	{
		module = null;
		localPosition = default;
		if ((bool)LevelGenerator.Instance && LevelGenerator.Instance.TryGetModuleAtPosition(worldPosition, out var _module))
		{
			module = _module;
			localPosition = module.transform.InverseTransformPoint(worldPosition);
			return true;
		}
		Module module2 = null;
		Collider[] array = Physics.OverlapSphere(worldPosition, 0.5f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Collide);
		if (array != null && array.Length != 0)
		{
			Collider[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				Module componentInParent = array2[i].GetComponentInParent<Module>();
				if ((bool)componentInParent)
				{
					module2 = componentInParent;
					break;
				}
			}
		}
		if (!module2)
		{
			return false;
		}
		module = module2;
		localPosition = module.transform.InverseTransformPoint(worldPosition);
		return true;
	}

	public static string ModuleNameGet(Transform _transform)
	{
		if (!_transform)
		{
			return "no module";
		}
		Module componentInParent = _transform.GetComponentInParent<Module>();
		if ((bool)componentInParent)
		{
			return ModuleNameClean(componentInParent);
		}
		return ModuleNameGet(_transform.position);
	}

	public static string ModuleNameGet(Vector3 _position)
	{
		if (GetModuleAtPosition(_position, out var module, out var _))
		{
			return ModuleNameClean(module);
		}
		return "no module";
	}

	private static string ModuleNameClean(Module _module)
	{
		return _module.name.Replace("(Clone)", "");
	}

	public static void PhysFollowPoint(Rigidbody rb, Vector3 targetPos, float spring, float damping, float maxSpeed = float.PositiveInfinity, float maxAccel = float.PositiveInfinity, float stopDistance = 0f)
	{
		if (!rb || rb.isKinematic)
		{
			return;
		}
		float fixedDeltaTime = Time.fixedDeltaTime;
		if (fixedDeltaTime <= 0f || rb == null)
		{
			return;
		}
		Vector3 vector = targetPos - rb.position;
		if (stopDistance > 0f && vector.sqrMagnitude <= stopDistance * stopDistance)
		{
			rb.linearVelocity *= Mathf.Clamp01(1f - damping * fixedDeltaTime);
			return;
		}
		Vector3 vector2 = vector * spring - rb.linearVelocity * damping;
		if (maxAccel < float.PositiveInfinity)
		{
			vector2 = Vector3.ClampMagnitude(vector2, maxAccel);
		}
		Vector3 vector3 = rb.linearVelocity + vector2 * fixedDeltaTime;
		if (maxSpeed < float.PositiveInfinity)
		{
			vector3 = Vector3.ClampMagnitude(vector3, maxSpeed);
		}
		rb.linearVelocity = vector3;
	}

	public static void PhysFollowRotationTorque(Rigidbody rb, Quaternion targetRotation, float torqueSpring, float torqueDamping, float maxAngularAccel = float.PositiveInfinity, float maxAngularSpeed = 20f, float stopAngleDeg = 0f)
	{
		if (!rb || rb.isKinematic)
		{
			return;
		}
		if (maxAngularSpeed > 0f)
		{
			rb.maxAngularVelocity = Mathf.Max(rb.maxAngularVelocity, maxAngularSpeed);
		}
		Quaternion quaternion = targetRotation * Quaternion.Inverse(rb.rotation);
		quaternion.Normalize();
		if (quaternion.w < 0f)
		{
			quaternion.x = 0f - quaternion.x;
			quaternion.y = 0f - quaternion.y;
			quaternion.z = 0f - quaternion.z;
			quaternion.w = 0f - quaternion.w;
		}
		quaternion.ToAngleAxis(out var angle, out var axis);
		if (axis.sqrMagnitude < 1E-12f)
		{
			return;
		}
		if (angle > 180f)
		{
			angle -= 360f;
		}
		if (stopAngleDeg > 0f && Mathf.Abs(angle) <= stopAngleDeg)
		{
			float fixedDeltaTime = Time.fixedDeltaTime;
			rb.angularVelocity *= Mathf.Clamp01(1f - torqueDamping * fixedDeltaTime);
			return;
		}
		float num = angle * (MathF.PI / 180f);
		Vector3 vector = axis.normalized * num * torqueSpring - rb.angularVelocity * torqueDamping;
		if (maxAngularAccel < float.PositiveInfinity)
		{
			vector = Vector3.ClampMagnitude(vector, maxAngularAccel);
		}
		rb.AddTorque(vector, ForceMode.Acceleration);
	}

	public static bool IsCurrentLevel(Level level, Level level2)
	{
		if (!level)
		{
			level = RunManager.instance?.levelCurrent;
		}
		if ((bool)level)
		{
			return level == level2;
		}
		return false;
	}

	public static bool IsLevelShop(Level _level)
	{
		foreach (Level item in RunManager.instance.levelShop)
		{
			if (_level == item)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsLevelArena(Level _level)
	{
		foreach (Level item in RunManager.instance.levelArena)
		{
			if (_level == item)
			{
				return true;
			}
		}
		return false;
	}

	public static void SplashScreenCompleted()
	{
		if ((bool)DataDirector.instance && DataDirector.instance.settingsLoaded)
		{
			int num = DataDirector.instance.SettingValueFetch(DataDirector.Setting.SplashScreenCount);
			if (num == 0)
			{
				DataDirector.instance.SettingValueSet(DataDirector.Setting.ItemUnequipAutoHold, 0);
			}
			if ((bool)RunManager.instance && num != RunManager.instance.splashScreenLatestVersion)
			{
				UnityEngine.Debug.Log($"[Splash Screen] Version changed from {num} to {RunManager.instance.splashScreenLatestVersion}");
				DataDirector.instance.SettingValueSet(DataDirector.Setting.SplashScreenCount, RunManager.instance.splashScreenLatestVersion);
				DataDirector.instance.SaveSettings();
			}
		}
	}

	public static void SplashScreenSkip(bool forceSkip = false)
	{
		if (!DataDirector.instance || !DataDirector.instance.settingsLoaded)
		{
			return;
		}
		int num = DataDirector.instance.SettingValueFetch(DataDirector.Setting.SplashScreenCount);
		if (!RunManager.instance || num < RunManager.instance.splashScreenLatestVersion)
		{
			return;
		}
		bool flag = forceSkip;
		if ((bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable && (DebugComputerCheck.instance.DisableSplashScreen || DebugComputerCheck.instance.Mode != DebugComputerCheck.StartMode.Normal))
		{
			flag = true;
		}
		if (!flag)
		{
			return;
		}
		SplashScreenCompleted();
		RunManager.instance.levelCurrent = RunManager.instance.levelMainMenu;
		if ((bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable)
		{
			switch (DebugComputerCheck.instance.Mode)
			{
			case DebugComputerCheck.StartMode.SinglePlayer:
				RunManager.instance.localSingleplayerTest = true;
				break;
			case DebugComputerCheck.StartMode.Multiplayer:
				RunManager.instance.localMultiplayerTest = true;
				break;
			}
		}
		UnityEngine.Debug.Log("[Splash Screen] Automatically Skipped");
	}

	public static bool IsMainEditor()
	{
		return true;
	}

	public static string ParseSemanticVersion(string input)
	{
		string text = input.TrimStart('v');
		string[] array = text.Split('_');
		if (array.Length > 2)
		{
			return text;
		}
		string[] array2 = array[0].Split('.');
		if (array2.Length < 3)
		{
			return text;
		}
		string text2;
		if (array.Length == 2)
		{
			text2 = array[1];
		}
		else
		{
			if (array2.Length < 4)
			{
				return text;
			}
			text2 = "rc";
		}
		try
		{
			string text3 = array2[0];
			string text4 = array2[1];
			string text5 = array2[2];
			string text6 = ((array2.Length >= 4) ? array2[3] : "0");
			return text3 + "." + text4 + "." + text5 + "-" + text2 + "." + text6;
		}
		catch
		{
			return text;
		}
	}

	public static void DrawLine(Vector3 p1, Vector3 p2, float thickness)
	{
		Gizmos.DrawLine(p1, p2);
	}

	public static void SetCurrentRoomProperty(string _key, object _value)
	{
		if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.IsMasterClient)
		{
			Hashtable hashtable = new Hashtable();
			hashtable[_key] = _value;
			PhotonNetwork.CurrentRoom.SetCustomProperties(hashtable);
		}
	}

	private static Sprite SpriteFromBytes(byte[] imageBytes)
	{
		if (imageBytes.Length == 0)
		{
			return null;
		}
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		if (!texture2D.LoadImage(imageBytes, markNonReadable: false))
		{
			UnityEngine.Object.Destroy(texture2D);
			return null;
		}
		texture2D.Compress(highQuality: false);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
	}

	public static Sprite LoadSpriteFromFile(string path)
	{
		if (string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return null;
		}
		return SpriteFromBytes(File.ReadAllBytes(path));
	}

	public static async Task<Sprite> LoadSpriteFromFileAsync(string path)
	{
		if (string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return null;
		}
		return SpriteFromBytes(await File.ReadAllBytesAsync(path));
	}

	public static string GetCommandLineArg(string key)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		for (int i = 0; i < commandLineArgs.Length - 1; i++)
		{
			if (commandLineArgs[i].Equals(key, StringComparison.OrdinalIgnoreCase))
			{
				return commandLineArgs[i + 1];
			}
		}
		return null;
	}

	public static void PlayerCausingRuckus(PlayerAvatar _player)
	{
		if (RunIsShop() && !(Time.time - playerCausingRuckusLastTime < 2f))
		{
			playerCausingRuckusLastTime = Time.time;
			if (IsMasterClientOrSingleplayer())
			{
				PlayerCausingRuckusHost(_player);
				return;
			}
			PunManager.instance.photonView.RPC("PlayerCausingRuckusRPC", RpcTarget.MasterClient, _player.photonView.ViewID);
		}
	}

	public static void PlayerCausingRuckusHost(PlayerAvatar _player)
	{
		if (RunIsShop() && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.ShootAtPlayer(_player);
		}
	}

	public static void PlayerDamagingPlayer(PlayerAvatar _attacker, PlayerAvatar _victim, int _damage, bool _tumbled, bool _killed, bool _forceRuckus = false)
	{
		if (RunIsShop() && (bool)_attacker && (bool)_victim && !(_attacker == _victim))
		{
			if (IsMasterClientOrSingleplayer())
			{
				PlayerDamagingPlayerHost(_attacker, _victim, _damage, _tumbled, _killed, _forceRuckus);
				return;
			}
			PunManager.instance.photonView.RPC("PlayerDamagingPlayerRPC", RpcTarget.MasterClient, _attacker.photonView.ViewID, _victim.photonView.ViewID, _damage, _tumbled, _killed, _forceRuckus);
		}
	}

	public static void PlayerDamagingPlayerHost(PlayerAvatar _attacker, PlayerAvatar _victim, int _damage, bool _tumbled, bool _killed, bool _forceRuckus = false)
	{
		if (RunIsShop() && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerDamagedPlayer(_attacker, _victim, _damage, _tumbled, _killed, _forceRuckus);
		}
	}

	public static void PlayerCarryThrust(PlayerAvatar _carrier, PlayerAvatar _victim)
	{
		if (RunIsShop() && (bool)_carrier && (bool)_victim && !(_carrier == _victim))
		{
			if (IsMasterClientOrSingleplayer())
			{
				PlayerCarryThrustHost(_carrier, _victim);
				return;
			}
			PunManager.instance.photonView.RPC("PlayerCarryThrustRPC", RpcTarget.MasterClient, _carrier.photonView.ViewID, _victim.photonView.ViewID);
		}
	}

	public static void PlayerCarryThrustHost(PlayerAvatar _carrier, PlayerAvatar _victim)
	{
		if (RunIsShop() && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerCarryThrust(_carrier, _victim);
		}
	}

	public static void PlayerShopKeeperShotGunHost(PlayerAvatar _shooter)
	{
		if (RunIsShop() && (bool)_shooter && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerShotGun(_shooter);
		}
	}

	public static void PlayerShopKeeperExplosiveHost(PlayerAvatar _player)
	{
		if (RunIsShop() && (bool)_player && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerActivatedExplosive(_player);
		}
	}

	public static void PlayerShopKeeperMineActivatedHost(PlayerAvatar _player)
	{
		if (RunIsShop() && (bool)_player && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerActivatedMine(_player);
		}
	}

	public static void PlayerShopKeeperExplosionDetonatedHost(PlayerAvatar _player)
	{
		if (RunIsShop() && (bool)_player && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerExplosiveDetonated(_player);
		}
	}

	public static void PlayerShopKeeperStaffCastHost(PlayerAvatar _player)
	{
		if (RunIsShop() && (bool)_player && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerStaffCast(_player);
		}
	}

	public static void PlayerShopKeeperMeleePhysHitHost(PlayerAvatar _player)
	{
		if (RunIsShop() && (bool)_player && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerMeleeHitPhysObject(_player);
		}
	}

	public static void PlayerShopKeeperDriftingHost(PlayerAvatar _driver)
	{
		if (RunIsShop() && (bool)_driver && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerDriftingTick(_driver);
		}
	}

	public static void PlayerShopKeeperLaserTickHost(PlayerAvatar _player)
	{
		if (RunIsShop() && (bool)_player && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerLaserTick(_player);
		}
	}

	public static void PlayerShopKeeperPhysObjectHitPlayerHost(PlayerAvatar _attacker, PlayerAvatar _victim, int _damage, bool _killed)
	{
		if (RunIsShop() && (bool)_attacker && (bool)_victim && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerPhysObjectHitPlayer(_attacker, _victim, _damage, _killed);
		}
	}

	public static void PlayerVehicleImpactHitPlayerHost(PlayerAvatar _driver, PlayerAvatar _victim)
	{
		if (RunIsShop() && (bool)_driver && (bool)_victim && (bool)ShopKeeper.instance)
		{
			ShopKeeper.instance.PlayerVehicleImpactHitPlayer(_driver, _victim);
		}
	}

	public static Module.Type GetModuleTypeFromName(string moduleName)
	{
		if (string.IsNullOrEmpty(moduleName))
		{
			return Module.Type.Normal;
		}
		string[] array = moduleName.ToLower().Split(" - ");
		if (array.Length <= 2)
		{
			return Module.Type.Normal;
		}
		return array[2] switch
		{
			"de" => Module.Type.DeadEnd, 
			"e" => Module.Type.Extraction, 
			"m" => Module.Type.Mega, 
			"p" => Module.Type.Passage, 
			"s" => Module.Type.Special, 
			_ => Module.Type.Normal, 
		};
	}

	public static Level GetModuleLevelFromName(string moduleName)
	{
		if (string.IsNullOrEmpty(moduleName))
		{
			return null;
		}
		string[] parts = moduleName.ToLower().Split(" - ");
		if (parts.Length <= 1)
		{
			return null;
		}
		if (!RunManager.instance)
		{
			return null;
		}
		switch (parts[1])
		{
		case "lobby":
			return RunManager.instance.levelLobby;
		case "lobby menu":
			return RunManager.instance.levelLobbyMenu;
		case "main menu":
			return RunManager.instance.levelMainMenu;
		case "recording":
			return RunManager.instance.levelRecording;
		case "splash screen":
			return RunManager.instance.levelSplashScreen;
		case "tutorial":
			return RunManager.instance.levelTutorial;
		default:
			if (parts[1].Contains("arena"))
			{
				return RunManager.instance.levelArena.FirstOrDefault((Level x) => x.name.ToLower() == "level - " + parts[1]);
			}
			return RunManager.instance.levels.FirstOrDefault((Level x) => x.name.ToLower() == "level - " + parts[1]);
		}
	}
}
