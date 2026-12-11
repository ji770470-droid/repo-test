using UnityEngine;
using UnityEngine.UI;

public class UINotActiveInEditor : MonoBehaviour
{
	private void Awake()
	{
		Image component = GetComponent<Image>();
		if ((bool)component)
		{
			component.enabled = true;
		}
		RawImage component2 = GetComponent<RawImage>();
		if ((bool)component2)
		{
			component2.enabled = true;
		}
	}
}
