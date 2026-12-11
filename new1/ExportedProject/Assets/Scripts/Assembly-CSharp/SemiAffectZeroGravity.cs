using System.Linq;
using UnityEngine;

public class SemiAffectZeroGravity : MonoBehaviour
{
	private SemiAffect semiAffect;

	private bool isLocalPlayer;

	private bool impulse;

	private Vector3 randomTorque;

	private float driftForce = 8f;

	private float driftDrag = 1f;

	private float driftAngularDrag = 1.5f;

	internal bool keepGrabbersAttached;

	private void Awake()
	{
		semiAffect = GetComponent<SemiAffect>();
	}

	private void Start()
	{
		semiAffect.timer *= 2f;
		semiAffect.timerTotal *= 2f;
		if ((bool)semiAffect.playerAvatar)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				semiAffect.playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				semiAffect.playerAvatar.tumble.TumbleOverrideTime(semiAffect.timerTotal);
			}
			isLocalPlayer = semiAffect.playerAvatar.isLocal;
			if (isLocalPlayer && (bool)PlayerAvatar.instance)
			{
				PlayerAvatar.instance.activeZeroGravityAffect = this;
			}
		}
		semiAffect.overrideTransformRotation = true;
		semiAffect.overrideRotation = Quaternion.LookRotation(Vector3.up);
		semiAffect.useBoundsForShape = true;
		semiAffect.useVolumeBasedEmission = true;
		semiAffect.volumeEmissionMultiplierMin = 0.1f;
		semiAffect.volumeEmissionMultiplierMax = 1f;
		semiAffect.volumeEmissionVolumeMin = 0f;
		semiAffect.volumeEmissionVolumeMax = 0.5f;
		semiAffect.useVolumeBasedSize = true;
		semiAffect.volumeSizeMultiplierMin = 0.5f;
		semiAffect.volumeSizeMultiplierMax = 1f;
		semiAffect.volumeSizeVolumeMin = 0f;
		semiAffect.volumeSizeVolumeMax = 1f;
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !(semiAffect.targetPhysGrabObject != null))
		{
			return;
		}
		if (!keepGrabbersAttached)
		{
			foreach (PhysGrabber item in semiAffect.targetPhysGrabObject.playerGrabbing.ToList())
			{
				if (!SemiFunc.IsMultiplayer())
				{
					item.ReleaseObject(semiAffect.targetPhysGrabObject.photonView.ViewID, 0.5f);
				}
				else
				{
					item.OverrideGrabRelease(semiAffect.targetPhysGrabObject.photonView.ViewID);
				}
			}
		}
		EnemyParent componentInParent = semiAffect.targetPhysGrabObject.GetComponentInParent<EnemyParent>();
		if ((bool)componentInParent)
		{
			componentInParent.Enemy.StateStunned.Set(semiAffect.timerTotal);
		}
		if (semiAffect.targetPhysGrabObject.isValuable)
		{
			semiAffect.targetPhysGrabObject.OverrideIndestructible(2f);
		}
	}

	private void Update()
	{
		if (!semiAffect.isActiveAndEnabled || !semiAffect.targetPhysGrabObject || !semiAffect.targetPhysGrabObject.gameObject.activeInHierarchy || semiAffect.TimerNormalized() <= 0f)
		{
			return;
		}
		CameraShakeLogic();
		semiAffect.targetPhysGrabObject.OverrideZeroGravity();
		semiAffect.targetPhysGrabObject.OverrideDrag(driftDrag);
		semiAffect.targetPhysGrabObject.OverrideAngularDrag(driftAngularDrag);
		if (isLocalPlayer)
		{
			PlayerController.instance.AntiGravity(0.1f);
		}
		if ((bool)semiAffect.playerAvatar && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (!semiAffect.playerAvatar.isTumbling)
			{
				semiAffect.playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			semiAffect.playerAvatar.tumble.TumbleOverrideTime(0.5f);
			semiAffect.playerAvatar.OverrideTumbleWings();
		}
		if (!impulse)
		{
			impulse = true;
			randomTorque = Random.insideUnitSphere.normalized;
			PhysGrabHinge component = semiAffect.targetPhysGrabObject.GetComponent<PhysGrabHinge>();
			if ((bool)component && (bool)component.joint)
			{
				component.joint.breakForce = 0f;
				component.joint.breakTorque = 0f;
			}
		}
		float num = 5f;
		if (SemiFunc.PerSecond(num, this))
		{
			PhysGrabObject targetPhysGrabObject = semiAffect.targetPhysGrabObject;
			Rigidbody rb = targetPhysGrabObject.rb;
			Vector3 force = Vector3.up * 0.5f / num * (rb.mass * 0.2f);
			if ((bool)targetPhysGrabObject.impactDetector)
			{
				targetPhysGrabObject.impactDetector.ImpactDisable(0.1f);
			}
			rb.AddForce(force, ForceMode.Impulse);
			rb.AddTorque(randomTorque * 0.01f / num * rb.mass, ForceMode.Impulse);
		}
	}

	private void CameraShakeLogic()
	{
		if (semiAffect.staffFeedback && isLocalPlayer && !semiAffect.playerAvatar.deadSet && !semiAffect.playerAvatar.isDisabled && !semiAffect.playerAvatar.spectating)
		{
			float num = Mathf.Clamp01((semiAffect.timerTotal - semiAffect.timer) / 0.5f);
			float num2 = Mathf.Clamp01(semiAffect.timer / 0.5f);
			GameDirector.instance.CameraShake.Shake(1.5f * num * num2, 0.1f);
		}
	}

	private void FixedUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !semiAffect || !semiAffect.targetPhysGrabObject || semiAffect.TimerNormalized() <= 0f || !semiAffect.playerAvatar || !semiAffect.playerAvatar.localCamera)
		{
			return;
		}
		Transform overrideTransform = semiAffect.playerAvatar.localCamera.GetOverrideTransform();
		Rigidbody rb = semiAffect.targetPhysGrabObject.rb;
		Quaternion targetRotation = Quaternion.LookRotation(overrideTransform.forward, Vector3.up);
		Vector3 torque = SemiFunc.PhysFollowRotation(semiAffect.targetPhysGrabObject.transform, targetRotation, rb, 20f);
		rb.AddTorque(torque, ForceMode.Impulse);
		Vector3 inputDirectionRaw = semiAffect.playerAvatar.InputDirectionRaw;
		if (inputDirectionRaw.sqrMagnitude < 0.0001f)
		{
			return;
		}
		Vector3 vector = overrideTransform.forward * inputDirectionRaw.z + overrideTransform.right * inputDirectionRaw.x;
		if (!(vector.sqrMagnitude < 0.0001f))
		{
			if (vector.sqrMagnitude > 1f)
			{
				vector.Normalize();
			}
			rb.AddForce(vector * driftForce * rb.mass, ForceMode.Force);
		}
	}

	private void OnDisable()
	{
		if (isLocalPlayer && (bool)PlayerAvatar.instance && PlayerAvatar.instance.activeZeroGravityAffect == this)
		{
			PlayerAvatar.instance.activeZeroGravityAffect = null;
		}
	}

	public float TimerNormalized()
	{
		if (!base.isActiveAndEnabled || !semiAffect || !semiAffect.isActiveAndEnabled)
		{
			return 0f;
		}
		return semiAffect.TimerNormalized();
	}
}
