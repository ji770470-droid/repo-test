using System.Collections.Generic;
using UnityEngine;

public class Cosmetic : MonoBehaviour
{
	public SemiFunc.CosmeticType type;

	internal CosmeticTypeAsset cosmeticTypeAsset;

	internal PlayerCosmetics.CosmeticParent cosmeticParent;

	internal PlayerCosmetics playerCosmetics;

	[Space]
	public List<Transform> meshParents;

	private List<Vector3> meshParentsScale = new List<Vector3>();

	internal CosmeticAsset cosmeticAsset;

	internal SemiFunc.Rarity rarity;

	internal bool iconCreation;

	internal bool iconCreationAvatar;

	private float equipLerp;

	private void Start()
	{
		SemiIconMaker componentInChildren = GetComponentInChildren<SemiIconMaker>(includeInactive: true);
		if ((bool)componentInChildren)
		{
			componentInChildren.gameObject.SetActive(iconCreation);
		}
		if (!iconCreation && !iconCreationAvatar)
		{
			CosmeticSprings[] componentsInChildren = GetComponentsInChildren<CosmeticSprings>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				foreach (CosmeticSprings.CosmeticSpring spring in componentsInChildren[i].springs)
				{
					spring.JumpImpulse(2f);
				}
			}
		}
		else
		{
			EquipAnimation();
			CustomTypesLogic();
		}
	}

	private void Update()
	{
		EquipAnimation();
		CustomTypesLogic();
	}

	public void Setup()
	{
		if (Debug.isDebugBuild)
		{
			if (!base.name.ToLower().Contains(cosmeticAsset.assetName.ToLower()))
			{
				Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> - asset has mismatching asset name!", base.gameObject);
			}
			if (!cosmeticAsset.prefab.PrefabName.ToLower().Contains(cosmeticAsset.assetName.ToLower()))
			{
				Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> - prefab has mismatching asset name!", base.gameObject);
			}
		}
		CosmeticBlocked[] componentsInChildren = GetComponentsInChildren<CosmeticBlocked>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].cosmetic = this;
		}
		CosmeticSprings[] componentsInChildren2 = GetComponentsInChildren<CosmeticSprings>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].cosmetic = this;
		}
		bool flag = false;
		PlayerMaterial[] componentsInChildren3 = GetComponentsInChildren<PlayerMaterial>(includeInactive: true);
		foreach (PlayerMaterial obj in componentsInChildren3)
		{
			obj.cosmeticType = type;
			obj.cosmetic = this;
			if (obj.tintable)
			{
				flag = true;
			}
		}
		if (Debug.isDebugBuild)
		{
			if (flag && !cosmeticAsset.tintable)
			{
				Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> has tintable Material but its Asset is not tintable!", base.gameObject);
			}
			else if (!flag && cosmeticAsset.tintable)
			{
				Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> has tintable Asset but no tintable Material!", base.gameObject);
			}
		}
		if (Debug.isDebugBuild)
		{
			MeshRenderer[] componentsInChildren4 = GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			SemiIconMaker componentInChildren = GetComponentInChildren<SemiIconMaker>(includeInactive: true);
			MeshRenderer[] array = componentsInChildren4;
			foreach (MeshRenderer meshRenderer in array)
			{
				if (!meshRenderer)
				{
					continue;
				}
				if (!meshRenderer.GetComponent<PlayerMaterial>())
				{
					Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> has no PlayerMaterial on ''" + meshRenderer.gameObject.name + "''!", meshRenderer.gameObject);
				}
				if (!meshRenderer.material.shader.name.Contains("Hurtable"))
				{
					Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> has a Material on ''" + meshRenderer.gameObject.name + "'' that is not a Hurtable shader!", meshRenderer.gameObject);
				}
				bool flag2 = false;
				if (meshRenderer.transform.IsChildOf(componentInChildren.transform))
				{
					continue;
				}
				foreach (Transform meshParent in meshParents)
				{
					if (meshParent != null && meshRenderer.transform.IsChildOf(meshParent))
					{
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> has a MeshRenderer on ''" + meshRenderer.gameObject.name + "'' that is not a child of any mesh parent!", meshRenderer.gameObject);
				}
			}
			bool flag3 = meshParents.Count == 0;
			if (!flag3)
			{
				foreach (Transform meshParent2 in meshParents)
				{
					if (!meshParent2)
					{
						flag3 = true;
						break;
					}
				}
			}
			if (flag3)
			{
				Debug.LogError("<b><color=yellow>" + base.name.Replace("(Clone)", "") + "</color></b> is missing mesh parents!", base.gameObject);
			}
		}
		foreach (Transform meshParent3 in meshParents)
		{
			if ((bool)meshParent3)
			{
				meshParentsScale.Add(meshParent3.localScale);
				if (!iconCreation && !iconCreationAvatar && !cosmeticTypeAsset.meshSwitch)
				{
					meshParent3.localScale = Vector3.zero;
				}
			}
		}
		equipLerp = cosmeticTypeAsset.equipLerpStart;
		if (cosmeticTypeAsset.meshSwitch)
		{
			if (cosmeticParent != null)
			{
				foreach (Transform baseMesh in cosmeticParent.baseMeshes)
				{
					if ((bool)baseMesh)
					{
						baseMesh.gameObject.SetActive(value: false);
					}
				}
			}
			foreach (Transform meshParent4 in meshParents)
			{
				if ((bool)meshParent4)
				{
					meshParent4.gameObject.SetActive(value: false);
				}
			}
		}
		if (cosmeticParent != null)
		{
			int num = 0;
			foreach (Transform baseMeshParent in cosmeticParent.baseMeshParents)
			{
				if (num >= meshParents.Count)
				{
					break;
				}
				meshParents[num].gameObject.SetActive(value: true);
				meshParents[num].SetParent(baseMeshParent);
				if (cosmeticParent.resetTransform)
				{
					meshParents[num].transform.localPosition = Vector3.zero;
					meshParents[num].transform.localRotation = Quaternion.identity;
					meshParents[num].transform.localScale = Vector3.one;
				}
				num++;
			}
		}
		if ((type == SemiFunc.CosmeticType.HeadTopMesh || type == SemiFunc.CosmeticType.Hat) && !GetComponentInChildren<CosmeticPlayerCrown>(includeInactive: true))
		{
			Debug.LogError("''" + base.name.Replace("(Clone)", "") + "'' has no CosmeticPlayerCrown!");
		}
		if (cosmeticParent != null && (bool)cosmeticParent.springImpulse && !iconCreation && !iconCreationAvatar)
		{
			cosmeticParent.springImpulse.Impulse(_inverted: false);
		}
	}

	public void Remove(bool _replacing = false)
	{
		if (!_replacing && cosmeticTypeAsset.meshSwitch && cosmeticParent != null)
		{
			foreach (Transform baseMesh in cosmeticParent.baseMeshes)
			{
				if ((bool)baseMesh)
				{
					baseMesh.gameObject.SetActive(value: true);
				}
			}
		}
		foreach (Transform meshParent in meshParents)
		{
			if ((bool)meshParent)
			{
				meshParent.SetParent(base.transform);
			}
		}
		if (cosmeticParent != null && (bool)cosmeticParent.springImpulse && !iconCreation && !iconCreationAvatar)
		{
			cosmeticParent.springImpulse.Impulse(_inverted: true);
		}
		base.transform.SetParent(null);
		Object.Destroy(base.gameObject);
	}

	private void EquipAnimation()
	{
		if (!(equipLerp < 1f))
		{
			return;
		}
		equipLerp += 3f * Time.deltaTime;
		if (iconCreation || iconCreationAvatar || cosmeticTypeAsset.meshSwitch)
		{
			equipLerp = 1f;
		}
		int num = 0;
		foreach (Transform meshParent in meshParents)
		{
			Vector3 vector = meshParentsScale[num];
			Vector3 vector2 = Vector3.Lerp(Vector3.zero, vector, 0.75f);
			meshParent.localScale = Vector3.LerpUnclamped(vector2, vector, AssetManager.instance.animationCurvePopOut.Evaluate(equipLerp));
			num++;
		}
	}

	private void CustomTypesLogic()
	{
		foreach (CosmeticCustomCondition.Type customType in cosmeticAsset.customTypeList)
		{
			playerCosmetics.ConditionCustomSet(customType);
		}
		foreach (CosmeticCustomCondition.Type customType2 in cosmeticTypeAsset.customTypeList)
		{
			playerCosmetics.ConditionCustomSet(customType2);
		}
	}

	private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
	{
		return SemiFunc.CosmeticGetTypes();
	}
}
