using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class PlayerCosmetics : MonoBehaviour
{
	[Serializable]
	public class HideConditionCustom
	{
		public CosmeticCustomCondition.Type type;

		internal float timer;
	}

	[Serializable]
	public class CosmeticParent
	{
		public SemiFunc.CosmeticType cosmeticType;

		[Space]
		public PlayerSpringImpulse springImpulse;

		public Transform parent;

		[Space]
		public bool resetTransform;

		[Space]
		public List<Transform> baseMeshParents;

		public List<Transform> baseMeshes;
	}

	private PhotonView photonView;

	public PlayerAvatarVisuals playerAvatarVisuals;

	public PlayerDeathHead deathHead;

	public PlayerCrown playerCrown;

	public List<CosmeticParent> cosmeticParents;

	public bool previewColors;

	public bool previewCosmetics;

	internal bool firstSetup = true;

	internal bool firstSetupCoroutine;

	internal List<Cosmetic> cosmeticEquipped = new List<Cosmetic>();

	internal List<int> cosmeticEquippedRaw = new List<int>();

	internal int[] colorsEquipped;

	internal List<PlayerMaterial> playerMaterials = new List<PlayerMaterial>();

	private List<CosmeticSprings> cosmeticSprings = new List<CosmeticSprings>();

	private List<CosmeticCustomSpring> cosmeticCustomSprings = new List<CosmeticCustomSpring>();

	private PlayerAvatarVisuals.Pose cosmeticPoseCurrent;

	private int playerAmount;

	private float noColorFailsafeTimer = 10f;

	private List<CosmeticSwitchCondition> switchConditionComponents = new List<CosmeticSwitchCondition>();

	private List<CosmeticHideCondition> hideConditionComponents = new List<CosmeticHideCondition>();

	private List<CosmeticOffsetCondition> offsetConditionComponents = new List<CosmeticOffsetCondition>();

	private List<HideConditionCustom> conditionsCustom = new List<HideConditionCustom>();

	internal List<CosmeticBlocked> blockedComponents = new List<CosmeticBlocked>();

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		colorsEquipped = new int[Enum.GetValues(typeof(SemiFunc.CosmeticType)).Length];
		for (int i = 0; i < colorsEquipped.Length; i++)
		{
			colorsEquipped[i] = -1;
		}
		if (!firstSetupCoroutine)
		{
			StartCoroutine(FirstSetup());
		}
	}

	private void OnEnable()
	{
		if (!firstSetupCoroutine)
		{
			StartCoroutine(FirstSetup());
		}
	}

	private void OnDisable()
	{
		firstSetupCoroutine = false;
	}

	private void Update()
	{
		if (SemiFunc.KeyDownAxel(KeyCode.R))
		{
			foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
			{
				if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootRight)
				{
					cosmeticCustomSpring.Impulse(-20f);
				}
			}
		}
		if (noColorFailsafeTimer > 0f && (bool)LevelGenerator.Instance && LevelGenerator.Instance.Generated && (!deathHead || deathHead.setup))
		{
			noColorFailsafeTimer -= Time.deltaTime;
			if (noColorFailsafeTimer <= 0f)
			{
				bool flag = true;
				int[] array = colorsEquipped;
				foreach (int num in array)
				{
					if (num < 0 || num >= MetaManager.instance.colors.Count)
					{
						flag = false;
						break;
					}
				}
				if (!flag)
				{
					Debug.LogError("PlayerCosmetics: No colors equipped after 10 seconds, equipping default colors.", base.gameObject);
					SetupColorsAllLogic(0);
				}
			}
		}
		ConditionCustomUpdate();
		PoseLogic();
	}

	private IEnumerator FirstSetup()
	{
		firstSetupCoroutine = true;
		if (!firstSetup)
		{
			yield break;
		}
		while (!LevelGenerator.Instance || !LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		while ((bool)deathHead && !deathHead.setup)
		{
			yield return new WaitForSeconds(0.1f);
		}
		PhotonView photonView = (((bool)deathHead && deathHead.setup && (bool)deathHead.playerAvatar) ? deathHead.playerAvatar.photonView : this.photonView);
		if (((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar) || !SemiFunc.IsMultiplayer() || photonView.IsMine)
		{
			if (!deathHead && (bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar)
			{
				if (playerAvatarVisuals.playerAvatarMenu.worldAvatar)
				{
					SetupColorsAllLogic(0);
				}
				else if (!playerAvatarVisuals.playerAvatarMenu.iconMakerAvatar)
				{
					while (!MetaManager.instance.saveReady)
					{
						yield return new WaitForSeconds(0.1f);
					}
					SetupCosmetics(_synced: false, _forced: false);
					SetupColors(_synced: false);
				}
			}
			else if (!deathHead || (bool)deathHead.playerAvatar)
			{
				while (!MetaManager.instance.saveReady)
				{
					yield return new WaitForSeconds(0.1f);
				}
				SetupCosmetics(_synced: true, _forced: false);
				SetupColors(_synced: true);
			}
		}
		firstSetup = false;
		firstSetupCoroutine = false;
	}

	private GameObject InstantiateCosmetic(CosmeticAsset _cosmeticAsset)
	{
		if (!_cosmeticAsset || !_cosmeticAsset.prefab.IsValid())
		{
			return null;
		}
		CosmeticParent cosmeticParent = cosmeticParents.Find((CosmeticParent x) => x.cosmeticType == _cosmeticAsset.type);
		if (cosmeticParent == null)
		{
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(_cosmeticAsset.prefab.Prefab, cosmeticParent.parent);
		Cosmetic component = gameObject.GetComponent<Cosmetic>();
		component.cosmeticAsset = _cosmeticAsset;
		component.cosmeticTypeAsset = MetaManager.instance.cosmeticTypeAssets[(int)_cosmeticAsset.type];
		component.cosmeticParent = cosmeticParent;
		component.playerCosmetics = this;
		component.type = _cosmeticAsset.type;
		component.rarity = _cosmeticAsset.rarity;
		if (cosmeticParent.resetTransform)
		{
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
		}
		if ((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar && playerAvatarVisuals.playerAvatarMenu.iconMakerAvatar)
		{
			component.iconCreationAvatar = true;
		}
		component.Setup();
		return gameObject;
	}

	private void PlayerMaterialSetup()
	{
		playerMaterials.Clear();
		if ((bool)playerAvatarVisuals)
		{
			playerMaterials.AddRange(playerAvatarVisuals.GetComponentsInChildren<PlayerMaterial>(includeInactive: true));
		}
		if ((bool)deathHead)
		{
			playerMaterials.AddRange(deathHead.GetComponentsInChildren<PlayerMaterial>(includeInactive: true));
		}
		foreach (PlayerMaterial playerMaterial in playerMaterials)
		{
			playerMaterial.Setup();
		}
	}

	private void SetupDeathHeadColors()
	{
		if ((bool)deathHead)
		{
			deathHead.UpdateParticleColors();
		}
	}

	private void ConditionsSetup()
	{
		hideConditionComponents.Clear();
		offsetConditionComponents.Clear();
		switchConditionComponents.Clear();
		blockedComponents.Clear();
		if ((bool)playerAvatarVisuals)
		{
			hideConditionComponents.AddRange(playerAvatarVisuals.GetComponentsInChildren<CosmeticHideCondition>(includeInactive: true));
			offsetConditionComponents.AddRange(playerAvatarVisuals.GetComponentsInChildren<CosmeticOffsetCondition>(includeInactive: true));
			switchConditionComponents.AddRange(playerAvatarVisuals.GetComponentsInChildren<CosmeticSwitchCondition>(includeInactive: true));
			blockedComponents.AddRange(playerAvatarVisuals.GetComponentsInChildren<CosmeticBlocked>(includeInactive: true));
		}
		if ((bool)deathHead)
		{
			hideConditionComponents.AddRange(deathHead.GetComponentsInChildren<CosmeticHideCondition>(includeInactive: true));
			offsetConditionComponents.AddRange(deathHead.GetComponentsInChildren<CosmeticOffsetCondition>(includeInactive: true));
			switchConditionComponents.AddRange(deathHead.GetComponentsInChildren<CosmeticSwitchCondition>(includeInactive: true));
			blockedComponents.AddRange(deathHead.GetComponentsInChildren<CosmeticBlocked>(includeInactive: true));
		}
		ConditionUpdateAll();
	}

	private void ConditionUpdateAll()
	{
		foreach (CosmeticHideCondition hideConditionComponent in hideConditionComponents)
		{
			bool flag = false;
			foreach (SemiFunc.CosmeticType _cosmeticType in hideConditionComponent.cosmeticTypeList)
			{
				if (cosmeticEquipped.Find((Cosmetic x) => x.type == _cosmeticType) != null)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				foreach (CosmeticCustomCondition.Type _custom in hideConditionComponent.customList)
				{
					if (conditionsCustom.Find((HideConditionCustom x) => x.type == _custom) != null)
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				foreach (PlayerAvatarVisuals.Pose playerPoses in hideConditionComponent.playerPosesList)
				{
					if (playerPoses == cosmeticPoseCurrent)
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				foreach (CosmeticAsset _cosmetic in hideConditionComponent.cosmeticList)
				{
					if ((bool)cosmeticEquipped.Find((Cosmetic x) => x.cosmeticAsset == _cosmetic))
					{
						flag = true;
						break;
					}
				}
			}
			hideConditionComponent.Setup(flag);
			if ((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar && playerAvatarVisuals.playerAvatarMenu.iconMakerAvatar)
			{
				hideConditionComponent.AnimateInstant();
			}
		}
		foreach (CosmeticOffsetCondition offsetConditionComponent in offsetConditionComponents)
		{
			offsetConditionComponent.offsetCurrent = null;
			foreach (CosmeticOffsetCondition.Offset offset in offsetConditionComponent.offsets)
			{
				foreach (SemiFunc.CosmeticType _type in offset.cosmeticTypes)
				{
					if (cosmeticEquipped.Find((Cosmetic x) => x.type == _type) != null)
					{
						offsetConditionComponent.offsetCurrent = offset;
						break;
					}
				}
				if (offsetConditionComponent.offsetCurrent == null)
				{
					foreach (CosmeticCustomCondition.Type _custom2 in offset.customTypes)
					{
						if (conditionsCustom.Find((HideConditionCustom x) => x.type == _custom2) != null)
						{
							offsetConditionComponent.offsetCurrent = offset;
							break;
						}
					}
				}
				if (offsetConditionComponent.offsetCurrent == null)
				{
					foreach (PlayerAvatarVisuals.Pose playerPose in offset.playerPoses)
					{
						if (playerPose == cosmeticPoseCurrent)
						{
							offsetConditionComponent.offsetCurrent = offset;
							break;
						}
					}
				}
				if (offsetConditionComponent.offsetCurrent != null)
				{
					continue;
				}
				foreach (CosmeticAsset _cosmetic2 in offset.cosmetics)
				{
					if ((bool)cosmeticEquipped.Find((Cosmetic x) => x.cosmeticAsset == _cosmetic2))
					{
						offsetConditionComponent.offsetCurrent = offset;
						break;
					}
				}
			}
			if ((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar && playerAvatarVisuals.playerAvatarMenu.iconMakerAvatar)
			{
				offsetConditionComponent.NewOffset();
				offsetConditionComponent.AnimateInstant();
			}
		}
		foreach (CosmeticSwitchCondition switchConditionComponent in switchConditionComponents)
		{
			foreach (CosmeticSwitchCondition.Setup setup in switchConditionComponent.setups)
			{
				bool flag2 = false;
				foreach (SemiFunc.CosmeticType _type2 in setup.cosmeticTypes)
				{
					if (cosmeticEquipped.Find((Cosmetic x) => x.type == _type2) != null)
					{
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					foreach (CosmeticCustomCondition.Type _custom3 in setup.customTypes)
					{
						if (conditionsCustom.Find((HideConditionCustom x) => x.type == _custom3) != null)
						{
							flag2 = true;
							break;
						}
					}
				}
				if (!flag2)
				{
					foreach (PlayerAvatarVisuals.Pose playerPose2 in setup.playerPoses)
					{
						if (playerPose2 == cosmeticPoseCurrent)
						{
							flag2 = true;
							break;
						}
					}
				}
				if (!flag2)
				{
					foreach (CosmeticAsset _cosmetic3 in setup.cosmetics)
					{
						if ((bool)cosmeticEquipped.Find((Cosmetic x) => x.cosmeticAsset == _cosmetic3))
						{
							flag2 = true;
							break;
						}
					}
				}
				setup.SetActive(flag2);
			}
		}
	}

	public void ConditionCustomSet(CosmeticCustomCondition.Type _type, float _time = 0.1f)
	{
		HideConditionCustom hideConditionCustom = conditionsCustom.Find((HideConditionCustom x) => x.type == _type);
		if (hideConditionCustom == null)
		{
			hideConditionCustom = new HideConditionCustom();
			hideConditionCustom.type = _type;
			conditionsCustom.Add(hideConditionCustom);
			ConditionUpdateAll();
		}
		hideConditionCustom.timer = _time;
	}

	public bool ConditionCustomCheck(CosmeticCustomCondition.Type _type)
	{
		return conditionsCustom.Contains(conditionsCustom.Find((HideConditionCustom x) => x.type == _type));
	}

	private void ConditionCustomUpdate()
	{
		if ((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar && (bool)playerAvatarVisuals.playerAvatarMenu && playerAvatarVisuals.playerAvatarMenu.iconMakerAvatar)
		{
			return;
		}
		for (int num = conditionsCustom.Count - 1; num >= 0; num--)
		{
			HideConditionCustom hideConditionCustom = conditionsCustom[num];
			hideConditionCustom.timer -= Time.deltaTime;
			if (hideConditionCustom.timer <= 0f)
			{
				conditionsCustom.RemoveAt(num);
				ConditionUpdateAll();
			}
		}
	}

	private void CosmeticSpringSetup()
	{
		this.cosmeticSprings.Clear();
		cosmeticCustomSprings.Clear();
		if ((bool)playerAvatarVisuals)
		{
			CosmeticSprings[] componentsInChildren = playerAvatarVisuals.GetComponentsInChildren<CosmeticSprings>(includeInactive: true);
			foreach (CosmeticSprings cosmeticSprings in componentsInChildren)
			{
				this.cosmeticSprings.Add(cosmeticSprings);
				cosmeticSprings.playerCosmetics = this;
			}
			CosmeticCustomSpring[] componentsInChildren2 = playerAvatarVisuals.GetComponentsInChildren<CosmeticCustomSpring>(includeInactive: true);
			foreach (CosmeticCustomSpring cosmeticCustomSpring in componentsInChildren2)
			{
				cosmeticCustomSprings.Add(cosmeticCustomSpring);
				cosmeticCustomSpring.playerCosmetics = this;
			}
		}
		if ((bool)deathHead)
		{
			CosmeticSprings[] componentsInChildren = deathHead.GetComponentsInChildren<CosmeticSprings>(includeInactive: true);
			foreach (CosmeticSprings cosmeticSprings2 in componentsInChildren)
			{
				this.cosmeticSprings.Add(cosmeticSprings2);
				cosmeticSprings2.playerCosmetics = this;
			}
			CosmeticCustomSpring[] componentsInChildren2 = deathHead.GetComponentsInChildren<CosmeticCustomSpring>(includeInactive: true);
			foreach (CosmeticCustomSpring cosmeticCustomSpring2 in componentsInChildren2)
			{
				cosmeticCustomSprings.Add(cosmeticCustomSpring2);
				cosmeticCustomSpring2.playerCosmetics = this;
			}
		}
	}

	public void CosmeticSpringJump()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.JumpImpulse();
		}
	}

	public void CosmeticSpringLand()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.LandImpulse();
		}
	}

	public void CosmeticSpringStandToCrouch()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.StandToCrouch();
		}
	}

	public void CosmeticSpringCrouchToStand()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.CrouchToStand();
		}
	}

	public void CosmeticSpringCrouchToCrawl()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.CrouchToCrawl();
		}
	}

	public void CosmeticSpringCrawlToCrouch()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.CrawlToCrouch();
		}
	}

	public void TumbleStart()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.TumbleStart();
		}
	}

	public void TumbleStop()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			cosmeticSpring.TumbleStop();
		}
	}

	public void CosmeticSpringFootRightUp()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRight || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRightMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootRight)
			{
				cosmeticSpring.Impulse(2f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootRight)
			{
				cosmeticCustomSpring.Impulse(-30f);
			}
		}
	}

	public void CosmeticSpringFootRightDown()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRight || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRightMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootRight)
			{
				cosmeticSpring.Impulse(-2f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootRight)
			{
				cosmeticCustomSpring.Impulse(30f);
			}
		}
	}

	public void CosmeticSpringFootLeftUp()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeft || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeftMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootLeft)
			{
				cosmeticSpring.Impulse(2f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootLeft)
			{
				cosmeticCustomSpring.Impulse(-30f);
			}
		}
	}

	public void CosmeticSpringFootLeftDown()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeft || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeftMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootLeft)
			{
				cosmeticSpring.Impulse(-2f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootLeft)
			{
				cosmeticCustomSpring.Impulse(30f);
			}
		}
	}

	public void CosmeticSpringFootRightUpSlow()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRight || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRightMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootRight)
			{
				cosmeticSpring.Impulse(1f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootRight)
			{
				cosmeticCustomSpring.Impulse(30f);
			}
		}
	}

	public void CosmeticSpringFootRightDownSlow()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRight || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegRightMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootRight)
			{
				cosmeticSpring.Impulse(-1f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootRight)
			{
				cosmeticCustomSpring.Impulse(-30f);
			}
		}
	}

	public void CosmeticSpringFootLeftUpSlow()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeft || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeftMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootLeft)
			{
				cosmeticSpring.Impulse(1f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootLeft)
			{
				cosmeticCustomSpring.Impulse(-30f);
			}
		}
	}

	public void CosmeticSpringFootLeftDownSlow()
	{
		foreach (CosmeticSprings cosmeticSpring in cosmeticSprings)
		{
			if (cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeft || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.LegLeftMesh || cosmeticSpring.cosmetic.type == SemiFunc.CosmeticType.FootLeft)
			{
				cosmeticSpring.Impulse(-1f);
			}
		}
		foreach (CosmeticCustomSpring cosmeticCustomSpring in cosmeticCustomSprings)
		{
			if (cosmeticCustomSpring.type == CosmeticCustomSpring.Type.FootLeft)
			{
				cosmeticCustomSpring.Impulse(30f);
			}
		}
	}

	private void PoseLogic()
	{
		if ((bool)playerAvatarVisuals && cosmeticPoseCurrent != playerAvatarVisuals.currentPose)
		{
			cosmeticPoseCurrent = playerAvatarVisuals.currentPose;
			ConditionUpdateAll();
		}
	}

	public void SetupCosmetics(bool _synced, bool _forced, List<int> _cosmetics = null)
	{
		PhotonView photonView = (((bool)deathHead && deathHead.setup && (bool)deathHead.playerAvatar) ? deathHead.playerAvatar.photonView : this.photonView);
		if (!_synced || !SemiFunc.IsMultiplayer() || photonView.IsMine)
		{
			List<int> list = _cosmetics ?? MetaManager.instance.cosmeticEquipped;
			if (SemiFunc.IsMultiplayer() & _synced)
			{
				PhotonNetwork.RemoveBufferedRPCs(this.photonView.ViewID, "SetupCosmeticsRPC");
				this.photonView.RPC("SetupCosmeticsRPC", RpcTarget.AllBuffered, list.ToArray(), _forced);
			}
			else
			{
				SetupCosmeticsLogic(list.ToArray(), _forced);
			}
		}
	}

	internal void SetupCosmeticsLogic(int[] _cosmeticEquipped, bool _forced)
	{
		if (!_forced)
		{
			cosmeticEquippedRaw = _cosmeticEquipped.ToList();
		}
		if (previewCosmetics && (bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar && MetaManager.instance.cosmeticPreviewEnabled)
		{
			_cosmeticEquipped = MetaManager.instance.cosmeticEquippedPreview.ToArray();
		}
		HashSet<SemiFunc.CosmeticType> hashSet = new HashSet<SemiFunc.CosmeticType>();
		int[] array = _cosmeticEquipped;
		foreach (int num in array)
		{
			if (num >= 0 && num < MetaManager.instance.cosmeticAssets.Count)
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[num];
				if ((bool)cosmeticAsset)
				{
					hashSet.Add(cosmeticAsset.type);
				}
			}
		}
		if (_forced)
		{
			foreach (Cosmetic item in cosmeticEquipped.ToList())
			{
				int index = cosmeticEquipped.IndexOf(item);
				item.Remove(hashSet.Contains(item.type));
				cosmeticEquipped.RemoveAt(index);
			}
		}
		else
		{
			foreach (Cosmetic item2 in cosmeticEquipped.ToList())
			{
				int value = MetaManager.instance.cosmeticAssets.IndexOf(item2.cosmeticAsset);
				if (!_cosmeticEquipped.Contains(value))
				{
					int index2 = cosmeticEquipped.IndexOf(item2);
					item2.Remove(hashSet.Contains(item2.type));
					cosmeticEquipped.RemoveAt(index2);
				}
			}
		}
		List<Cosmetic> list = new List<Cosmetic>();
		HashSet<SemiFunc.CosmeticType> hashSet2 = new HashSet<SemiFunc.CosmeticType>();
		if (((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar && (previewCosmetics || playerAvatarVisuals.playerAvatarMenu.worldAvatar)) || !GameplayManager.instance || GameplayManager.instance.cosmetics)
		{
			array = _cosmeticEquipped;
			foreach (int num2 in array)
			{
				if (num2 < 0 || num2 >= MetaManager.instance.cosmeticAssets.Count)
				{
					continue;
				}
				CosmeticAsset _cosmeticAsset = MetaManager.instance.cosmeticAssets[num2];
				Cosmetic cosmetic = cosmeticEquipped.FirstOrDefault((Cosmetic cosmetic2) => cosmetic2.cosmeticAsset == _cosmeticAsset);
				if (!_cosmeticAsset || hashSet2.Contains(_cosmeticAsset.type))
				{
					if ((bool)cosmetic)
					{
						int index3 = cosmeticEquipped.IndexOf(cosmetic);
						cosmetic.Remove(hashSet.Contains(cosmetic.type));
						cosmeticEquipped.RemoveAt(index3);
					}
					continue;
				}
				CosmeticTypeAsset cosmeticTypeAsset = MetaManager.instance.cosmeticTypeAssets[(int)_cosmeticAsset.type];
				if (!cosmeticTypeAsset || !cosmeticTypeAsset.canEquipMultiple)
				{
					hashSet2.Add(_cosmeticAsset.type);
				}
				if ((bool)cosmetic)
				{
					if (!list.Contains(cosmetic))
					{
						list.Add(cosmetic);
					}
					continue;
				}
				GameObject gameObject = InstantiateCosmetic(_cosmeticAsset);
				if ((bool)gameObject)
				{
					Cosmetic component = gameObject.GetComponent<Cosmetic>();
					if ((bool)component)
					{
						list.Add(component);
					}
				}
			}
		}
		cosmeticEquipped = list;
		for (int num3 = 0; num3 < cosmeticEquipped.Count; num3++)
		{
			cosmeticEquipped[num3].transform.SetSiblingIndex(num3);
		}
		if ((bool)playerAvatarVisuals)
		{
			if ((bool)playerAvatarVisuals.playerAvatar && playerAvatarVisuals.playerAvatar.isLocal)
			{
				playerAvatarVisuals.ApplyLocalVisibilityBody();
			}
			else
			{
				LayerMask layerMask = LayerMask.NameToLayer("PlayerVisuals");
				PlayerMaterial[] componentsInChildren = playerAvatarVisuals.animBotRoot.GetComponentsInChildren<PlayerMaterial>(includeInactive: true);
				foreach (PlayerMaterial playerMaterial in componentsInChildren)
				{
					if ((bool)playerMaterial)
					{
						playerMaterial.gameObject.layer = layerMask;
					}
				}
			}
		}
		PlayerMaterialSetup();
		ConditionsSetup();
		CosmeticSpringSetup();
		if ((bool)playerCrown)
		{
			playerCrown.UpdateTarget();
		}
	}

	internal void ToggleCosmeticsLocal()
	{
		List<int> list = new List<int>();
		if (GameplayManager.instance.cosmetics)
		{
			list = cosmeticEquippedRaw;
		}
		SetupCosmeticsLogic(list.ToArray(), _forced: true);
		SetupColorsLogic(colorsEquipped);
	}

	public void SetupColors(bool _synced, int[] _colors = null)
	{
		PhotonView photonView = (((bool)deathHead && deathHead.setup && (bool)deathHead.playerAvatar) ? deathHead.playerAvatar.photonView : this.photonView);
		if (_synced && SemiFunc.IsMultiplayer() && !photonView.IsMine)
		{
			return;
		}
		int[] array = ((_colors != null) ? _colors : ((!((!MetaManager.instance.colorsPreviewEnabled || !previewColors) | _synced)) ? MetaManager.instance.colorsEquippedPreview : MetaManager.instance.colorsEquipped));
		int num = -1;
		int[] array2 = array;
		foreach (int num2 in array2)
		{
			if (num == -1)
			{
				num = num2;
			}
			else if (num != num2)
			{
				num = -1;
				break;
			}
		}
		if (num != -1)
		{
			if (SemiFunc.IsMultiplayer() & _synced)
			{
				PhotonNetwork.RemoveBufferedRPCs(this.photonView.ViewID, "SetupColorsAllRPC");
				PhotonNetwork.RemoveBufferedRPCs(this.photonView.ViewID, "SetupColorsRPC");
				this.photonView.RPC("SetupColorsAllRPC", RpcTarget.AllBuffered, num);
			}
			else
			{
				SetupColorsAllLogic(num);
			}
		}
		else if (SemiFunc.IsMultiplayer() & _synced)
		{
			PhotonNetwork.RemoveBufferedRPCs(this.photonView.ViewID, "SetupColorsAllRPC");
			PhotonNetwork.RemoveBufferedRPCs(this.photonView.ViewID, "SetupColorsRPC");
			this.photonView.RPC("SetupColorsRPC", RpcTarget.AllBuffered, array.ToArray());
		}
		else
		{
			SetupColorsLogic(array.ToArray());
		}
	}

	internal void SetupColorsLogic(int[] _colors)
	{
		if (MetaManager.instance.colors == null || MetaManager.instance.colors.Count == 0)
		{
			return;
		}
		int albedoColor = Shader.PropertyToID("_AlbedoColor");
		int emissionColor = Shader.PropertyToID("_EmissionColor");
		int fresnelColor = Shader.PropertyToID("_FresnelColor");
		int _index;
		for (_index = 0; _index < _colors.Length; _index++)
		{
			int num = _colors[_index];
			if (_index < 0 || _index >= colorsEquipped.Length)
			{
				continue;
			}
			if (num < 0)
			{
				num = 0;
			}
			if (num >= MetaManager.instance.colors.Count)
			{
				num = 0;
			}
			if (colorsEquipped[_index] != -1 && colorsEquipped[_index] != num)
			{
				CosmeticParent cosmeticParent = cosmeticParents.Find((CosmeticParent x) => x.cosmeticType == (SemiFunc.CosmeticType)_index);
				if (cosmeticParent != null && (bool)cosmeticParent.springImpulse)
				{
					cosmeticParent.springImpulse.Impulse(_inverted: false);
				}
			}
			colorsEquipped[_index] = num;
			foreach (PlayerMaterial playerMaterial in playerMaterials)
			{
				if (playerMaterial.cosmeticType == (SemiFunc.CosmeticType)_index)
				{
					playerMaterial.ColorSet(albedoColor, emissionColor, fresnelColor, num);
				}
			}
		}
		SetupDeathHeadColors();
	}

	internal void SetupColorsAllLogic(int _updatedColor)
	{
		if (MetaManager.instance.colors == null || MetaManager.instance.colors.Count == 0)
		{
			return;
		}
		if (_updatedColor < 0)
		{
			_updatedColor = 0;
		}
		if (_updatedColor >= MetaManager.instance.colors.Count)
		{
			_updatedColor = 0;
		}
		int albedoColor = Shader.PropertyToID("_AlbedoColor");
		int emissionColor = Shader.PropertyToID("_EmissionColor");
		int fresnelColor = Shader.PropertyToID("_FresnelColor");
		int _i;
		for (_i = 0; _i < colorsEquipped.Length; _i++)
		{
			if (colorsEquipped[_i] != -1 && colorsEquipped[_i] != _updatedColor)
			{
				CosmeticParent cosmeticParent = cosmeticParents.Find((CosmeticParent x) => x.cosmeticType == (SemiFunc.CosmeticType)_i);
				if (cosmeticParent != null && (bool)cosmeticParent.springImpulse)
				{
					cosmeticParent.springImpulse.Impulse(_inverted: false);
				}
			}
			colorsEquipped[_i] = _updatedColor;
		}
		foreach (PlayerMaterial playerMaterial in playerMaterials)
		{
			playerMaterial.ColorSet(albedoColor, emissionColor, fresnelColor, _updatedColor);
		}
		SetupDeathHeadColors();
	}

	[PunRPC]
	private void SetupCosmeticsRPC(int[] _cosmeticEquipped, bool _forced, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar)
		{
			if (!SemiFunc.MasterOnlyRPC(_info))
			{
				return;
			}
		}
		else
		{
			PhotonView photonView = (((bool)deathHead && deathHead.setup && (bool)deathHead.playerAvatar) ? deathHead.playerAvatar.photonView : this.photonView);
			if (!SemiFunc.OwnerOnlyRPC(_info, photonView))
			{
				return;
			}
		}
		SetupCosmeticsLogic(_cosmeticEquipped, _forced);
	}

	[PunRPC]
	private void SetupColorsRPC(int[] _colors, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar)
		{
			if (!SemiFunc.MasterOnlyRPC(_info))
			{
				return;
			}
		}
		else
		{
			PhotonView photonView = (((bool)deathHead && deathHead.setup && (bool)deathHead.playerAvatar) ? deathHead.playerAvatar.photonView : this.photonView);
			if (!SemiFunc.OwnerOnlyRPC(_info, photonView))
			{
				return;
			}
		}
		SetupColorsLogic(_colors);
	}

	[PunRPC]
	private void SetupColorsAllRPC(int _updatedColor, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if ((bool)playerAvatarVisuals && playerAvatarVisuals.isMenuAvatar)
		{
			if (!SemiFunc.MasterOnlyRPC(_info))
			{
				return;
			}
		}
		else
		{
			PhotonView photonView = (((bool)deathHead && deathHead.setup && (bool)deathHead.playerAvatar) ? deathHead.playerAvatar.photonView : this.photonView);
			if (!SemiFunc.OwnerOnlyRPC(_info, photonView))
			{
				return;
			}
		}
		SetupColorsAllLogic(_updatedColor);
	}

	private IEnumerable<CosmeticCustomCondition.Type> GetCosmeticCustomConditionTypes()
	{
		return CosmeticCustomCondition.GetTypes();
	}
}
