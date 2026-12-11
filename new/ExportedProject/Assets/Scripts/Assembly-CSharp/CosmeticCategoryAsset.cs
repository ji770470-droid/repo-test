using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Cosmetic Category - _____", menuName = "Cosmetics/Cosmetic Category", order = 2)]
public class CosmeticCategoryAsset : ScriptableObject
{
	public string categoryName = "";

	public LocalizedAsset localizedName;

	[Space]
	public List<SemiFunc.CosmeticType> typeList;

	private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
	{
		return SemiFunc.CosmeticGetTypes();
	}
}
