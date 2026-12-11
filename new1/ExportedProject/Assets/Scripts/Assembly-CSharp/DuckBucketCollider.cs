using UnityEngine;

public class DuckBucketCollider : MonoBehaviour
{
	public bool _;

	private float bucketActiveTimer;

	public void OverrideBucketActive(float time)
	{
		bucketActiveTimer = time;
	}

	public bool IsActive()
	{
		return bucketActiveTimer > 0f;
	}

	private void Update()
	{
		if (bucketActiveTimer > 0f)
		{
			bucketActiveTimer -= Time.deltaTime;
		}
	}
}
