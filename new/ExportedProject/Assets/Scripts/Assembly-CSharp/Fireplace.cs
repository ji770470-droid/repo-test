using System.Collections.Generic;
using UnityEngine;

public class Fireplace : MonoBehaviour
{
	public bool isLit;

	public bool isCornerFireplace;

	public Vector3 offsetOverride = new Vector3(0f, 0f, 0f);

	public GameObject fire;

	public List<GameObject> fireEffects;

	public GameObject[] emissiveMesh;

	private List<Material> emissiveMaterials = new List<Material>();

	private Vector3 fireOffset = new Vector3(0f, 0.028f, 0.249f);

	private void Awake()
	{
		if (!isLit)
		{
			return;
		}
		if (fireEffects.Count > 0)
		{
			foreach (GameObject fireEffect in fireEffects)
			{
				fireEffect.gameObject.SetActive(value: true);
			}
		}
		if (emissiveMesh.Length != 0)
		{
			GameObject[] array = emissiveMesh;
			for (int i = 0; i < array.Length; i++)
			{
				Renderer component = array[i].GetComponent<Renderer>();
				if ((bool)component && (bool)component.material)
				{
					emissiveMaterials.Add(component.material);
				}
			}
		}
		if (emissiveMaterials.Count > 0)
		{
			foreach (Material emissiveMaterial in emissiveMaterials)
			{
				emissiveMaterial.EnableKeyword("_EMISSION");
			}
		}
		GameObject gameObject = Object.Instantiate(fire, base.transform.position, base.transform.rotation);
		gameObject.transform.parent = base.transform;
		gameObject.transform.localRotation = Quaternion.identity;
		if (isCornerFireplace)
		{
			fireOffset = new Vector3(0.824f, 0.028f, 0.824f);
			gameObject.transform.localRotation *= Quaternion.Euler(0f, 45f, 0f);
		}
		if (offsetOverride != Vector3.zero)
		{
			fireOffset = offsetOverride;
		}
		gameObject.transform.localPosition = fireOffset;
	}
}
