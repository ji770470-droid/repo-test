using UnityEngine;

public class GizmoOutsideVoid : MonoBehaviour
{
	private Color color = new Color(1f, 0f, 1f, 0.02f);

	public bool drawWireframe = true;

	public bool includeInactive = true;

	private MeshFilter[] meshFilters;
}
