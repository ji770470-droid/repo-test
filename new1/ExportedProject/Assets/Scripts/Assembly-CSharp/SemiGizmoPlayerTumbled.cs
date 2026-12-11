using UnityEngine;

public class SemiGizmoPlayerTumbled : MonoBehaviour
{
	public bool drawGizmos = true;

	public bool onlyWhenSelected;

	[Range(0.2f, 1f)]
	public float gizmoTransparency = 1f;

	public Color gizmoColor = new Color(1f, 0.55f, 0f, 1f);

	public bool drawRigidbodyOrigin = true;

	public Color originColor = new Color(0.2f, 1f, 0.4f, 1f);

	public float originSize = 0.15f;

	public GameObject playerTumblePrefabOverride;
}
