using UnityEngine;

public class ArenaRaceTrackPieceEnd : MonoBehaviour
{
	internal int pieceIndex;

	private void OnDrawGizmos()
	{
		Gizmos.color = Color.green;
		Gizmos.DrawWireSphere(base.transform.position, 0.5f);
		Gizmos.color = Color.yellow;
		Vector3 vector = base.transform.position + base.transform.forward * 10f;
		Gizmos.DrawLine(base.transform.position, vector);
		Gizmos.DrawLine(vector, vector - base.transform.forward * 2f + base.transform.right * 1.2f);
		Gizmos.DrawLine(vector, vector - base.transform.forward * 2f - base.transform.right * 1.2f);
		Gizmos.color = Color.green;
		Gizmos.DrawLine(base.transform.position - base.transform.right * 20f, base.transform.position + base.transform.right * 20f);
		Vector3 vector2 = Quaternion.AngleAxis(35f, base.transform.up) * base.transform.right;
		Vector3 vector3 = Quaternion.AngleAxis(-35f, base.transform.up) * -base.transform.right;
		Gizmos.color = Color.red;
		Gizmos.DrawLine(base.transform.position, base.transform.position + vector2 * 20f);
		Gizmos.DrawLine(base.transform.position, base.transform.position + vector3 * 20f);
	}
}
