using System;
using UnityEngine;

public class EnemyFloaterHalloween : MonoBehaviour
{
	private enum State
	{
		Rest = 0,
		Rise = 1,
		Hover = 2,
		Fall = 3,
		Hidden = 4,
		Reveal = 5
	}

	private enum BucketState
	{
		Intact = 0,
		Broken = 1,
		Regrowing = 2,
		Dead = 3
	}

	private class CandyMotion
	{
		internal Transform transform;

		internal Vector3 originalPosition;

		internal Quaternion originalRotation;

		internal Vector3 originalScale;

		internal float targetHeight;

		internal float riseDuration;

		internal float height;

		internal float startHeight;

		internal float yaw;

		internal float startYaw;
	}

	private State currentState;

	private CandyMotion[] candyMotions;

	private double floatElapsed;

	private double lastMotionTime;

	private double stateStartedAt;

	private float candyScale = 1f;

	private int previousClapCycle = -1;

	public FloaterAttackLogic attackLogic;

	public Transform candy;

	public PumpkinDeathBurst impactEffect;

	[Min(0.01f)]
	public float impactSize = 0.4f;

	public ParticleSystem candyBits;

	[Min(0.01f)]
	public float bucketImpactSize = 0.6f;

	public Sound breakSound = new Sound();

	[Min(0.01f)]
	public float bucketRegrowTime = 1f;

	private BucketState bucketState;

	private Vector3 bucketOriginalScale;

	private Vector3 bucketCenter;

	private double bucketStartedAt;

	[Min(0f)]
	public float lift = 0.387f;

	[Min(0f)]
	public float heightVariation = 0.117f;

	[Min(0.1f)]
	public float riseTime = 8f;

	[Min(0f)]
	public float spinSpeed = 12f;

	[Min(0.01f)]
	public float fallAcceleration = 1.2f;

	[Min(0.01f)]
	public float revealTime = 0.9f;

	private void Awake()
	{
		Initialize();
	}

	private void LateUpdate()
	{
		BucketScale();
		if (bucketState == BucketState.Intact)
		{
			StateUpdate();
			double timeAsDouble = Time.timeAsDouble;
			double deltaTime = Math.Max(0.0, timeAsDouble - lastMotionTime);
			lastMotionTime = timeAsDouble;
			if (!attackLogic.controller.enemy.Rigidbody.frozen || (currentState != State.Rise && currentState != State.Hover))
			{
				StateTick(deltaTime);
				CandyPose();
			}
		}
	}

	private void OnDisable()
	{
		lastMotionTime = Time.timeAsDouble;
	}

	private void OnEnable()
	{
		lastMotionTime = Time.timeAsDouble;
	}

	private void StateTick(double _deltaTime)
	{
		switch (currentState)
		{
		case State.Rise:
		case State.Hover:
			StateFloat(_deltaTime);
			break;
		case State.Fall:
			StateFall();
			break;
		case State.Reveal:
			StateReveal();
			break;
		case State.Hidden:
			break;
		}
	}

	private void StateRest()
	{
		currentState = State.Rest;
		floatElapsed = 0.0;
		lastMotionTime = Time.timeAsDouble;
		candyScale = 1f;
		CandyMotion[] array = candyMotions;
		foreach (CandyMotion obj in array)
		{
			obj.height = 0f;
			obj.startHeight = 0f;
			obj.yaw = 0f;
			obj.startYaw = 0f;
		}
	}

	private void StateFloat(double _deltaTime)
	{
		floatElapsed += _deltaTime;
		float num = (float)floatElapsed;
		float num2 = Mathf.Min(num, 2.857143f);
		float num3 = 0.5f * spinSpeed * 0.35f * num2 * num2 + spinSpeed * Mathf.Max(0f, num - num2);
		CandyMotion[] array = candyMotions;
		foreach (CandyMotion candyMotion in array)
		{
			float num4 = Mathf.Clamp01(num / candyMotion.riseDuration);
			float t = 2f * num4 * num4;
			if (num4 > 0.5f)
			{
				t = 1f - 2f * (1f - num4) * (1f - num4);
			}
			candyMotion.height = Mathf.Lerp(candyMotion.startHeight, candyMotion.targetHeight, t);
			candyMotion.yaw = candyMotion.startYaw + num3;
		}
	}

	private void StateFall()
	{
		float num = (float)Math.Max(0.0, Time.timeAsDouble - stateStartedAt);
		float num2 = 0.5f * Mathf.Max(0.01f, fallAcceleration) * num * num;
		int num3 = 0;
		CandyMotion[] array = candyMotions;
		foreach (CandyMotion candyMotion in array)
		{
			candyMotion.height = Mathf.Max(0f, candyMotion.startHeight - num2);
			candyMotion.yaw = candyMotion.startYaw * Mathf.Exp(-10f * num);
			if (candyMotion.height > 0f)
			{
				num3++;
			}
		}
		if (num3 == 0)
		{
			StateRest();
		}
	}

