using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ArenaRaceTrackPiece : MonoBehaviour, IPunInstantiateMagicCallback
{
	public float minimumClearanceTime = 5f;

	internal int pieceIndex;

	internal List<GameObject> spawnedObjects = new List<GameObject>();

	private bool registered;

	internal bool countdownStarted;

	private bool warningPhaseStarted;

	internal float countdownTimer;

	private float countdownDuration;

	private int lastBeepSecond;

	private Light warningLight;

	private GameObject warningLightObject;

	private bool plunging;

	private float plungeSpeed = 30f;

	private Vector3 originalPosition;

	private Vector3 soundPlayPosition;

	private bool localPlayerOnPiece;

	private float spawnedObjectDestroyTimer;

	private float spawnedObjectDestroyInterval;

	private int spawnedObjectDestroyIndex;

	public void OnPhotonInstantiate(PhotonMessageInfo _info)
	{
		object[] instantiationData = _info.photonView.InstantiationData;
		if (instantiationData != null && instantiationData.Length >= 1)
		{
			pieceIndex = (int)instantiationData[0];
			TryRegister();
		}
	}

	private void TryRegister()
	{
		if (!registered && (bool)ArenaRace.instance)
		{
			ArenaRace.instance.RegisterTrackPiece(this);
			registered = true;
		}
	}

	public void StartCountdown()
	{
		if (!countdownStarted)
		{
			ArenaRace instance = ArenaRace.instance;
			float t = Mathf.Clamp01((float)instance.totalPiecesDisappeared / (float)instance.pieceCountdownScalePieceCount);
			float num = Mathf.Lerp(minimumClearanceTime * 2f, minimumClearanceTime, t);
			int num2 = Mathf.Max(1, instance.pieceCountdownScaleEndPieceCount - instance.pieceCountdownScalePieceCount);
			float t2 = Mathf.Clamp01((float)(instance.totalPiecesDisappeared - instance.pieceCountdownScalePieceCount) / (float)num2);
			num = Mathf.Lerp(num, minimumClearanceTime * instance.pieceCountdownScaleEndMultiplier, t2);
			countdownStarted = true;
			countdownDuration = num;
			countdownTimer = num;
			originalPosition = base.transform.position;
		}
	}

	public void StartCountdown(float _duration)
	{
		if (!countdownStarted)
		{
			countdownStarted = true;
			countdownDuration = _duration;
			countdownTimer = _duration;
			originalPosition = base.transform.position;
		}
	}

	private void StartWarningPhase()
	{
		if (!warningPhaseStarted)
		{
			warningPhaseStarted = true;
			Bounds bounds = CalculateBounds();
			soundPlayPosition = new Vector3(bounds.center.x, base.transform.position.y, bounds.center.z);
		}
	}

	private void CreateWarningLight()
	{
		if (!warningLightObject)
		{
			warningLightObject = new GameObject("WarningLight");
			warningLight = warningLightObject.AddComponent<Light>();
			warningLight.type = LightType.Point;
			warningLight.color = new Color(0.5f, 0f, 0f);
			warningLight.intensity = 1f;
			warningLight.range = 20f;
		}
	}

	private void DestroyWarningLight()
	{
		if ((bool)warningLightObject)
		{
			Object.Destroy(warningLightObject);
			warningLightObject = null;
			warningLight = null;
		}
	}

	private bool LocalPlayerOnThisPiece()
	{
		foreach (KeyValuePair<ItemVehicle, int> item in ArenaRace.instance.vehicleCurrentPiece)
		{
			if (item.Value != pieceIndex || !item.Key)
			{
				continue;
			}
			ItemVehicle.VehicleSeat[] seats = item.Key.seats;
			foreach (ItemVehicle.VehicleSeat vehicleSeat in seats)
			{
				if ((bool)vehicleSeat.seatedPlayer && vehicleSeat.seatedPlayer.isLocal)
				{
					return true;
				}
			}
		}
		return false;
	}

	private Bounds CalculateBounds()
	{
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
		Bounds bounds = componentsInChildren[0].bounds;
		for (int i = 1; i < componentsInChildren.Length; i++)
		{
			bounds.Encapsulate(componentsInChildren[i].bounds);
		}
		return bounds;
	}

	private void Update()
	{
		if (!registered)
		{
			TryRegister();
		}
		if (countdownStarted && !plunging)
		{
			CountdownLogic();
		}
		if (plunging)
		{
			PlungeLogic();
		}
	}

	private void CountdownLogic()
	{
		countdownTimer -= Time.deltaTime;
		float pieceWarningDuration = ArenaRace.instance.pieceWarningDuration;
		if (countdownTimer <= pieceWarningDuration && !warningPhaseStarted)
		{
			StartWarningPhase();
		}
		if (warningPhaseStarted)
		{
			localPlayerOnPiece = LocalPlayerOnThisPiece();
			float t = 1f - Mathf.Clamp01(countdownTimer / pieceWarningDuration);
			if (localPlayerOnPiece && !SemiFunc.Photosensitivity())
			{
				if (!warningLightObject)
				{
					CreateWarningLight();
				}
				Vector3 position = PlayerController.instance.transform.position;
				warningLightObject.transform.position = position + Vector3.up * 0.5f;
				float num = countdownTimer - Mathf.Floor(countdownTimer);
				float t2 = num * num;
				float num2 = Mathf.Lerp(1f, 10f, t);
				float num3 = Mathf.Lerp(0.2f, 2f, t);
				warningLight.intensity = Mathf.Lerp(num3, num2, t2);
				warningLight.color = Color.Lerp(new Color(0.3f, 0f, 0f), Color.red, t);
			}
			else
			{
				DestroyWarningLight();
			}
			int num4 = Mathf.CeilToInt(countdownTimer);
			if (num4 != lastBeepSecond && num4 >= 0)
			{
				lastBeepSecond = num4;
				if (localPlayerOnPiece)
				{
					ArenaRace.instance.soundPieceCountdownBeep.Play(PlayerController.instance.transform.position);
				}
			}
		}
		if (countdownTimer <= 0f)
		{
			StartPlunge();
		}
	}

	private void StartPlunge()
	{
		plunging = true;
		if (localPlayerOnPiece)
		{
			ArenaRace.instance.soundPiecePlunge.Play(PlayerController.instance.transform.position);
			PlayerAvatar instance = PlayerAvatar.instance;
			if ((bool)instance && !instance.isDisabled && !instance.deadSet)
			{
				GameDirector.instance.CameraShake.Shake(3f, 0.2f);
				GameDirector.instance.CameraImpact.Shake(5f, 0.08f);
			}
		}
		DestroyWarningLight();
		if (pieceIndex == 0)
		{
			ArenaRace.instance.OnStartingPiecePlunge();
		}
		if (pieceIndex == 4)
		{
			ArenaRace.instance.StartRoomDisable();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && spawnedObjects.Count > 0)
		{
			spawnedObjectDestroyInterval = 1f / (float)spawnedObjects.Count;
			spawnedObjectDestroyTimer = 0f;
			spawnedObjectDestroyIndex = 0;
		}
	}

	private void DestroySpawnedObjectsOverTime()
	{
		if (spawnedObjectDestroyIndex < spawnedObjects.Count)
		{
			spawnedObjectDestroyTimer -= Time.deltaTime;
			if (!(spawnedObjectDestroyTimer > 0f))
			{
				spawnedObjectDestroyTimer = spawnedObjectDestroyInterval;
				DestroyNextSpawnedObject();
			}
		}
	}

	private void DestroyNextSpawnedObject()
	{
		if (spawnedObjectDestroyIndex >= spawnedObjects.Count)
		{
			return;
		}
		GameObject gameObject = spawnedObjects[spawnedObjectDestroyIndex];
		spawnedObjectDestroyIndex++;
		if ((bool)gameObject)
		{
			PhysGrabObjectImpactDetector component = gameObject.GetComponent<PhysGrabObjectImpactDetector>();
			if ((bool)component)
			{
				component.DestroyObject();
			}
		}
	}

	private void DestroyRemainingSpawnedObjects()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			while (spawnedObjectDestroyIndex < spawnedObjects.Count)
			{
				DestroyNextSpawnedObject();
			}
		}
	}

	private void OnDestroy()
	{
		DestroyRemainingSpawnedObjects();
	}

	private void PlungeLogic()
	{
		plungeSpeed += 20f * Time.deltaTime;
		base.transform.position += Vector3.down * plungeSpeed * Time.deltaTime;
		DestroySpawnedObjectsOverTime();
		if (base.transform.position.y < originalPosition.y - 50f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
