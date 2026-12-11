using System.Collections.Generic;
using UnityEngine;

public class BreakableProp : MonoBehaviour
{
	public List<GameObject> enableOnDestroy = new List<GameObject>();

	public void EnableOnDestroy()
	{
		foreach (GameObject item in enableOnDestroy)
		{
			item.SetActive(value: true);
		}
	}
}
