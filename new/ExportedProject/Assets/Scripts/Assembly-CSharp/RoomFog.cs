using UnityEngine;

[CreateAssetMenu(fileName = "Room Fog - _____", menuName = "Level/Room Fog", order = 0)]
public class RoomFog : ScriptableObject
{
	public Level importSettingsFromLevel;

	[Space]
	public Color fogColor = Color.black;

	public float fogStartDistance;

	public float fogEndDistance = 15f;

	public void OnValidate()
	{
		if (!SemiFunc.OnValidateCheck() && importSettingsFromLevel != null)
		{
			fogColor = importSettingsFromLevel.FogColor;
			fogStartDistance = importSettingsFromLevel.FogStartDistance;
			fogEndDistance = importSettingsFromLevel.FogEndDistance;
			importSettingsFromLevel = null;
		}
	}
}
