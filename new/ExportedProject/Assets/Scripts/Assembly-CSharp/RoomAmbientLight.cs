using UnityEngine;

[CreateAssetMenu(fileName = "Room Ambient Light - _____", menuName = "Level/Room Ambient Light", order = 0)]
public class RoomAmbientLight : ScriptableObject
{
	public Level importSettingsFromLevel;

	[Space]
	public bool shopActivateFlashlight;

	[Space]
	public Color color;

	public Color colorAdaptation;

	public void OnValidate()
	{
		if (!SemiFunc.OnValidateCheck() && importSettingsFromLevel != null)
		{
			color = importSettingsFromLevel.AmbientColor;
			colorAdaptation = importSettingsFromLevel.AmbientColorAdaptation;
			importSettingsFromLevel = null;
		}
	}
}
