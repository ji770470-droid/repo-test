using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
	public bool debug;

	public SemiFunc.User debugUser = SemiFunc.User.None;

	private void Awake()
	{
		if (!Application.isEditor)
		{
			debug = false;
		}
	}

	private void OnDrawGizmos()
	{
		if (debug)
		{
			Gizmos.color = new Color(1f, 0f, 0.39f);
		}
		else
		{
			Gizmos.color = new Color(1f, 0.84f, 0f);
		}
		Vector3 vector = base.transform.position + base.transform.forward * 0.5f;
		Gizmos.DrawLine(base.transform.position, vector);
		Gizmos.DrawLine(vector, vector + Vector3.LerpUnclamped(-base.transform.forward, -base.transform.right, 0.5f) * 0.25f);
		Gizmos.DrawLine(vector, vector + Vector3.LerpUnclamped(-base.transform.forward, base.transform.right, 0.5f) * 0.25f);
	}
}
