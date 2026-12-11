using UnityEngine;

public class EnemyValuableExplosion : MonoBehaviour
{
	public enum Size
	{
		Small = 0,
		Medium = 1,
		Big = 2
	}

	public Size size = Size.Medium;

	public Sound explosionSoundSmall;

	public Sound explosionSoundSmallGlobal;

	public Sound explosionSoundMedium;

	public Sound explosionSoundMediumGlobal;

	public Sound explosionSoundBig;

	public Sound explosionSoundBigGlobal;

	private void Start()
	{
		if (size == Size.Small)
		{
			explosionSoundSmall.Play(base.transform.position);
			explosionSoundSmallGlobal.Play(base.transform.position);
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 6f, base.transform.position, 0.2f);
			GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 6f, base.transform.position, 0.5f);
		}
		else if (size == Size.Medium)
		{
			explosionSoundMedium.Play(base.transform.position);
			explosionSoundMediumGlobal.Play(base.transform.position);
			GameDirector.instance.CameraImpact.ShakeDistance(10f, 4f, 8f, base.transform.position, 0.2f);
			GameDirector.instance.CameraShake.ShakeDistance(6f, 4f, 8f, base.transform.position, 0.5f);
		}
		else if (size == Size.Big)
		{
			explosionSoundBig.Play(base.transform.position);
			explosionSoundBigGlobal.Play(base.transform.position);
			GameDirector.instance.CameraImpact.ShakeDistance(18f, 6f, 12f, base.transform.position, 0.2f);
			GameDirector.instance.CameraShake.ShakeDistance(10f, 6f, 12f, base.transform.position, 0.5f);
		}
	}
}
