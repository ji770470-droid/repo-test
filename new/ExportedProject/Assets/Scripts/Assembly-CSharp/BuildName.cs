using TMPro;
using UnityEngine;

public class BuildName : MonoBehaviour
{
	private void Start()
	{
		TextMeshProUGUI component = GetComponent<TextMeshProUGUI>();
		component.text = BuildManager.instance.version.title;
		if (ModdedCheck.IsModded())
		{
			component.text += " [MODDED]";
		}
	}
}
