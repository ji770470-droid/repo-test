using UnityEngine;

[ExecuteAlways]
public class MegaSemibotFoliageSphere : MonoBehaviour
{
	[Range(0f, 1f)]
	public float foliageAmount = 1f;

	[Range(0f, 1f)]
	public float rustAmount = 1f;

	public float rustDripLength = 2f;

	internal float RadiusGet()
	{
		return base.transform.lossyScale.x * 0.5f;
	}
}
