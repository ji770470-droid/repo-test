using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Other/Item")]
public class Item : ScriptableObject
{
	public enum Status
	{
		WIP = 0,
		Finalized = 1
	}

	public Status status;

	public bool disabled;

	[Space]
	public string itemName = "N/A";

	public LocalizedAsset itemNameLocalized;

	public string description;

	[Space]
	public SemiFunc.itemType itemType;

	public SemiFunc.emojiIcon emojiIcon;

	public SemiFunc.itemVolume itemVolume;

	public SemiFunc.itemSecretShopType itemSecretShopType;

	[Space]
	public ColorPresets colorPreset;

	public PrefabRef prefab;

	public Value value;

	[Space]
	public int maxAmount = 1;

	public int maxAmountInShop = 1;

	public int minPlayerCount = 1;

	[Space]
	public bool maxPurchase;

	public int maxPurchaseAmount = 1;

	[Space]
	public Quaternion spawnRotationOffset;

	public bool physicalItem = true;

	internal Color GetStatusColor()
	{
		return status switch
		{
			Status.WIP => new Color32(byte.MaxValue, 16, 0, byte.MaxValue), 
			Status.Finalized => new Color32(0, byte.MaxValue, 2, byte.MaxValue), 
			_ => Color.white, 
		};
	}
}
