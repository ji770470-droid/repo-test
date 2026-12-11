using UnityEngine;

public class StartRoom : MonoBehaviour
{
	private void Start()
	{
		base.transform.parent = LevelGenerator.Instance.LevelParent.transform;
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		CustomConnectionObject[] componentsInChildren = GetComponentsInChildren<CustomConnectionObject>();
		foreach (CustomConnectionObject customConnectionObject in componentsInChildren)
		{
			if (customConnectionObject.gameObject.activeInHierarchy)
			{
				customConnectionObject.Setup();
			}
		}
	}
}
