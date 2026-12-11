using UnityEngine;

public class InvisibleWall : MonoBehaviour
{
	private void OnDrawGizmos()
	{
		BoxCollider componentInChildren = GetComponentInChildren<BoxCollider>();
		Gizmos.color = new Color(0.1f, 1f, 0.4f);
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.DrawWireCube(componentInChildren.center, componentInChildren.size);
		Gizmos.color = new Color(0.1f, 1f, 0.4f, 0.5f);
		Gizmos.DrawCube(componentInChildren.center, componentInChildren.size);
	}
}
