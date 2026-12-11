using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomVolumeCheck : MonoBehaviour
{
	public List<RoomVolume> CurrentRooms;

	public bool Continuous = true;

	internal float PauseCheckTimer;

	private LayerMask Mask;

	[Space]
	public bool DebugCheckPosition;

	public Vector3 CheckPosition = Vector3.one;

	public Vector3 currentSize = Vector3.one;

	internal bool inTruck;

	internal bool inTruckPrevious;

	internal bool inExtractionPoint;

	private bool checkActive;

	private bool wasInRoom;

	private PlayerAvatar player;

	private ValuableObject valuableObject;

	private bool gizmoIsCapsule;

	private Matrix4x4 gizmoBoxMatrix;

	private Vector3 gizmoCapsulePoint0;

	private Vector3 gizmoCapsulePoint1;

	private float gizmoCapsuleRadius;

	private void Awake()
	{
		player = GetComponentInParent<PlayerAvatar>();
		valuableObject = GetComponent<ValuableObject>();
		Mask = LayerMask.GetMask("RoomVolume");
		CheckStart();
	}

	private void OnEnable()
	{
		CheckStart();
	}

	private void OnDisable()
	{
		checkActive = false;
		StopAllCoroutines();
	}

	public void CheckSet()
	{
		inTruck = false;
		inExtractionPoint = false;
		CurrentRooms.Clear();
		Collider[] array;
		if ((bool)player && TryGetPlayerCapsule(out var point, out var point2, out var radius))
		{
			array = Physics.OverlapCapsule(point, point2, radius, Mask);
			gizmoIsCapsule = true;
			gizmoCapsulePoint0 = point;
			gizmoCapsulePoint1 = point2;
			gizmoCapsuleRadius = radius;
		}
		else
		{
			Vector3 localScale = currentSize;
			if (localScale == Vector3.zero)
			{
				localScale = base.transform.localScale;
			}
			Vector3 vector = base.transform.position + base.transform.rotation * CheckPosition;
			Vector3 vector2 = localScale / 2f;
			Quaternion rotation = base.transform.rotation;
			array = Physics.OverlapBox(vector, vector2, rotation, Mask);
			gizmoIsCapsule = false;
			gizmoBoxMatrix = Matrix4x4.TRS(vector, rotation, vector2 * 2f);
		}
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			RoomVolume roomVolume = collider.transform.GetComponent<RoomVolume>();
			if (!roomVolume)
			{
				roomVolume = collider.transform.GetComponentInParent<RoomVolume>();
			}
			if (!CurrentRooms.Contains(roomVolume))
			{
				CurrentRooms.Add(roomVolume);
			}
			if (roomVolume.Truck)
			{
				inTruck = true;
			}
			if (roomVolume.Extraction)
			{
				inExtractionPoint = true;
			}
		}
		if ((bool)player)
		{
			if (CurrentRooms.Count > 0)
			{
				bool flag = true;
				MapModule mapModule = CurrentRooms[0].MapModule;
				foreach (RoomVolume currentRoom in CurrentRooms)
				{
					if (mapModule != currentRoom.MapModule)
					{
						flag = false;
						break;
					}
				}
				if (flag && CurrentRooms[0].SetExplored() && (bool)player && player.isLocal && (bool)TruckSafetySpawnPoint.instance)
				{
					float num = Vector3.Distance(player.playerTransform.position, TruckSafetySpawnPoint.instance.transform.position) / 20f;
					ProgressionManager.instance.roundPointsScouting += 100f * num;
				}
			}
			else if (Debug.isDebugBuild && wasInRoom && (bool)player && player.isLocal)
			{
				string text = "Player: Not in RoomVolume: ";
				if (SemiFunc.GetModuleAtPosition(player.playerTransform.position, out var module, out var localPosition))
				{
					text = text + "\n     Module Name: " + module?.name;
					text = text + "\n     Local Position: " + localPosition;
				}
				else
				{
					text += "\n     Module Name: N/A";
					text = text + "\n     Position: " + player.playerTransform.position;
				}
				Debug.LogError(text + "\n", module?.gameObject ?? base.gameObject);
			}
		}
		wasInRoom = CurrentRooms.Count > 0;
		TutorialExtractionReminderLogic();
	}

	private bool TryGetPlayerCapsule(out Vector3 point0, out Vector3 point1, out float radius)
	{
		point0 = default;
		point1 = default;
		radius = 0f;
		CapsuleCollider capsuleCollider = null;
		if (player.isTumbling && (bool)player.tumble)
		{
			Collider[] colliders = player.tumble.colliders;
			for (int i = 0; i < colliders.Length; i++)
			{
				if (colliders[i] is CapsuleCollider capsuleCollider2)
				{
					capsuleCollider = capsuleCollider2;
					break;
				}
			}
		}
		else if (player.isLocal && (bool)PlayerController.instance)
		{
			capsuleCollider = PlayerController.instance.col as CapsuleCollider;
		}
		else if ((bool)player.playerAvatarCollision)
		{
			capsuleCollider = player.playerAvatarCollision.Collider;
		}
		if (!capsuleCollider)
		{
			return false;
		}
		SemiFunc.CapsuleColliderGetWorldPoints(capsuleCollider, capsuleCollider.transform.position, out point0, out point1, out radius);
		return true;
	}

	private IEnumerator Check()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(0.5f);
		while (true)
		{
			if (PauseCheckTimer > 0f)
			{
				PauseCheckTimer -= 0.5f;
				yield return new WaitForSeconds(0.5f);
				continue;
			}
			CheckSet();
			if (Continuous)
			{
				if ((bool)player)
				{
					yield return new WaitForSeconds(0.1f);
				}
				else
				{
					yield return new WaitForSeconds(0.5f);
				}
				continue;
			}
			break;
		}
	}

	private void CheckStart()
	{
		if (!checkActive)
		{
			checkActive = true;
			StartCoroutine(Check());
		}
	}

	private void TutorialExtractionReminderLogic()
	{
		if (inTruckPrevious != inTruck)
		{
			inTruckPrevious = inTruck;
			if (inTruck && TutorialDirector.instance.extractionReminderActive && (bool)valuableObject)
			{
				TutorialDirector.instance.ExtractionReminderValuable(valuableObject);
			}
		}
	}

	private void OnDrawGizmosSelected()
	{
		if (!DebugCheckPosition)
		{
			return;
		}
		Gizmos.color = new Color(1f, 0f, 0.79f, 1f);
		if (!Application.isPlaying)
		{
			Vector3 localScale = currentSize;
			if (localScale == Vector3.zero)
			{
				localScale = base.transform.localScale;
			}
			Vector3 pos = base.transform.position + base.transform.rotation * CheckPosition;
			Vector3 vector = localScale / 2f;
			Quaternion rotation = base.transform.rotation;
			gizmoIsCapsule = false;
			gizmoBoxMatrix = Matrix4x4.TRS(pos, rotation, vector * 2f);
		}
		if (gizmoIsCapsule)
		{
			Gizmos.matrix = Matrix4x4.identity;
			Gizmos.DrawWireSphere(gizmoCapsulePoint0, gizmoCapsuleRadius);
			Gizmos.DrawWireSphere(gizmoCapsulePoint1, gizmoCapsuleRadius);
			Gizmos.DrawLine(gizmoCapsulePoint0 + Vector3.forward * gizmoCapsuleRadius, gizmoCapsulePoint1 + Vector3.forward * gizmoCapsuleRadius);
			Gizmos.DrawLine(gizmoCapsulePoint0 - Vector3.forward * gizmoCapsuleRadius, gizmoCapsulePoint1 - Vector3.forward * gizmoCapsuleRadius);
			Gizmos.DrawLine(gizmoCapsulePoint0 + Vector3.right * gizmoCapsuleRadius, gizmoCapsulePoint1 + Vector3.right * gizmoCapsuleRadius);
			Gizmos.DrawLine(gizmoCapsulePoint0 - Vector3.right * gizmoCapsuleRadius, gizmoCapsulePoint1 - Vector3.right * gizmoCapsuleRadius);
		}
		else
		{
			Gizmos.matrix = gizmoBoxMatrix;
			Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
		}
	}
}