	private void StateReveal()
	{
		float num = (float)(Time.timeAsDouble - stateStartedAt) / Mathf.Max(0.01f, revealTime);
		candyScale = Mathf.SmoothStep(0f, 1f, num);
		if (num >= 1f)
		{
			StateRest();
		}
	}

	private void StateUpdate()
	{
		State state = StateRequestedGet();
		if (state != State.Fall || currentState != State.Rest)
		{
			StateSet(state);
		}
	}

	private void StateSet(State _state)
	{
		if (currentState != _state)
		{
			if ((_state == State.Rise || _state == State.Hover) && currentState != State.Rise && currentState != State.Hover)
			{
				floatElapsed = 0.0;
				lastMotionTime = Time.timeAsDouble;
				MotionStart();
			}
			if (_state == State.Fall)
			{
				MotionStart();
			}
			if (_state == State.Reveal)
			{
				StateRest();
			}
			if (_state == State.Hidden || _state == State.Reveal)
			{
				candyScale = 0f;
			}
			stateStartedAt = Time.timeAsDouble;
			currentState = _state;
		}
	}

	private State StateRequestedGet()
	{
		if (currentState == State.Reveal)
		{
			return State.Reveal;
		}
		EnemyFloater.State state = attackLogic.controller.currentState;
		if ((uint)(state - 7) <= 2u)
		{
			if (currentState == State.Hidden)
			{
				return State.Hidden;
			}
			if (!attackLogic.isActiveAndEnabled || attackLogic.controller.enemy.IsStunned())
			{
				return State.Fall;
			}
			return attackLogic.state switch
			{
				FloaterAttackLogic.FloaterAttackState.levitate => State.Rise, 
				FloaterAttackLogic.FloaterAttackState.stop => State.Hover, 
				_ => State.Fall, 
			};
		}
		if (currentState == State.Hidden)
		{
			return State.Reveal;
		}
		return State.Fall;
	}

	public void SetBucketState(int _state, double _startedAt, bool _effects)
	{
		if (_state < 0 || _state > 3 || double.IsNaN(_startedAt) || double.IsInfinity(_startedAt))
		{
			return;
		}
		Initialize();
		if (bucketState != (BucketState)_state || bucketStartedAt != _startedAt)
		{
			if (_effects && _state == 1 && (bucketState == BucketState.Intact || bucketState == BucketState.Regrowing) && base.isActiveAndEnabled && base.transform.localScale.sqrMagnitude > 0.0001f)
			{
				BucketBreakPlay();
			}
			bucketState = (BucketState)_state;
			bucketStartedAt = _startedAt;
			StateRest();
			CandyPose();
			BucketScale();
		}
	}

	private void BucketScale()
	{
		float num = 0f;
		if (bucketState == BucketState.Intact)
		{
			num = 1f;
		}
		if (bucketState == BucketState.Regrowing)
		{
			float t = (float)attackLogic.controller.HalloweenElapsed(bucketStartedAt) / Mathf.Max(0.01f, bucketRegrowTime);
			num = Mathf.SmoothStep(0f, 1f, t);
		}
		base.transform.localScale = bucketOriginalScale * num;
	}

