using UnityEngine;
using UnityEngine.UI;

public class PlayerAvatarMenuHover : MonoBehaviour
{
	private RectTransform rectTransform;

	private MenuPage parentPage;

	public Transform pointer;

	private bool startClick;

	private Vector2 mouseClickPos;

	public PlayerAvatarMenu playerAvatarMenu;

	private MenuElementHover menuElementHover;

	private RectTransform navigationTarget;

	public RenderTexture renderTexture;

	private Camera previewCamera;

	private RawImage rawImage;

	private RenderTexture renderTextureInstance;

	private void Awake()
	{
		rectTransform = GetComponent<RectTransform>();
		parentPage = GetComponentInParent<MenuPage>();
		menuElementHover = GetComponent<MenuElementHover>();
		rawImage = GetComponent<RawImage>();
		previewCamera = playerAvatarMenu.cameraAndStuff.GetComponentInChildren<Camera>();
		if ((bool)renderTexture)
		{
			renderTextureInstance = new RenderTexture(renderTexture.descriptor);
			renderTextureInstance.name = renderTexture.name + "_Instance";
			renderTextureInstance.Create();
			rawImage.texture = renderTextureInstance;
			previewCamera.targetTexture = renderTextureInstance;
		}
	}

	private void Update()
	{
		Vector2 vector = SemiFunc.UIMouseGetLocalPositionWithinRectTransform(rectTransform);
		Vector2 vector2 = vector;
		if (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating)
		{
			if ((bool)MenuManager.instance.currentMenuIDTransform)
			{
				navigationTarget = MenuManager.instance.currentMenuIDTransform;
			}
			if ((bool)navigationTarget && navigationTarget.gameObject.activeInHierarchy && (bool)MenuCursor.instance)
			{
				Vector3 position = navigationTarget.TransformPoint(navigationTarget.rect.center);
				Vector3 vector3 = MenuCursor.instance.transform.parent.InverseTransformPoint(position);
				vector2 = SemiFunc.UIMouseGetLocalPositionWithinRectTransform(rectTransform, vector3);
			}
		}
		else
		{
			navigationTarget = null;
		}
		pointer.localPosition = new Vector3(vector2.x * 0.98f, vector2.y * 1.035f, 0f) / SemiFunc.UIMulti() * 2.23f;
		pointer.localPosition += new Vector3(-0.065f, -0.06f, 0f);
		pointer.GetComponent<MeshRenderer>().enabled = false;
		if (SemiFunc.InputMode() == InputModes.MouseAndKeyboard && !MenuManager.instance.isKeyboardNavigating && SemiFunc.InputHold(InputKey.UIClick) && menuElementHover.isHovering)
		{
			if (!startClick)
			{
				startClick = true;
				mouseClickPos = vector;
			}
			Vector2 vector4 = (vector - mouseClickPos) * 25f;
			playerAvatarMenu.Rotate(new Vector3(0f, 0f - vector4.x, 0f));
		}
		else
		{
			startClick = false;
		}
	}

	private void OnDestroy()
	{
		if ((bool)renderTextureInstance)
		{
			if ((bool)previewCamera)
			{
				previewCamera.targetTexture = null;
			}
			renderTextureInstance.Release();
			Object.Destroy(renderTextureInstance);
		}
	}
}
