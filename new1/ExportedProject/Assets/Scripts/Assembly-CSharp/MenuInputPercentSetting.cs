using UnityEngine;

public class MenuInputPercentSetting : MonoBehaviour
{
	public InputPercentSetting setting;

	public int maxPercent = 100;

	private MenuSlider menuSlider;

	private void Start()
	{
		menuSlider = GetComponent<MenuSlider>();
		menuSlider.SetBar((float)InputManager.instance.inputPercentSettings[setting] / (float)maxPercent);
	}
}
