using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class PlayerExpressionWheel : MonoBehaviour
{
	public enum State
	{
		Closed = 0,
		Opening = 1,
		Open = 2,
		Closing = 3
	}

	private class WheelItem
	{
		public int expressionIndex;

		public RectTransform rectTransform;

		public ExpressionWheelPortrait portrait;

		public ExpressionWheelPortrait piePiece;

		public float introDelay;

		public Vector2 moveStartPosition;

		public float moveStartProgress;

		public float moveStartScale;

		public SpringFloat hoverScaleSpring = new SpringFloat
		{
			damping = 0.4f,
			speed = 30f
		};
	}

	public PlayerExpressionsUI expressionUI;

	public RectTransform wheelRoot;

	public RectTransform itemTemplate;

	public ExpressionWheelPortrait cursor;

	public RawImage avatarImage;

	[Space]
	[Min(0.01f)]
	public float wheelSizeMultiplier = 0.75f;

	[Min(1f)]
	public float wheelRadius = 126f;

	[Min(1f)]
	public float cursorRadius = 130f;

	[Min(1f)]
	public float wheelInnerRadius = 88f;

	[Min(1f)]
	public float wheelOuterRadius = 164f;

	[Range(1f, 2f)]
	public float avatarHeightScale = 1.45f;

	[Min(0.01f)]
	public float itemAnimationTime = 0.5f;

	[Min(0f)]
	public float itemAnimationDelay = 0.1f;

	[Min(0.01f)]
	public float avatarMoveTime = 0.5f;

	[Min(0.01f)]
	public float closingSpeed = 1.5f;

	[Min(0.1f)]
	public float avatarWheelScale = 1.86f;

	[Min(0f)]
	public float avatarNeckImpulse = 300f;

	public AnimationCurve itemCurve;

	private State currentState;

	private float wheelAnimationTime;

	private int hoveredItemIndex = -1;

	private int moveSoundOrder = -1;

	private readonly List<int> selectedExpressions = new List<int>();

	private readonly List<WheelItem> wheelItems = new List<WheelItem>();

	private readonly PhysGrabber.GamepadGrabCursor cursorLead = new PhysGrabber.GamepadGrabCursor
	{
		horizontalPaddingPercent = 0f,
		verticalPaddingPercent = 0f,
		moveSpeed = 24f,
		returnSpeed = 9f
	};

	private readonly SpringFloat avatarMoveSpring = new SpringFloat
	{
		damping = 0.65f
	};

	private readonly SpringFloat cursorScaleSpring = new SpringFloat
	{
		damping = 0.4f,
		speed = 30f
	};

	private Vector3 wheelHomePosition;

	private Canvas wheelCanvas;

	private Vector3 avatarHomeFacePosition;

	private float avatarNeckTimer;

	private float avatarNeckHomeDamping;

	private Vector3 avatarHomePosition;

	private Vector3 avatarHomeScale;

	private Transform avatarHomeParent;

	private int avatarHomeSibling;

	private Quaternion avatarHomeRotation;

	private Vector2 avatarHomeSize;

	private Texture avatarHomeTexture;

	private RenderTexture avatarHomeTarget;

	private RenderTexture avatarWheelTexture;

	private Matrix4x4 avatarHomeProjection;

	private UISoftCircle avatarFade;

	private RectMask2D avatarBottomMask;

	private readonly Vector3[] avatarCorners = new Vector3[4];

	private Vector3 avatarWheelFullScale;

	private Quaternion avatarWheelHomeRotation;

	private ExpressionWheelPortraitCache expressionPortraits;

	private Camera avatarCamera;

	private PlayerAvatarMenu avatarMenu;

	private PlayerEyes avatarEyes;

	private InputModes wheelInputMode;

	private bool initialized;

	private float deltaTime;

	private Animator avatarAnimator;

	private Transform avatarBodyBottom;

	private bool avatarHomeBodyVisible;

	public bool Ready => initialized;

	public bool InputActive
	{
		get
		{
			if (currentState != State.Opening)
			{
				return currentState == State.Open;
			}
			return true;
		}
	}

	public bool Visible
	{
		get
		{
			if (currentState == State.Closed)
			{
				if ((bool)avatarImage && (bool)avatarBottomMask)
				{
					return avatarImage.transform.parent == avatarBottomMask.transform;
				}
				return false;
			}
			return true;
		}
	}

	private void Start()
	{
		if (!expressionUI || !wheelRoot || !itemTemplate || !cursor || !avatarImage)
		{
			return;
		}
		if (itemCurve == null || itemCurve.length == 0)
		{
			itemCurve = AssetManager.instance.animationCurvePopOut;
		}
		wheelHomePosition = wheelRoot.localPosition;
		wheelCanvas = wheelRoot.GetComponentInParent<Canvas>();
		if ((bool)wheelCanvas)
		{
			wheelCanvas = wheelCanvas.rootCanvas;
		}
		avatarHomePosition = avatarImage.transform.localPosition;
		avatarHomeScale = avatarImage.transform.localScale;
		avatarHomeParent = avatarImage.transform.parent;
		avatarHomeSibling = avatarImage.transform.GetSiblingIndex();
		avatarHomeRotation = avatarImage.transform.localRotation;
		avatarHomeSize = avatarImage.rectTransform.sizeDelta;
		avatarFade = avatarImage.gameObject.AddComponent<UISoftCircle>();
		avatarFade.enabled = false;
		AvatarBottomMaskSetup();
		avatarMenu = expressionUI.PlayerAvatarMenu.GetComponent<PlayerAvatarMenu>();
		if (!avatarMenu || !avatarMenu.cameraAndStuff || !expressionUI.playerExpression)
		{
			return;
		}
		avatarCamera = avatarMenu.cameraAndStuff.GetComponentInChildren<Camera>(includeInactive: true);
		avatarEyes = expressionUI.playerAvatarVisuals.playerEyes;
		avatarNeckHomeDamping = expressionUI.playerAvatarVisuals.lookUpSpring.damping;
		avatarAnimator = expressionUI.playerAvatarVisuals.GetComponent<Animator>();
		if ((bool)avatarCamera && (bool)avatarEyes)
		{
			PlayerCosmetics componentInChildren = avatarMenu.GetComponentInChildren<PlayerCosmetics>(includeInactive: true);
			PlayerCosmetics.CosmeticParent cosmeticParent = (componentInChildren ? componentInChildren.cosmeticParents.Find((PlayerCosmetics.CosmeticParent _parent) => _parent.cosmeticType == SemiFunc.CosmeticType.BodyBottomMesh) : null);
			if (cosmeticParent != null)
			{
				avatarBodyBottom = cosmeticParent.parent;
			}
			expressionPortraits = new ExpressionWheelPortraitCache(expressionUI.playerExpression, expressionUI.playerAvatarVisuals, avatarCamera);
			WheelItemsSetup();
			initialized = true;
			WheelReset();
		}
	}

	private void Update()
	{
		if (initialized)
		{
			deltaTime = Time.unscaledDeltaTime;
			AvatarNeckUpdate();
			WheelInputUpdate();
			StateMachine();
			WheelItemsUpdate();
		}
	}

	private void WheelInputUpdate()
	{
		if (!InputManager.instance)
		{
			WheelClose();
			return;
		}
		InputManager instance = InputManager.instance;
		bool num = instance.ExpressionWheelInputAllowed();
		bool flag = InputActive && instance.CurrentMode != wheelInputMode;
		if (!num | flag)
		{
			WheelClose();
			return;
		}
		bool num2 = instance.InputToggleGet(InputKey.ExpressionWheel);
		bool flag2 = instance.KeyDown(InputKey.ExpressionWheel);
		bool flag3 = instance.KeyHold(InputKey.ExpressionWheel);
		bool flag4 = flag2;
		bool flag5 = (num2 ? flag2 : (!flag3));
		if (InputActive)
		{
			if (flag5)
			{
				StateOpen();
				WheelClose();
			}
		}
		else if (flag4)
		{
			selectedExpressions.Clear();
			cursorLead.Reset();
			cursor.rectTransform.anchoredPosition = Vector2.zero;
			hoveredItemIndex = -1;
			wheelInputMode = instance.CurrentMode;
			StateSet(State.Opening);
		}
	}

	private void LateUpdate()
	{
		if (initialized)
		{
			AvatarMoveUpdate();
			if (Visible && expressionUI.PlayerAvatarMenu.activeInHierarchy)
			{
				PortraitsUpdate();
				AvatarLookUpdate();
			}
		}
	}

	private void OnDisable()
	{
		if (initialized)
		{
			WheelReset();
		}
	}

	private void OnDestroy()
	{
		AvatarLookReset();
		if (initialized)
		{
			AvatarNeckReset();
		}
		expressionPortraits?.Dispose();
		AvatarHomeRestore();
		if ((bool)avatarWheelTexture)
		{
			avatarWheelTexture.Release();
			UnityEngine.Object.Destroy(avatarWheelTexture);
		}
		if ((bool)avatarFade)
		{
			UnityEngine.Object.Destroy(avatarFade);
		}
		if ((bool)avatarBottomMask)
		{
			UnityEngine.Object.Destroy(avatarBottomMask.gameObject);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Opening:
			wheelAnimationTime = Mathf.Min(AnimationDurationGet(), wheelAnimationTime + deltaTime);
			StateOpen();
			if (wheelAnimationTime >= AnimationDurationGet())
			{
				StateSet(State.Open);
			}
			break;
		case State.Open:
			StateOpen();
			break;
		case State.Closing:
			wheelAnimationTime = Mathf.Max(0f, wheelAnimationTime - deltaTime * closingSpeed);
			cursorLead.Tick(Vector2.zero, deltaTime, 100f);
			if (wheelAnimationTime <= 0f)
			{
				WheelMoveSoundUpdate();
				StateSet(State.Closed);
			}
			break;
		}
	}

	private void StateOpen()
	{
		if ((bool)CameraTopFade.Instance)
		{
			CameraTopFade.Instance.Set(0.5f, 0.1f);
		}
		if ((bool)Aim.instance)
		{
			Aim.instance.SetState(Aim.State.Hidden);
		}
		if (wheelInputMode == InputModes.Gamepad)
		{
			CursorMoveUpdate(InputManager.instance.ExpressionWheelLookGet());
		}
		else if ((bool)CursorManager.instance && (bool)CameraOverlay.instance && (bool)HUDCanvas.instance)
		{
			CursorManager.instance.Unlock(0.1f);
			if ((bool)MenuCursor.instance)
			{
				MenuCursor.instance.OverrideHide();
			}
			Vector2 position = SemiFunc.UIMousePosToUIPos();
			Vector2 input = CursorMouseConfine(position);
			CursorMoveUpdate(input);
		}
	}

	private void CursorMoveUpdate(Vector2 input)
	{
		Vector2 anchoredPosition = cursor.rectTransform.anchoredPosition;
		Vector2 vector;
		if (wheelInputMode == InputModes.Gamepad)
		{
			cursorLead.Tick(input, deltaTime, 100f);
			vector = cursorLead.offset * (cursorRadius * 2f);
		}
		else
		{
			vector = CursorMousePositionGet(input);
		}
		cursor.rectTransform.anchoredPosition = vector;
		CursorSelectionUpdate(anchoredPosition, vector);
	}

	private void CursorSelectionUpdate(Vector2 previousPosition, Vector2 position)
	{
		if (wheelItems.Count == 0)
		{
			return;
		}
		float num = CursorSizeGet();
		float num2 = wheelInnerRadius * Mathf.Sin(MathF.PI / (float)wheelItems.Count) * 2f;
		float num3 = Mathf.Max(1f, Mathf.Min(num * 2f, num2 * 0.5f));
		float num4 = Vector2.Distance(previousPosition, position);
		if (num4 > num3)
		{
			float num5 = num3 * 0.25f;
			int num6 = Mathf.CeilToInt(num4 / num5);
			for (int i = 1; i < num6; i++)
			{
				float t = (float)i / (float)num6;
				Vector2 position2 = Vector2.Lerp(previousPosition, position, t);
				int itemIndex = HoveredItemGet(position2);
				SelectionUpdate(itemIndex);
			}
		}
		SelectionUpdate(HoveredItemGet(position));
	}

	private void SelectionUpdate(int itemIndex)
	{
		if (itemIndex == hoveredItemIndex)
		{
			return;
		}
		hoveredItemIndex = itemIndex;
		if (itemIndex >= 0)
		{
			int expressionIndex = wheelItems[itemIndex].expressionIndex;
			if (!selectedExpressions.Remove(expressionIndex))
			{
				selectedExpressions.Add(expressionIndex);
			}
			SelectionApply();
			cursorScaleSpring.springVelocity += 5f;
			WheelSelectionSound();
		}
	}

	private void WheelClose()
	{
		if (initialized && InputActive)
		{
			SelectionApply();
			StateSet(State.Closing);
		}
	}

	public void CloseForMenu()
	{
		if (initialized && Visible)
		{
			WheelClose();
			if (wheelInputMode == InputModes.MouseAndKeyboard && (bool)MenuCursor.instance)
			{
				MenuCursor.instance.OverrideHideReset();
			}
		}
	}

	private void StateSet(State state)
	{
		if (currentState == state)
		{
			return;
		}
		currentState = state;
		if (state == State.Opening || state == State.Closing)
		{
			foreach (WheelItem wheelItem in wheelItems)
			{
				wheelItem.moveStartPosition = wheelItem.rectTransform.anchoredPosition;
				float num = 1f + wheelItem.hoverScaleSpring.lastPosition;
				wheelItem.moveStartScale = wheelItem.rectTransform.localScale.x / Mathf.Max(0.01f, num);
				wheelItem.moveStartProgress = Mathf.Clamp01((wheelAnimationTime - wheelItem.introDelay) / Mathf.Max(0.01f, itemAnimationTime));
			}
		}
		if (state == State.Opening)
		{
			int num2 = ((itemAnimationDelay > 0f) ? Mathf.FloorToInt(wheelAnimationTime / itemAnimationDelay) : (wheelItems.Count / 2));
			moveSoundOrder = ((wheelAnimationTime > 0f) ? num2 : (-1));
			wheelRoot.gameObject.SetActive(value: true);
			expressionUI.Show();
			expressionUI.ShrinkReset();
			AvatarPrepare();
			AvatarNeckImpulse(-1f);
		}
		if (state == State.Closed)
		{
			WheelItemsScaleReset();
			wheelRoot.gameObject.SetActive(value: false);
		}
		if (state == State.Closing)
		{
			AvatarLookReset();
			hoveredItemIndex = -1;
			float num3 = AnimationDurationGet() - wheelAnimationTime;
			int num4 = ((itemAnimationDelay > 0f) ? Mathf.FloorToInt(num3 / itemAnimationDelay) : (wheelItems.Count / 2));
			moveSoundOrder = Mathf.Min(num4, wheelItems.Count / 2) - 1;
			AvatarNeckImpulse(1f);
		}
		if (state == State.Opening || state == State.Closing)
		{
			WheelMoveSoundUpdate();
		}
	}

	private void WheelItemsSetup()
	{
		int num = expressionUI.playerExpression.expressions.Count - 1;
		itemTemplate.gameObject.SetActive(value: false);
		for (int i = 0; i < num; i++)
		{
			RectTransform rectTransform = UnityEngine.Object.Instantiate(itemTemplate, wheelRoot);
			rectTransform.name = "Expression " + (i + 1);
			rectTransform.gameObject.SetActive(value: true);
			ExpressionWheelPortrait componentInChildren = rectTransform.GetComponentInChildren<ExpressionWheelPortrait>(includeInactive: true);
			ExpressionWheelPortrait expressionWheelPortrait = rectTransform.gameObject.AddComponent<ExpressionWheelPortrait>();
			float num2 = 360f / (float)num;
			expressionWheelPortrait.PiePieceSet((float)i * num2, num2 - 3f, wheelInnerRadius, wheelOuterRadius);
			rectTransform.sizeDelta = Vector2.one * wheelOuterRadius * 2f;
			float f = (float)i * MathF.PI * 2f / (float)num;
			Vector2 anchoredPosition = new Vector2(Mathf.Sin(f), Mathf.Cos(f)) * wheelRadius;
			float f2 = Mathf.Min(90f, (num2 - 3f) * 0.5f) * (MathF.PI / 180f);
			float num3 = 2f * wheelRadius * Mathf.Sin(f2);
			float num4 = wheelOuterRadius - wheelInnerRadius;
			float num5 = 8f;
			float num6 = Mathf.Min(componentInChildren.rectTransform.sizeDelta.x, num3 - num5, num4);
			componentInChildren.rectTransform.sizeDelta = Vector2.one * Mathf.Max(8f, num6);
			componentInChildren.rectTransform.anchoredPosition = anchoredPosition;
			int num7 = Mathf.Min(i, num - i);
			wheelItems.Add(new WheelItem
			{
				expressionIndex = i + 1,
				rectTransform = rectTransform,
				portrait = componentInChildren,
				piePiece = expressionWheelPortrait,
				introDelay = (float)num7 * itemAnimationDelay
			});
		}
		cursor.CursorSet();
		cursor.color = AssetManager.instance.colorYellow;
		cursor.rectTransform.sizeDelta = Vector2.one * 20f;
		cursor.transform.SetAsLastSibling();
	}

	private Vector2 CursorMouseConfine(Vector2 position)
	{
		Vector2 vector = CursorMouseBoundsGet(position);
		Vector3 position2 = wheelRoot.TransformPoint(vector);
		Vector2 vector2 = wheelCanvas.transform.InverseTransformPoint(position2);
		if (Vector2.Distance(position, vector2) > 0.01f)
		{
			Vector2 position3 = SemiFunc.UIPositionToMousePosition(vector2);
			CursorManager.instance.PositionSet(position3);
		}
		return vector2;
	}

	private Vector2 CursorMouseBoundsGet(Vector2 position)
	{
		Vector3 position2 = wheelCanvas.transform.TransformPoint(position);
		Vector2 vector = wheelRoot.InverseTransformPoint(position2);
		float maxLength = Mathf.Max(1f, wheelOuterRadius - CursorSizeGet());
		return Vector2.ClampMagnitude(vector, maxLength);
	}

	private Vector2 CursorMousePositionGet(Vector2 position)
	{
		Vector2 result = CursorMouseBoundsGet(position);
		float num = Mathf.Max(1f, wheelOuterRadius - CursorSizeGet());
		float magnitude = result.magnitude;
		float num2 = num * 0.8f;
		if (magnitude <= num2)
		{
			return result;
		}
		float num3 = num - num2;
		float num4 = (magnitude - num2) / num3;
		float num5 = num4 / Mathf.Sqrt(1f + num4 * num4);
		float num6 = num2 + num3 * num5;
		return result.normalized * num6;
	}

	private float CursorSizeGet()
	{
		Vector2 size = cursor.rectTransform.rect.size;
		return Mathf.Min(size.x, size.y) * 0.5f;
	}

	private int HoveredItemGet(Vector2 position)
	{
		float magnitude = position.magnitude;
		float num = CursorSizeGet();
		float num2 = Mathf.Max(num, wheelInnerRadius - num);
		float num3 = wheelOuterRadius + num;
		if (magnitude < num2 || magnitude > num3 || wheelItems.Count == 0)
		{
			return -1;
		}
		float num4 = Mathf.Repeat(Mathf.Atan2(position.x, position.y) * 57.29578f, 360f);
		float num5 = 360f / (float)wheelItems.Count;
		return Mathf.FloorToInt((num4 + num5 * 0.5f) / num5) % wheelItems.Count;
	}

	private float AnimationDurationGet()
	{
		return (float)(wheelItems.Count / 2) * itemAnimationDelay + itemAnimationTime;
	}

	private void SelectionApply()
	{
		PlayerAvatar instance = PlayerAvatar.instance;
		if ((bool)instance && (bool)instance.playerExpression)
		{
			instance.playerExpression.WheelExpressionsSet(selectedExpressions);
		}
	}

	private void WheelReset()
	{
		if (initialized)
		{
			currentState = State.Closed;
			wheelAnimationTime = 0f;
			hoveredItemIndex = -1;
			moveSoundOrder = -1;
			selectedExpressions.Clear();
			cursorLead.Reset();
			cursor.rectTransform.anchoredPosition = Vector2.zero;
			avatarMoveSpring.lastPosition = 0f;
			avatarMoveSpring.springVelocity = 0f;
			cursorScaleSpring.lastPosition = 0f;
			cursorScaleSpring.springVelocity = 0f;
			WheelItemsScaleReset();
			wheelRoot.gameObject.SetActive(value: false);
			AvatarLookReset();
			AvatarNeckReset();
			AvatarHomeRestore();
		}
	}

	private void WheelMoveSoundUpdate()
	{
		if (currentState != State.Closed && (bool)MenuManager.instance && wheelItems.Count != 0)
		{
			bool flag = currentState == State.Closing;
			float num = (flag ? (AnimationDurationGet() - wheelAnimationTime) : wheelAnimationTime);
			int num2 = wheelItems.Count / 2;
			int num3 = ((itemAnimationDelay > 0f) ? Mathf.FloorToInt(num / itemAnimationDelay) : num2);
			num3 = Mathf.Min(num3, num2);
			for (int i = moveSoundOrder + 1; i <= num3; i++)
			{
				int order = (flag ? (num2 - i) : i);
				float pitch = WheelSoundPitchGet(order, num2);
				float volumeMultiplier = 0.5f;
				MenuManager.instance.MenuEffectMove(pitch, volumeMultiplier);
			}
			moveSoundOrder = num3;
		}
	}

	private void WheelSelectionSound()
	{
		if ((bool)MenuManager.instance)
		{
			int order = selectedExpressions.Count - 1;
			int lastOrder = wheelItems.Count - 1;
			float pitch = WheelSoundPitchGet(order, lastOrder);
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Action, null, pitch, -1f, soundOnly: true);
		}
	}

	private float WheelSoundPitchGet(int order, int lastOrder)
	{
		float num = 2f;
		float t = (float)order / (float)Mathf.Max(1, lastOrder);
		return Mathf.Lerp(1.2f, num, t);
	}

	private void WheelSizeUpdate()
	{
		float num = Mathf.Max(0.01f, wheelSizeMultiplier);
		wheelRoot.localScale = Vector3.one * num;
	}

	private void WheelItemsUpdate()
	{
		WheelSizeUpdate();
		if (currentState == State.Closed)
		{
			return;
		}
		WheelMoveSoundUpdate();
		float num = deltaTime;
		foreach (WheelItem wheelItem in wheelItems)
		{
			float value = Mathf.Clamp01((wheelAnimationTime - wheelItem.introDelay) / Mathf.Max(0.01f, itemAnimationTime));
			bool flag = hoveredItemIndex >= 0 && wheelItems[hoveredItemIndex] == wheelItem;
			float num2 = SemiFunc.SpringFloatGet(wheelItem.hoverScaleSpring, flag ? 0.035f : 0f, num);
			bool flag2 = currentState == State.Closing;
			float time = Mathf.InverseLerp(wheelItem.moveStartProgress, flag2 ? 0f : 1f, value);
			float t = (flag2 ? AssetManager.instance.animationCurveWooshIn : itemCurve).Evaluate(time);
			float num3 = (flag2 ? 0f : 1f);
			float t2 = itemCurve.Evaluate(time);
			float num4 = Mathf.LerpUnclamped(wheelItem.moveStartScale, num3, t2);
			Vector3 position = avatarHomeParent.TransformPoint(avatarHomeFacePosition);
			Vector2 vector = (flag2 ? ((Vector2)wheelRoot.InverseTransformPoint(position)) : Vector2.zero);
			wheelItem.rectTransform.anchoredPosition = Vector2.LerpUnclamped(wheelItem.moveStartPosition, vector, t);
			wheelItem.rectTransform.localScale = Vector3.one * Mathf.Max(0f, num4 * (1f + num2));
			bool num5 = selectedExpressions.Contains(wheelItem.expressionIndex);
			Color colorYellow = AssetManager.instance.colorYellow;
			Color fill = (flag ? new Color(0.245f, 0.072f, 0.006f, 0.96f) : new Color(0f, 0f, 0f, 0.88f));
			Color edge = colorYellow;
			if (!num5)
			{
				float num6 = (flag ? 1f : 0.35f);
				edge = new Color(1f, 1f, 1f, num6);
			}
			float outlineScale = (num5 ? 6f : 3f);
			wheelItem.piePiece.PiePieceVisualsSet(fill, edge, outlineScale);
			wheelItem.portrait.color = Color.white;
		}
		Color colorYellow2 = AssetManager.instance.colorYellow;
		colorYellow2.a *= CursorAttentionGet();
		cursor.color = colorYellow2;
		float targetFloat = ((currentState == State.Closing) ? 0f : 1f);
		float num7 = SemiFunc.SpringFloatGet(cursorScaleSpring, targetFloat, num);
		cursor.rectTransform.localScale = Vector3.one * Mathf.Max(0f, num7);
	}

	private void WheelItemsScaleReset()
	{
		foreach (WheelItem wheelItem in wheelItems)
		{
			wheelItem.rectTransform.localScale = Vector3.zero;
		}
	}

	private void AvatarPrepare()
	{
		avatarMenu.ExpressionAvatarPrepare();
		if (!avatarBottomMask || !(avatarImage.transform.parent == avatarBottomMask.transform))
		{
			avatarHomeBodyVisible = (bool)avatarBodyBottom && avatarBodyBottom.gameObject.activeSelf;
			AvatarPosePrepare();
			AvatarHomeFacePositionSave();
			AvatarTexturePrepare();
			AvatarImagePrepare();
			avatarCamera.Render();
		}
	}

	private void AvatarHomeFacePositionSave()
	{
		Vector3 position = (avatarEyes.eyeLeft.position + avatarEyes.eyeRight.position) * 0.5f;
		Vector3 vector = avatarCamera.WorldToViewportPoint(position);
		Rect rect = avatarImage.rectTransform.rect;
		Vector3 vector2 = new Vector3(rect.xMin + rect.width * vector.x, rect.yMin + rect.height * vector.y, 0f);
		Vector3 vector3 = avatarHomeRotation * Vector3.Scale(avatarHomeScale, vector2);
		avatarHomeFacePosition = avatarHomePosition + vector3;
	}

	private void AvatarNeckImpulse(float direction)
	{
		expressionUI.playerAvatarVisuals.lookUpSpring.damping = Mathf.Max(avatarNeckHomeDamping, 0.8f);
		avatarNeckTimer = 0.75f;
		float amount = avatarNeckImpulse * direction;
		expressionUI.playerAvatarVisuals.HeadTiltImpulse(amount);
	}

	private void AvatarNeckUpdate()
	{
		if (!(avatarNeckTimer <= 0f))
		{
			avatarNeckTimer = Mathf.Max(0f, avatarNeckTimer - deltaTime);
			if (avatarNeckTimer <= 0f)
			{
				AvatarNeckReset();
			}
		}
	}

	private void AvatarNeckReset()
	{
		avatarNeckTimer = 0f;
		expressionUI.playerAvatarVisuals.lookUpSpring.damping = avatarNeckHomeDamping;
	}

	private void AvatarPosePrepare()
	{
		if ((bool)avatarAnimator)
		{
			avatarAnimator.SetBool("Crouching", value: false);
			avatarAnimator.Play("Stand", 0, 0f);
			avatarAnimator.Update(0f);
		}
	}

	private void AvatarTexturePrepare()
	{
		avatarHomeTexture = avatarImage.texture;
		avatarHomeTarget = avatarCamera.targetTexture;
		avatarHomeProjection = avatarCamera.projectionMatrix;
		int num = (avatarHomeTarget ? avatarHomeTarget.width : 256);
		int num2 = (avatarHomeTarget ? avatarHomeTarget.height : 256);
		int num3 = Mathf.CeilToInt((float)num2 * avatarHeightScale);
		if ((bool)avatarWheelTexture && (avatarWheelTexture.width != num || avatarWheelTexture.height != num3))
		{
			avatarWheelTexture.Release();
			UnityEngine.Object.Destroy(avatarWheelTexture);
			avatarWheelTexture = null;
		}
		if (!avatarWheelTexture)
		{
			avatarWheelTexture = new RenderTexture(num, num3, 24, RenderTextureFormat.ARGB32)
			{
				name = "Expression Wheel Avatar",
				filterMode = FilterMode.Bilinear,
				wrapMode = TextureWrapMode.Clamp,
				hideFlags = HideFlags.DontSave
			};
		}
		if (!avatarWheelTexture.IsCreated())
		{
			avatarWheelTexture.Create();
		}
		Matrix4x4 projectionMatrix = avatarHomeProjection;
		float num4 = (float)num3 / (float)num2;
		float num5 = 1f - 1f / num4;
		Vector4 vector = avatarHomeProjection.GetRow(1) / num4;
		Vector4 vector2 = avatarHomeProjection.GetRow(3) * num5;
		projectionMatrix.SetRow(1, vector + vector2);
		avatarCamera.targetTexture = avatarWheelTexture;
		avatarCamera.projectionMatrix = projectionMatrix;
		avatarImage.texture = avatarWheelTexture;
	}

	private void AvatarImagePrepare()
	{
		avatarBottomMask.gameObject.SetActive(value: true);
		avatarBottomMask.transform.SetAsFirstSibling();
		avatarImage.transform.SetParent(avatarBottomMask.transform, worldPositionStays: true);
		avatarFade.enabled = true;
		Vector3 localScale = avatarImage.transform.localScale;
		Vector3 localScale2 = expressionUI.rectShrink.localScale;
		avatarWheelFullScale = new Vector3(localScale.x / Mathf.Max(0.001f, localScale2.x), localScale.y / Mathf.Max(0.001f, localScale2.y), localScale.z / Mathf.Max(0.001f, localScale2.z));
		avatarWheelHomeRotation = avatarImage.transform.localRotation;
		float num = (float)avatarWheelTexture.height / (float)(avatarHomeTarget ? avatarHomeTarget.height : 256);
		avatarImage.rectTransform.sizeDelta = new Vector2(avatarHomeSize.x, avatarHomeSize.y * num);
	}

	private void AvatarBottomMaskSetup()
	{
		GameObject gameObject = new GameObject("Avatar Bottom Fade", typeof(RectTransform), typeof(RectMask2D));
		avatarBottomMask = gameObject.GetComponent<RectMask2D>();
		avatarBottomMask.transform.SetParent(base.transform, worldPositionStays: false);
		avatarBottomMask.transform.SetAsFirstSibling();
		gameObject.SetActive(value: false);
	}

	private void AvatarBottomMaskUpdate()
	{
		RectTransform rectTransform = avatarImage.rectTransform;
		Vector3 position = rectTransform.position;
		rectTransform.GetWorldCorners(avatarCorners);
		Vector2 vector = base.transform.InverseTransformPoint(avatarCorners[0]);
		Vector2 vector2 = base.transform.InverseTransformPoint(avatarCorners[2]);
		float num = rectTransform.rect.height - avatarHomeSize.y;
		Vector3 vector3 = rectTransform.TransformVector(Vector3.up * num);
		float y = Mathf.Abs(base.transform.InverseTransformVector(vector3).y) + 2f;
		Vector2 vector4 = vector - Vector2.right * 2f;
		Vector2 sizeDelta = vector2 + new Vector2(2f, y) - vector4;
		RectTransform rectTransform2 = avatarBottomMask.rectTransform;
		rectTransform2.sizeDelta = sizeDelta;
		rectTransform2.pivot = new Vector2((0f - vector4.x) / sizeDelta.x, (0f - vector4.y) / sizeDelta.y);
		rectTransform2.localPosition = Vector3.zero;
		rectTransform.position = position;
		float num2 = Mathf.Abs(wheelCanvas.transform.InverseTransformVector(vector3).y);
		avatarBottomMask.softness = new Vector2Int(0, Mathf.RoundToInt(num2 * 2f));
	}

	private void AvatarHomeRestore()
	{
		if ((bool)avatarImage && (bool)avatarHomeParent && (bool)avatarBottomMask && !(avatarImage.transform.parent != avatarBottomMask.transform))
		{
			if ((bool)avatarCamera)
			{
				avatarCamera.targetTexture = avatarHomeTarget;
				avatarCamera.projectionMatrix = avatarHomeProjection;
			}
			avatarImage.texture = avatarHomeTexture;
			avatarImage.transform.SetParent(avatarHomeParent, worldPositionStays: false);
			avatarImage.transform.SetSiblingIndex(avatarHomeSibling);
			avatarImage.rectTransform.sizeDelta = avatarHomeSize;
			avatarImage.transform.localRotation = avatarHomeRotation;
			avatarImage.transform.localPosition = avatarHomePosition;
			avatarImage.transform.localScale = avatarHomeScale;
			if ((bool)avatarBodyBottom)
			{
				avatarBodyBottom.gameObject.SetActive(avatarHomeBodyVisible);
			}
			if ((bool)avatarFade)
			{
				avatarFade.CircleSet(Vector2.zero, 0f, 0f, 0f);
				avatarFade.enabled = false;
			}
			avatarBottomMask.gameObject.SetActive(value: false);
		}
	}

	private void AvatarMoveUpdate()
	{
		float num = ((currentState == State.Closed || currentState == State.Closing) ? 0f : 1f);
		float num2 = ((num == 0f) ? closingSpeed : 1f);
		avatarMoveSpring.speed = 10f * num2 / Mathf.Max(0.01f, avatarMoveTime);
		float num3 = SemiFunc.SpringFloatGet(avatarMoveSpring, num, deltaTime);
		if (num == 0f && Mathf.Abs(num3) < 5E-05f && Mathf.Abs(avatarMoveSpring.springVelocity) < 0.001f)
		{
			avatarMoveSpring.lastPosition = 0f;
			avatarMoveSpring.springVelocity = 0f;
			AvatarHomeRestore();
			return;
		}
		expressionUI.PlayerAvatarMenu.SetActive(value: true);
		if ((bool)avatarBodyBottom)
		{
			avatarBodyBottom.gameObject.SetActive(value: true);
		}
		avatarImage.transform.localRotation = avatarWheelHomeRotation;
		Vector3 localScale = expressionUI.rectShrink.localScale;
		Vector3 vector = Vector3.Scale(avatarWheelFullScale, localScale);
		float num4 = Mathf.Max(0.01f, wheelSizeMultiplier);
		Vector3 vector2 = avatarWheelFullScale * avatarWheelScale * num4;
		avatarImage.transform.localScale = Vector3.LerpUnclamped(vector, vector2, num3);
		float num5 = (avatarImage.rectTransform.sizeDelta.y - avatarHomeSize.y) * (1f - avatarImage.rectTransform.pivot.y);
		Vector3 vector3 = avatarImage.rectTransform.TransformVector(Vector2.up * num5);
		Vector3 vector4 = avatarHomeParent.TransformPoint(avatarHomePosition) - vector3;
		Rect rect = avatarImage.rectTransform.rect;
		Vector3 position = (avatarEyes.eyeLeft.position + avatarEyes.eyeRight.position) * 0.5f;
		Vector3 vector5 = avatarCamera.WorldToViewportPoint(position);
		Vector2 vector6 = new Vector2(rect.xMin + rect.width * vector5.x, rect.yMin + rect.height * vector5.y);
		Vector3 vector7 = avatarImage.rectTransform.TransformVector(vector6);
		Vector3 vector8 = wheelRoot.parent.TransformPoint(wheelHomePosition) - vector7;
		avatarImage.transform.position = Vector3.LerpUnclamped(vector4, vector8, num3);
		Vector3 vector9 = wheelRoot.TransformVector(Vector3.right * (wheelInnerRadius - 2f));
		float magnitude = avatarImage.rectTransform.InverseTransformVector(vector9).magnitude;
		float feather = Mathf.Max(1f, magnitude * 0.18f);
		avatarFade.CircleSet(vector6, magnitude, feather, num3);
		AvatarBottomMaskUpdate();
		cursor.transform.SetAsLastSibling();
	}

	private void AvatarLookUpdate()
	{
		if ((currentState == State.Opening || currentState == State.Open) && (bool)avatarEyes && (bool)avatarCamera)
		{
			Vector3 vector = avatarImage.rectTransform.InverseTransformPoint(cursor.transform.position);
			Rect rect = avatarImage.rectTransform.rect;
			float x = (vector.x - rect.xMin) / rect.width;
			float y = (vector.y - rect.yMin) / rect.height;
			Vector3 vector2 = (avatarEyes.eyeLeft.position + avatarEyes.eyeRight.position) * 0.5f;
			float num = Vector3.Dot(vector2 - avatarCamera.transform.position, avatarCamera.transform.forward);
			Vector3 vector3 = avatarCamera.ViewportToWorldPoint(new Vector3(x, y, Mathf.Max(0.1f, num - 0.3f)));
			Vector3 vector4 = vector2 - avatarCamera.transform.forward * 5f;
			float t = CursorAttentionGet();
			Vector3 position = Vector3.Lerp(vector4, vector3, t);
			avatarEyes.OverrideDisableMenuLookAt();
			avatarEyes.OverrideForce(position, 0.1f, base.gameObject);
		}
	}

	private void AvatarLookReset()
	{
		if ((bool)avatarEyes)
		{
			avatarEyes.OverrideRelease(base.gameObject);
		}
	}

	private float CursorAttentionGet()
	{
		if (wheelInputMode != InputModes.Gamepad)
		{
			return 1f;
		}
		float magnitude = cursor.rectTransform.anchoredPosition.magnitude;
		float num = Mathf.Max(1f, wheelInnerRadius * 0.6f);
		float t = Mathf.Clamp01(magnitude / num);
		return Mathf.SmoothStep(0f, 1f, t);
	}

	private void PortraitsUpdate()
	{
		expressionPortraits.Tick();
		foreach (WheelItem wheelItem in wheelItems)
		{
			Texture texture = expressionPortraits.Get(wheelItem.expressionIndex);
			wheelItem.portrait.PortraitSet(texture);
			wheelItem.portrait.enabled = texture;
		}
	}
}
