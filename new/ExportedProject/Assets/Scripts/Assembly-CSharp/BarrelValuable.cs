using UnityEngine;

public class BarrelValuable : Trap
{
	private ParticleScriptExplosion particleScriptExplosion;

	private int HitCount;

	private int MaxHitCount = 3;

	private bool exploded;

	public Transform Center;

	protected override void Start()
	{
		base.Start();
		particleScriptExplosion = GetComponent<ParticleScriptExplosion>();
	}

	public void Explode()
	{
		if (exploded)
		{
			return;
		}
		exploded = true;
		particleScriptExplosion.Spawn(Center.position, 1f, 50, 100);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PhysGrabObject component = GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				component.impactDetector.DestroyObject();
			}
		}
	}

	public void PotentialExplode()
	{
		if (isLocal && !exploded)
		{
			if (HitCount >= MaxHitCount - 1)
			{
				Explode();
			}
			else
			{
				HitCount++;
			}
		}
	}
}
