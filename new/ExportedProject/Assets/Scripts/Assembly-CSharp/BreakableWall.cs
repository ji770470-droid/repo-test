using UnityEngine;

public class BreakableWall : MonoBehaviour
{
	public GameObject brokenBits;

	public GameObject crack1;

	public GameObject crack2;

	public GameObject crack3;

	public ParticleSystem crackingParticles;

	public Sound crackSound;

	private PhysGrabObject physGrabObject;

	private bool broken;

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
	}

	private void Update()
	{
		if (!broken)
		{
			physGrabObject.OverrideKinematic();
			physGrabObject.OverrideGrabDisable();
			physGrabObject.OverrideDroneTargetDisable();
		}
	}

	public void BreakWall()
	{
		if (!broken && !physGrabObject.dead)
		{
			GameDirector.instance.CameraShake.ShakeDistance(3f, 2f, 8f, base.transform.position, 0.15f);
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 2f, 8f, base.transform.position, 0.08f);
		}
		SpawnBits();
		broken = true;
	}

	public void SpawnBits()
	{
		brokenBits.SetActive(value: true);
	}

	public void Crack()
	{
		if (crack1.activeSelf)
		{
			crack1.SetActive(value: false);
			crack2.SetActive(value: true);
		}
		else if (crack2.activeSelf)
		{
			crack2.SetActive(value: false);
			crack3.SetActive(value: true);
		}
		crackingParticles.Play(withChildren: true);
		crackSound.Play(base.transform.position);
	}
}
