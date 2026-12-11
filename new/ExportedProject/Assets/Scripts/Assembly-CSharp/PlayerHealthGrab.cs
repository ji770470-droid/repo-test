using Photon.Pun;
using UnityEngine;

public class PlayerHealthGrab : MonoBehaviour
{
	public Transform followTransform;

	public Transform hideTransform;

	public PlayerAvatar playerAvatar;

	internal StaticGrabObject staticGrabObject;

	private Collider physCollider;

	private bool colliderActive = true;

	private float grabbingTimer;

	[Space]
	public AnimationCurve hideCurve;

	private float hideLerp;

	private void Start()
	{
		physCollider = GetComponent<Collider>();
		staticGrabObject = GetComponent<StaticGrabObject>();
		if (playerAvatar.isLocal)
		{
			staticGrabObject.enabled = false;
			physCollider.enabled = false;
		}
	}

	private void Update()
	{
		if (this.playerAvatar.isTumbling || SemiFunc.RunIsShop() || RunManager.instance.levelIsShop || SemiFunc.RunIsArena())
		{
			if (hideLerp < 1f)
			{
				hideLerp += Time.deltaTime * 5f;
				hideLerp = Mathf.Clamp(hideLerp, 0f, 1f);
				hideTransform.localScale = new Vector3(1f, hideCurve.Evaluate(hideLerp), 1f);
				if (hideLerp >= 1f)
				{
					hideTransform.gameObject.SetActive(value: false);
				}
			}
		}
		else if (hideLerp > 0f)
		{
			if (!hideTransform.gameObject.activeSelf)
			{
				hideTransform.gameObject.SetActive(value: true);
			}
			hideLerp -= Time.deltaTime * 2f;
			hideLerp = Mathf.Clamp(hideLerp, 0f, 1f);
			hideTransform.localScale = new Vector3(1f, hideCurve.Evaluate(hideLerp), 1f);
		}
		bool flag = true;
		if (this.playerAvatar.isDisabled || hideLerp > 0f)
		{
			flag = false;
		}
		if (colliderActive != flag)
		{
			colliderActive = flag;
			physCollider.enabled = colliderActive && !this.playerAvatar.isLocal;
		}
		base.transform.position = followTransform.position;
		base.transform.rotation = followTransform.rotation;
		if (!colliderActive || (GameManager.Multiplayer() && !PhotonNetwork.IsMasterClient))
		{
			return;
		}
		if (staticGrabObject.playerGrabbing.Count > 0)
		{
			grabbingTimer += Time.deltaTime;
			int num = this.playerAvatar.playerHealth.maxHealth - this.playerAvatar.playerHealth.health;
			foreach (PhysGrabber item in staticGrabObject.playerGrabbing)
			{
				if (!(grabbingTimer >= 1f))
				{
					continue;
				}
				PlayerAvatar playerAvatar = item.playerAvatar;
				int num2 = Mathf.Min(10, num);
				if (num2 > 0 && playerAvatar.playerHealth.health > 10)
				{
					num -= num2;
					this.playerAvatar.playerHealth.HealOther(num2, effect: true);
					playerAvatar.playerHealth.HurtOther(num2, Vector3.zero, savingGrace: false, -1, hurtByHeal: true);
					if (playerAvatar.isLocal)
					{
						ProgressionManager.instance.roundPointsSupport += num2;
					}
					if (this.playerAvatar.isLocal)
					{
						ProgressionManager.instance.roundPointsSupport -= num2;
						ProgressionManager.instance.roundPointsSupport = Mathf.Clamp(ProgressionManager.instance.roundPointsSupport, 0f, float.MaxValue);
					}
					playerAvatar.HealedOther();
				}
			}
			if (grabbingTimer >= 1f)
			{
				grabbingTimer = 0f;
			}
		}
		else
		{
			grabbingTimer = 0f;
		}
	}
}
