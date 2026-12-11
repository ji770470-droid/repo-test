using System.Collections.Generic;
using UnityEngine;

public class UIObjectsNotActiveInEditor : MonoBehaviour
{
	public List<GameObject> objects;

	private void Awake()
	{
		foreach (GameObject @object in objects)
		{
			@object.SetActive(value: true);
		}
	}
}
