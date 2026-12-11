using UnityEngine;

[DefaultExecutionOrder(-100)]
public class EnemyShadowHalloween : MonoBehaviour
{
	public Transform meshParent;

	public Material originalMaterial;

	public Material halloweenMaterial;

	public Material originalHairMaterial;

	public Material halloweenHairMaterial;

	public GameObject witchHat;

	private void Awake()
	{
		bool flag = (bool)GameManager.instance && SemiFunc.GameEventIsHalloween();
		if ((bool)witchHat)
		{
			witchHat.SetActive(flag);
		}
		if (!flag || !meshParent)
		{
			return;
		}
		Renderer[] componentsInChildren = meshParent.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				if ((bool)originalMaterial && (bool)halloweenMaterial && sharedMaterials[j] == originalMaterial)
				{
					sharedMaterials[j] = halloweenMaterial;
				}
				else if ((bool)originalHairMaterial && (bool)halloweenHairMaterial && sharedMaterials[j] == originalHairMaterial)
				{
					sharedMaterials[j] = halloweenHairMaterial;
				}
			}
			renderer.sharedMaterials = sharedMaterials;
		}
	}
}
