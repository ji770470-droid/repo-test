using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NavMeshValidator
{
	private sealed class VertexSearch
	{
		private static readonly IComparer<Vector3>[] comparers = new IComparer<Vector3>[3]
		{
			Comparer<Vector3>.Create((Vector3 _a, Vector3 _b) => _a.x.CompareTo(_b.x)),
			Comparer<Vector3>.Create((Vector3 _a, Vector3 _b) => _a.y.CompareTo(_b.y)),
			Comparer<Vector3>.Create((Vector3 _a, Vector3 _b) => _a.z.CompareTo(_b.z))
		};

		private readonly Vector3[] points;

		private readonly bool linear;

		public VertexSearch(List<Vector3> _points)
		{
			points = _points.ToArray();
			Vector3[] array = points;
			for (int i = 0; i < array.Length; i++)
			{
				if (!Finite(array[i]))
				{
					linear = true;
					break;
				}
			}
			if (!linear)
			{
				Build(0, points.Length, 0);
			}
		}

		private static bool Finite(Vector3 _point)
		{
			if (!float.IsNaN(_point.x) && !float.IsInfinity(_point.x) && !float.IsNaN(_point.y) && !float.IsInfinity(_point.y) && !float.IsNaN(_point.z))
			{
				return !float.IsInfinity(_point.z);
			}
			return false;
		}

		private void Build(int _start, int _count, int _axis)
		{
			if (_count > 1)
			{
				Array.Sort(points, _start, _count, comparers[_axis]);
				int num = _count / 2;
				int num2 = _start + num;
				int axis = (_axis + 1) % 3;
				Build(_start, num, axis);
				Build(num2 + 1, _count - num - 1, axis);
			}
		}

		public float DistanceSquared(Vector3 _point, float _best)
		{
			if (linear || !Finite(_point))
			{
				Vector3[] array = points;
				foreach (Vector3 vector in array)
				{
					float sqrMagnitude = (_point - vector).sqrMagnitude;
					if (sqrMagnitude < _best)
					{
						_best = sqrMagnitude;
					}
				}
				return _best;
			}
			Search(_point, 0, points.Length, 0, ref _best);
			return _best;
		}

		private void Search(Vector3 _point, int _start, int _count, int _axis, ref float _best)
		{
			if (_count == 0)
			{
				return;
			}
			int num = _count / 2;
			int num2 = _start + num;
			Vector3 vector = _point - points[num2];
			float sqrMagnitude = vector.sqrMagnitude;
			if (sqrMagnitude < _best)
			{
				_best = sqrMagnitude;
			}
			if (_best <= 0f)
			{
				return;
			}
			float num3 = vector[_axis];
			int axis = (_axis + 1) % 3;
			int start = num2 + 1;
			int count = _count - num - 1;
			if (num3 <= 0f)
			{
				Search(_point, _start, num, axis, ref _best);
				if (num3 * num3 <= _best)
				{
					Search(_point, start, count, axis, ref _best);
				}
			}
			else
			{
				Search(_point, start, count, axis, ref _best);
				if (num3 * num3 <= _best)
				{
					Search(_point, _start, num, axis, ref _best);
				}
			}
		}
	}

	internal static void SafetyCheck()
	{
		NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
		List<List<int>> list = FindIslands(tri);
		if (list == null || list.Count <= 1)
		{
			return;
		}
		List<int> mainIsland = GetMainIsland(list);
		if (mainIsland == null || mainIsland.Count == 0)
		{
			return;
		}
		VertexSearch mainSearch = new VertexSearch(GetTriangleVertices(tri, mainIsland));
		Vector3 sourcePosition = GetBestReportPoint(tri, mainIsland, mainSearch);
		if (NavMesh.SamplePosition(sourcePosition, out var hit, 2f, -1))
		{
			sourcePosition = hit.position;
		}
		foreach (List<int> item in list)
		{
			if (item == mainIsland || item.Count == 0)
			{
				continue;
			}
			Vector3 vector = GetBestReportPoint(tri, item, mainSearch);
			if (NavMesh.SamplePosition(vector, out var hit2, 0.25f, -1))
			{
				vector = hit2.position;
			}
			bool flag = IsPathConnected(sourcePosition, vector, -1);
			if (!flag)
			{
				GameObject context = null;
				if (Application.isEditor)
				{
					context = UnityEngine.Object.Instantiate(AssetManager.instance.debugNavMeshError, vector, Quaternion.identity);
					DrawBoundsWire(ComputeIslandBounds(tri, item), flag ? Color.green : Color.red, 120f);
				}
				string text = "Navmesh: Unattached region: ";
				if (SemiFunc.GetModuleAtPosition(vector, out var module, out var localPosition))
				{
					text = text + "\n     Module Name: " + module.name;
					text = text + "\n     Local Position: " + localPosition;
				}
				else
				{
					text += "\n     Module Name: N/A";
					text = text + "\n     Position: " + vector;
				}
				Debug.LogError(text + "\n", context);
			}
		}
	}

	private static Vector3 GetBestReportPoint(NavMeshTriangulation _tri, List<int> _island, VertexSearch _mainSearch)
	{
		float num = float.PositiveInfinity;
		Vector3 result = default;
		foreach (int item in _island)
		{
			int num2 = item * 3;
			for (int i = 0; i < 3; i++)
			{
				Vector3 vector = _tri.vertices[_tri.indices[num2 + i]];
				float num3 = _mainSearch.DistanceSquared(vector, num);
				if (!(num3 >= num))
				{
					num = num3;
					result = vector;
					if (num <= 0f)
					{
						return result;
					}
				}
			}
		}
		if (!(num < float.PositiveInfinity))
		{
			return GetTriangleCentroid(_tri, _island[0]);
		}
		return result;
	}

	private static List<Vector3> GetTriangleVertices(NavMeshTriangulation _tri, List<int> _triangles)
	{
		List<Vector3> list = new List<Vector3>(_triangles.Count * 3);
		HashSet<int> hashSet = new HashSet<int>();
		foreach (int _triangle in _triangles)
		{
			int num = _triangle * 3;
			for (int i = 0; i < 3; i++)
			{
				int num2 = _tri.indices[num + i];
				if (hashSet.Add(num2))
				{
					list.Add(_tri.vertices[num2]);
				}
			}
		}
		return list;
	}

	private static Vector3 GetTriangleCentroid(NavMeshTriangulation tri, int triIndex)
	{
		int num = triIndex * 3;
		Vector3 vector = tri.vertices[tri.indices[num]];
		Vector3 vector2 = tri.vertices[tri.indices[num + 1]];
		Vector3 vector3 = tri.vertices[tri.indices[num + 2]];
		return (vector + vector2 + vector3) / 3f;
	}

	private static List<int> GetMainIsland(List<List<int>> islands)
	{
		List<int> list = null;
		for (int i = 0; i < islands.Count; i++)
		{
			List<int> list2 = islands[i];
			if (list == null || list2.Count > list.Count)
			{
				list = list2;
			}
		}
		return list;
	}

	private static List<List<int>> FindIslands(NavMeshTriangulation tri)
	{
		int[] array = BuildWeldedVertexMap(tri.vertices, 0.05f);
		Dictionary<(int, int), List<int>> dictionary = BuildEdgeToTriangles(array, tri.indices);
		int num = tri.indices.Length / 3;
		HashSet<int> hashSet = new HashSet<int>();
		List<List<int>> list = new List<List<int>>();
		for (int i = 0; i < num; i++)
		{
			if (!hashSet.Add(i))
			{
				continue;
			}
			List<int> list2 = new List<int>();
			Stack<int> stack = new Stack<int>();
			stack.Push(i);
			while (stack.Count > 0)
			{
				int num2 = stack.Pop();
				list2.Add(num2);
				int num3 = num2 * 3;
				for (int j = 0; j < 3; j++)
				{
					int num4 = array[tri.indices[num3 + j]];
					int num5 = array[tri.indices[num3 + (j + 1) % 3]];
					if (num4 > num5)
					{
						int num6 = num4;
						num4 = num5;
						num5 = num6;
					}
					if (!dictionary.TryGetValue((num4, num5), out var value))
					{
						continue;
					}
					for (int k = 0; k < value.Count; k++)
					{
						int item = value[k];
						if (hashSet.Add(item))
						{
							stack.Push(item);
						}
					}
				}
			}
			list.Add(list2);
		}
		return list;
	}

	private static int[] BuildWeldedVertexMap(Vector3[] vertices, float epsilon)
	{
		Dictionary<(int, int, int), int> dictionary = new Dictionary<(int, int, int), int>();
		int[] array = new int[vertices.Length];
		int num = 0;
		for (int i = 0; i < vertices.Length; i++)
		{
			Vector3 vector = vertices[i];
			(int, int, int) key = (Mathf.RoundToInt(vector.x / epsilon), Mathf.RoundToInt(vector.y / epsilon), Mathf.RoundToInt(vector.z / epsilon));
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = num++);
			}
			array[i] = value;
		}
		return array;
	}

	private static Dictionary<(int, int), List<int>> BuildEdgeToTriangles(int[] vertexMap, int[] indices)
	{
		Dictionary<(int, int), List<int>> dictionary = new Dictionary<(int, int), List<int>>();
		for (int i = 0; i < indices.Length; i += 3)
		{
			int item = i / 3;
			for (int j = 0; j < 3; j++)
			{
				int num = vertexMap[indices[i + j]];
				int num2 = vertexMap[indices[i + (j + 1) % 3]];
				if (num > num2)
				{
					int num3 = num;
					num = num2;
					num2 = num3;
				}
				if (!dictionary.TryGetValue((num, num2), out var value))
				{
					value = new List<int>();
					dictionary[(num, num2)] = value;
				}
				value.Add(item);
			}
		}
		return dictionary;
	}

	private static bool IsPathConnected(Vector3 a, Vector3 b, int areaMask)
	{
		if (!NavMesh.SamplePosition(a, out var hit, 2f, areaMask))
		{
			return false;
		}
		if (!NavMesh.SamplePosition(b, out var hit2, 2f, areaMask))
		{
			return false;
		}
		NavMeshPath navMeshPath = new NavMeshPath();
		if (NavMesh.CalculatePath(hit.position, hit2.position, areaMask, navMeshPath))
		{
			return navMeshPath.status == NavMeshPathStatus.PathComplete;
		}
		return false;
	}

	private static Bounds ComputeIslandBounds(NavMeshTriangulation tri, List<int> islandTris)
	{
		bool flag = false;
		Bounds result = new Bounds(Vector3.zero, Vector3.zero);
		for (int i = 0; i < islandTris.Count; i++)
		{
			int num = islandTris[i] * 3;
			for (int j = 0; j < 3; j++)
			{
				Vector3 vector = tri.vertices[tri.indices[num + j]];
				if (!flag)
				{
					result = new Bounds(vector, Vector3.zero);
					flag = true;
				}
				else
				{
					result.Encapsulate(vector);
				}
			}
		}
		return result;
	}

	private static void DrawBoundsWire(Bounds b, Color color, float duration)
	{
		Vector3 center = b.center;
		Vector3 extents = b.extents;
		Vector3 start = center + new Vector3(0f - extents.x, 0f - extents.y, 0f - extents.z);
		Vector3 vector = center + new Vector3(0f - extents.x, 0f - extents.y, extents.z);
		Vector3 vector2 = center + new Vector3(0f - extents.x, extents.y, 0f - extents.z);
		Vector3 end = center + new Vector3(0f - extents.x, extents.y, extents.z);
		Vector3 vector3 = center + new Vector3(extents.x, 0f - extents.y, 0f - extents.z);
		Vector3 end2 = center + new Vector3(extents.x, 0f - extents.y, extents.z);
		Vector3 end3 = center + new Vector3(extents.x, extents.y, 0f - extents.z);
		Vector3 start2 = center + new Vector3(extents.x, extents.y, extents.z);
		Debug.DrawLine(start, vector, color, duration);
		Debug.DrawLine(start, vector2, color, duration);
		Debug.DrawLine(start, vector3, color, duration);
		Debug.DrawLine(start2, end2, color, duration);
		Debug.DrawLine(start2, end3, color, duration);
		Debug.DrawLine(start2, end, color, duration);
		Debug.DrawLine(vector, end, color, duration);
		Debug.DrawLine(vector, end2, color, duration);
		Debug.DrawLine(vector2, end, color, duration);
		Debug.DrawLine(vector2, end3, color, duration);
		Debug.DrawLine(vector3, end2, color, duration);
		Debug.DrawLine(vector3, end3, color, duration);
	}
}
