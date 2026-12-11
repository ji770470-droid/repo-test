using System;
using System.Collections.Generic;
using UnityEngine;

public class LarvaPukeDeathParticles : MonoBehaviour
{
	[Serializable]
	public class Emitter
	{
		public ParticleSystem particles;

		public int particleCount;
	}

	public List<Emitter> emitters = new List<Emitter>();

	public List<ParticleSystem> authoredEmitters = new List<ParticleSystem>();

	public float destroyTime = 5f;

	public void Burst(Vector3 _position, Vector3 _upHint)
	{
		Vector3 vector = Vector3.ProjectOnPlane(_upHint, Vector3.up);
		if (vector.sqrMagnitude <= 0.001f)
		{
			vector = Vector3.forward;
		}
		base.transform.SetParent(null, worldPositionStays: true);
		base.transform.SetPositionAndRotation(_position, Quaternion.LookRotation(Vector3.up, vector.normalized));
		base.gameObject.SetActive(value: true);
		foreach (Emitter emitter in emitters)
		{
			if (emitter != null && (bool)emitter.particles && emitter.particleCount > 0)
			{
				emitter.particles.Clear(withChildren: false);
				emitter.particles.Play(withChildren: false);
				emitter.particles.Emit(emitter.particleCount);
			}
		}
		foreach (ParticleSystem authoredEmitter in authoredEmitters)
		{
			if ((bool)authoredEmitter)
			{
				authoredEmitter.Clear(withChildren: false);
				authoredEmitter.Play(withChildren: false);
			}
		}
		UnityEngine.Object.Destroy(base.gameObject, Mathf.Max(0.1f, destroyTime));
	}
}
