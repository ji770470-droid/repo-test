using System;
using UnityEngine;
using UnityEngine.Rendering;

public class TruckHalloweenForest : MonoBehaviour
{
	[Serializable]
	public class TreeProp
	{
		public Mesh mesh;

		public Material material;
	}

	public TreeProp[] roadsideTrees = new TreeProp[0];

	public Material treeMaterial;

	public int treeCount = 28;

	public Vector2 treeHeight = new Vector2(12f, 20f);

	public Vector2 forestDepth = new Vector2(18f, 38f);

	private bool treesCreated;

	private void OnEnable()
	{
		if (!treesCreated)
		{
			ForestCreate();
		}
	}

	private void ForestCreate()
	{
		System.Random random = new System.Random();
		for (int i = 0; i < treeCount; i++)
		{
			TreeCreate(random, i);
		}
		if (roadsideTrees.Length != 0)
		{
			RoadsideCreate(random, 5, new Vector2(-14f, -12f), new Vector2(6f, 9f));
			RoadsideCreate(random, 8, new Vector2(8f, 10f), new Vector2(7f, 11f));
		}
		treesCreated = true;
	}

	private void TreeCreate(System.Random _random, int _index)
	{
		float num = Mathf.Lerp(treeHeight.x, treeHeight.y, (float)_random.NextDouble());
		float x = -102f + ((float)_index + (float)_random.NextDouble()) * 160f / (float)treeCount;
		float z = Mathf.Lerp(forestDepth.x, forestDepth.y, (float)_random.NextDouble());
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
		obj.name = "dead pine";
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(x, num * 0.5f - 0.5f, z);
		obj.transform.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-12f, 12f, (float)_random.NextDouble()), 0f);
		obj.transform.localScale = new Vector3(num * 0.7f, num, 1f);
		Collider component = obj.GetComponent<Collider>();
		component.enabled = false;
		UnityEngine.Object.Destroy(component);
		MeshRenderer component2 = obj.GetComponent<MeshRenderer>();
		component2.sharedMaterial = treeMaterial;
		component2.shadowCastingMode = ShadowCastingMode.Off;
		obj.AddComponent<LobbyObjectScroller>().recycleVisibilityRenderer = component2;
	}

	private void RoadsideCreate(System.Random _random, int _count, Vector2 _depthRange, Vector2 _heightRange)
	{
		for (int i = 0; i < _count; i++)
		{
			TreeProp treeProp = roadsideTrees[_random.Next(roadsideTrees.Length)];
			float num = Mathf.Lerp(_heightRange.x, _heightRange.y, (float)_random.NextDouble()) / treeProp.mesh.bounds.size.y;
			float x = -102f + ((float)i + (float)_random.NextDouble()) * 160f / (float)_count;
			float z = Mathf.Lerp(_depthRange.x, _depthRange.y, (float)_random.NextDouble());
			GameObject obj = new GameObject("dead roadside tree", typeof(MeshFilter), typeof(MeshRenderer));
			obj.transform.SetParent(base.transform, worldPositionStays: false);
			obj.transform.localPosition = new Vector3(x, -1.5f - treeProp.mesh.bounds.min.y * num, z);
			obj.transform.localRotation = Quaternion.Euler(0f, (float)_random.NextDouble() * 360f, 0f);
			obj.transform.localScale = Vector3.one * num;
			obj.GetComponent<MeshFilter>().sharedMesh = treeProp.mesh;
			MeshRenderer component = obj.GetComponent<MeshRenderer>();
			component.sharedMaterial = treeProp.material;
			obj.AddComponent<LobbyObjectScroller>().recycleVisibilityRenderer = component;
		}
	}
}
