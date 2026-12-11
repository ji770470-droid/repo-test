using System.Collections.Generic;
using UnityEngine;

public class PlayerCrown : MonoBehaviour
{
	public PlayerCosmetics playerCosmetics;

	private PlayerAvatar playerAvatar;

	private bool active;

	private bool disabled;

	private bool firstSetup = true;

	private List<CosmeticPlayerCrown> cosmeticPlayerCrowns = new List<CosmeticPlayerCrown>();

	private CosmeticPlayerCrown cosmeticPlayerCrownCurrent;

	private Transform targetTransform;

	private Transform targetTransformPrevious;

	[Space]
	public Transform crownMesh;

	[Space]
	public Transform defaultPosition;

	public AnimationCurve popCurveY;

	public AnimationCurve popCurveRotation;

	public Transform popTransform;

	private float popLerp = 1f;

	public SpringQuaternionSystem spring;

	private void Awake()
	{
		targetTransform = defaultPosition;
		crownMesh.gameObject.SetActive(value: false);
	}

	private void Update()
	{
		if (!DisableLogic())
		{
			FetchLogic();
			AnimationLogic();
			CosmeticHideLogic();
		}
	}

	private void LateUpdate()
	{
		if (!DisableLogic())
		{
			FollowLogic();
		}
	}

	private bool DisableLogic()
	{
		if (!LevelGenerator.Instance.Generated)
		{
			return true;
		}
		if (((bool)playerCosmetics.playerAvatarVisuals && (bool)playerCosmetics.playerAvatarVisuals.playerAvatar && playerCosmetics.playerAvatarVisuals.playerAvatar.isDisabled) || ((bool)playerCosmetics.deathHead && !playerCosmetics.deathHead.triggered))
		{
			crownMesh.gameObject.SetActive(value: false);
			disabled = true;
			return true;
		}
		if (disabled)
		{
			disabled = false;
			firstSetup = true;
		}
		return false;
	}

	private void FetchLogic()
	{
		if (!firstSetup && !SemiFunc.PerSecond(2f, this))
		{
			return;
		}
		if ((bool)playerAvatar)
		{
			active = playerAvatar == SessionManager.instance.CrownedPlayerGet();
			if ((bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable && DebugComputerCheck.instance.PlayerDebug && DebugComputerCheck.instance.DebugTinyCrown)
			{
				active = true;
			}
			if (active != crownMesh.gameObject.activeSelf)
			{
				crownMesh.gameObject.SetActive(active);
			}
			firstSetup = false;
		}
		else if ((bool)playerCosmetics.playerAvatarVisuals)
		{
			playerAvatar = playerCosmetics.playerAvatarVisuals.playerAvatar;
		}
		else if ((bool)playerCosmetics.deathHead)
		{
			playerAvatar = playerCosmetics.deathHead.playerAvatar;
		}
	}

	private void FollowLogic()
	{
		targetTransform = defaultPosition;
		if ((bool)cosmeticPlayerCrownCurrent)
		{
			if (!cosmeticPlayerCrownCurrent.cosmeticBlocked)
			{
				targetTransform = cosmeticPlayerCrownCurrent.targetMain;
			}
			else if (cosmeticPlayerCrownCurrent.cosmeticBlocked.blocked)
			{
				targetTransform = cosmeticPlayerCrownCurrent.targetBlocked;
			}
			else
			{
				targetTransform = cosmeticPlayerCrownCurrent.targetUnblocked;
			}
		}
		if ((bool)targetTransform)
		{
			base.transform.position = targetTransform.position;
			base.transform.rotation = targetTransform.rotation;
		}
	}

	private void AnimationLogic()
	{
		if (targetTransform != targetTransformPrevious)
		{
			popLerp = 0f;
			targetTransformPrevious = targetTransform;
		}
		if (popLerp < 1f)
		{
			popLerp += Time.deltaTime * 3f;
			popTransform.localPosition = new Vector3(0f, popCurveY.Evaluate(popLerp) * 0.05f, 0f);
			popTransform.localEulerAngles = new Vector3(popCurveRotation.Evaluate(popLerp) * 30f, 0f, 0f);
		}
		if ((bool)cosmeticPlayerCrownCurrent && cosmeticPlayerCrownCurrent.disableSpring && (bool)targetTransform)
		{
			spring.transform.localRotation = targetTransform.localRotation;
		}
		else
		{
			spring.UpdateWorldSpace();
		}
	}

	private void CosmeticHideLogic()
	{
		if (active)
		{
			playerCosmetics.ConditionCustomSet(CosmeticCustomCondition.Type.Player_Crown);
		}
	}

	public void UpdateTarget()
	{
		cosmeticPlayerCrownCurrent = null;
		cosmeticPlayerCrowns.Clear();
		foreach (Cosmetic item in playerCosmetics.cosmeticEquipped)
		{
			CosmeticPlayerCrown componentInChildren = item.GetComponentInChildren<CosmeticPlayerCrown>(includeInactive: true);
			if ((bool)componentInChildren)
			{
				cosmeticPlayerCrowns.Add(componentInChildren);
			}
		}
		int num = -999;
		foreach (CosmeticPlayerCrown cosmeticPlayerCrown in cosmeticPlayerCrowns)
		{
			if ((!(cosmeticPlayerCrown.targetMain == null) || (bool)cosmeticPlayerCrown.cosmeticBlocked) && cosmeticPlayerCrown.priority > num)
			{
				num = cosmeticPlayerCrown.priority;
				cosmeticPlayerCrownCurrent = cosmeticPlayerCrown;
			}
		}
	}
}
