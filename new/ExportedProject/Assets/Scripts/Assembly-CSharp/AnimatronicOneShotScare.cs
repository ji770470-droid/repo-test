using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class AnimatronicOneShotScare : MonoBehaviour
{
	private PhotonView photonView;

	public Transform animationTransform;

	public AnimationCurve animationCurve;

	private Quaternion animationStartRotation;

	private Quaternion animationEndRotation;

	[Space]
	public Vector3 animationEnd;

	private float animationLerp;

	[Space]
	public Sound sound;

	private bool active = true;

	private bool triggered;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		animationStartRotation = animationTransform.localRotation;
		animationTransform.localRotation = Quaternion.Euler(animationEnd);
		animationEndRotation = animationTransform.localRotation;
		animationTransform.localRotation = animationStartRotation;
	}

	private void Update()
	{
		if (triggered)
		{
			if (animationLerp < 1f)
			{
				animationLerp += 0.5f * Time.deltaTime;
				animationTransform.localRotation = Quaternion.LerpUnclamped(animationStartRotation, animationEndRotation, animationCurve.Evaluate(animationLerp));
			}
			else
			{
				triggered = false;
			}
		}
	}

	private void OnTriggerEnter(Collider _other)
	{
		if (!active || !SemiFunc.IsMasterClientOrSingleplayer() || _other.gameObject.layer == LayerMask.NameToLayer("CollisionCheck") || _other.isTrigger)
		{
			return;
		}
		PlayerController componentInParent = _other.GetComponentInParent<PlayerController>();
		PlayerAvatar playerAvatar = ((!componentInParent) ? _other.GetComponentInParent<PlayerAvatar>() : componentInParent.playerAvatarScript);
		if ((bool)playerAvatar)
		{
			active = false;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("TriggerRPC", RpcTarget.All);
			}
			else
			{
				Trigger();
			}
		}
	}

	private void Trigger()
	{
		sound.Play(animationTransform.position);
		SemiFunc.CameraShakeDistance(animationTransform.transform.position, 2f, 0.5f, 3f, 5f);
		SemiFunc.CameraShakeImpactDistance(animationTransform.transform.position, 2f, 0.1f, 3f, 5f);
		if (Vector3.Distance(PlayerController.instance.transform.position, animationTransform.position) < 3f)
		{
			AudioScare.instance.PlaySoft();
			PostProcessing.Instance.VignetteOverride(Color.black, 0.5f, 1f, 1f, 0.5f, 2f, base.gameObject);
			CameraZoom.Instance.OverrideZoomSet(60f, 0.5f, 1f, 0.2f, base.gameObject, 20);
		}
		triggered = true;
	}

	[PunRPC]
	private void TriggerRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			Trigger();
		}
	}
}
