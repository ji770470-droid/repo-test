using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PhysObjectParticles : MonoBehaviour
{
	public Gradient gradient;

	public ParticleSystem particleSystemBits;

	public ParticleSystem particleSystemBitsSmall;

	public ParticleSystem particleSystemSmoke;

	internal bool particleSystemSmokeDisable;

	private ParticleSystem.Particle[] particles;

	private bool particlesSpawned;

	internal float multiplier = 1f;

	public List<Transform> colliderTransforms = new List<Transform>();

	public List<Collider> colliderColliders = new List<Collider>();

	public void DestroyParticles()
	{
		DestroyParticles(Vector3.zero, Vector3.one);
	}

	public void DestroyParticles(Vector3 objectVelocity, Vector3 objectScale, bool freezeFrame = true)
	{
		DestroySetup();
		float[] array = new float[colliderTransforms.Count];
		float num = 0f;
		bool flag = false;
		Bounds bounds = default;
		for (int i = 0; i < colliderTransforms.Count; i++)
		{
			Transform transform = colliderTransforms[i];
			if (!transform)
			{
				continue;
			}
			Collider component = transform.GetComponent<Collider>();
			colliderColliders.Add(component);
			if (!component)
			{
				continue;
			}
			Bounds bounds2 = component.bounds;
			if (!(bounds2.size.sqrMagnitude <= 0f))
			{
				if (!flag)
				{
					bounds = bounds2;
					flag = true;
				}
				else
				{
					bounds.Encapsulate(bounds2);
				}
				array[i] = GetColliderVolume(transform, objectScale);
				num += array[i];
			}
		}
		float num2 = 0.001f;
		if (flag)
		{
			Vector3 vector = Vector3.Scale(bounds.size, objectScale);
			num2 = Mathf.Max(0.001f, vector.x * vector.y * vector.z);
		}
		if (num <= 0f)
		{
			num = 1f;
		}
		float num3 = Mathf.Max(objectScale.x, objectScale.y, objectScale.z);
		float num4 = ((num3 > 1f) ? num3 : 1f);
		float num5 = 1f + Mathf.Min(num2 * 1.5f, 3f);
		int num6 = (int)(Mathf.Clamp(10f + Mathf.Sqrt(num2) * 150f, 10f, 100f) * num4 * num4 * multiplier);
		for (int j = 0; j < colliderTransforms.Count; j++)
		{
			Transform transform2 = colliderTransforms[j];
			if ((bool)transform2 && j < colliderColliders.Count && (bool)colliderColliders[j])
			{
				float num7 = array[j] / num;
				int bitCount = Mathf.Max(3, Mathf.RoundToInt((float)num6 * num7));
				Vector3 emissionScale = GetEmissionScale(transform2, objectScale);
				float num8 = Mathf.Max(emissionScale.x, emissionScale.y, emissionScale.z);
				float num9 = ((num3 > 1f) ? num3 : 1f);
				float max = ((num3 > 1f) ? (1.25f * num3) : 1.25f);
				float num10 = Mathf.Clamp(num8 * 0.3f * num9 * num5, 0.32f, max);
				SpawnParticles(bitCount, num10 * multiplier, transform2, objectScale, objectVelocity, colliderColliders[j]);
			}
		}
		if (freezeFrame)
		{
			SetSimulationSpeed(0.05f);
			StartCoroutine(UnfreezeParticles(0.15f));
		}
	}

	public void DestroyParticles(Vector3 _position, Vector3 _size, Quaternion _rotation)
	{
		DestroySetup();
		float num = Mathf.Max(0.001f, _size.x * _size.y * _size.z);
		int bitCount = (int)(Mathf.Clamp(10f + Mathf.Sqrt(num) * 150f, 10f, 100f) * multiplier);
		float num2 = Mathf.Clamp(Mathf.Max(_size.x, Mathf.Max(_size.y, _size.z)) * 0.3f * (1f + Mathf.Min(num * 1.5f, 3f)), 0.32f, 1.25f);
		SpawnParticles(bitCount, num2 * multiplier, _position, _size, ParticleSystemShapeType.Box, _rotation, Vector3.zero);
	}

	private void DestroySetup()
	{
		if (!SemiFunc.RunIsTutorial())
		{
			StartCoroutine(DestroyParticlesAfterTime(4f));
		}
		ParticleSystem.CollisionModule collision = particleSystemBits.collision;
		float constant = collision.bounce.constant;
		ParticleSystem.MinMaxCurve bounce = (collision.bounce = new ParticleSystem.MinMaxCurve(constant * 0.7f, constant));
		ParticleSystem.CollisionModule collision2 = particleSystemBitsSmall.collision;
		collision2.bounce = bounce;
	}

	private void SetSimulationSpeed(float _speed)
	{
		ParticleSystem.MainModule main = particleSystemBits.main;
		main.simulationSpeed = _speed;
		ParticleSystem.MainModule main2 = particleSystemBitsSmall.main;
		main2.simulationSpeed = _speed;
		ParticleSystem.MainModule main3 = particleSystemSmoke.main;
		main3.simulationSpeed = _speed;
	}

	private IEnumerator UnfreezeParticles(float _delay)
	{
		yield return new WaitForSecondsRealtime(_delay);
		if ((bool)particleSystemBits && (bool)particleSystemBitsSmall && (bool)particleSystemSmoke)
		{
			SetSimulationSpeed(1f);
		}
	}

	private float GetColliderVolume(Transform _colliderTransform, Vector3 _objectScale)
	{
		BoxCollider component = _colliderTransform.GetComponent<BoxCollider>();
		if ((bool)component)
		{
			Vector3 vector = Vector3.Scale(Vector3.Scale(component.size, _colliderTransform.localScale), _objectScale);
			return vector.x * vector.y * vector.z;
		}
		SphereCollider component2 = _colliderTransform.GetComponent<SphereCollider>();
		if ((bool)component2)
		{
			float num = Mathf.Max(_colliderTransform.localScale.x, _colliderTransform.localScale.y, _colliderTransform.localScale.z);
			float num2 = Mathf.Max(_objectScale.x, _objectScale.y, _objectScale.z);
			float num3 = component2.radius * num * num2;
			return 4.1887903f * num3 * num3 * num3;
		}
		CapsuleCollider component3 = _colliderTransform.GetComponent<CapsuleCollider>();
		if ((bool)component3)
		{
			Vector3 localScale = _colliderTransform.localScale;
			float num4;
			float num5;
			if (component3.direction == 0)
			{
				num4 = Mathf.Max(localScale.y, localScale.z);
				num5 = localScale.x;
			}
			else if (component3.direction == 2)
			{
				num4 = Mathf.Max(localScale.x, localScale.y);
				num5 = localScale.z;
			}
			else
			{
				num4 = Mathf.Max(localScale.x, localScale.z);
				num5 = localScale.y;
			}
			float num6 = Mathf.Max(_objectScale.x, _objectScale.y, _objectScale.z);
			float num7 = component3.radius * num4 * num6;
			float num8 = component3.height * num5 * num6;
			float num9 = Mathf.Max(0f, num8 - 2f * num7);
			return MathF.PI * num7 * num7 * num9 + 4.1887903f * num7 * num7 * num7;
		}
		Vector3 vector2 = Vector3.Scale(_colliderTransform.localScale, _objectScale);
		return vector2.x * vector2.y * vector2.z;
	}

	private Vector3 GetEmissionScale(Transform _colliderTransform, Vector3 _objectScale)
	{
		BoxCollider component = _colliderTransform.GetComponent<BoxCollider>();
		if ((bool)component)
		{
			return Vector3.Scale(Vector3.Scale(component.size, _colliderTransform.localScale), _objectScale);
		}
		SphereCollider component2 = _colliderTransform.GetComponent<SphereCollider>();
		if ((bool)component2)
		{
			float num = Mathf.Max(_colliderTransform.localScale.x, _colliderTransform.localScale.y, _colliderTransform.localScale.z);
			float num2 = Mathf.Max(_objectScale.x, _objectScale.y, _objectScale.z);
			float num3 = component2.radius * 2f * num * num2;
			return Vector3.one * num3;
		}
		CapsuleCollider component3 = _colliderTransform.GetComponent<CapsuleCollider>();
		if ((bool)component3)
		{
			Vector3 localScale = _colliderTransform.localScale;
			float num4;
			float num5;
			if (component3.direction == 0)
			{
				num4 = Mathf.Max(localScale.y, localScale.z);
				num5 = localScale.x;
			}
			else if (component3.direction == 2)
			{
				num4 = Mathf.Max(localScale.x, localScale.y);
				num5 = localScale.z;
			}
			else
			{
				num4 = Mathf.Max(localScale.x, localScale.z);
				num5 = localScale.y;
			}
			float num6 = Mathf.Max(_objectScale.x, _objectScale.y, _objectScale.z);
			float num7 = component3.radius * num4 * num6;
			float num8 = component3.height * num5 * num6;
			float num9 = num7 * 2f;
			Vector3 result = Vector3.one * num9;
			if (component3.direction == 0)
			{
				result.x = num8;
			}
			else if (component3.direction == 2)
			{
				result.z = num8;
			}
			else
			{
				result.y = num8;
			}
			return result;
		}
		return Vector3.Scale(_colliderTransform.localScale, _objectScale);
	}

	private ParticleSystemShapeType GetShapeType(Transform _colliderTransform)
	{
		if ((bool)_colliderTransform.GetComponent<SphereCollider>())
		{
			return ParticleSystemShapeType.Sphere;
		}
		return ParticleSystemShapeType.Box;
	}

	private Vector3 GetRelativeRotation(Transform _particleSystemTransform, Quaternion _rotation)
	{
		return (Quaternion.Inverse(_particleSystemTransform.rotation) * _rotation).eulerAngles;
	}

	private IEnumerator DestroyParticlesAfterTime(float time)
	{
		yield return new WaitForSeconds(time);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	public void ImpactSmoke(int amount, Vector3 position, float size)
	{
		size = Mathf.Clamp(size, 0.7f, 1.5f);
		Vector3 localPosition = base.transform.InverseTransformPoint(position);
		particleSystemSmoke.transform.localPosition = localPosition;
		ParticleSystem.MainModule main = particleSystemSmoke.main;
		ParticleSystem.ShapeModule shape = particleSystemSmoke.shape;
		float startSizeMultiplier = main.startSizeMultiplier;
		shape.scale = new Vector3(0.2f, 0.2f, 0.2f);
		float max = Mathf.Clamp(size / 4f, 0f, 2f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0f, max);
		main.startSizeXMultiplier *= size;
		main.startSizeYMultiplier *= size;
		main.startSizeZMultiplier *= size;
		particleSystemSmoke.Emit(amount);
		main.startSizeXMultiplier = startSizeMultiplier;
		main.startSizeYMultiplier = startSizeMultiplier;
		main.startSizeZMultiplier = startSizeMultiplier;
	}

	private void SpawnParticles(int bitCount, float size, Transform colliderTransform, Vector3 objectScale, Vector3 objectVelocity, Collider _collider)
	{
		if ((bool)colliderTransform)
		{
			SpawnParticles(bitCount, size, _collider.bounds.center, GetEmissionScale(colliderTransform, objectScale), GetShapeType(colliderTransform), colliderTransform.rotation, objectVelocity);
		}
	}

	private void SpawnParticles(int _bitCount, float _size, Vector3 _position, Vector3 _emissionScale, ParticleSystemShapeType _shapeType, Quaternion _rotation, Vector3 _velocity)
	{
		_size = Mathf.Clamp(_size, 0.1f, 10f);
		particleSystemBits.transform.position = _position;
		particleSystemBitsSmall.transform.position = _position;
		particleSystemSmoke.transform.position = _position;
		bool num = _shapeType == ParticleSystemShapeType.Sphere;
		ParticleSystem.ShapeModule shape = particleSystemBits.shape;
		ParticleSystem.MainModule main = particleSystemBits.main;
		shape.shapeType = _shapeType;
		if (num)
		{
			shape.radiusThickness = 0.1f;
		}
		else
		{
			shape.boxThickness = new Vector3(0.1f, 0.1f, 0.1f);
		}
		main.startSizeXMultiplier *= _size;
		main.startSizeYMultiplier *= _size;
		main.startSizeZMultiplier *= _size;
		shape.scale = _emissionScale;
		shape.rotation = GetRelativeRotation(particleSystemBits.transform, _rotation);
		shape = particleSystemBitsSmall.shape;
		main = particleSystemBitsSmall.main;
		shape.shapeType = _shapeType;
		if (num)
		{
			shape.radiusThickness = 0.1f;
		}
		else
		{
			shape.boxThickness = new Vector3(0.1f, 0.1f, 0.1f);
		}
		main.startSizeXMultiplier *= _size;
		main.startSizeYMultiplier *= _size;
		main.startSizeZMultiplier *= _size;
		shape.scale = _emissionScale;
		shape.rotation = GetRelativeRotation(particleSystemBitsSmall.transform, _rotation);
		shape = particleSystemSmoke.shape;
		main = particleSystemSmoke.main;
		float startSizeMultiplier = main.startSizeMultiplier;
		shape.shapeType = _shapeType;
		if (num)
		{
			shape.radiusThickness = 0.3f;
		}
		else
		{
			shape.boxThickness = new Vector3(0.3f, 0.3f, 0.3f);
		}
		main.startSizeXMultiplier *= Mathf.Clamp(_size, 0.4f, 1.5f);
		main.startSizeYMultiplier *= Mathf.Clamp(_size, 0.4f, 1.5f);
		main.startSizeZMultiplier *= Mathf.Clamp(_size, 0.4f, 1.5f);
		float max = Mathf.Clamp(_size, 0.4f, 2f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0f, max);
		shape.scale = _emissionScale;
		shape.rotation = GetRelativeRotation(particleSystemSmoke.transform, _rotation);
		int particleCount = particleSystemBits.particleCount;
		int particleCount2 = particleSystemBitsSmall.particleCount;
		particleSystemBits.Emit(_bitCount);
		particleSystemBitsSmall.Emit(_bitCount / 3);
		if (!particleSystemSmokeDisable)
		{
			particleSystemSmoke.Emit(_bitCount);
		}
		particlesSpawned = true;
		RandomizeSize(particleSystemBits, particleCount, 0.3f, _size);
		RandomizeSize(particleSystemBitsSmall, particleCount2, 0.3f, _size);
		if (_velocity.sqrMagnitude > 0.01f)
		{
			ApplyVelocity(particleSystemBits, particleCount, _velocity);
			ApplyVelocity(particleSystemBitsSmall, particleCount2, _velocity);
		}
		main = particleSystemBits.main;
		main.startSizeXMultiplier /= _size;
		main.startSizeYMultiplier /= _size;
		main.startSizeZMultiplier /= _size;
		main = particleSystemBitsSmall.main;
		main.startSizeXMultiplier /= _size;
		main.startSizeYMultiplier /= _size;
		main.startSizeZMultiplier /= _size;
		main = particleSystemSmoke.main;
		main.startSizeXMultiplier = startSizeMultiplier;
		main.startSizeYMultiplier = startSizeMultiplier;
		main.startSizeZMultiplier = startSizeMultiplier;
	}

	private void RandomizeSize(ParticleSystem _particleSystem, int _previousCount, float _variance, float _baseSize)
	{
		int particleCount = _particleSystem.particleCount;
		if (particleCount > _previousCount)
		{
			ParticleSystem.Particle[] array = new ParticleSystem.Particle[particleCount];
			_particleSystem.GetParticles(array);
			for (int i = _previousCount; i < particleCount; i++)
			{
				float num = UnityEngine.Random.Range(1f - _variance, 1f + _variance);
				float num2 = Mathf.Clamp(array[i].startSize * num, 0.01f, 5f);
				array[i].startSize = num2;
				float num3 = Mathf.Clamp01(num2 / Mathf.Max(_baseSize, 0.01f));
				array[i].velocity *= Mathf.Lerp(1f, 0.15f, num3);
				array[i].velocity += Vector3.down * num3 * 3f;
				array[i].startLifetime = Mathf.Max(0.1f, array[i].startLifetime * Mathf.Lerp(1f, 0.4f, num3));
			}
			_particleSystem.SetParticles(array, particleCount);
		}
	}

	private void ApplyVelocity(ParticleSystem _particleSystem, int _previousCount, Vector3 _velocity)
	{
		int particleCount = _particleSystem.particleCount;
		if (particleCount <= _previousCount)
		{
			return;
		}
		ParticleSystem.Particle[] array = new ParticleSystem.Particle[particleCount];
		_particleSystem.GetParticles(array);
		for (int i = _previousCount; i < particleCount; i++)
		{
			if (UnityEngine.Random.value > 0.3f)
			{
				array[i].velocity += _velocity;
			}
		}
		_particleSystem.SetParticles(array, particleCount);
	}

	private void LateUpdate()
	{
		if (particlesSpawned)
		{
			int maxParticles = particleSystemBits.main.maxParticles;
			if (particles == null || particles.Length < maxParticles)
			{
				particles = new ParticleSystem.Particle[maxParticles];
			}
			int num = particleSystemBits.GetParticles(particles);
			for (int i = 0; i < num; i++)
			{
				float time = (float)i / (float)num;
				Color color = gradient.Evaluate(time);
				particles[i].startColor = color;
			}
			particleSystemBits.SetParticles(particles, num);
			maxParticles = particleSystemBitsSmall.main.maxParticles;
			if (particles == null || particles.Length < maxParticles)
			{
				particles = new ParticleSystem.Particle[maxParticles];
			}
			num = particleSystemBitsSmall.GetParticles(particles);
			for (int j = 0; j < num; j++)
			{
				float time2 = (float)j / (float)num;
				Color color2 = gradient.Evaluate(time2);
				particles[j].startColor = color2;
			}
			particleSystemBitsSmall.SetParticles(particles, num);
			particlesSpawned = false;
		}
	}
}
