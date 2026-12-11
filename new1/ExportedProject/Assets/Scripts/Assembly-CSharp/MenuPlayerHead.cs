using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MenuPlayerHead : MonoBehaviour
{
	internal PlayerAvatar playerAvatar;

	public Transform headRight;

	public Transform headLeft;

	private RectTransform eyesTransform;

	private MenuPlayerListed playerListed;

	private int listSpotPrev = -1;

	private int listSpot;

	private bool left;

	private bool right = true;

	private List<RawImage> allRawImagesInChildren = new List<RawImage>();

	private Vector3 eyesStartPosOriginal;

	private Vector3 eyesStartPos;

	private bool isTalkingPrev;

	internal bool isTalking;

	public RectTransform focusPoint;

	public RectTransform myFocusPoint;

	private RectTransform navigationTarget;

	private RectTransform playerListedTransform;

	private RectTransform rectTransform;

	internal RectTransform headTransform;

	internal float startedTalkingAtTime;

	public bool isWinnerHead;

	[Space]
	public RectTransform muteIconTransform;

	public Image muteIcon;

	public AnimationCurve muteIntroCurve;

	public AnimationCurve muteOutroCurve;

	private float muteAnimationLerp;

	private bool muteShow;

	private Vector3 muteScalePrevious;

	private bool playerColorFirstSetup = true;

	private Color playerColorTop;

	private Color playerColorBottom;

	[Space]
	public bool manualEnabled;

	public bool sideRight;

	public float mouthOpenAmount;

	private void Start()
	{
		rectTransform = GetComponent<RectTransform>();
		playerListed = GetComponentInParent<MenuPlayerListed>();
		if ((bool)playerListed)
		{
			playerListedTransform = playerListed.GetComponent<RectTransform>();
		}
		allRawImagesInChildren.AddRange(GetComponentsInChildren<RawImage>());
		MenuManager.instance.PlayerHeadAdd(this);
		startedTalkingAtTime = Time.time;
		if ((bool)muteIconTransform)
		{
			muteIconTransform.localScale = Vector3.zero;
			muteScalePrevious = muteIconTransform.localScale;
		}
	}

	public void SetColor()
	{
		int num = (playerAvatar ? playerAvatar.playerCosmetics.colorsEquipped[5] : 0);
		int num2 = (playerAvatar ? playerAvatar.playerCosmetics.colorsEquipped[6] : 0);
		if (num < 0 || num >= MetaManager.instance.colors.Count || num2 < 0 || num2 >= MetaManager.instance.colors.Count)
		{
			num = 0;
			num2 = 0;
			Debug.LogError("Menu Player Head - Invalid color index for player head colors.");
		}
		playerColorTop = MetaManager.instance.colors[num].color;
		playerColorBottom = MetaManager.instance.colors[num2].color;
		foreach (RawImage allRawImagesInChild in allRawImagesInChildren)
		{
			if (allRawImagesInChild.name != "Arena Crown" && allRawImagesInChild.name != "Steam Icon")
			{
				if (allRawImagesInChild.name != "Jaw Sprite")
				{
					allRawImagesInChild.color = playerColorTop;
				}
				else
				{
					allRawImagesInChild.color = playerColorBottom;
				}
			}
		}
		if ((bool)muteIcon)
		{
			muteIcon.color = Color.Lerp(playerColorTop, Color.white, 0.5f);
		}
		playerColorFirstSetup = false;
	}

	private void HeadRight()
	{
		headRight.gameObject.SetActive(value: true);
		headLeft.gameObject.SetActive(value: false);
		eyesTransform = headRight.Find("Eyes").GetComponent<RectTransform>();
		left = false;
		right = true;
		headTransform = headRight.GetComponent<RectTransform>();
	}

	private void HeadLeft()
	{
		headRight.gameObject.SetActive(value: false);
		headLeft.gameObject.SetActive(value: true);
		eyesTransform = headLeft.Find("Eyes").GetComponent<RectTransform>();
		left = true;
		right = false;
		headTransform = headLeft.GetComponent<RectTransform>();
	}

	private void Update()
	{
		if (SemiFunc.IsMultiplayer())
		{
			if ((bool)playerAvatar)
			{
				isTalkingPrev = isTalking;
				if (playerAvatar.voiceChatFetched)
				{
					isTalking = playerAvatar.voiceChat.isTalking;
				}
			}
			else
			{
				playerAvatar = playerListed.playerAvatar;
			}
		}
		else if (!playerAvatar)
		{
			playerAvatar = PlayerAvatar.instance;
		}
		if ((bool)myFocusPoint && SemiFunc.MenuLevel())
		{
			Vector3 position = MenuCursor.instance.transform.position;
			if (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating)
			{
				if ((bool)MenuManager.instance.currentMenuIDTransform)
				{
					navigationTarget = MenuManager.instance.currentMenuIDTransform;
				}
				if ((bool)navigationTarget && navigationTarget.gameObject.activeInHierarchy)
				{
					position = navigationTarget.TransformPoint(navigationTarget.rect.center);
				}
			}
			else
			{
				navigationTarget = null;
			}
			Vector3 vector = myFocusPoint.parent.InverseTransformPoint(position);
			myFocusPoint.localPosition = new Vector3(vector.x, vector.y, 0f);
		}
		if (playerColorFirstSetup || SemiFunc.PerSecond(2f, this))
		{
			int num = (playerAvatar ? playerAvatar.playerCosmetics.colorsEquipped[5] : 0);
			int num2 = (playerAvatar ? playerAvatar.playerCosmetics.colorsEquipped[6] : 0);
			if (num >= 0 && num < MetaManager.instance.colors.Count && num2 >= 0 && num2 < MetaManager.instance.colors.Count && (playerColorTop != MetaManager.instance.colors[num].color || playerColorBottom != MetaManager.instance.colors[num2].color))
			{
				SetColor();
			}
		}
		if ((bool)muteIconTransform)
		{
			if ((bool)playerAvatar && playerAvatar.voiceChatFetched && muteShow != playerAvatar.voiceChat.toggleMute)
			{
				muteShow = playerAvatar.voiceChat.toggleMute;
				muteAnimationLerp = 0f;
				muteScalePrevious = muteIconTransform.localScale;
			}
			if (muteShow)
			{
				if (muteAnimationLerp < 1f)
				{
					muteAnimationLerp += Time.deltaTime * 5f;
					muteIconTransform.localScale = Vector3.LerpUnclamped(muteScalePrevious, Vector3.one, muteIntroCurve.Evaluate(muteAnimationLerp));
				}
			}
			else if (muteAnimationLerp < 1f)
			{
				muteAnimationLerp += Time.deltaTime * 10f;
				muteIconTransform.localScale = Vector3.LerpUnclamped(muteScalePrevious, Vector3.zero, muteOutroCurve.Evaluate(muteAnimationLerp));
			}
		}
		if ((bool)playerAvatar && (bool)playerAvatar.playerDeathHead && playerAvatar.playerDeathHead.spectated)
		{
			Color color = Color.Lerp(playerColorTop, Color.black, 0.9f);
			foreach (RawImage allRawImagesInChild in allRawImagesInChildren)
			{
				allRawImagesInChild.color = Color.Lerp(allRawImagesInChild.color, color, 10f * Time.deltaTime);
			}
		}
		else
		{
			foreach (RawImage allRawImagesInChild2 in allRawImagesInChildren)
			{
				if (allRawImagesInChild2.name == "Steam Icon")
				{
					continue;
				}
				if (allRawImagesInChild2.name != "Arena Crown")
				{
					if (allRawImagesInChild2.name != "Jaw Sprite")
					{
						allRawImagesInChild2.color = Color.Lerp(allRawImagesInChild2.color, playerColorTop, 10f * Time.deltaTime);
					}
					else
					{
						allRawImagesInChild2.color = Color.Lerp(allRawImagesInChild2.color, playerColorBottom, 10f * Time.deltaTime);
					}
				}
				else
				{
					allRawImagesInChild2.color = Color.Lerp(allRawImagesInChild2.color, Color.white, 10f * Time.deltaTime);
				}
			}
		}
		if (!isWinnerHead && (bool)headTransform && (bool)focusPoint)
		{
			if ((bool)playerListedTransform)
			{
				focusPoint.localPosition = playerListedTransform.localPosition + rectTransform.localPosition + headTransform.localPosition * rectTransform.localScale.x;
			}
			else
			{
				focusPoint.localPosition = rectTransform.localPosition + headTransform.localPosition * rectTransform.localScale.x;
			}
			float length = 12.5f;
			if (left)
			{
				length = -12.5f;
			}
			focusPoint.localPosition += new Vector3(LengthDirX(length, headTransform.localEulerAngles.z), LengthDirY(length, headTransform.localEulerAngles.z), 0f);
			length = 6f;
			focusPoint.localPosition += new Vector3(LengthDirX(length, headTransform.localEulerAngles.z + 90f), LengthDirY(length, headTransform.localEulerAngles.z + 90f), 0f);
		}
		if (isTalking != isTalkingPrev)
		{
			if (isTalking)
			{
				startedTalkingAtTime = Time.time;
			}
			isTalkingPrev = isTalking;
		}
		if (!isWinnerHead)
		{
			if (manualEnabled)
			{
				listSpot = ((!sideRight) ? 1 : 0);
			}
			else
			{
				listSpot = playerListed.listSpot;
			}
			if (listSpot != listSpotPrev)
			{
				if (listSpot % 2 == 0)
				{
					HeadRight();
				}
				else
				{
					HeadLeft();
				}
				listSpotPrev = listSpot;
			}
		}
		if (!isWinnerHead && (bool)focusPoint)
		{
			MenuPlayerHead menuPlayerHead = null;
			float num3 = 0f;
			foreach (MenuPlayerHead playerHead in MenuManager.instance.playerHeads)
			{
				if (!(playerHead == this) && playerHead.isTalking && (!playerHead.playerAvatar || !playerHead.playerAvatar.playerDeathHead || !playerHead.playerAvatar.playerDeathHead.spectated))
				{
					float num4 = playerHead.startedTalkingAtTime;
					if (num4 > num3)
					{
						num3 = num4;
						menuPlayerHead = playerHead;
					}
				}
			}
			if ((bool)menuPlayerHead && (bool)menuPlayerHead.focusPoint)
			{
				float num5 = 10f;
				Vector3 vector2 = menuPlayerHead.focusPoint.localPosition - focusPoint.localPosition;
				vector2.z = 0f;
				Vector3 vector3 = new Vector3(50f, 25f, 0f) + vector2.normalized * num5;
				if (left)
				{
					vector3 = new Vector3(-50f, 25f, 0f) + vector2.normalized * num5;
				}
				eyesTransform.localPosition = Vector3.Lerp(eyesTransform.localPosition, vector3, Time.deltaTime * 10f);
			}
			else
			{
				float num6 = 10f;
				Vector3 vector4 = myFocusPoint.localPosition - focusPoint.localPosition;
				vector4.z = 0f;
				Vector3 vector5 = new Vector3(50f, 25f, 0f) + vector4.normalized * num6;
				if (left)
				{
					vector5 = new Vector3(-50f, 25f, 0f) + vector4.normalized * num6;
				}
				eyesTransform.localPosition = Vector3.Lerp(eyesTransform.localPosition, vector5, Time.deltaTime * 10f);
			}
		}
		if (manualEnabled || ((bool)playerAvatar && playerAvatar.voiceChatFetched && (!playerAvatar.playerDeathHead || !playerAvatar.playerDeathHead.spectated)))
		{
			if (left)
			{
				float num7 = (manualEnabled ? mouthOpenAmount : playerAvatar.voiceChat.clipLoudness);
				headLeft.localEulerAngles = new Vector3(0f, 0f, (0f - num7) * 200f);
			}
			if (right)
			{
				float num8 = (manualEnabled ? mouthOpenAmount : playerAvatar.voiceChat.clipLoudness);
				headRight.localEulerAngles = new Vector3(0f, 0f, num8 * 200f);
			}
		}
		else
		{
			headRight.localEulerAngles = new Vector3(0f, 0f, 0f);
			headLeft.localEulerAngles = new Vector3(0f, 0f, 0f);
		}
	}

	public void SetPlayer(PlayerAvatar player)
	{
		playerAvatar = player;
		if (allRawImagesInChildren.Count == 0)
		{
			allRawImagesInChildren.AddRange(GetComponentsInChildren<RawImage>(includeInactive: true));
		}
	}

	private void OnDestroy()
	{
		MenuManager.instance.PlayerHeadRemove(this);
		if ((bool)focusPoint)
		{
			UnityEngine.Object.Destroy(focusPoint.gameObject);
		}
		if ((bool)myFocusPoint)
		{
			UnityEngine.Object.Destroy(myFocusPoint.gameObject);
		}
	}

	public static float LengthDirX(float length, float direction)
	{
		return length * Mathf.Cos(direction * (MathF.PI / 180f));
	}

	public static float LengthDirY(float length, float direction)
	{
		return length * Mathf.Sin(direction * (MathF.PI / 180f));
	}
}
