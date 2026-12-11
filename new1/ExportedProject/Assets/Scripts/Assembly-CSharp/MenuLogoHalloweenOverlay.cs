using UnityEngine;
using UnityEngine.UI;

public class MenuLogoHalloweenOverlay : MonoBehaviour
{
	public Texture overlayTexture;

	public float heightMultiplier = 1f;

	private void Awake()
	{
		if (GameManager.instance.currentGameEvent == GameManager.GameEvents.Halloween)
		{
			OverlayCreate();
		}
	}

	private void OverlayCreate()
	{
		RectTransform rectTransform = (RectTransform)base.transform;
		GameObject obj = new GameObject("Halloween Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage))
		{
			layer = base.gameObject.layer
		};
		RectTransform obj2 = (RectTransform)obj.transform;
		obj2.SetParent(rectTransform, worldPositionStays: false);
		obj2.anchorMin = new Vector2(0f, 1f);
		obj2.anchorMax = Vector2.one;
		obj2.pivot = new Vector2(0.5f, 1f);
		obj2.sizeDelta = new Vector2(0f, rectTransform.rect.height * heightMultiplier);
		obj2.anchoredPosition = Vector2.zero;
		RawImage component = obj.GetComponent<RawImage>();
		component.texture = overlayTexture;
		component.raycastTarget = false;
	}
}
