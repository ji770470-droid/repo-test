using UnityEngine;

public class ItemDroneBattery : MonoBehaviour, ITargetingCondition
{
	private ItemDrone itemDrone;

	private PhysGrabObject myPhysGrabObject;

	private ItemEquippable itemEquippable;

	private ItemBattery itemBattery;

	private void Start()
	{
		itemBattery = GetComponent<ItemBattery>();
		itemEquippable = GetComponent<ItemEquippable>();
		itemDrone = GetComponent<ItemDrone>();
		myPhysGrabObject = GetComponent<PhysGrabObject>();
	}

	public bool CustomTargetingCondition(GameObject target)
	{
		ItemBattery component = target.GetComponent<ItemBattery>();
		return itemBattery.CanTransferChargeTo(component);
	}

	private void Update()
	{
		if (itemEquippable.isEquipped || !SemiFunc.IsMasterClientOrSingleplayer() || !itemDrone.itemActivated)
		{
			return;
		}
		myPhysGrabObject.OverrideZeroGravity();
		myPhysGrabObject.OverrideDrag(1f);
		myPhysGrabObject.OverrideAngularDrag(10f);
		if (itemDrone.magnetActive && (bool)itemDrone.magnetTargetPhysGrabObject)
		{
			ItemBattery component = itemDrone.magnetTargetPhysGrabObject.GetComponent<ItemBattery>();
			itemBattery.TransferCharge(component, 5f);
			if (!itemBattery.CanTransferChargeTo(component))
			{
				itemDrone.MagnetActiveToggle(toggleBool: false);
				itemDrone.DeactivateDrone();
			}
		}
	}
}
