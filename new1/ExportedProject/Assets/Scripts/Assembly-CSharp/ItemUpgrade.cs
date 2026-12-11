using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;

public class ItemUpgrade : MonoBehaviour
{
	public UnityEvent upgradeEvent;

	public bool isPlayerUpgrade;

	public ColorPresets colorPreset;

	internal Color beamColor;

	private Rigidbody rb;

	private Vector3 attachPoint;

	internal bool itemActivated;

	private PhotonView photonView;

	private PhysGrabObjectImpactDetector impactDetector;

	private ItemAttributes itemAttributes;

	private Transform particleEffects;

	private Transform onSwitchTransform;

	internal Vector3 connectionPoint;

	internal Transform lastPlayerToTouch;

	private PhysGrabObject physGrabObject;

	private PhysicsMaterial physicMaterialOriginal;

	private ItemToggle itemToggle;

	internal PlayerAvatar playerAvatarTarget;

	private Camera cameraMain;

	private bool upgradeDone;

	private bool pushedOrPulled;

	private ITargetingCondition customTargetingCondition;

	private void Awake()
	{
		itemAttributes = GetComponent<ItemAttributes>();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		customTargetingCondition = GetComponent<ITargetingCondition>();
		particleEffects = base.transform.Find("Particle Effects");
		cameraMain = Camera.main;
		itemToggle = GetComponent<ItemToggle>();
		rb = GetComponent<Rigidbody>();
		photonView = GetComponent<PhotonView>();
		physGrabObject = GetComponent<PhysGrabObject>();
	}

	private void Start()
	{
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		int num = 0;
		if (num < componentsInChildren.Length)
		{
			Collider collider = componentsInChildren[num];
			physicMaterialOriginal = collider.material;
		}
		if (SemiFunc.RunIsShop())
		{
			itemToggle.enabled = false;
		}
		physGrabObject.clientNonKinematic = true;
	}

	private void Update()
	{
		if (physGrabObject.playerGrabbing.Count > 0)
		{
			bool flag = false;
			foreach (PhysGrabber item in physGrabObject.playerGrabbing)
			{
				if (item.isRotating)
				{
					flag = true;
				}
			}
			float dist = 0.5f;
			if (physGrabObject.grabbed)
			{
				if (physGrabObject.grabbedLocal && !pushedOrPulled)
				{
					PhysGrabber.instance.OverrideGrabDistance(dist);
				}
				if (PhysGrabber.instance.isPulling || PhysGrabber.instance.isPushing)
				{
					pushedOrPulled = true;
				}
			}
			else
			{
				pushedOrPulled = false;
			}
			if (!flag && !pushedOrPulled)
			{
				Quaternion turnX = Quaternion.Euler(45f, 0f, 0f);
				Quaternion turnY = Quaternion.Euler(45f, 180f, 0f);
				Quaternion identity = Quaternion.identity;
				physGrabObject.TurnXYZ(turnX, turnY, identity);
			}
		}
		else
		{
			pushedOrPulled = false;
		}
	}

	public void PlayerUpgrade()
	{
		if (upgradeDone || !isPlayerUpgrade || !itemToggle.toggleState)
		{
			return;
		}
		Transform transform = base.transform.Find("Mesh");
		if ((bool)transform)
		{
			transform.GetComponent<MeshRenderer>().enabled = false;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(itemToggle.playerTogglePhotonID);
		if ((bool)playerAvatar)
		{
			upgradeEvent.Invoke();
		}
		particleEffects.parent = null;
		particleEffects.gameObject.SetActive(value: true);
		if ((bool)playerAvatar && playerAvatar.isLocal)
		{
			StatsUI.instance.Fetch();
			StatsUI.instance.ShowStats();
			CameraGlitch.Instance.PlayUpgrade();
		}
		else
		{
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 1f, 6f, base.transform.position, 0.2f);
		}
		if ((bool)playerAvatar && (!GameManager.Multiplayer() || PhotonNetwork.IsMasterClient))
		{
			playerAvatar.playerHealth.MaterialEffectOverride(PlayerHealth.Effect.Upgrade);
		}
		if (StatsManager.instance.itemsPurchased.TryGetValue(itemAttributes.item.name, out var value))
		{
			value--;
			if (value > 0)
			{
				StatsManager.instance.itemsPurchased[itemAttributes.item.name] = value;
			}
			else
			{
				StatsManager.instance.itemsPurchased.Remove(itemAttributes.item.name);
			}
		}
		impactDetector.DestroyObject(effects: false);
		upgradeDone = true;
	}

	private void ButtonToggleLogic(bool activated)
	{
		itemActivated = activated;
	}

	public void ButtonToggle()
	{
		itemActivated = !itemActivated;
		if (GameManager.instance.gameMode == 0)
		{
			ButtonToggleLogic(itemActivated);
		}
		else if (PhotonNetwork.IsMasterClient)
		{
			photonView.RPC("ButtonToggleRPC", RpcTarget.All, itemActivated);
		}
	}

	[PunRPC]
	private void ButtonToggleRPC(bool activated, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ButtonToggleLogic(activated);
		}
	}
}
