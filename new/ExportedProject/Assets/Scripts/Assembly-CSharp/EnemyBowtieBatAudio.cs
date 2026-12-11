using System;
using UnityEngine;

public class EnemyBowtieBatAudio : MonoBehaviour
{
	public enum State
	{
		Silent = 0,
		Playing = 1,
		Fading = 2
	}

	public EnemyBowtieAnim anim;

	public BoxCollider gustCollider;

	public Sound batLoop;

	[Space]
	public float raycastInterval = 0.2f;

	public float positionSmoothTime = 0.1f;

	public float positionMaxSpeed = 6f;

	public float wallPadding = 0.15f;

	public LayerMask obstructionMask;

	internal State currentState;

	internal Vector3 lineStart;

	internal Vector3 lineEnd;

	internal Vector3 closestPosition;

	internal Vector3[] rayStarts = new Vector3[5];

	internal Vector3[] rayEnds = new Vector3[5];

	internal int raycastCount;

	private readonly RaycastHit[] rayHits = new RaycastHit[32];

	private readonly Collider[] overlapHits = new Collider[8];

	private Transform enemyRoot;

	private float raycastTimer;

	private float windDistance;

	private float audioDistance;

	private float sourceDistance;

	private float sourceVelocity;

	private Vector3 sourcePosition;

	private void Awake()
	{
		if ((bool)anim && (bool)anim.enemy)
		{
			enemyRoot = anim.enemy.transform.root;
		}
	}

	public void Tick()
	{
		if (!anim || !gustCollider || batLoop == null || !batLoop.Source)
		{
			return;
		}
		AudioListenerFollow instance = AudioListenerFollow.instance;
		ParticleSystem particleHalloweenBats = anim.particleHalloweenBats;
		if ((bool)instance && anim.isActiveAndEnabled && (bool)anim.controller && anim.controller.currentState == EnemyBowtie.State.Yell && (bool)particleHalloweenBats && particleHalloweenBats.gameObject.activeInHierarchy && particleHalloweenBats.isEmitting)
		{
			if (currentState != State.Playing)
			{
				StateSet(State.Playing);
			}
		}
		else if (currentState == State.Playing)
		{
			StateSet(State.Fading);
		}
		switch (currentState)
		{
		case State.Playing:
			StatePlaying(instance.transform.position);
			break;
		case State.Fading:
			StateFading(instance ? instance.transform.position : closestPosition);
			break;
		}
	}

	private void OnDisable()
	{
		ResetAudio();
	}

	private void StateSet(State state)
	{
		if (currentState != state)
		{
			currentState = state;
			if (state == State.Playing)
			{
				raycastTimer = 0f;
				sourceVelocity = 0f;
				UpdateWindLine(sample: true);
				Vector3 position = AudioListenerFollow.instance.transform.position;
				sourceDistance = ClosestDistance(position);
				sourcePosition = lineStart + (lineEnd - lineStart).normalized * sourceDistance;
				UpdateAudioPosition(position);
			}
		}
	}

	private void StatePlaying(Vector3 listenerPosition)
	{
		raycastTimer -= Time.deltaTime;
		UpdateWindLine(raycastTimer <= 0f);
		UpdateAudioPosition(listenerPosition);
		batLoop.PlayLoop(playing: true, 4f, 4f);
	}

	private void StateFading(Vector3 listenerPosition)
	{
		UpdateWindLine(sample: false);
		UpdateAudioPosition(listenerPosition);
		batLoop.PlayLoop(playing: false, 4f, 4f);
		if (!batLoop.Source.isPlaying)
		{
			ResetAudio();
		}
	}

