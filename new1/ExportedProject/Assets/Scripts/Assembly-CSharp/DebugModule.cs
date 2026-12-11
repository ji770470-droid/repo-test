using UnityEngine;

[RequireComponent(typeof(Module))]
public class DebugModule : MonoBehaviour
{
	public float padding = 0.1f;

	private void CheckColliders()
	{
		float halfExtent = GetHalfExtent();
		int num = 0;
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (BoundsOutsideWorld(collider.bounds, halfExtent))
			{
				num++;
				Debug.LogWarning("Collider outside boundaries: " + GetHierarchyPath(collider.transform), collider.gameObject);
			}
		}
		if (num == 0)
		{
			Debug.Log("Check Colliders: All colliders are inside the " + halfExtent * 2f + " x " + halfExtent * 2f + " space.", base.gameObject);
		}
		else
		{
			Debug.LogWarning("Check Colliders: " + num + " collider(s) outside the " + halfExtent * 2f + " x " + halfExtent * 2f + " space.", base.gameObject);
		}
	}

	private void CheckMeshes()
	{
		float halfExtent = GetHalfExtent();
		int num = 0;
		MeshFilter[] componentsInChildren = GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if ((bool)meshFilter.sharedMesh && BoundsOutsideLocal(meshFilter.transform, meshFilter.sharedMesh.bounds, halfExtent))
			{
				num++;
				Debug.LogWarning("Mesh outside boundaries: " + GetHierarchyPath(meshFilter.transform), meshFilter.gameObject);
			}
		}
		if (num == 0)
		{
			Debug.Log("Check Meshes: All meshes are inside the " + halfExtent * 2f + " x " + halfExtent * 2f + " space.", base.gameObject);
		}
		else
		{
			Debug.LogWarning("Check Meshes: " + num + " mesh(es) outside the " + halfExtent * 2f + " x " + halfExtent * 2f + " space.", base.gameObject);
		}
	}

	private float GetHalfExtent()
	{
		return ((GetComponent<Module>().type == Module.Type.Mega) ? 15f : 7.5f) + padding;
	}

	private bool BoundsOutsideWorld(Bounds _worldBounds, float _halfExtent)
	{
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					Vector3 position = _worldBounds.center + Vector3.Scale(_worldBounds.extents, new Vector3(i, j, k));
					Vector3 vector = base.transform.InverseTransformPoint(position);
					if (Mathf.Abs(vector.x) > _halfExtent || Mathf.Abs(vector.z) > _halfExtent)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private bool BoundsOutsideLocal(Transform _source, Bounds _localBounds, float _halfExtent)
	{
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					Vector3 position = _localBounds.center + Vector3.Scale(_localBounds.extents, new Vector3(i, j, k));
					Vector3 position2 = _source.TransformPoint(position);
					Vector3 vector = base.transform.InverseTransformPoint(position2);
					if (Mathf.Abs(vector.x) > _halfExtent || Mathf.Abs(vector.z) > _halfExtent)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private string GetHierarchyPath(Transform _target)
	{
		string text = _target.name;
		Transform parent = _target.parent;
		while ((bool)parent && parent != base.transform)
		{
			text = parent.name + "/" + text;
			parent = parent.parent;
		}
		return text;
	}
}
