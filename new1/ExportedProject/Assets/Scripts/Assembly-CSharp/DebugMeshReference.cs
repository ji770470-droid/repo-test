using UnityEngine;

public class DebugMeshReference : MonoBehaviour
{
	public bool debugEnabled = true;

	[Space]
	public Mesh debugMesh;

	public Color debugColor = new Color(0f, 0.46f, 1f);

	private void Start()
	{
		base.enabled = false;
	}

	private void OnDrawGizmos()
	{
		if (base.enabled && debugEnabled && !(debugMesh == null))
		{
			Gizmos.matrix = base.transform.localToWorldMatrix;
			Gizmos.color = debugColor;
			Gizmos.DrawWireMesh(debugMesh, Vector3.zero, Quaternion.identity, Vector3.one);
			Gizmos.color = new Color(debugColor.r, debugColor.g, debugColor.b, debugColor.a * 0.7f);
			Gizmos.DrawMesh(debugMesh, Vector3.zero, Quaternion.identity, Vector3.one);
		}
	}
}
