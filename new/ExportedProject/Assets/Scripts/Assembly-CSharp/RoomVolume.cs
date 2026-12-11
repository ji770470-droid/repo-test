using System.Collections;
using UnityEngine;

public class RoomVolume : MonoBehaviour
{
	public bool Truck;

	public bool Extraction;

	[Space]
	public Color Color = Color.blue;

	[Space]
	public bool priorityVolume;

	public int priority;

	[Space]
	public ReverbPreset ReverbPreset;

	public RoomAmbience RoomAmbience;

	public LevelAmbience RoomAmbienceOverride;

	public RoomAmbientLight RoomAmbientLight;

	public RoomFog RoomFog;

	[Space]
	public float RoomTransitionSpeedMultiplier = 1f;

	public Module Module;

	public MapModule MapModule;

	private bool Explored;

	private void Awake()
	{
		Module = GetComponentInParent<Module>();
		RoomVolume[] componentsInChildren = GetComponentsInChildren<RoomVolume>(includeInactive: true);
		foreach (RoomVolume roomVolume in componentsInChildren)
		{
			if (roomVolume != this)
			{
				Object.Destroy(roomVolume);
			}
		}
		Collider[] componentsInChildren2 = GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider obj in componentsInChildren2)
		{
			obj.isTrigger = true;
			obj.gameObject.layer = LayerMask.NameToLayer("RoomVolume");
		}
	}

	private void Start()
	{
		StartCoroutine(Setup());
	}

	private IEnumerator Setup()
	{
		yield return new WaitForSeconds(0.1f);
		BoxCollider[] componentsInChildren = GetComponentsInChildren<BoxCollider>();
		foreach (BoxCollider boxCollider in componentsInChildren)
		{
			Vector3 halfExtents = boxCollider.size * 0.5f;
			halfExtents.x *= Mathf.Abs(boxCollider.transform.lossyScale.x);
			halfExtents.y *= Mathf.Abs(boxCollider.transform.lossyScale.y);
			halfExtents.z *= Mathf.Abs(boxCollider.transform.lossyScale.z);
			Collider[] array = Physics.OverlapBox(boxCollider.transform.TransformPoint(boxCollider.center), halfExtents, boxCollider.transform.rotation, LayerMask.GetMask("Other"), QueryTriggerInteraction.Collide);
			for (int j = 0; j < array.Length; j++)
			{
				LevelPoint component = array[j].transform.GetComponent<LevelPoint>();
				if ((bool)component)
				{
					component.Room = this;
				}
			}
		}
		MeshCollider[] componentsInChildren2 = GetComponentsInChildren<MeshCollider>();
		foreach (MeshCollider meshCollider in componentsInChildren2)
		{
			Collider[] array = Physics.OverlapBox(meshCollider.bounds.center, meshCollider.bounds.size, meshCollider.transform.rotation, LayerMask.GetMask("Other"), QueryTriggerInteraction.Collide);
			for (int j = 0; j < array.Length; j++)
			{
				LevelPoint component2 = array[j].transform.GetComponent<LevelPoint>();
				if ((bool)component2)
				{
					component2.Room = this;
				}
			}
		}
		if (!Extraction && !Truck && !Module.StartRoom)
		{
			componentsInChildren = GetComponentsInChildren<BoxCollider>();
			foreach (BoxCollider boxCollider2 in componentsInChildren)
			{
				Vector3 scale = boxCollider2.size * 0.5f;
				scale.x *= Mathf.Abs(boxCollider2.transform.lossyScale.x);
				scale.y *= Mathf.Abs(boxCollider2.transform.lossyScale.y);
				scale.z *= Mathf.Abs(boxCollider2.transform.lossyScale.z);
				Vector3 position = boxCollider2.transform.TransformPoint(boxCollider2.center);
				Vector3 euler = new Vector3(0f, boxCollider2.transform.rotation.eulerAngles.y, 0f);
				MapModule = Map.Instance.AddRoomVolume(base.gameObject, position, Quaternion.Euler(euler), scale, Module);
			}
			componentsInChildren2 = GetComponentsInChildren<MeshCollider>();
			foreach (MeshCollider meshCollider2 in componentsInChildren2)
			{
				Vector3 scale2 = meshCollider2.transform.lossyScale * 0.5f;
				Vector3 position2 = meshCollider2.transform.position;
				Quaternion rotation = meshCollider2.transform.rotation;
				MapModule = Map.Instance.AddRoomVolume(base.gameObject, position2, rotation, scale2, Module, meshCollider2.sharedMesh);
			}
			if ((SemiFunc.RunIsShop() || SemiFunc.RunIsArena()) && (bool)MapModule)
			{
				MapModule.Hide();
			}
		}
	}

	public bool SetExplored()
	{
		if (Explored)
		{
			return false;
		}
		Explored = true;
		if ((bool)MapModule)
		{
			MapModule.Hide();
		}
		return true;
	}

	private void DrawGizmos(float _alphaBaseLines, float _alphaBase, float _alphaWire)
	{
		Matrix4x4 matrix = Gizmos.matrix;
		float thickness = 3f;
		BoxCollider[] componentsInChildren = GetComponentsInChildren<BoxCollider>();
		foreach (BoxCollider boxCollider in componentsInChildren)
		{
			Quaternion rotation = boxCollider.transform.rotation;
			Vector3 vector = boxCollider.size * 0.5f;
			vector.x *= Mathf.Abs(boxCollider.transform.lossyScale.x);
			vector.y *= Mathf.Abs(boxCollider.transform.lossyScale.y);
			vector.z *= Mathf.Abs(boxCollider.transform.lossyScale.z);
			Vector3 vector2 = boxCollider.transform.TransformPoint(boxCollider.center);
			Vector3[] array = new Vector3[4]
			{
				vector2 + rotation * new Vector3(0f - vector.x, 0f - vector.y, 0f - vector.z),
				vector2 + rotation * new Vector3(vector.x, 0f - vector.y, 0f - vector.z),
				vector2 + rotation * new Vector3(vector.x, 0f - vector.y, vector.z),
				vector2 + rotation * new Vector3(0f - vector.x, 0f - vector.y, vector.z)
			};
			Gizmos.color = new Color(Color.r, Color.g, Color.b, _alphaBaseLines);
			SemiFunc.DrawLine(array[0], array[1], thickness);
			SemiFunc.DrawLine(array[1], array[2], thickness);
			SemiFunc.DrawLine(array[2], array[3], thickness);
			SemiFunc.DrawLine(array[3], array[0], thickness);
			Gizmos.matrix = Matrix4x4.TRS(vector2, rotation, Vector3.one);
			Color color = Color;
			color.a = _alphaWire;
			Gizmos.color = color;
			Gizmos.DrawWireCube(Vector3.zero, vector * 2f);
		}
		Gizmos.matrix = matrix;
		MeshCollider[] componentsInChildren2 = GetComponentsInChildren<MeshCollider>();
		foreach (MeshCollider meshCollider in componentsInChildren2)
		{
			Gizmos.color = new Color(Color.r, Color.g, Color.b, _alphaBaseLines);
			SemiFunc.DrawLine(meshCollider.bounds.center + new Vector3(0f - meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, 0f - meshCollider.bounds.size.z) * 0.5f, meshCollider.bounds.center + new Vector3(meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, 0f - meshCollider.bounds.size.z) * 0.5f, thickness);
			SemiFunc.DrawLine(meshCollider.bounds.center + new Vector3(meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, 0f - meshCollider.bounds.size.z) * 0.5f, meshCollider.bounds.center + new Vector3(meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, meshCollider.bounds.size.z) * 0.5f, thickness);
			SemiFunc.DrawLine(meshCollider.bounds.center + new Vector3(meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, meshCollider.bounds.size.z) * 0.5f, meshCollider.bounds.center + new Vector3(0f - meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, meshCollider.bounds.size.z) * 0.5f, thickness);
			SemiFunc.DrawLine(meshCollider.bounds.center + new Vector3(0f - meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, meshCollider.bounds.size.z) * 0.5f, meshCollider.bounds.center + new Vector3(0f - meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, 0f - meshCollider.bounds.size.z) * 0.5f, thickness);
			_ = new Vector3[4]
			{
				meshCollider.bounds.center + new Vector3(0f - meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, 0f - meshCollider.bounds.size.z) * 0.5f,
				meshCollider.bounds.center + new Vector3(meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, 0f - meshCollider.bounds.size.z) * 0.5f,
				meshCollider.bounds.center + new Vector3(meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, meshCollider.bounds.size.z) * 0.5f,
				meshCollider.bounds.center + new Vector3(0f - meshCollider.bounds.size.x, 0f - meshCollider.bounds.size.y, meshCollider.bounds.size.z) * 0.5f
			};
			Color color2 = Color;
			color2.a = _alphaWire;
			Gizmos.color = color2;
			Gizmos.DrawWireCube(meshCollider.bounds.center, meshCollider.bounds.size);
		}
	}

	private void OnDrawGizmos()
	{
		DrawGizmos(0.5f, 0.05f, 0.1f);
	}

	private void OnDrawGizmosSelected()
	{
		DrawGizmos(1f, 0.2f, 1f);
	}
}
