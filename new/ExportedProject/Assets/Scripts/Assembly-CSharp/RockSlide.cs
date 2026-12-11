using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class RockSlide : MonoBehaviour
{
	public enum State
	{
		WaitingForPlayer = 0,
		InitialDelay = 1,
		WaitingForPlayerReset = 2,
		Ready = 3,
		Cooldown = 4,
		Done = 5
	}

	public PrefabRef rockPrefab;

	public Vector2Int rockCount = new Vector2Int(4, 8);

	[Tooltip("how many slides fire in a row at this spawn")]
	public Vector2Int slideCount = new Vector2Int(1, 3);

	[Tooltip("gap between back to back slides")]
	public Vector2 slideGap = new Vector2(2f, 4f);

	[Tooltip("quiet beat after the sound before the rocks start falling")]
	public Vector2 spawnDelay = new Vector2(1.5f, 2.5f);

	[Tooltip("rocks fall across this many seconds, bigger = more spread out")]
	public float spawnDuration = 3f;

	public float rockSpawnSpread = 1.5f;

	public float rockSpawnMinDistance = 1f;

	public int spawnPlacementAttempts = 16;

	public float targetSpread = 3f;

	[Range(1f, 90f)]
	public float placementAngle = 35f;

	[Tooltip("target has to sit inside this distance band, down the slide cone, for the slide to trigger")]
	public Vector2 triggerDistanceRange = new Vector2(25f, 60f);

	[Tooltip("auto-capped to the inner trigger distance so the band always has a live zone just outside the suppression sphere")]
	public float playerSeeDistance = 25f;

	public float rockslideRadius = 10f;

	[Tooltip("how many separate rock slide events this spawn can do before it is done")]
	public Vector2Int rockSlideCount = new Vector2Int(1, 3);

	[Range(0f, 100f)]
	[Tooltip("chance that this spawn will activate at all after the first player trigger")]
	public int rockSlideRisk = 100;

	[Tooltip("wait after the first player trigger, 0-300 seconds is the 0-5 min band")]
	public Vector2 triggerDelay = new Vector2(0f, 300f);

	[Tooltip("wait between rock slide events, 120-900 seconds is the 2-15 min band")]
	public Vector2 cooldown = new Vector2(120f, 900f);

	public float shakeStrength = 6f;

	public float shakeTime = 1f;

	public float shakeImpactStrength = 10f;

	public Sound triggerSound;

	public bool debugDetection;

	private PhotonView photonView;

	private State currentState;

	private float stateTimer;

	private int rockSlidesMax;

	private int rockSlidesDone;

	private int visionObstructMask;

	private Vector3 SlideDirection => -base.transform.up;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		visionObstructMask = (int)SemiFunc.LayerMaskGetVisionObstruct() & ~(1 << LayerMask.NameToLayer("Player"));
	}

	private void Update()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			StateMachine();
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.WaitingForPlayer:
			StateWaitingForPlayer();
			break;
		case State.InitialDelay:
			StateInitialDelay();
			break;
		case State.WaitingForPlayerReset:
			StateWaitingForPlayerReset();
			break;
		case State.Ready:
			StateReady();
			break;
		case State.Cooldown:
			StateCooldown();
			break;
		}
	}

	private void StateWaitingForPlayer()
	{
		if (!SemiFunc.PerSecond(2f, this))
		{
			return;
		}
		PlayerAvatar playerAvatar = FindTarget();
		if ((bool)playerAvatar)
		{
			rockSlidesMax = Random.Range(rockSlideCount.x, rockSlideCount.y + 1);
			if (Random.Range(0, 100) >= rockSlideRisk)
			{
				DebugDetection(playerAvatar.playerName + " triggered the risk roll, this spawn will stay quiet");
				StateSet(State.Done);
			}
			else
			{
				stateTimer = Random.Range(triggerDelay.x, triggerDelay.y);
				DebugDetection(playerAvatar.playerName + " triggered the risk roll, armed for " + stateTimer.ToString("F0") + " seconds");
				StateSet(State.InitialDelay);
			}
		}
	}

	private void StateInitialDelay()
	{
		StateTimerTick();
		if (!(stateTimer > 0f))
		{
			StateSet(State.WaitingForPlayerReset);
		}
	}

	private void StateWaitingForPlayerReset()
	{
		if (SemiFunc.PerSecond(2f, this) && !FindTarget())
		{
			StateSet(State.Ready);
		}
	}

	private void StateReady()
	{
		if (SemiFunc.PerSecond(2f, this))
		{
			PlayerAvatar playerAvatar = FindTarget();
			if ((bool)playerAvatar)
			{
				TriggerRockSlide(playerAvatar);
			}
		}
	}

	private void StateCooldown()
	{
		StateTimerTick();
		if (!(stateTimer > 0f))
		{
			StateSet(State.WaitingForPlayerReset);
		}
	}

	private void StateSet(State _state)
	{
		if (currentState != _state)
		{
			currentState = _state;
		}
	}

	private PlayerAvatar FindTarget()
	{
		PlayerAvatar playerAvatar = null;
		float num = float.MaxValue;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!PlayerIsValid(item))
			{
				continue;
			}
			Vector3 vector = Vector3.Lerp(item.transform.position, item.PlayerVisionTarget.VisionTransform.position, 0.5f) - base.transform.position;
			float magnitude = vector.magnitude;
			if (magnitude < 0.01f)
			{
				continue;
			}
			float num2 = Vector3.Angle(SlideDirection, vector);
			bool flag = magnitude <= playerSeeDistance;
			bool flag2 = magnitude >= triggerDistanceRange.x && magnitude <= triggerDistanceRange.y && num2 <= placementAngle;
			if (!flag && !flag2)
			{
				DebugDetection(item.playerName + " out of the green wedge: " + magnitude.ToString("F1") + "m at " + num2.ToString("F0") + "deg (needs " + triggerDistanceRange.x + "-" + triggerDistanceRange.y + "m within " + placementAngle + "deg)");
			}
			else if (Physics.Raycast(base.transform.position, vector / magnitude, magnitude, visionObstructMask, QueryTriggerInteraction.Ignore))
			{
				DebugDetection(item.playerName + " blocked, no line of sight from the spawner pivot");
			}
			else
			{
				if (flag)
				{
					DebugDetection(item.playerName + " inside the suppression radius, slide held back");
					return null;
				}
				if (flag2 && magnitude < num)
				{
					num = magnitude;
					playerAvatar = item;
				}
			}
		}
		if ((bool)playerAvatar)
		{
			DebugDetection(playerAvatar.playerName + " locked as trigger target");
		}
		return playerAvatar;
	}

	private void DebugDetection(string _message)
	{
		if (debugDetection)
		{
			SemiFunc.Log("rockslide: " + _message, base.gameObject, Color.yellow);
		}
	}

	private bool PlayerIsValid(PlayerAvatar _player)
	{
		if (!_player)
		{
			return false;
		}
		if (_player.deadSet)
		{
			return false;
		}
		if (_player.isDisabled)
		{
			return false;
		}
		if (_player.spectating)
		{
			return false;
		}
		return true;
	}

	private void TriggerRockSlide(PlayerAvatar _target)
	{
		rockSlidesDone++;
		if (rockSlidesDone >= rockSlidesMax)
		{
			StateSet(State.Done);
		}
		else
		{
			stateTimer = Random.Range(cooldown.x, cooldown.y);
			StateSet(State.Cooldown);
		}
		StartCoroutine(RockSlideSequence(_target.transform.position));
	}

	private IEnumerator RockSlideSequence(Vector3 _targetPosition)
	{
		int _slides = Random.Range(slideCount.x, slideCount.y + 1);
		for (int _i = 0; _i < _slides; _i++)
		{
			FireRockSlide(_targetPosition);
			yield return new WaitForSeconds(Random.Range(slideGap.x, slideGap.y));
		}
	}

	private void FireRockSlide(Vector3 _targetPosition)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("RockSlideRPC", RpcTarget.All, _targetPosition);
		}
		else
		{
			RockSlideRPC(_targetPosition);
		}
	}

	[PunRPC]
	private void RockSlideRPC(Vector3 _targetPosition, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			triggerSound.Play(base.transform.position);
			SemiFunc.CameraShakeDistance(_targetPosition, shakeStrength, shakeTime, 0f, rockslideRadius);
			SemiFunc.CameraShakeImpactDistance(_targetPosition, shakeImpactStrength, shakeTime, 0f, rockslideRadius);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				StartCoroutine(SpawnRocks(_targetPosition));
			}
		}
	}

	private IEnumerator SpawnRocks(Vector3 _targetPosition)
	{
		yield return new WaitForSeconds(Random.Range(spawnDelay.x, spawnDelay.y));
		int _count = Random.Range(rockCount.x, rockCount.y + 1);
		float _delay = spawnDuration / (float)_count;
		List<Vector3> _usedPositions = new List<Vector3>();
		for (int _i = 0; _i < _count; _i++)
		{
			SpawnRock(_targetPosition, _usedPositions);
			yield return new WaitForSeconds(_delay);
		}
	}

	private void SpawnRock(Vector3 _targetPosition, List<Vector3> _usedPositions)
	{
		if (rockPrefab.IsValid() && TryGetSpawnPosition(_usedPositions, out var _spawnPosition))
		{
			_usedPositions.Add(_spawnPosition);
			Vector3 vector = Vector3.ProjectOnPlane(Random.insideUnitSphere * targetSpread, SlideDirection);
			Vector3 normalized = (_targetPosition + vector - _spawnPosition).normalized;
			GameObject gameObject = ((!SemiFunc.IsMultiplayer()) ? Object.Instantiate(rockPrefab.Prefab, _spawnPosition, Random.rotation) : PhotonNetwork.Instantiate(rockPrefab.ResourcePath, _spawnPosition, Random.rotation, 0));
			RockSlideRock component = gameObject.GetComponent<RockSlideRock>();
			if ((bool)component)
			{
				float sizeMultiplier = Random.Range(component.sizeRange.x, component.sizeRange.y);
				component.Launch(normalized, sizeMultiplier);
			}
		}
	}

	private bool TryGetSpawnPosition(List<Vector3> _usedPositions, out Vector3 _spawnPosition)
	{
		for (int i = 0; i < spawnPlacementAttempts; i++)
		{
			Vector3 vector = base.transform.position + Random.insideUnitSphere * rockSpawnSpread;
			if (PositionHasClearView(vector) && !PositionOverlaps(vector, _usedPositions))
			{
				_spawnPosition = vector;
				return true;
			}
		}
		_spawnPosition = Vector3.zero;
		return false;
	}

	private bool PositionHasClearView(Vector3 _position)
	{
		Vector3 vector = _position - base.transform.position;
		float magnitude = vector.magnitude;
		if (magnitude < 0.01f)
		{
			return true;
		}
		return !Physics.Raycast(base.transform.position, vector / magnitude, magnitude, visionObstructMask, QueryTriggerInteraction.Ignore);
	}

	private bool PositionOverlaps(Vector3 _position, List<Vector3> _usedPositions)
	{
		foreach (Vector3 _usedPosition in _usedPositions)
		{
			if (Vector3.Distance(_position, _usedPosition) < rockSpawnMinDistance)
			{
				return true;
			}
		}
		return false;
	}

	private void StateTimerTick()
	{
		if (stateTimer > 0f)
		{
			stateTimer -= Time.deltaTime;
		}
	}
}
