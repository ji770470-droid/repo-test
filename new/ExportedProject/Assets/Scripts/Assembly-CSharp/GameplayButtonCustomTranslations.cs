using UnityEngine;

public class GameplayButtonCustomTranslations : MonoBehaviour
{
	public void ButtonPressed()
	{
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.UpdateLocalizationOverrides();
		}
		if ((bool)DataDirector.instance)
		{
			DataDirector.instance.SaveSettings();
		}
	}
}