	private void Initialize()
	{
		if (candyMotions != null)
		{
			return;
		}
		bucketOriginalScale = base.transform.localScale;
		MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			if (!meshRenderer.transform.IsChildOf(candy))
			{
				bucketCenter = base.transform.InverseTransformPoint(meshRenderer.bounds.center);
				break;
			}
		}
		lastMotionTime = Time.timeAsDouble;
		candyMotions = new CandyMotion[candy.childCount];
		for (int j = 0; j < candyMotions.Length; j++)
		{
			Transform child = candy.GetChild(j);
			float f = (float)j * 2.399963f;
			float num = 0f;
			if (candyMotions.Length > 1)
			{
				num = 2f * (float)j / (float)(candyMotions.Length - 1) - 1f;
			}
			candyMotions[j] = new CandyMotion
			{
				transform = child,
				originalPosition = child.localPosition,
				originalRotation = child.localRotation,
				originalScale = child.localScale,
				targetHeight = Mathf.Max(0f, lift + heightVariation * num),
				riseDuration = Mathf.Max(0.1f, riseTime * (0.975f + Mathf.Sin(f) * 0.125f))
			};
		}
	}

	private void MotionStart()
	{
		CandyMotion[] array = candyMotions;
		foreach (CandyMotion obj in array)
		{
			obj.startHeight = obj.height;
			obj.startYaw = obj.yaw;
		}
	}

	private void CandyPose()
	{
		CandyMotion[] array = candyMotions;
		foreach (CandyMotion candyMotion in array)
		{
			candyMotion.transform.localPosition = candyMotion.originalPosition + Vector3.up * candyMotion.height;
			candyMotion.transform.localRotation = Quaternion.Euler(0f, candyMotion.yaw, 0f) * candyMotion.originalRotation;
			candyMotion.transform.localScale = candyMotion.originalScale * candyScale;
		}
	}

	public void Clap()
	{
		if (base.isActiveAndEnabled && bucketState == BucketState.Intact && attackLogic.controller.currentState == EnemyFloater.State.DelayAttack && !attackLogic.controller.enemy.IsStunned() && currentState != State.Hidden && currentState != State.Reveal && previousClapCycle != attackLogic.controller.halloweenAttackCycle)
		{
			previousClapCycle = attackLogic.controller.halloweenAttackCycle;
			ImpactPlay();
			StateSet(State.Hidden);
			CandyPose();
		}
	}

	private void ImpactPlay()
	{
		if (candyMotions.Length == 0)
		{
			return;
		}
		Vector3 zero = Vector3.zero;
		CandyMotion[] array = candyMotions;
		foreach (CandyMotion candyMotion in array)
		{
			zero += candyMotion.transform.position;
		}
		zero /= (float)candyMotions.Length;
		UnityEngine.Random.State state = UnityEngine.Random.state;
		try
		{
			UnityEngine.Random.InitState(attackLogic.controller.halloweenBucketRevision * 397 + 17);
			PumpkinPlay(zero, impactSize);
		}
		finally
		{
			UnityEngine.Random.state = state;
		}
	}

	private void BucketBreakPlay()
	{
		UnityEngine.Random.State state = UnityEngine.Random.state;
		try
		{
			UnityEngine.Random.InitState(attackLogic.controller.halloweenBucketRevision * 397 + 71);
			Vector3 position = base.transform.TransformPoint(bucketCenter);
			PumpkinPlay(position, bucketImpactSize);
			CandyBitsPlay();
			BreakSoundPlay(position);
		}
		finally
		{
			UnityEngine.Random.state = state;
		}
	}

	private void PumpkinPlay(Vector3 _position, float _size)
	{
		PumpkinDeathBurst pumpkinDeathBurst = UnityEngine.Object.Instantiate(impactEffect, _position, Quaternion.identity);
		ParticleSystem[] componentsInChildren = pumpkinDeathBurst.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem obj in componentsInChildren)
		{
			obj.useAutoRandomSeed = false;
			obj.randomSeed = (uint)UnityEngine.Random.Range(1, int.MaxValue);
		}
		pumpkinDeathBurst.Play(_size, attackLogic.transform.forward);
	}

	private void CandyBitsPlay()
	{
		if (!(candyScale <= 0f))
		{
			ParticleSystem particleSystem = UnityEngine.Object.Instantiate(candyBits, Vector3.zero, Quaternion.identity);
			particleSystem.transform.localScale = Vector3.one;
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			component.alignment = ParticleSystemRenderSpace.World;
			Bounds bounds = component.mesh.bounds;
			component.pivot = new Vector3((0f - bounds.center.x) / bounds.size.x, (0f - bounds.center.y) / bounds.size.y, bounds.center.z / bounds.size.z);
			ParticleSystem.MainModule main = particleSystem.main;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.scalingMode = ParticleSystemScalingMode.Local;
			main.startColor = Color.white;
			main.startSize3D = false;
			main.startRotation3D = true;
			ParticleSystem.CollisionModule collision = particleSystem.collision;
			collision.radiusScale = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) * 2f;
			particleSystem.useAutoRandomSeed = false;
			particleSystem.randomSeed = (uint)UnityEngine.Random.Range(1, int.MaxValue);
			particleSystem.Play(withChildren: false);
			CandyMotion[] array = candyMotions;
			foreach (CandyMotion candyMotion in array)
			{
				Vector3 lossyScale = candyMotion.transform.lossyScale;
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					position = candyMotion.transform.position,
					rotation3D = candyMotion.transform.rotation.eulerAngles,
					startSize = Mathf.Max(lossyScale.x, lossyScale.y, lossyScale.z),
					startColor = Color.white,
					startLifetime = UnityEngine.Random.Range(2.4f, 3.2f),
					velocity = UnityEngine.Random.onUnitSphere * 3.5f + Vector3.up * 4.5f,
					applyShapeToPosition = false
				};
				particleSystem.Emit(emitParams, 1);
			}
		}
	}

	private void BreakSoundPlay(Vector3 _position)
	{
		AudioClip[] sounds = breakSound.Sounds;
		breakSound.Sounds = new AudioClip[1] { sounds[UnityEngine.Random.Range(0, sounds.Length)] };
		try
		{
			breakSound.Play(_position);
		}
		finally
		{
			breakSound.Sounds = sounds;
		}
	}
}
