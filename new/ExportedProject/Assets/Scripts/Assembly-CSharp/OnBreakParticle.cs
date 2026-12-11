using System.Collections.Generic;
using UnityEngine;

public class OnBreakParticle : MonoBehaviour
{
	public List<ParticleSystem> particles;

	public void ParticlesOnBreak()
	{
		foreach (ParticleSystem particle in particles)
		{
			if (particle != null)
			{
				particle.Play(withChildren: true);
			}
		}
	}
}
