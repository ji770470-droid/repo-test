using UnityEngine;

[CreateAssetMenu(fileName = "Color - _____", menuName = "Other/Color", order = 1)]
public class SemiColor : ScriptableObject
{
	public Color color;

	public string colorName = "";

	public LocalizedAsset localizedName;
}
