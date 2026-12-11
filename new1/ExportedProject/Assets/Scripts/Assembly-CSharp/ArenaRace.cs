using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ArenaRace : MonoBehaviour
{
	public enum States
	{
		WaitForPlayers = 0,
		Countdown = 1,
		HatchOpen = 2,
		Falling = 3,
		RaceActive = 4,
		Winner = 5,
		EveryoneLoser = 6
	}

	public static ArenaRace instance;

	private PhotonView photonView;

	public LocalizedAsset kingLocalized;

	public LocalizedAsset losersLocalized;

	public LocalizedAsset introLocalized;

	internal States currentState;

	private bool stateStart;

	private float stateTimer;

	[Space(10f)]
	[Header("Track")]
	public List<GameObject> trackSegmentPrefabs;

	public GameObject startingPiecePrefab;

	public Transform trackSpawnOrigin;

	public int trackPieceBuffer = 3;

	public float trackRotationMin = 5f;

	public float trackRotationMax = 25f;

	public int pieceCountdownScalePieceCount = 15;

	public int pieceCountdownScaleEndPieceCount = 100;

	public float pieceCountdownScaleEndMultiplier = 0.75f;

	public float pieceWarningDuration = 3f;

	[Space(10f)]
	[Header("Hatch")]
	public Transform floorDoorTransform;

	public AnimationCurve floorDoorCurve;

	public GameObject pipeLights;

	public Transform arenaStartStuff;

	[Space(10f)]
	[Header("Crown")]
	public Transform crownTransform;

	public ParticleScriptExplosion crownExplosion;

	[Space(10f)]
	[Header("Debug")]
	public bool testTrackPiece;

	public GameObject testTrackPiecePrefab;

	public bool debugSkipIntro;

	public bool debugFreezeCurrentPieceTimer;

	public Sound soundCountdown3;

	public Sound soundCountdown2;

	public Sound soundCountdown1;

	public Sound soundCountdownGo;

	public Sound soundHatchOpen;

	public Sound soundPieceCountdownBeep;

	public Sound soundPiecePlunge;

	public Sound soundPlayerEliminated;

	public Sound soundWinner;

	public Sound soundEveryoneLoser;

	public Sound soundGlobalWarning;

	public Sound soundGlobalGoDown;

	public Sound soundCrownSpawn;

	public Sound soundArenaRaceMusic;

	[Space(10f)]
	[Header("PhysGrabObject Spawning")]
	public List<ArenaRaceSpawnObject> physGrabObjectPrefabs = new List<ArenaRaceSpawnObject>();

	internal List<ItemVehicle> vehicles;

	internal List<ArenaRaceTrackPiece> spawnedTrackPieces = new List<ArenaRaceTrackPiece>();

	private Vector3 nextSpawnPosition;

	private Quaternion nextSpawnRotation;

	private int totalPiecesSpawned;

	internal int totalPiecesDisappeared;

	internal int leadPieceIndex = -1;

	internal Dictionary<ItemVehicle, int> vehicleCurrentPiece;

	private int playersAlive;

	private int playersAlivePrev;

	private int numberOfPlayers;

	private int countdownNumber;

	internal PlayerAvatar winnerPlayer;

	private List<int> shuffledTrackIndices;

	private int shuffledTrackPosition;

	private Dictionary<ValuableVolume.Type, List<PrefabRef>> physGrabObjectsByVolume = new Dictionary<ValuableVolume.Type, List<PrefabRef>>();

	internal Dictionary<PlayerAvatar, int> playerPlacement = new Dictionary<PlayerAvatar, int>();

	private Dictionary<PlayerAvatar, float> playerPlacementCooldown = new Dictionary<PlayerAvatar, float>();

	private float placementUpdateTimer;

	private float placementPeriodicSyncTimer;

	internal List<PlayerAvatar> placementOrder = new List<PlayerAvatar>();

	private List<int> lastSyncedPlacementViewIDs = new List<int>();

	private HashSet<PlayerAvatar> eliminatedPlayers = new HashSet<PlayerAvatar>();

	private float lastPiecePassedTime;

	private float sessionBestPieceTime = float.MaxValue;

	private bool lateStartDone;

	internal Dictionary<PlayerAvatar, ItemVehicle> playerVehicleMap;

	private Vector3 floorDoorStartPos;

	private Vector3 floorDoorEndPos;

	private float floorDoorAnimationProgress;

	internal bool crownActivated;

	private float crownScaleCurrent;

	private float crownScaleVelocity;

	private bool crownChasing;

	private float crownChaseTimer;

	private bool crownExploded;

	private Vector3 crownTargetPosition;

	internal Vector3 crownCurrentPosition;

	private SpringVector3 crownSpring = new SpringVector3
	{
		damping = 0.55f,
		speed = 8f
	};

	private SpringVector3 crownAvoidanceSpring = new SpringVector3
	{
		damping = 0.6f,
		speed = 15f
	};

	private float crownHeightOffset = 6f;

	private float crownRaycastYVelocity;

	private Vector3 crownEndMarkerPosition;

	private Vector3 crownEndMarkerForward;

	private float crownLeadAheadDistance = 12f;

	private float crownMinLeadDistance = 7f;

	private int crownLookAheadPieceMax = 6;

	private float crownVelocityPredictionStrength = 0.5f;

	private Vector3 crownAvoidanceOffset;

	private Vector3 crownDragonflyOffset;

	private float crownDragonflyTimer;

	private Vector3 crownDragonflyTarget;

	private float crownDragonflyStrength = 1.5f;

	private Transform crownWingLeft;

	private Transform crownWingRight;

	private Vector3 crownPreviousPosition;

	private Vector3 crownVelocity;

	private SpringQuaternion crownRotationSpring = new SpringQuaternion
	{
		damping = 0.5f,
		speed = 6f
	};

	private int crownAvoidanceRayCount = 8;

	private float crownAvoidanceRayLength = 4f;

	private float crownAvoidancePushStrength = 3f;

	private bool crownGoingToPieceEnd;

	private int crownLeadVehicleViewID = -1;

	private float crownLeadSyncTimer;

	private Dictionary<int, Vector3> cachedPieceEndPositions = new Dictionary<int, Vector3>();

	private Dictionary<int, Vector3> cachedPieceEndForwards = new Dictionary<int, Vector3>();

	private Light raceLight;

	private float raceLightIntensityTarget;

	private float raceLightIntensityCurrent;

	private bool arenaStartStuffMoving;

	private float arenaStartStuffSpeed = 30f;

	private Vector3 arenaStartStuffOriginalPosition;

	private bool musicToggle;

	private bool musicTogglePrev;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		CategorizePhysGrabObjects();
	}

	private void Start()
	{
		if ((bool)crownTransform)
		{
			crownTransform.localScale = Vector3.zero;
			crownTransform.gameObject.SetActive(value: false);
		}
		photonView = GetComponent<PhotonView>();
		vehicles = new List<ItemVehicle>();
		vehicleCurrentPiece = new Dictionary<ItemVehicle, int>();
		numberOfPlayers = SemiFunc.PlayerGetAll().Count;
		playersAlive = numberOfPlayers;
		playersAlivePrev = playersAlive;
		nextSpawnPosition = trackSpawnOrigin.position;
		nextSpawnRotation = trackSpawnOrigin.rotation;
		shuffledTrackIndices = new List<int>();
		shuffledTrackPosition = 0;
		ShuffleTrackList(-1);
		playerVehicleMap = new Dictionary<PlayerAvatar, ItemVehicle>();
		floorDoorStartPos = floorDoorTransform.localPosition;
		floorDoorEndPos = new Vector3(floorDoorStartPos.x, floorDoorStartPos.y, 8.25f);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			for (int i = 0; i < trackPieceBuffer; i++)
			{
				SpawnTrackPiece();
			}
		}
		if (debugSkipIntro && SemiFunc.IsMasterClientOrSingleplayer())
		{
			StateSet(States.HatchOpen);
		}
		StartCoroutine(LateStart());
	}

	private IEnumerator LateStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return null;
		}
		yield return new WaitForSeconds(0.2f);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			SpawnVehiclesForPlayers();
		}
		lateStartDone = true;
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case States.WaitForPlayers:
			StateWaitForPlayers();
			break;
		case States.Countdown:
			StateCountdown();
			break;
		case States.HatchOpen:
			StateHatchOpen();
			break;
		case States.Falling:
			StateFalling();
			break;
		case States.RaceActive:
			StateRaceActive();
			break;
		case States.Winner:
			StateWinner();
			break;
		case States.EveryoneLoser:
			StateEveryoneLoser();
			break;
		}
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateStart = false;
		}
	}

	private void StateWaitForPlayers()
	{
		if (stateStart)
		{
			stateStart = false;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.PerSecond(1f, this))
		{
			return;
		}
		int num = 0;
		foreach (ItemVehicle vehicle in vehicles)
		{
			ItemVehicle.VehicleSeat[] seats = vehicle.seats;
			for (int i = 0; i < seats.Length; i++)
			{
				if (seats[i].seatedPlayer != null)
				{
					num++;
				}
			}
		}
		numberOfPlayers = SemiFunc.PlayerGetAll().Count;
		if (num >= numberOfPlayers)
		{
			StateSet(States.Countdown);
		}
	}

	private void StateCountdown()
	{
		if (stateStart)
		{
			stateStart = false;
			if (testTrackPiece)
			{
				StateSet(States.HatchOpen);
				return;
			}
			countdownNumber = -1;
			stateTimer = 5.5f;
		}
		if (countdownNumber > 0)
		{
			ArenaMessageUI.instance.ArenaText(countdownNumber.ToString());
		}
		if (countdownNumber == -1)
		{
			if (stateTimer <= 0f)
			{
				countdownNumber = 3;
				stateTimer = 1f;
				soundCountdown3.Play(PlayerController.instance.transform.position);
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					TruckScreenText.instance.MessageSendCustom("", "3...", 0);
				}
			}
		}
		else
		{
			if (!(stateTimer <= 0f) || countdownNumber <= 0)
			{
				return;
			}
			countdownNumber--;
			stateTimer = 1f;
			if (countdownNumber == 2)
			{
				soundCountdown2.Play(PlayerController.instance.transform.position);
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					TruckScreenText.instance.MessageSendCustom("", "2...", 0);
				}
			}
			else if (countdownNumber == 1)
			{
				soundCountdown1.Play(PlayerController.instance.transform.position);
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					TruckScreenText.instance.MessageSendCustom("", "1...", 0);
				}
			}
			else if (countdownNumber == 0)
			{
				StateSet(States.HatchOpen);
			}
		}
	}

	private void StateHatchOpen()
	{
		if (stateStart)
		{
			stateStart = false;
			pipeLights.SetActive(value: true);
			stateTimer = 1f;
			musicToggle = true;
			soundArenaRaceMusic.Source.time = 0f;
			soundCountdownGo.Play(PlayerController.instance.transform.position);
			soundHatchOpen.Play(PlayerController.instance.transform.position);
			CameraGlitch.Instance.PlayLong();
			GameDirector.instance.CameraShake.Shake(4f, 0.25f);
			GameDirector.instance.CameraImpact.Shake(4f, 0.1f);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				TruckScreenText.instance.MessageSendCustom("", "{poof}{truck}", 0);
			}
			GameObject gameObject = new GameObject("Race Light");
			raceLight = gameObject.AddComponent<Light>();
			raceLight.type = LightType.Point;
			raceLight.range = 50f;
			raceLight.intensity = 0f;
			raceLight.color = new Color(0.85f, 0.9f, 1f);
			raceLight.shadows = LightShadows.None;
			raceLightIntensityCurrent = 0f;
			raceLightIntensityTarget = 1f;
		}
		floorDoorAnimationProgress += Time.deltaTime * 2f;
		if (floorDoorAnimationProgress >= 1f)
		{
			floorDoorAnimationProgress = 1f;
		}
		floorDoorTransform.localPosition = Vector3.Lerp(floorDoorStartPos, floorDoorEndPos, floorDoorCurve.Evaluate(floorDoorAnimationProgress));
		if (stateTimer <= 0f)
		{
			StateSet(States.Falling);
		}
	}

	private void StateFalling()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 1f;
		}
		ArenaMessageUI.instance.ArenaText(introLocalized?.GetLocalizedString() ?? "Last Loser Standing");
		FallingShake();
		if (stateTimer <= 0f)
		{
			StateSet(States.RaceActive);
		}
	}

	private void FallingShake()
	{
		PlayerAvatar playerAvatar = PlayerAvatar.instance;
		if (!playerAvatar || playerAvatar.isDisabled || playerAvatar.deadSet || !playerVehicleMap.TryGetValue(playerAvatar, out var value) || !value || !value.physGrabObject || value.isFullyDestroyed)
		{
			return;
		}
		float num = Mathf.InverseLerp(4f, 18f, 0f - value.physGrabObject.rbVelocity.y) * 2.5f;
		if (num <= 0f)
		{
			return;
		}
		ItemVehicle.VehicleSeat[] seats = value.seats;
		for (int i = 0; i < seats.Length; i++)
		{
			if (!(seats[i].seatedPlayer != playerAvatar))
			{
				GameDirector.instance.CameraShake.Shake(num, 0.1f);
				break;
			}
		}
	}

	private void StateRaceActive()
	{
		if (stateStart)
		{
			stateStart = false;
			ArenaRaceTrackPiece[] array = UnityEngine.Object.FindObjectsByType<ArenaRaceTrackPiece>(FindObjectsSortMode.InstanceID);
			string text = "";
			ArenaRaceTrackPiece[] array2 = array;
			foreach (ArenaRaceTrackPiece arenaRaceTrackPiece in array2)
			{
				text = text + arenaRaceTrackPiece.pieceIndex + " ";
			}
			array2 = array;
			foreach (ArenaRaceTrackPiece arenaRaceTrackPiece2 in array2)
			{
				if (!spawnedTrackPieces.Contains(arenaRaceTrackPiece2))
				{
					RegisterTrackPiece(arenaRaceTrackPiece2);
				}
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				foreach (KeyValuePair<ItemVehicle, int> item in vehicleCurrentPiece)
				{
					int num = item.Value - 1;
					if (num > leadPieceIndex)
					{
						leadPieceIndex = num;
					}
				}
			}
			if (spawnedTrackPieces.Count > 0 && !spawnedTrackPieces[0].countdownStarted)
			{
				ArenaRaceTrackPiece arenaRaceTrackPiece3 = spawnedTrackPieces[0];
				float t = Mathf.Clamp01((float)totalPiecesDisappeared / (float)pieceCountdownScalePieceCount);
				float num2 = Mathf.Lerp(arenaRaceTrackPiece3.minimumClearanceTime * 2f, arenaRaceTrackPiece3.minimumClearanceTime, t);
				int num3 = Mathf.Max(1, pieceCountdownScaleEndPieceCount - pieceCountdownScalePieceCount);
				float t2 = Mathf.Clamp01((float)(totalPiecesDisappeared - pieceCountdownScalePieceCount) / (float)num3);
				num2 = Mathf.Lerp(num2, arenaRaceTrackPiece3.minimumClearanceTime * pieceCountdownScaleEndMultiplier, t2);
				arenaRaceTrackPiece3.StartCountdown(num2);
			}
			if (!crownActivated)
			{
				ItemVehicle leadVehicle = GetLeadVehicle();
				int pieceIndex = 0;
				if ((bool)leadVehicle && vehicleCurrentPiece.ContainsKey(leadVehicle))
				{
					pieceIndex = vehicleCurrentPiece[leadVehicle];
				}
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					ActivateCrown(pieceIndex);
					if ((bool)leadVehicle && SemiFunc.IsMultiplayer())
					{
						int num4 = (leadVehicle.GetComponent<PhotonView>() ? leadVehicle.GetComponent<PhotonView>().ViewID : (-1));
						photonView.RPC("SetCrownLeadVehicleRPC", RpcTarget.Others, num4);
						crownLeadVehicleViewID = num4;
					}
				}
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			VehiclePieceAdvancementCheck();
			TrackManagement();
			PlayerAliveCheck();
		}
		else
		{
			LocalVehiclePieceAdvancementCheck();
		}
	}

	private void VehicleDestroyedDeathCheck()
	{
		if (!lateStartDone || !SemiFunc.IsMasterClientOrSingleplayer() || currentState == States.Winner || currentState == States.EveryoneLoser || playerVehicleMap == null)
		{
			return;
		}
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			PlayerAvatar key = item.Key;
			ItemVehicle value = item.Value;
			if ((bool)key && !key.isDisabled && (!value || value.isFullyDestroyed))
			{
				key.PlayerDeath(-1);
			}
		}
	}

	private void AllPlayersDeadCheck()
	{
		if (crownChasing || crownExploded || !SemiFunc.IsMasterClientOrSingleplayer() || currentState == States.Winner || currentState == States.EveryoneLoser || currentState == States.WaitForPlayers || currentState == States.RaceActive || !SemiFunc.PerSecond(1f, this))
		{
			return;
		}
		List<PlayerAvatar> list = SemiFunc.PlayerGetAll();
		int num = list.Count;
		foreach (PlayerAvatar item in list)
		{
			if (item.isDisabled)
			{
				num--;
			}
		}
		if (num <= 0)
		{
			StateSet(States.EveryoneLoser);
		}
	}

	private void StateWinner()
	{
		if (stateStart)
		{
			stateStart = false;
			soundWinner.Play(Vector3.zero);
			stateTimer = 10f;
			musicToggle = false;
			if ((bool)winnerPlayer)
			{
				ArenaMessageWinUI.instance.kingObject.GetComponent<MenuPlayerListed>().ForcePlayer(winnerPlayer);
			}
		}
		ArenaMessageWinUI.instance.ArenaText(kingLocalized?.GetLocalizedString() ?? "KING OF THE LOSERS!", _kingCrowned: true);
		if (stateTimer <= 0f && SemiFunc.IsMasterClientOrSingleplayer() && (!DebugComputerCheck.instance || DebugComputerCheck.instance.DebugDisable || !DebugComputerCheck.instance.LevelDebug || DebugComputerCheck.instance.DeathLevelChange))
		{
			if ((bool)DebugCommandHandler.instance && DebugCommandHandler.instance.arenaRaceLoop)
			{
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false);
			}
			else
			{
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: true);
			}
		}
	}

	private void StateEveryoneLoser()
	{
		if (stateStart)
		{
			stateStart = false;
			soundEveryoneLoser.Play(Vector3.zero);
			stateTimer = 5f;
			musicToggle = false;
		}
		ArenaMessageWinUI.instance.ArenaText(losersLocalized?.GetLocalizedString() ?? "EVERYONE'S A LOSER!");
		if (stateTimer <= 0f && SemiFunc.IsMasterClientOrSingleplayer() && (!DebugComputerCheck.instance || DebugComputerCheck.instance.DebugDisable || !DebugComputerCheck.instance.LevelDebug || DebugComputerCheck.instance.DeathLevelChange))
		{
			if ((bool)DebugCommandHandler.instance && DebugCommandHandler.instance.arenaRaceLoop)
			{
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false);
			}
			else
			{
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: true);
			}
		}
	}

	private void VehiclePieceAdvancementCheck()
	{
		if (vehicles == null)
		{
			return;
		}
		foreach (ItemVehicle vehicle in vehicles)
		{
			if (!vehicle || !vehicleCurrentPiece.ContainsKey(vehicle))
			{
				continue;
			}
			int num = vehicleCurrentPiece[vehicle];
			if (cachedPieceEndPositions.ContainsKey(num))
			{
				Vector3 vector = cachedPieceEndPositions[num];
				Vector3 rhs = cachedPieceEndForwards[num];
				if (Vector3.Dot(vehicle.rb.position - vector, rhs) > 0f)
				{
					vehicleCurrentPiece[vehicle] = num + 1;
					SyncVehiclePiece(vehicle, num + 1);
					PiecePassedByPlayer(num);
				}
			}
		}
	}

	private void LocalVehiclePieceAdvancementCheck()
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
		if (!playerAvatar || !playerVehicleMap.ContainsKey(playerAvatar))
		{
			return;
		}
		ItemVehicle itemVehicle = playerVehicleMap[playerAvatar];
		if (!itemVehicle || !itemVehicle.rb || !vehicleCurrentPiece.ContainsKey(itemVehicle))
		{
			return;
		}
		int num = 20;
		while (num > 0)
		{
			num--;
			int num2 = vehicleCurrentPiece[itemVehicle];
			if (!cachedPieceEndPositions.ContainsKey(num2))
			{
				break;
			}
			Vector3 vector = cachedPieceEndPositions[num2];
			Vector3 rhs = cachedPieceEndForwards[num2];
			if (Vector3.Dot(itemVehicle.rb.position - vector, rhs) <= 0f)
			{
				break;
			}
			vehicleCurrentPiece[itemVehicle] = num2 + 1;
			foreach (ArenaRaceTrackPiece spawnedTrackPiece in spawnedTrackPieces)
			{
				if ((bool)spawnedTrackPiece && spawnedTrackPiece.pieceIndex == num2 + 1 && !spawnedTrackPiece.countdownStarted)
				{
					spawnedTrackPiece.StartCountdown();
					totalPiecesDisappeared++;
				}
			}
		}
	}

	private void TrackManagement()
	{
		if (totalPiecesSpawned < leadPieceIndex + trackPieceBuffer + 2)
		{
		}
		while (totalPiecesSpawned < leadPieceIndex + trackPieceBuffer + 2)
		{
			SpawnTrackPiece();
		}
	}

	private int GetNextTrackIndex()
	{
		if (shuffledTrackPosition >= shuffledTrackIndices.Count)
		{
			int lastUsedIndex = ((shuffledTrackIndices.Count > 0) ? shuffledTrackIndices[shuffledTrackIndices.Count - 1] : (-1));
			ShuffleTrackList(lastUsedIndex);
			shuffledTrackPosition = 0;
		}
		return shuffledTrackIndices[shuffledTrackPosition++];
	}

	private void ShuffleTrackList(int _lastUsedIndex)
	{
		shuffledTrackIndices.Clear();
		for (int i = 0; i < trackSegmentPrefabs.Count; i++)
		{
			shuffledTrackIndices.Add(i);
		}
		for (int num = shuffledTrackIndices.Count - 1; num > 0; num--)
		{
			int num2 = UnityEngine.Random.Range(0, num + 1);
			List<int> list = shuffledTrackIndices;
			int index = num;
			List<int> list2 = shuffledTrackIndices;
			int index2 = num2;
			int num3 = shuffledTrackIndices[num2];
			int num4 = shuffledTrackIndices[num];
			int num5 = (list[index] = num3);
			num5 = (list2[index2] = num4);
		}
		if (shuffledTrackIndices.Count > 1 && shuffledTrackIndices[0] == _lastUsedIndex)
		{
			int num8 = UnityEngine.Random.Range(1, shuffledTrackIndices.Count);
			List<int> list3 = shuffledTrackIndices;
			List<int> list2 = shuffledTrackIndices;
			int index2 = num8;
			int index = shuffledTrackIndices[num8];
			int num4 = shuffledTrackIndices[0];
			int num3 = (list3[0] = index);
			num3 = (list2[index2] = num4);
		}
	}

	private void SpawnTrackPiece()
	{
		GameObject gameObject;
		float y;
		if (totalPiecesSpawned == 0 && (bool)startingPiecePrefab)
		{
			gameObject = startingPiecePrefab;
			y = 0f;
		}
		else if (testTrackPiece && (bool)testTrackPiecePrefab)
		{
			gameObject = testTrackPiecePrefab;
			y = UnityEngine.Random.Range(trackRotationMin, trackRotationMax);
		}
		else
		{
			gameObject = trackSegmentPrefabs[GetNextTrackIndex()];
			y = UnityEngine.Random.Range(trackRotationMin, trackRotationMax);
		}
		Quaternion rotation = nextSpawnRotation * Quaternion.Euler(0f, y, 0f);
		if (SemiFunc.IsMultiplayer())
		{
			PhotonNetwork.InstantiateRoomObject("Level/Arena/Race/" + gameObject.name, nextSpawnPosition, rotation, 0, new object[1] { totalPiecesSpawned });
		}
		else
		{
			ArenaRaceTrackPiece component = UnityEngine.Object.Instantiate(gameObject, nextSpawnPosition, rotation).GetComponent<ArenaRaceTrackPiece>();
			component.pieceIndex = totalPiecesSpawned;
			RegisterTrackPiece(component);
		}
	}

	public void RegisterTrackPiece(ArenaRaceTrackPiece _trackPiece)
	{
		if (!spawnedTrackPieces.Contains(_trackPiece))
		{
			spawnedTrackPieces.Add(_trackPiece);
			ArenaRaceTrackPieceEnd componentInChildren = _trackPiece.GetComponentInChildren<ArenaRaceTrackPieceEnd>();
			if ((bool)componentInChildren)
			{
				componentInChildren.pieceIndex = _trackPiece.pieceIndex;
				nextSpawnPosition = componentInChildren.transform.position;
				nextSpawnRotation = componentInChildren.transform.rotation;
				cachedPieceEndPositions[_trackPiece.pieceIndex] = componentInChildren.transform.position;
				cachedPieceEndForwards[_trackPiece.pieceIndex] = componentInChildren.transform.forward;
			}
			totalPiecesSpawned++;
		}
	}

	private void PlayerAliveCheck()
	{
		if (crownChasing || crownExploded || !SemiFunc.PerSecond(1f, this))
		{
			return;
		}
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			PlayerAvatar key = item.Key;
			ItemVehicle value = item.Value;
			if ((bool)key && !key.isDisabled && (!value || value.isFullyDestroyed))
			{
				key.PlayerDeath(-1);
			}
		}
		List<PlayerAvatar> list = SemiFunc.PlayerGetAll();
		playersAlive = list.Count;
		foreach (PlayerAvatar item2 in list)
		{
			if (item2.isDisabled)
			{
				playersAlive--;
			}
		}
		if (playersAlivePrev != playersAlive)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("PlayerEliminatedRPC", RpcTarget.All, playersAlive);
			}
			else
			{
				PlayerEliminatedRPC(playersAlive);
			}
			playersAlivePrev = playersAlive;
		}
		if (playersAlive == 1 && numberOfPlayers > 1)
		{
			foreach (PlayerAvatar item3 in SemiFunc.PlayerGetAll())
			{
				if (!item3.isDisabled)
				{
					winnerPlayer = item3;
					break;
				}
			}
			if ((bool)winnerPlayer)
			{
				SessionManager.instance.crownedPlayerSteamID = winnerPlayer.steamID;
				StatsManager.instance.UpdateCrown(winnerPlayer.steamID);
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("SetWinnerRPC", RpcTarget.All, winnerPlayer.photonView.ViewID);
				}
			}
			if (!crownGoingToPieceEnd)
			{
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("CrownGoToPieceEndRPC", RpcTarget.All);
				}
				else
				{
					CrownGoToPieceEndRPC();
				}
			}
		}
		else if (playersAlive <= 0)
		{
			StateSet(States.EveryoneLoser);
		}
	}

	public void SyncVehiclePiece(ItemVehicle _vehicle, int _pieceIndex)
	{
		if (SemiFunc.IsMultiplayer())
		{
			PhotonView component = _vehicle.GetComponent<PhotonView>();
			if ((bool)component)
			{
				photonView.RPC("SyncVehiclePieceRPC", RpcTarget.Others, component.ViewID, _pieceIndex);
			}
		}
	}

	public void PiecePassedByPlayer(int _pieceIndex)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState != States.RaceActive)
		{
			return;
		}
		if (testTrackPiece)
		{
			float time = Time.time;
			if (lastPiecePassedTime > 0f)
			{
				float num = time - lastPiecePassedTime;
				if (num < sessionBestPieceTime)
				{
					sessionBestPieceTime = num;
				}
			}
			lastPiecePassedTime = time;
		}
		if (_pieceIndex > leadPieceIndex)
		{
			leadPieceIndex = _pieceIndex;
		}
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("PiecePassedRPC", RpcTarget.All, _pieceIndex);
		}
		else
		{
			PiecePassedRPC(_pieceIndex);
		}
	}

	public void StateSet(States _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, _state);
			}
			else
			{
				StateSetRPC(_state);
			}
		}
	}

	[PunRPC]
	public void StateSetRPC(States _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			currentState = _state;
			stateStart = true;
		}
	}

	[PunRPC]
	private void SetWinnerRPC(int _playerPhotonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !winnerPlayer)
		{
			if (SemiFunc.IsMultiplayer())
			{
				winnerPlayer = SemiFunc.PlayerAvatarGetFromPhotonID(_playerPhotonViewID);
			}
			else
			{
				winnerPlayer = PlayerAvatar.instance;
			}
			SessionManager.instance.crownedPlayerSteamID = winnerPlayer.steamID;
			StatsManager.instance.UpdateCrown(winnerPlayer.steamID);
		}
	}

	[PunRPC]
	private void PiecePassedRPC(int _pieceIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		float t = Mathf.Clamp01((float)totalPiecesDisappeared / (float)pieceCountdownScalePieceCount);
		int num = Mathf.Max(1, pieceCountdownScaleEndPieceCount - pieceCountdownScalePieceCount);
		float t2 = Mathf.Clamp01((float)(totalPiecesDisappeared - pieceCountdownScalePieceCount) / (float)num);
		foreach (ArenaRaceTrackPiece spawnedTrackPiece in spawnedTrackPieces)
		{
			if ((bool)spawnedTrackPiece && spawnedTrackPiece.pieceIndex == _pieceIndex + 1 && !spawnedTrackPiece.countdownStarted)
			{
				float num2 = Mathf.Lerp(spawnedTrackPiece.minimumClearanceTime * 2f, spawnedTrackPiece.minimumClearanceTime, t);
				num2 = Mathf.Lerp(num2, spawnedTrackPiece.minimumClearanceTime * pieceCountdownScaleEndMultiplier, t2);
				spawnedTrackPiece.StartCountdown(num2);
				totalPiecesDisappeared++;
			}
		}
	}

	private void ActivateCrown(int _pieceIndex)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ActivateCrownRPC", RpcTarget.All, _pieceIndex);
		}
		else
		{
			ActivateCrownRPC(_pieceIndex);
		}
	}

	[PunRPC]
	private void ActivateCrownRPC(int _pieceIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			crownActivated = true;
			Vector3 pieceEndPosition = GetPieceEndPosition(_pieceIndex);
			crownTargetPosition = pieceEndPosition + Vector3.up * crownHeightOffset;
			crownCurrentPosition = crownTargetPosition;
			crownSpring.lastPosition = crownCurrentPosition;
			crownSpring.springVelocity = Vector3.zero;
			crownAvoidanceSpring.lastPosition = Vector3.zero;
			crownAvoidanceSpring.springVelocity = Vector3.zero;
			crownTransform.position = crownCurrentPosition;
			crownTransform.gameObject.SetActive(value: true);
			crownTransform.localScale = Vector3.zero;
			crownScaleCurrent = 0f;
			crownScaleVelocity = 0f;
			crownPreviousPosition = crownCurrentPosition;
			crownVelocity = Vector3.zero;
			crownRotationSpring.lastRotation = Quaternion.identity;
			if (!crownWingLeft)
			{
				crownWingLeft = crownTransform.Find("WingLeft");
			}
			if (!crownWingRight)
			{
				crownWingRight = crownTransform.Find("WingRight");
			}
			soundCrownSpawn.Play(crownTransform.position);
		}
	}

	[PunRPC]
	private void SyncPlacementsRPC(int[] _viewIDs, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		List<PlayerAvatar> list = new List<PlayerAvatar>();
		for (int i = 0; i < _viewIDs.Length; i++)
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_viewIDs[i]);
			if ((bool)playerAvatar)
			{
				list.Add(playerAvatar);
			}
		}
		placementOrder = list;
		for (int j = 0; j < placementOrder.Count; j++)
		{
			playerPlacement[placementOrder[j]] = j + 1;
		}
		if ((bool)ArenaRaceTimerUI.instance)
		{
			ArenaRaceTimerUI.instance.OnPlacementsUpdated(placementOrder);
		}
	}

	[PunRPC]
	private void PlayerEliminatedFromRaceRPC(int _playerViewID, int _placementIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerViewID);
		if ((bool)playerAvatar)
		{
			if (!eliminatedPlayers.Contains(playerAvatar))
			{
				eliminatedPlayers.Add(playerAvatar);
			}
			placementOrder.Remove(playerAvatar);
			for (int i = 0; i < placementOrder.Count; i++)
			{
				playerPlacement[placementOrder[i]] = i + 1;
			}
			if ((bool)ArenaRaceTimerUI.instance)
			{
				ArenaRaceTimerUI.instance.OnPlayerEliminated(playerAvatar, _placementIndex);
			}
		}
	}

	[PunRPC]
	private void PlayerEliminatedRPC(int _playersAlive, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			playersAlive = _playersAlive;
			soundPlayerEliminated.Play(PlayerController.instance.transform.position);
		}
	}

	[PunRPC]
	private void SyncVehiclePieceRPC(int _vehicleViewID, int _pieceIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(_vehicleViewID);
		if ((bool)photonView)
		{
			ItemVehicle component = photonView.GetComponent<ItemVehicle>();
			if ((bool)component && (!vehicleCurrentPiece.ContainsKey(component) || _pieceIndex > vehicleCurrentPiece[component]))
			{
				vehicleCurrentPiece[component] = _pieceIndex;
			}
		}
	}

	[PunRPC]
	private void CrownGoToPieceEndRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			crownGoingToPieceEnd = true;
		}
	}

	[PunRPC]
	private void SetCrownLeadVehicleRPC(int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			crownLeadVehicleViewID = _viewID;
		}
	}

	[PunRPC]
	private void CrownChaseRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			crownChasing = true;
		}
	}

	[PunRPC]
	private void CrownExplodeRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			crownExploded = true;
			crownExplosion.Spawn(crownTransform.position, 1.2f, 75, 160, 4f);
			crownTransform.gameObject.SetActive(value: false);
		}
	}

	[PunRPC]
	private void AssignVehiclesRPC(int[] _vehicleViewIDs, int[] _playerViewIDs, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			StartCoroutine(AssignVehiclesCoroutine(_vehicleViewIDs, _playerViewIDs));
		}
	}

	private IEnumerator AssignVehiclesCoroutine(int[] _vehicleViewIDs, int[] _playerViewIDs)
	{
		for (int _i = 0; _i < _vehicleViewIDs.Length; _i++)
		{
			PhotonView photonView = PhotonView.Find(_vehicleViewIDs[_i]);
			PhotonView photonView2 = PhotonView.Find(_playerViewIDs[_i]);
			while (!photonView || !photonView2)
			{
				yield return null;
				photonView = PhotonView.Find(_vehicleViewIDs[_i]);
				photonView2 = PhotonView.Find(_playerViewIDs[_i]);
			}
			ItemVehicle component = photonView.GetComponent<ItemVehicle>();
			PlayerAvatar component2 = photonView2.GetComponent<PlayerAvatar>();
			if ((bool)component && (bool)component2)
			{
				vehicles.Add(component);
				if (!vehicleCurrentPiece.ContainsKey(component))
				{
					vehicleCurrentPiece[component] = 0;
				}
				playerVehicleMap[component2] = component;
			}
		}
	}

	private void SpawnVehiclesForPlayers()
	{
		List<PlayerAvatar> list = SemiFunc.PlayerGetAll();
		if (SemiFunc.IsMultiplayer())
		{
			int[] array = new int[list.Count];
			int[] array2 = new int[list.Count];
			for (int i = 0; i < list.Count; i++)
			{
				PlayerAvatar playerAvatar = list[i];
				Vector3 position = playerAvatar.transform.position + Vector3.down * 1.3f;
				GameObject gameObject = PhotonNetwork.InstantiateRoomObject("Items/Item Vehicle Semiscooter Small", position, Quaternion.identity, 0);
				array[i] = gameObject.GetComponent<PhotonView>().ViewID;
				array2[i] = playerAvatar.photonView.ViewID;
			}
			photonView.RPC("AssignVehiclesRPC", RpcTarget.All, array, array2);
		}
		else
		{
			for (int j = 0; j < list.Count; j++)
			{
				PlayerAvatar playerAvatar2 = list[j];
				Vector3 position2 = playerAvatar2.transform.position + Vector3.down * 1.3f;
				ItemVehicle component = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Items/Item Vehicle Semiscooter Small"), position2, Quaternion.identity).GetComponent<ItemVehicle>();
				vehicles.Add(component);
				vehicleCurrentPiece[component] = 0;
				playerVehicleMap[playerAvatar2] = component;
			}
		}
	}

	private void ForceGrabVehicles()
	{
		if (!lateStartDone || (currentState != States.WaitForPlayers && currentState != States.Countdown && currentState != States.HatchOpen && currentState != States.Falling && currentState != States.RaceActive))
		{
			return;
		}
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			PlayerAvatar key = item.Key;
			ItemVehicle value = item.Value;
			if (!key || !value || key.isDisabled || !value.physGrabObject || value.isFullyDestroyed || value.seats.Length == 0)
			{
				continue;
			}
			key.playerHealth.godMode = true;
			if (key.isLocal)
			{
				key.physGrabber.OverrideGrab(value.physGrabObject, 0.5f);
				key.physGrabber.OverrideAlwaysGrabbable(0.5f);
				if ((bool)value.seats[0].grabPoint)
				{
					key.physGrabber.OverrideGrabPoint(value.seats[0].grabPoint);
				}
			}
			value.seats[0].grabbedTimer = 0.5f;
			if (SemiFunc.IsMasterClientOrSingleplayer() && value.seats[0].seatedPlayer != key)
			{
				value.ForceSeatPlayer(0, key);
			}
		}
	}

	private PlayerAvatar GetLeadPlayer()
	{
		PlayerAvatar result = null;
		int num = -1;
		float num2 = float.MinValue;
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			if (!item.Key || item.Key.isDisabled || !item.Value || !item.Value.rb || !vehicleCurrentPiece.ContainsKey(item.Value))
			{
				continue;
			}
			int num3 = vehicleCurrentPiece[item.Value];
			if (num3 >= num)
			{
				float num4 = float.MinValue;
				if (cachedPieceEndPositions.ContainsKey(num3) && cachedPieceEndForwards.ContainsKey(num3))
				{
					num4 = Vector3.Dot(item.Value.rb.position - cachedPieceEndPositions[num3], cachedPieceEndForwards[num3]);
				}
				if (num3 > num || num4 > num2)
				{
					num = num3;
					num2 = num4;
					result = item.Key;
				}
			}
		}
		return result;
	}

	private ItemVehicle GetLeadVehicle()
	{
		ItemVehicle result = null;
		int num = -1;
		float num2 = float.MinValue;
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			if (!item.Key || item.Key.isDisabled || !item.Value || !item.Value.rb || !vehicleCurrentPiece.ContainsKey(item.Value))
			{
				continue;
			}
			int num3 = vehicleCurrentPiece[item.Value];
			if (num3 >= num)
			{
				float num4 = float.MinValue;
				if (cachedPieceEndPositions.ContainsKey(num3) && cachedPieceEndForwards.ContainsKey(num3))
				{
					num4 = Vector3.Dot(item.Value.rb.position - cachedPieceEndPositions[num3], cachedPieceEndForwards[num3]);
				}
				if (num3 > num || num4 > num2)
				{
					num = num3;
					num2 = num4;
					result = item.Value;
				}
			}
		}
		return result;
	}

	private int GetVehiclePieceLocal(ItemVehicle _vehicle)
	{
		Vector3 position = _vehicle.transform.position;
		int num = -1;
		if (vehicleCurrentPiece.ContainsKey(_vehicle))
		{
			num = vehicleCurrentPiece[_vehicle] - 1;
		}
		foreach (ArenaRaceTrackPiece spawnedTrackPiece in spawnedTrackPieces)
		{
			if ((bool)spawnedTrackPiece)
			{
				ArenaRaceTrackPieceEnd componentInChildren = spawnedTrackPiece.GetComponentInChildren<ArenaRaceTrackPieceEnd>();
				if ((bool)componentInChildren && Vector3.Dot(position - componentInChildren.transform.position, componentInChildren.transform.forward) > 0f && spawnedTrackPiece.pieceIndex > num)
				{
					num = spawnedTrackPiece.pieceIndex;
				}
			}
		}
		return num + 1;
	}

	private Vector3 WalkPathAhead(ItemVehicle _vehicle, float _aheadDistance, out Vector3 _outForward)
	{
		Vector3 position = _vehicle.transform.position;
		int num = (vehicleCurrentPiece.ContainsKey(_vehicle) ? vehicleCurrentPiece[_vehicle] : 0);
		Vector3 vector = position;
		float num2 = _aheadDistance;
		_outForward = crownEndMarkerForward;
		_outForward.y = 0f;
		if (_outForward.sqrMagnitude > 0.01f)
		{
			_outForward.Normalize();
		}
		else
		{
			_outForward = Vector3.forward;
		}
		int num3 = crownLookAheadPieceMax;
		int num4 = num;
		while (num2 > 0f && num3 > 0)
		{
			num3--;
			GetPieceEndPosition(num4);
			if (!cachedPieceEndPositions.ContainsKey(num4))
			{
				break;
			}
			Vector3 vector2 = cachedPieceEndPositions[num4];
			Vector3 vector3 = vector2 - vector;
			float magnitude = vector3.magnitude;
			if (magnitude < 0.01f)
			{
				vector = vector2;
				num4++;
				continue;
			}
			Vector3 vector4 = vector3 / magnitude;
			Vector3 vector5 = vector4;
			vector5.y = 0f;
			if (vector5.sqrMagnitude > 0.01f)
			{
				_outForward = vector5.normalized;
			}
			if (magnitude >= num2)
			{
				return vector + vector4 * num2;
			}
			num2 -= magnitude;
			vector = vector2;
			num4++;
		}
		return vector + _outForward * num2;
	}

	private Vector3 ComputeCrownTargetFromLead(ItemVehicle _vehicle)
	{
		Vector3 position = _vehicle.transform.position;
		Vector3 result = WalkPathAhead(_vehicle, crownLeadAheadDistance, out var _outForward);
		crownEndMarkerForward = _outForward;
		if ((bool)_vehicle.fakeVelocities)
		{
			Vector3 velocity = _vehicle.fakeVelocities.velocity;
			velocity.y = 0f;
			result += velocity * crownVelocityPredictionStrength;
		}
		float num = _vehicle.transform.forward.y * crownLeadAheadDistance;
		result.y = position.y + crownHeightOffset + num;
		result.y = Mathf.Max(result.y, position.y + 2f);
		return result;
	}

	private void EnforceCrownMinLead(ItemVehicle _leadVehicle, Vector3 _trackForward)
	{
		if (!_leadVehicle)
		{
			return;
		}
		_trackForward.y = 0f;
		if (_trackForward.sqrMagnitude < 0.01f)
		{
			return;
		}
		_trackForward.Normalize();
		Vector3 position = _leadVehicle.transform.position;
		float num = 0f;
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			if ((bool)item.Key && !item.Key.isDisabled && (bool)item.Value)
			{
				Vector3 lhs = item.Value.transform.position - position;
				lhs.y = 0f;
				float num2 = Vector3.Dot(lhs, _trackForward);
				if (num2 > num)
				{
					num = num2;
				}
			}
		}
		Vector3 lhs2 = crownCurrentPosition - position;
		lhs2.y = 0f;
		float num3 = Vector3.Dot(lhs2, _trackForward);
		float num4 = num + crownMinLeadDistance;
		if (num3 < num4)
		{
			Vector3 vector = _trackForward * (num4 - num3);
			crownCurrentPosition += vector;
			crownSpring.lastPosition = crownCurrentPosition;
		}
		float num5 = position.y + 2.5f;
		if (crownCurrentPosition.y < num5)
		{
			crownCurrentPosition.y = num5;
			crownSpring.lastPosition = crownCurrentPosition;
		}
	}

	private Vector3 CrownAvoidanceUpdate(Vector3 _targetPos, Vector3 _trackForward)
	{
		Vector3 normalized = Vector3.Cross(Vector3.up, _trackForward).normalized;
		Vector3 normalized2 = Vector3.Cross(_trackForward, normalized).normalized;
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < crownAvoidanceRayCount; i++)
		{
			float f = (float)i / (float)crownAvoidanceRayCount * 360f * (MathF.PI / 180f);
			Vector3 vector = normalized * Mathf.Cos(f) + normalized2 * Mathf.Sin(f);
			vector.Normalize();
			if (Physics.Raycast(_targetPos, vector, out var hitInfo, crownAvoidanceRayLength, SemiFunc.LayerMaskGetVisionObstruct()))
			{
				float num = 1f - hitInfo.distance / crownAvoidanceRayLength;
				zero -= vector * num * crownAvoidancePushStrength;
			}
		}
		return zero;
	}

	private Vector3 GetPieceEndPosition(int _pieceIndex)
	{
		foreach (ArenaRaceTrackPiece spawnedTrackPiece in spawnedTrackPieces)
		{
			if ((bool)spawnedTrackPiece && spawnedTrackPiece.pieceIndex == _pieceIndex)
			{
				ArenaRaceTrackPieceEnd componentInChildren = spawnedTrackPiece.GetComponentInChildren<ArenaRaceTrackPieceEnd>();
				if (!componentInChildren)
				{
					break;
				}
				Transform transform = componentInChildren.transform;
				if (!transform)
				{
					break;
				}
				if (!cachedPieceEndPositions.ContainsKey(_pieceIndex))
				{
					_ = Vector3.zero;
				}
				else
				{
					_ = cachedPieceEndPositions[_pieceIndex];
				}
				Vector3 position = transform.position;
				crownEndMarkerPosition = position;
				crownEndMarkerForward = transform.forward;
				cachedPieceEndPositions[_pieceIndex] = crownEndMarkerPosition;
				cachedPieceEndForwards[_pieceIndex] = crownEndMarkerForward;
				return crownEndMarkerPosition;
			}
		}
		if (cachedPieceEndPositions.ContainsKey(_pieceIndex))
		{
			crownEndMarkerPosition = cachedPieceEndPositions[_pieceIndex];
			crownEndMarkerForward = cachedPieceEndForwards[_pieceIndex];
			return crownEndMarkerPosition;
		}
		return crownEndMarkerPosition;
	}

	private void CrownAnimation()
	{
		if (!crownActivated)
		{
			return;
		}
		if (!crownExploded)
		{
			if (crownChasing && !winnerPlayer && currentState != States.EveryoneLoser && SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(States.EveryoneLoser);
			}
			if (crownChasing && (bool)winnerPlayer)
			{
				Vector3 position = winnerPlayer.transform.position;
				crownChaseTimer += Time.deltaTime;
				float num = Mathf.Lerp(1f, 2f, Mathf.Clamp01(crownChaseTimer / 3f));
				crownTransform.position = Vector3.MoveTowards(crownTransform.position, position, 20f * num * Time.deltaTime);
				if (Vector3.Distance(crownTransform.position, position) < 0.1f && SemiFunc.IsMasterClientOrSingleplayer())
				{
					if (SemiFunc.IsMultiplayer())
					{
						this.photonView.RPC("CrownExplodeRPC", RpcTarget.All);
					}
					else
					{
						CrownExplodeRPC();
					}
					winnerPlayer.PlayerDeath(-1);
					StateSet(States.Winner);
				}
			}
			else if (crownGoingToPieceEnd && (bool)winnerPlayer && playerVehicleMap.ContainsKey(winnerPlayer))
			{
				ItemVehicle key = playerVehicleMap[winnerPlayer];
				if (vehicleCurrentPiece.ContainsKey(key))
				{
					int pieceIndex = vehicleCurrentPiece[key];
					Vector3 targetPosition = GetPieceEndPosition(pieceIndex) + Vector3.up * crownHeightOffset;
					crownCurrentPosition = SemiFunc.SpringVector3Get(crownSpring, targetPosition);
					crownTransform.position = crownCurrentPosition;
					if (Vector3.Distance(crownCurrentPosition, targetPosition) < 1f && SemiFunc.IsMasterClientOrSingleplayer())
					{
						if (SemiFunc.IsMultiplayer())
						{
							this.photonView.RPC("CrownChaseRPC", RpcTarget.All);
						}
						else
						{
							CrownChaseRPC();
						}
					}
				}
			}
			else
			{
				ItemVehicle itemVehicle = null;
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					itemVehicle = GetLeadVehicle();
					if ((bool)itemVehicle && SemiFunc.IsMultiplayer())
					{
						int num2 = (itemVehicle.GetComponent<PhotonView>() ? itemVehicle.GetComponent<PhotonView>().ViewID : (-1));
						if (num2 != crownLeadVehicleViewID)
						{
							crownLeadSyncTimer -= Time.deltaTime;
							if (crownLeadSyncTimer <= 0f)
							{
								crownLeadSyncTimer = 1f;
								this.photonView.RPC("SetCrownLeadVehicleRPC", RpcTarget.Others, num2);
								crownLeadVehicleViewID = num2;
							}
						}
					}
				}
				else
				{
					if (crownLeadVehicleViewID >= 0)
					{
						PhotonView photonView = PhotonView.Find(crownLeadVehicleViewID);
						if ((bool)photonView)
						{
							itemVehicle = photonView.GetComponent<ItemVehicle>();
						}
					}
					if (!itemVehicle)
					{
						itemVehicle = GetLeadVehicle();
					}
				}
				Vector3 forward = crownEndMarkerForward;
				if ((bool)itemVehicle)
				{
					crownTargetPosition = ComputeCrownTargetFromLead(itemVehicle);
					forward = crownEndMarkerForward;
					forward.y = 0f;
					if (forward.sqrMagnitude > 0.01f)
					{
						forward.Normalize();
					}
					else
					{
						forward = Vector3.forward;
					}
					Vector3 targetPosition2 = CrownAvoidanceUpdate(crownTargetPosition, forward);
					crownAvoidanceOffset = SemiFunc.SpringVector3Get(crownAvoidanceSpring, targetPosition2);
				}
				crownDragonflyTimer -= Time.deltaTime;
				if (crownDragonflyTimer <= 0f)
				{
					crownDragonflyTimer = UnityEngine.Random.Range(0.3f, 0.8f);
					crownDragonflyTarget = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(-1f, 1f)) * crownDragonflyStrength;
				}
				crownDragonflyOffset = Vector3.Lerp(crownDragonflyOffset, crownDragonflyTarget, Time.deltaTime * 4f);
				Vector3 targetPosition3 = crownTargetPosition + crownAvoidanceOffset + crownDragonflyOffset;
				crownCurrentPosition = SemiFunc.SpringVector3Get(crownSpring, targetPosition3);
				EnforceCrownMinLead(itemVehicle, forward);
				crownTransform.position = crownCurrentPosition;
			}
		}
		float num3 = 80f * (1f - crownScaleCurrent) - 4f * crownScaleVelocity;
		crownScaleVelocity += num3 * Time.deltaTime;
		crownScaleCurrent += crownScaleVelocity * Time.deltaTime;
		crownTransform.localScale = Vector3.one * crownScaleCurrent;
		crownVelocity = (crownTransform.position - crownPreviousPosition) / Mathf.Max(Time.deltaTime, 0.001f);
		crownPreviousPosition = crownTransform.position;
		Vector3 vector = new Vector3(crownVelocity.x, 0f, crownVelocity.z);
		float magnitude = vector.magnitude;
		Quaternion targetRotation = Quaternion.identity;
		if (magnitude > 0.5f)
		{
			Quaternion quaternion = Quaternion.LookRotation(vector.normalized, Vector3.up);
			float x = Mathf.Clamp(magnitude * 0.8f, 0f, 15f);
			targetRotation = quaternion * Quaternion.Euler(x, 0f, 0f);
		}
		crownTransform.rotation = SemiFunc.SpringQuaternionGet(crownRotationSpring, targetRotation);
		float num4 = -54f;
		float num5 = Mathf.Sin(Time.time * 40f) * num4;
		if ((bool)crownWingLeft)
		{
			crownWingLeft.localRotation = Quaternion.Euler(0f, -34f - num5, 0f);
		}
		if ((bool)crownWingRight)
		{
			crownWingRight.localRotation = Quaternion.Euler(0f, 34f + num5, 0f);
		}
	}

	private void DisableVehicleControls()
	{
		if (currentState == States.WaitForPlayers || currentState == States.Countdown || currentState == States.HatchOpen)
		{
			PlayerController.instance.InputDisable(0.2f);
			PlayerController.instance.InputDirectionRaw = Vector3.zero;
		}
	}

	private void Update()
	{
		StateMachine();
		AllPlayersDeadCheck();
		VehicleDestroyedDeathCheck();
		ForceGrabVehicles();
		DisableVehicleControls();
		CrownAnimation();
		RaceLightUpdate();
		OverrideVehicleLightsOff();
		ArenaStartStuffUpdate();
		MusicLogic();
		if (stateTimer > 0f)
		{
			stateTimer -= Time.deltaTime;
		}
		SemiFunc.UIHideCurrency();
		SemiFunc.UIHideInventory();
		SemiFunc.UIHideHaul();
		SemiFunc.UIHideGoal();
		SemiFunc.UIHideShopCost();
		SemiFunc.UIHideHealth();
		SemiFunc.UIHideEnergy();
		if ((bool)ShopIncreaseUI.instance)
		{
			ShopIncreaseUI.instance.Hide();
		}
		DebugFreezeCurrentPieceTimer();
		UpdateTimerUI();
		UpdatePlacements();
	}

	private void MusicLogic()
	{
		soundArenaRaceMusic.PlayLoop(musicToggle, 20f, 2f);
		if (!musicTogglePrev && musicToggle)
		{
			soundArenaRaceMusic.Source.time = 0f;
			musicTogglePrev = musicToggle;
		}
	}

	private void DebugFreezeCurrentPieceTimer()
	{
		if (!debugFreezeCurrentPieceTimer || currentState != States.RaceActive)
		{
			return;
		}
		int num = -1;
		foreach (KeyValuePair<ItemVehicle, int> item in vehicleCurrentPiece)
		{
			if (!item.Key)
			{
				continue;
			}
			ItemVehicle.VehicleSeat[] seats = item.Key.seats;
			foreach (ItemVehicle.VehicleSeat vehicleSeat in seats)
			{
				if ((bool)vehicleSeat.seatedPlayer && vehicleSeat.seatedPlayer.isLocal)
				{
					num = item.Value;
					break;
				}
			}
			if (num >= 0)
			{
				break;
			}
		}
		if (num < 0)
		{
			return;
		}
		foreach (ArenaRaceTrackPiece spawnedTrackPiece in spawnedTrackPieces)
		{
			if ((bool)spawnedTrackPiece && spawnedTrackPiece.pieceIndex == num && spawnedTrackPiece.countdownStarted)
			{
				spawnedTrackPiece.countdownTimer = 999f;
				break;
			}
		}
	}

	private void UpdateTimerUI()
	{
		if (!ArenaRaceTimerUI.instance || currentState != States.RaceActive || SemiFunc.IsSpectating())
		{
			return;
		}
		ItemVehicle itemVehicle = null;
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			if ((bool)item.Key && item.Key.isLocal)
			{
				itemVehicle = item.Value;
				break;
			}
		}
		if (!itemVehicle || !vehicleCurrentPiece.ContainsKey(itemVehicle))
		{
			return;
		}
		int num = vehicleCurrentPiece[itemVehicle];
		bool flag = false;
		foreach (ArenaRaceTrackPiece spawnedTrackPiece in spawnedTrackPieces)
		{
			if (!spawnedTrackPiece || spawnedTrackPiece.pieceIndex != num)
			{
				continue;
			}
			if (!spawnedTrackPiece.countdownStarted)
			{
				spawnedTrackPiece.StartCountdown();
			}
			float progress = 0f;
			ArenaRaceTrackPieceEnd componentInChildren = spawnedTrackPiece.GetComponentInChildren<ArenaRaceTrackPieceEnd>();
			if ((bool)componentInChildren)
			{
				Vector3 position = spawnedTrackPiece.transform.position;
				Vector3 position2 = componentInChildren.transform.position;
				float num2 = Vector3.Distance(position, position2);
				if (num2 > 0.01f)
				{
					progress = Mathf.Clamp01(Vector3.Distance(position, itemVehicle.transform.position) / num2);
				}
			}
			ArenaRaceTimerUI.instance.SetTimer(spawnedTrackPiece.countdownTimer, spawnedTrackPiece.pieceIndex, progress);
			flag = true;
			break;
		}
		if (!flag)
		{
			string text = "";
			foreach (ArenaRaceTrackPiece spawnedTrackPiece2 in spawnedTrackPieces)
			{
				if ((bool)spawnedTrackPiece2)
				{
					text = text + spawnedTrackPiece2.pieceIndex + "(cd:" + spawnedTrackPiece2.countdownStarted + " t:" + spawnedTrackPiece2.countdownTimer.ToString("F1") + ") ";
				}
			}
			ArenaRaceTimerUI.instance.SetTimer(0f, num, 1f);
		}
		int localPlayerPlace = GetLocalPlayerPlace();
		if (localPlayerPlace > 0)
		{
			ArenaRaceTimerUI.instance.SetPlace(localPlayerPlace);
		}
	}

	private float GetPlayerRaceScore(PlayerAvatar _player)
	{
		if (!playerVehicleMap.ContainsKey(_player))
		{
			return -1f;
		}
		ItemVehicle itemVehicle = playerVehicleMap[_player];
		if (!itemVehicle)
		{
			return -1f;
		}
		if (!vehicleCurrentPiece.ContainsKey(itemVehicle))
		{
			return -1f;
		}
		int num = vehicleCurrentPiece[itemVehicle];
		float num2 = 0f;
		bool flag = false;
		foreach (ArenaRaceTrackPiece spawnedTrackPiece in spawnedTrackPieces)
		{
			if (!spawnedTrackPiece || spawnedTrackPiece.pieceIndex != num)
			{
				continue;
			}
			ArenaRaceTrackPieceEnd componentInChildren = spawnedTrackPiece.GetComponentInChildren<ArenaRaceTrackPieceEnd>();
			if ((bool)componentInChildren)
			{
				Vector3 position = spawnedTrackPiece.transform.position;
				Vector3 position2 = componentInChildren.transform.position;
				float num3 = Vector3.Distance(position, position2);
				if (num3 > 0.01f)
				{
					num2 = Mathf.Clamp01(Vector3.Distance(position, itemVehicle.transform.position) / num3);
				}
				flag = true;
			}
			break;
		}
		if (!flag && cachedPieceEndPositions.ContainsKey(num))
		{
			Vector3 vector = cachedPieceEndPositions[num];
			Vector3 vector2 = (cachedPieceEndPositions.ContainsKey(num - 1) ? cachedPieceEndPositions[num - 1] : vector);
			float num4 = Vector3.Distance(vector2, vector);
			if (num4 > 0.01f)
			{
				num2 = Mathf.Clamp01(Vector3.Distance(vector2, itemVehicle.transform.position) / num4);
			}
		}
		return (float)num + num2;
	}

	private void UpdatePlacements()
	{
		if (currentState != States.RaceActive || playerVehicleMap == null || playerVehicleMap.Count == 0)
		{
			return;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			if ((bool)ArenaRaceTimerUI.instance)
			{
				ArenaRaceTimerUI.instance.OnPlacementsUpdated(placementOrder);
			}
			return;
		}
		placementUpdateTimer -= Time.deltaTime;
		if (placementUpdateTimer > 0f)
		{
			return;
		}
		placementUpdateTimer = 0.1f;
		List<PlayerAvatar> list = new List<PlayerAvatar>(placementOrder);
		List<KeyValuePair<PlayerAvatar, float>> list2 = new List<KeyValuePair<PlayerAvatar, float>>();
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			if ((bool)item.Key && !item.Key.isDisabled && !eliminatedPlayers.Contains(item.Key))
			{
				float playerRaceScore = GetPlayerRaceScore(item.Key);
				if (!(playerRaceScore < 0f))
				{
					list2.Add(new KeyValuePair<PlayerAvatar, float>(item.Key, playerRaceScore));
				}
			}
		}
		list2.Sort((KeyValuePair<PlayerAvatar, float> _a, KeyValuePair<PlayerAvatar, float> _b) => _b.Value.CompareTo(_a.Value));
		placementOrder.Clear();
		for (int num = 0; num < list2.Count; num++)
		{
			PlayerAvatar key = list2[num].Key;
			int num2 = num + 1;
			placementOrder.Add(key);
			if (playerPlacementCooldown.ContainsKey(key) && playerPlacementCooldown[key] > 0f)
			{
				playerPlacementCooldown[key] -= 0.1f;
			}
			else if (!playerPlacement.ContainsKey(key) || playerPlacement[key] != num2)
			{
				playerPlacement[key] = num2;
				if (playerPlacementCooldown.ContainsKey(key))
				{
					playerPlacementCooldown[key] = 0.1f;
				}
				else
				{
					playerPlacementCooldown[key] = 0.1f;
				}
			}
		}
		foreach (PlayerAvatar item2 in list)
		{
			bool num3 = placementOrder.Contains(item2);
			bool flag = eliminatedPlayers.Contains(item2);
			if (!num3 && !flag)
			{
				eliminatedPlayers.Add(item2);
				int num4 = list.IndexOf(item2);
				placementOrder.Add(item2);
				for (int num5 = 0; num5 < placementOrder.Count; num5++)
				{
					playerPlacement[placementOrder[num5]] = num5 + 1;
				}
				if ((bool)ArenaRaceTimerUI.instance)
				{
					ArenaRaceTimerUI.instance.OnPlayerEliminated(item2, num4);
				}
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("PlayerEliminatedFromRaceRPC", RpcTarget.Others, item2.photonView.ViewID, num4);
				}
			}
		}
		if ((bool)ArenaRaceTimerUI.instance)
		{
			ArenaRaceTimerUI.instance.OnPlacementsUpdated(placementOrder);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			SyncPlacementsToAll();
		}
	}

	private void SyncPlacementsToAll()
	{
		int[] array = new int[placementOrder.Count];
		for (int i = 0; i < placementOrder.Count; i++)
		{
			array[i] = placementOrder[i].photonView.ViewID;
		}
		bool flag = false;
		if (array.Length != lastSyncedPlacementViewIDs.Count)
		{
			flag = true;
		}
		else
		{
			for (int j = 0; j < array.Length; j++)
			{
				if (array[j] != lastSyncedPlacementViewIDs[j])
				{
					flag = true;
					break;
				}
			}
		}
		placementPeriodicSyncTimer -= 0.1f;
		if (flag || !(placementPeriodicSyncTimer > 0f))
		{
			placementPeriodicSyncTimer = 0.5f;
			lastSyncedPlacementViewIDs.Clear();
			lastSyncedPlacementViewIDs.AddRange(array);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SyncPlacementsRPC", RpcTarget.Others, array);
			}
			else
			{
				SyncPlacementsRPC(array);
			}
		}
	}

	internal int GetLocalPlayerPlace()
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
		if (!playerAvatar)
		{
			return -1;
		}
		if (!playerPlacement.ContainsKey(playerAvatar))
		{
			return -1;
		}
		return playerPlacement[playerAvatar];
	}

	internal int GetAlivePlayerCount()
	{
		int num = 0;
		foreach (KeyValuePair<PlayerAvatar, ItemVehicle> item in playerVehicleMap)
		{
			if ((bool)item.Key && !item.Key.isDisabled)
			{
				num++;
			}
		}
		return num;
	}

	public void StartRace()
	{
		StateSet(States.WaitForPlayers);
	}

	public void StartCountdown()
	{
		if (!debugSkipIntro && currentState == States.WaitForPlayers)
		{
			StateSet(States.Countdown);
		}
	}

	private void OverrideVehicleLightsOff()
	{
		if (currentState == States.HatchOpen || currentState == States.Falling || currentState == States.RaceActive || currentState == States.Winner || currentState == States.EveryoneLoser)
		{
			return;
		}
		foreach (ItemVehicle vehicle in vehicles)
		{
			if ((bool)vehicle)
			{
				vehicle.OverrideFrontLightOff();
			}
		}
	}

	private void RaceLightUpdate()
	{
		if ((bool)raceLight)
		{
			PlayerAvatar playerAvatar = PlayerAvatar.instance;
			if ((bool)playerAvatar && (playerAvatar.isDisabled || playerAvatar.deadSet))
			{
				raceLightIntensityTarget = 0f;
			}
			raceLightIntensityCurrent = Mathf.Lerp(raceLightIntensityCurrent, raceLightIntensityTarget, Time.deltaTime * 3f);
			raceLight.intensity = raceLightIntensityCurrent;
			raceLight.transform.position = SemiFunc.MainCamera().transform.position;
			if (raceLightIntensityTarget == 0f && raceLightIntensityCurrent < 0.01f)
			{
				UnityEngine.Object.Destroy(raceLight.gameObject);
				raceLight = null;
			}
		}
	}

	public void StartRoomDisable()
	{
		StartRoom componentInParent = GetComponentInParent<StartRoom>();
		if ((bool)componentInParent)
		{
			base.transform.SetParent(componentInParent.transform.parent, worldPositionStays: true);
			componentInParent.gameObject.SetActive(value: false);
		}
	}

	public void OnStartingPiecePlunge()
	{
		if (!arenaStartStuffMoving && (bool)arenaStartStuff)
		{
			arenaStartStuffMoving = true;
			arenaStartStuffOriginalPosition = arenaStartStuff.position;
			arenaStartStuffSpeed = 30f;
		}
	}

	private void ArenaStartStuffUpdate()
	{
		if (arenaStartStuffMoving && (bool)arenaStartStuff)
		{
			arenaStartStuffSpeed += 20f * Time.deltaTime;
			arenaStartStuff.position += Vector3.up * arenaStartStuffSpeed * Time.deltaTime;
			if (arenaStartStuff.position.y >= arenaStartStuffOriginalPosition.y + 500f)
			{
				arenaStartStuff.position = arenaStartStuffOriginalPosition + Vector3.up * 500f;
				arenaStartStuffMoving = false;
			}
		}
	}

	private void CategorizePhysGrabObjects()
	{
		physGrabObjectsByVolume.Clear();
		foreach (ArenaRaceSpawnObject physGrabObjectPrefab in physGrabObjectPrefabs)
		{
			if (physGrabObjectPrefab.prefab.IsValid())
			{
				if (!physGrabObjectsByVolume.ContainsKey(physGrabObjectPrefab.volumeType))
				{
					physGrabObjectsByVolume[physGrabObjectPrefab.volumeType] = new List<PrefabRef>();
				}
				physGrabObjectsByVolume[physGrabObjectPrefab.volumeType].Add(physGrabObjectPrefab.prefab);
			}
		}
	}

	public List<PrefabRef> GetPhysGrabObjectsForVolume(ValuableVolume.Type _volumeType)
	{
		if (physGrabObjectsByVolume.TryGetValue(_volumeType, out var value))
		{
			return value;
		}
		return null;
	}
}
