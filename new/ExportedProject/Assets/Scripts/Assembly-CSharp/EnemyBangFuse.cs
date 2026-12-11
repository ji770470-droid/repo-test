using UnityEngine;

public class EnemyBangFuse : MonoBehaviour
{
	public bool standalone;

	private float standaloneFuseLerp;

	internal float standaloneFuseSpeed;

	private bool standaloneStiffnessOverride;

	internal PhysGrabObject standalonePhysObject;

	private bool standaloneForceDone;

	private bool standaloneExplosionDone;

	private ValuableDesertExplosiveTowerDynamite standaloneExplosiveTowerDynamite;

	[Space]
	public Sound soundFuseIgnite;

	public Sound soundFuseLoop;

	internal EnemyBang controller;

	internal bool setup;

	private bool active;

	private float delayTimer;

	[Space]
	public GameObject tipObject;

	public Transform glowTransform;

	private float glowLerp = 1f;

	private float glowSpeed;

	private Vector3 glowTargetOld;

	private Vector3 glowTargetNew;

	[Space]
	public Transform particleParent;

	public ParticleSystem particleFire;

	public ParticleSystem particleSpark;

	private float sparkTimer;

	[Space]
	public AnimationCurve glowCurve;

	public AnimationCurve stiffCurve;

	public AnimationCurve shrinkCurve;

	[Space]
	public SpringQuaternion botSpring;

	public Transform botTransformSource;

	public Transform botTransformTarget;

	[Space]
	public SpringQuaternion topSpring;

	public Transform topTransformSource;

	public Transform topTransformTarget;

	private void Awake()
	{
		tipObject.SetActive(value: false);
		delayTimer = Random.Range(0.25f, 0.6f);
		if (standalone)
		{
			standalonePhysObject = GetComponentInParent<PhysGrabObject>();
			standaloneExplosiveTowerDynamite = GetComponentInParent<ValuableDesertExplosiveTowerDynamite>();
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				standaloneFuseSpeed = Random.Range(10f, 15f);
				standaloneExplosiveTowerDynamite.StandaloneSetup(standaloneFuseSpeed);
			}
		}
	}

	private void Update()
	{
		if (!setup && !standalone)
		{
			return;
		}
		if (standalone || controller.fuseActive)
		{
			if (!active)
			{
				if (delayTimer <= 0f)
				{
					tipObject.SetActive(value: true);
					particleFire.Play();
					if (!standalone)
					{
						SparkPlay();
					}
					active = true;
				}
				else
				{
					delayTimer -= Time.deltaTime;
				}
			}
		}
		else if (active)
		{
			tipObject.SetActive(value: false);
			particleFire.Stop();
			active = false;
			delayTimer = Random.Range(0.25f, 0.6f);
		}
		float num = 0f;
		float num2 = 0.9f;
		if (standalone)
		{
			standaloneFuseLerp += Time.deltaTime / standaloneFuseSpeed;
			num = standaloneFuseLerp;
		}
		else
		{
			num = controller.fuseLerp;
			num2 = controller.explosionTellFuseThreshold;
		}
		float t = stiffCurve.Evaluate(num);
		if (standalone && standaloneStiffnessOverride)
		{
			t = 0.8f;
		}
		float t2 = shrinkCurve.Evaluate(num);
		Vector3 direction = botTransformTarget.position - (botTransformTarget.position + Vector3.up);
		direction = SemiFunc.ClampDirection(direction, base.transform.forward, Mathf.Lerp(30f, 0f, t));
		botTransformTarget.rotation = Quaternion.RotateTowards(botTransformTarget.rotation, Quaternion.LookRotation(direction), 800f * Time.deltaTime);
		Vector3 direction2 = topTransformTarget.position - (topTransformTarget.position + Vector3.up);
		direction2 = SemiFunc.ClampDirection(direction2, botTransformTarget.forward, Mathf.Lerp(90f, 0f, t));
		topTransformTarget.rotation = Quaternion.RotateTowards(topTransformTarget.rotation, Quaternion.LookRotation(direction2), 800f * Time.deltaTime);
		botTransformSource.rotation = SemiFunc.SpringQuaternionGet(botSpring, botTransformTarget.rotation);
		topTransformSource.rotation = SemiFunc.SpringQuaternionGet(topSpring, topTransformTarget.rotation);
		botSpring.damping = Mathf.Lerp(0.3f, 0.8f, t);
		botSpring.speed = Mathf.Lerp(10f, 15f, t);
		botSpring.maxAngle = Mathf.Lerp(90f, 5f, t);
		topSpring.damping = Mathf.Lerp(0.3f, 0.8f, t);
		topSpring.speed = Mathf.Lerp(10f, 15f, t);
		topSpring.maxAngle = Mathf.Lerp(90f, 5f, t);
		botTransformSource.localPosition = Vector3.Lerp(Vector3.zero, -Vector3.forward * 0.1f, t2);
		if (active)
		{
			if (!standalone)
			{
				controller.anim.FuseLoop();
			}
			particleParent.position = tipObject.transform.position;
			glowLerp += glowSpeed * Time.deltaTime;
			glowLerp = Mathf.Clamp01(glowLerp);
			if (glowLerp >= 1f)
			{
				glowTargetOld = glowTransform.localScale;
				glowTargetNew = Vector3.one * Random.Range(0.75f, 1.25f);
				glowSpeed = Random.Range(5f, 30f);
				glowLerp = 0f;
			}
			glowTransform.localScale = Vector3.Lerp(glowTargetOld, glowTargetNew, glowCurve.Evaluate(glowLerp));
			if (num >= num2)
			{
				if (sparkTimer <= 0f)
				{
					sparkTimer = 0.2f;
					SparkPlay();
				}
				else
				{
					sparkTimer -= Time.deltaTime;
				}
			}
			else
			{
				sparkTimer = 0f;
			}
		}
		else
		{
			glowTargetOld = Vector3.one * 5f;
			glowTargetNew = Vector3.one;
			glowSpeed = 5f;
			glowLerp = 0f;
		}
		if (!standalone)
		{
			return;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && !standaloneForceDone && !standalonePhysObject.rb.isKinematic)
		{
			standaloneForceDone = true;
			standalonePhysObject.rb.AddForce(Random.insideUnitSphere.normalized * 5f, ForceMode.Impulse);
			standalonePhysObject.rb.AddTorque(Random.insideUnitSphere.normalized * 30f, ForceMode.Impulse);
		}
		soundFuseLoop.PlayLoop(playing: true, 5f, 5f);
		if (SemiFunc.PerSecond(5f, this))
		{
			bool flag = false;
			Collider[] array = Physics.OverlapSphere(standalonePhysObject.centerPoint, 0.1f, SemiFunc.LayerMaskGetVisionObstruct());
			for (int i = 0; i < array.Length; i++)
			{
				NotValuableObject componentInParent = array[i].GetComponentInParent<NotValuableObject>();
				if (!componentInParent || !componentInParent.GetComponentInChildren<EnemyBangFuse>())
				{
					flag = true;
					break;
				}
			}
			standaloneStiffnessOverride = flag;
		}
		if (num >= 1f && !standaloneExplosionDone)
		{
			standaloneExplosionDone = true;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				standaloneExplosiveTowerDynamite.Explode();
			}
		}
	}

	public void SparkPlay()
	{
		particleSpark.Play();
		if (standalone)
		{
			soundFuseIgnite.Play(tipObject.transform.position);
		}
		else
		{
			controller.anim.soundFuseIgnite.Play(tipObject.transform.position);
		}
	}

	private void OnDisable()
	{
		particleFire.Stop();
	}
}
