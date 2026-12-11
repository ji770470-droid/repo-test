using UnityEngine;

public class GraphicsButtonMirrorQuality : MonoBehaviour
{
	public void ButtonPress()
	{
		GraphicsManager.instance.UpdateMirrorQuality();
	}
}
