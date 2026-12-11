using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "Cosmetic - _____", menuName = "Cosmetics/Cosmetic Asset", order = 0)]
public class CosmeticAsset : ScriptableObject
{
	public enum Status
	{
		WIP = 0,
		FirstIteration = 1,
		NeedRevision = 2,
		Finalized = 3
	}

	public Status status;

	public string assetName = "";

	public SemiFunc.CosmeticType type;

	public SemiFunc.Rarity rarity;

	[Space]
	public PrefabRef prefab;

	public List<CosmeticCustomCondition.Type> customTypeList;

	[Space]
	public bool tintable;

	public SemiColor defaultColor;

	internal Sprite icon;

	public AssetReferenceSprite iconRef;

	public const string IconOutputFolder = "Assets/Icons/Cosmetics";

	internal string assetId = "";

	public Sprite GenerateIcon()
	{
		GameObject gameObject = Object.Instantiate(prefab.Prefab, Vector3.zero, Quaternion.identity);
		try
		{
			PrepareIcon(gameObject);
			gameObject.transform.position = new Vector3(-1000f, -1000f, -1000f);
			SemiIconMaker componentInChildren = gameObject.GetComponentInChildren<SemiIconMaker>(includeInactive: true);
			if ((bool)componentInChildren)
			{
				icon = componentInChildren.CreateIconFromRenderTexture(null);
			}
			return icon;
		}
		finally
		{
			DestroyIconObject(gameObject);
		}
	}

	internal async Task<Sprite> GenerateIconAsync(Object _owner)
	{
		if (!_owner || prefab == null || !prefab.IsValid())
		{
			return null;
		}
		GameObject _spawnedCosmetic = Object.Instantiate(prefab.Prefab, Vector3.zero, Quaternion.identity);
		Sprite sprite = null;
		try
		{
			PrepareIcon(_spawnedCosmetic);
			_spawnedCosmetic.transform.position = new Vector3(-1000f, -1000f, -1000f);
			SemiIconMaker componentInChildren = _spawnedCosmetic.GetComponentInChildren<SemiIconMaker>(includeInactive: true);
			if ((bool)componentInChildren)
			{
				sprite = await componentInChildren.CreateIconAsync(null, () => (bool)_owner && (bool)_spawnedCosmetic);
			}
			if (!_owner && (bool)sprite)
			{
				Object.Destroy(sprite.texture);
				Object.Destroy(sprite);
				return null;
			}
			return sprite;
		}
		finally
		{
			DestroyIconObject(_spawnedCosmetic);
		}
	}

	public void PrepareIcon(GameObject _spawnedCosmetic)
	{
		MetaManager instance = MetaManager.instance;
		Cosmetic component = _spawnedCosmetic.GetComponent<Cosmetic>();
		if (!component)
		{
			return;
		}
		component.iconCreation = true;
		component.cosmeticAsset = this;
		component.cosmeticTypeAsset = instance.cosmeticTypeAssets[(int)type];
		component.type = type;
		component.rarity = rarity;
		if (!defaultColor)
		{
			return;
		}
		int albedoColor = Shader.PropertyToID("_AlbedoColor");
		int emissionColor = Shader.PropertyToID("_EmissionColor");
		int fresnelColor = Shader.PropertyToID("_FresnelColor");
		int num = instance.colors.IndexOf(defaultColor);
		if (num != -1)
		{
			PlayerMaterial[] componentsInChildren = component.GetComponentsInChildren<PlayerMaterial>(includeInactive: true);
			foreach (PlayerMaterial obj in componentsInChildren)
			{
				obj.Setup();
				obj.ColorSet(albedoColor, emissionColor, fresnelColor, num);
			}
		}
	}

	public static void DestroyIconObject(GameObject _spawnedCosmetic)
	{
		if ((bool)_spawnedCosmetic)
		{
			PlayerMaterial[] componentsInChildren = _spawnedCosmetic.GetComponentsInChildren<PlayerMaterial>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].DestroyMaterialInstance();
			}
			_spawnedCosmetic.SetActive(value: false);
			Object.Destroy(_spawnedCosmetic);
		}
	}

	internal Color GetRarityColor()
	{
		return rarity switch
		{
			SemiFunc.Rarity.Common => new Color32(0, byte.MaxValue, 2, byte.MaxValue), 
			SemiFunc.Rarity.Uncommon => new Color32(0, 195, byte.MaxValue, byte.MaxValue), 
			SemiFunc.Rarity.Rare => new Color32(byte.MaxValue, 110, 244, byte.MaxValue), 
			SemiFunc.Rarity.UltraRare => new Color32(byte.MaxValue, 199, 0, byte.MaxValue), 
			_ => Color.white, 
		};
	}

	internal Color GetDefaultColor()
	{
		if (!defaultColor)
		{
			return Color.white;
		}
		return defaultColor.color;
	}

	internal Color GetStatusColor()
	{
		return status switch
		{
			Status.WIP => new Color32(byte.MaxValue, 16, 0, byte.MaxValue), 
			Status.FirstIteration => new Color32(byte.MaxValue, 233, 0, byte.MaxValue), 
			Status.NeedRevision => new Color32(byte.MaxValue, 84, 0, byte.MaxValue), 
			Status.Finalized => new Color32(0, byte.MaxValue, 2, byte.MaxValue), 
			_ => Color.white, 
		};
	}

	private IEnumerable<CosmeticCustomCondition.Type> GetCosmeticCustomConditionTypes()
	{
		return CosmeticCustomCondition.GetTypes();
	}

	private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
	{
		return SemiFunc.CosmeticGetTypes();
	}
}
