using UnityEngine;

public class SoundFollowTransform : MonoBehaviour
{
	public Transform Target;

	public Vector3 Offset;

	private void LateUpdate()
	{
		if ((bool)Target)
		{
			base.transform.position = Target.TransformPoint(Offset);
		}
	}
}