	private void UpdateWindLine(bool sample)
	{
		Transform transform = gustCollider.transform;
		Vector3 vector = gustCollider.size * 0.5f;
		lineStart = transform.TransformPoint(gustCollider.center - Vector3.forward * vector.z);
		Vector3 vector2 = transform.TransformVector(Vector3.forward * gustCollider.size.z);
		float magnitude = vector2.magnitude;
		Vector3 vector3 = ((magnitude > 0.001f) ? (vector2 / magnitude) : transform.forward);
		if (sample)
		{
			Vector3 vector4 = transform.TransformVector(Vector3.right * vector.x);
			Vector3 vector5 = transform.TransformVector(Vector3.up * vector.y);
			windDistance = 0f;
			for (int i = 0; i < rayStarts.Length; i++)
			{
				Vector3 vector6 = Vector3.zero;
				if (i > 0)
				{
					vector6 = ((i <= 2) ? (-vector4) : vector4) + ((i % 2 == 0) ? (-vector5) : vector5);
				}
				rayStarts[i] = lineStart;
				Vector3 vector7 = vector2 + vector6;
				Vector3 normalized = vector7.normalized;
				float num = RayDistance(lineStart, normalized, vector7.magnitude);
				rayEnds[i] = lineStart + normalized * num;
				windDistance = Mathf.Max(windDistance, num * Vector3.Dot(normalized, vector3));
				if (i == 0)
				{
					audioDistance = num;
				}
			}
			raycastTimer += Mathf.Max(0.02f, raycastInterval);
			raycastCount++;
		}
		windDistance = Mathf.Clamp(windDistance, 0f, magnitude);
		audioDistance = Mathf.Clamp(audioDistance, 0f, windDistance);
		lineEnd = lineStart + vector3 * audioDistance;
	}

	private float RayDistance(Vector3 origin, Vector3 direction, float distance)
	{
		int num = Physics.OverlapSphereNonAlloc(origin, 0.02f, overlapHits, obstructionMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			if (IsWindObstruction(overlapHits[i]))
			{
				return 0f;
			}
		}
		int num2 = Physics.RaycastNonAlloc(origin, direction, rayHits, distance, obstructionMask, QueryTriggerInteraction.Ignore);
		for (int j = 0; j < num2; j++)
		{
			RaycastHit raycastHit = rayHits[j];
			if (IsWindObstruction(raycastHit.collider))
			{
				distance = Mathf.Min(distance, Mathf.Max(0f, raycastHit.distance - wallPadding));
			}
		}
		return distance;
	}

	private bool IsWindObstruction(Collider collider)
	{
		if (!collider || (bool)collider.attachedRigidbody)
		{
			return false;
		}
		if ((bool)enemyRoot)
		{
			return !collider.transform.IsChildOf(enemyRoot);
		}
		return true;
	}

	private float ClosestDistance(Vector3 listenerPosition)
	{
		Vector3 vector = lineEnd - lineStart;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.001f)
		{
			return 0f;
		}
		return Mathf.Clamp(Vector3.Dot(listenerPosition - lineStart, vector / magnitude), 0f, magnitude);
	}

	private void UpdateAudioPosition(Vector3 listenerPosition)
	{
		Vector3 vector = lineEnd - lineStart;
		float magnitude = vector.magnitude;
		Vector3 vector2 = ((magnitude > 0.001f) ? (vector / magnitude) : Vector3.zero);
		float num = ClosestDistance(listenerPosition);
		closestPosition = lineStart + vector2 * num;
		sourceDistance = Mathf.SmoothDamp(sourceDistance, num, ref sourceVelocity, positionSmoothTime, Mathf.Max(0.1f, positionMaxSpeed), Time.deltaTime);
		sourceDistance = Mathf.Clamp(sourceDistance, 0f, magnitude);
		Vector3 target = lineStart + vector2 * sourceDistance;
		sourcePosition = Vector3.MoveTowards(sourcePosition, target, Mathf.Max(0.1f, positionMaxSpeed) * Time.deltaTime);
		batLoop.Source.transform.position = sourcePosition;
	}

	public float BatFlightRangeGet(Vector3 origin, Vector3 direction)
	{
		if (!gustCollider)
		{
			return float.PositiveInfinity;
		}
		Vector3 forward = gustCollider.transform.forward;
		float num = windDistance - Vector3.Dot(origin - lineStart, forward);
		float num2 = Mathf.Max(0.1f, Vector3.Dot(direction, forward));
		return Mathf.Max(0f, num + wallPadding) / num2;
	}

	public void ResetAudio()
	{
		if (batLoop != null && (bool)batLoop.Source)
		{
			batLoop.Source.Stop();
			batLoop.Source.volume = 0f;
		}
		currentState = State.Silent;
		raycastTimer = 0f;
		windDistance = 0f;
		audioDistance = 0f;
		sourceDistance = 0f;
		sourceVelocity = 0f;
		lineStart = Vector3.zero;
		lineEnd = Vector3.zero;
		closestPosition = Vector3.zero;
		Array.Clear(rayStarts, 0, rayStarts.Length);
		Array.Clear(rayEnds, 0, rayEnds.Length);
	}
}
