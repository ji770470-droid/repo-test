using System.Collections.Generic;
using UnityEngine;

public class PlayerMaterial : MonoBehaviour
{
	public enum TintType
	{
		Albedo = 0,
		Emission = 1,
		Both = 2
	}

	public SemiFunc.CosmeticType cosmeticType;

	internal Cosmetic cosmetic;

	[Space(20f)]
	public bool tintable;

	public TintType tintType;

	public bool tintFresnel;

	internal Material material;

	private bool materialFetched;

	public void Setup()
	{
		if (materialFetched)
		{
			return;
		}
		Renderer component = GetComponent<Renderer>();
		if (!component)
		{
			Debug.LogError("<b><color=yellow>" + cosmetic.name.Replace("(Clone)", "") + "</color></b> is missing renderer on " + base.gameObject.name + "!", base.gameObject);
			return;
		}
		material = new Material(component.sharedMaterial);
		component.material = material;
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].isTrigger = true;
		}
		materialFetched = true;
	}

	private void OnDestroy()
	{
		DestroyMaterialInstance();
	}

	internal void DestroyMaterialInstance()
	{
		if ((bool)material)
		{
			Object.Destroy(material);
			material = null;
			materialFetched = false;
		}
	}

	public void ColorSet(int _albedoColor, int _emissionColor, int _fresnelColor, int _colorIndex)
	{
		if (tintable && (!cosmetic || cosmetic.cosmeticAsset.tintable))
		{
			Color color = MetaManager.instance.colors[_colorIndex].color;
			if (tintType == TintType.Albedo || tintType == TintType.Both)
			{
				Color color2 = material.GetColor(_albedoColor);
				material.SetColor(_albedoColor, new Color(color.r, color.g, color.b, color2.a));
			}
			if (tintType == TintType.Emission || tintType == TintType.Both)
			{
				Color color3 = material.GetColor(_emissionColor);
				material.SetColor(_emissionColor, new Color(color.r, color.g, color.b, color3.a));
			}
			if (tintFresnel)
			{
				material.SetColor(_fresnelColor, new Color(color.r, color.g, color.b, color.a));
			}
		}
	}

	private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
	{
		return SemiFunc.CosmeticGetTypes();
	}
}
