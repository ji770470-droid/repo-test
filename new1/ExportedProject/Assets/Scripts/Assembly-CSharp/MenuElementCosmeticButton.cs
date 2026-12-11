using System;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

public class MenuElementCosmeticButton : MonoBehaviour
{
	internal MenuElementCosmeticSection cosmeticSection;

	internal CosmeticAsset cosmeticAsset;

	private int cosmeticIndex = -1;

	public Image iconImage;

	private Shadow iconImageShadow;

	private TextMeshProUGUI iconText;

	internal MenuButton menuButton;

	private bool wasHovering;

	private bool wasHoveringNoCooldown;

	private bool wasEquipped;

	private bool hasBeenEquipped;

	internal bool firstUpdate = true;

	public Sprite iconLocked;

	public Sprite iconNew;

	public MenuButton tintableButton;

	public Image tintableBg;

	public RectTransform tintableShakeTransform;

	private SemiUI tintableSemiUI;

	public RawImage bgBorder;

	public RawImage bgMain;

	public Material materialMain;

	public Material materialHighlight;

	private Color32 bgColorMain = new Color32(0, 0, 0, byte.MaxValue);

	private Color32 bgColorSelected = new Color32(0, 0, 0, 175);

	private SemiUI semiUI;

	public AnimationCurve borderAnimationCurve;

	private float borderColorLerp = 1f;

	private Color borderColorOld;

	private Color borderColorNew;

	public RawImage debugImage;

	private bool debugImageState;

	[Space]
	private float flashLerp = 1f;

	public RawImage bgFlash;

	public AnimationCurve flashAnimationCurve;

	[Space]
	public ShakeAnimation shakeAnimationX;

	public ShakeAnimation shakeAnimationY;

	public ShakeAnimation shakeAnimationRotation;

	public RectTransform shakeTransform;

	[Space]
	public AnimationCurve sheenCurve;

	public RectTransform sheenTransform;

	public Image sheenMask;

	[Space]
	public AnimationCurve sheenCurveBg;

	public RectTransform sheenTransformBg;

	public Image sheenMaskBg;

	[Space]
	public ParticleSystem sheenParticle;

	private float sheenLerp = 1f;

	private float sheenBgLerp = 1f;

	private float sheenTimer;

	private float sheenBgTimer;

	[Space]
	public Sound soundClick;

	public Sound soundHover;

	public Sound soundReveal;

	internal bool _iconRequested = true;

	private AsyncOperationHandle<Sprite> _iconHandle;

	private bool _iconHandleValid;

	private bool iconLoading;

	private Sprite generatedIcon;

	private void Awake()
	{
		materialMain = iconImage.material;
		iconImageShadow = iconImage.GetComponent<Shadow>();
		cosmeticSection = GetComponentInParent<MenuElementCosmeticSection>();
		iconText = GetComponentInChildren<TextMeshProUGUI>();
		menuButton = GetComponentInChildren<MenuButton>();
		semiUI = GetComponentInChildren<SemiUI>();
		tintableSemiUI = tintableButton.GetComponentInChildren<SemiUI>();
	}

	private void Start()
	{
		if ((bool)cosmeticAsset)
		{
			cosmeticIndex = MetaManager.instance.cosmeticAssets.IndexOf(cosmeticAsset);
		}
		bool flag = cosmeticIndex != -1 && !MetaManager.instance.cosmeticUnlocks.Contains(cosmeticIndex);
		if (flag)
		{
			menuButton.disabled = true;
		}
		hasBeenEquipped = flag || cosmeticIndex == -1 || MetaManager.instance.cosmeticHistory.Contains(cosmeticIndex);
		if ((bool)cosmeticAsset && !cosmeticAsset.icon)
		{
			LoadIconAsync();
		}
		UpdateIcon(_initial: true);
	}

	private void OnEnable()
	{
		if ((bool)cosmeticAsset && !cosmeticAsset.icon)
		{
			LoadIconAsync();
		}
		else if (!firstUpdate)
		{
			UpdateIcon(_initial: true);
		}
	}

	private void Update()
	{
		bool flag = false;
		bool flag2 = IsEquipped();
		if (wasEquipped != flag2)
		{
			wasEquipped = flag2;
			if (!wasEquipped && !MetaManager.instance.cosmeticEquipped.Any((int x) => cosmeticSection.cosmeticIndexes.Contains(x)))
			{
				cosmeticSection.UpdateColorButton(null);
			}
			if (wasEquipped && !hasBeenEquipped)
			{
				DisableHighlight();
			}
			flag = true;
			if (!firstUpdate)
			{
				TriggerClickAnimations();
			}
		}
		bool flag3 = menuButton.hovering || tintableButton.hovering;
		if (flag3)
		{
			cosmeticSection.menuPageCosmetics.pendingHoveredCosmeticButton = this;
		}
		if (wasHoveringNoCooldown != flag3)
		{
			wasHoveringNoCooldown = flag3;
			if (wasHoveringNoCooldown && !DisableHighlight())
			{
				soundHover.Play(MenuManager.instance.soundPosition);
				semiUI.SemiUISpringShakeY(5f, 2f, 0.3f);
				tintableSemiUI.SemiUISpringShakeY(5f, 2f, 0.3f);
			}
			flag = true;
		}
		if (wasHovering != flag3 && (!flag3 || cosmeticSection.menuPageCosmetics.cosmeticHoverCooldown <= 0f))
		{
			wasHovering = flag3;
			if (wasHovering)
			{
				cosmeticSection.menuPageCosmetics.cosmeticHoverCooldown = 0.2f;
				if (!menuButton.disabled && !wasEquipped)
				{
					MetaManager.instance.cosmeticEquippedPreview = MetaManager.instance.cosmeticEquipped.ToList();
					MetaManager.instance.colorsEquippedPreview = MetaManager.instance.colorsEquipped.ToArray();
					if ((bool)this.cosmeticAsset)
					{
						MetaManager.instance.CosmeticEquip(this.cosmeticAsset, _isPreview: true);
						cosmeticSection.menuPageCosmetics.shouldSave = true;
					}
					else
					{
						foreach (int item in MetaManager.instance.cosmeticEquippedPreview.ToList())
						{
							if (item >= 0 && item < MetaManager.instance.cosmeticAssets.Count)
							{
								CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[item];
								if ((bool)cosmeticAsset && cosmeticSection.subCategory == cosmeticAsset.type)
								{
									MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: true, _resetColor: false);
									cosmeticSection.menuPageCosmetics.shouldSave = true;
								}
							}
						}
					}
					MetaManager.instance.CosmeticPreviewSet(_state: true);
				}
				else
				{
					MetaManager.instance.CosmeticPreviewSet(_state: false);
				}
				MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
				if (MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
				{
					cosmeticSection.menuPageCosmetics.SetGrabberActive(cosmeticSection.menuPageCosmetics.selectedSubCategory == SemiFunc.CosmeticType.GrabberMesh || cosmeticSection.subCategory == SemiFunc.CosmeticType.GrabberMesh);
				}
				flag = true;
			}
		}
		if (flag)
		{
			UpdateIcon();
		}
		SheenLogic();
		ShakeLogic();
		DebugLogic();
		if (flashLerp < 1f)
		{
			flashLerp += 3f * Time.deltaTime;
			flashLerp = Mathf.Clamp01(flashLerp);
			bgFlash.color = new Color(bgFlash.color.r, bgFlash.color.g, bgFlash.color.b, Mathf.Lerp(0.75f, 0f, flashAnimationCurve.Evaluate(flashLerp)));
			if (flashLerp >= 1f)
			{
				bgFlash.gameObject.SetActive(value: false);
			}
		}
		if (borderColorLerp < 1f)
		{
			borderColorLerp += 5f * Time.deltaTime;
			borderColorLerp = Mathf.Clamp01(borderColorLerp);
			bgBorder.color = Color.Lerp(borderColorOld, borderColorNew, borderAnimationCurve.Evaluate(borderColorLerp));
		}
		firstUpdate = false;
	}

	private void OnDisable()
	{
		ForceDisableHover();
	}

	private void OnDestroy()
	{
		ForceDisableHover();
		Sprite sprite = (cosmeticAsset ? cosmeticAsset.icon : null);
		if ((bool)generatedIcon && generatedIcon != sprite)
		{
			UnityEngine.Object.Destroy(generatedIcon.texture);
			UnityEngine.Object.Destroy(generatedIcon);
		}
		if (_iconHandleValid && (!sprite || _iconHandle.Result != sprite))
		{
			Addressables.Release(_iconHandle);
			_iconHandleValid = false;
		}
	}

	private void ForceDisableHover()
	{
		if ((bool)cosmeticSection && (bool)cosmeticSection.menuPageCosmetics && cosmeticSection.menuPageCosmetics.hoveredCosmeticButton == this)
		{
			cosmeticSection.menuPageCosmetics.hoveredCosmeticButton = null;
			MetaManager.instance.CosmeticPreviewSet(_state: false);
			MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		}
	}

	private void SetBorderColor(Color _color, bool _instant)
	{
		if (!(bgBorder.color == _color))
		{
			if (_instant)
			{
				borderColorLerp = 1f;
				borderColorOld = _color;
				borderColorNew = _color;
				bgBorder.color = _color;
			}
			else
			{
				borderColorOld = bgBorder.color;
				borderColorNew = _color;
				borderColorLerp = 0f;
			}
		}
	}

	private async void LoadIconAsync()
	{
		if (iconLoading || !cosmeticAsset || (bool)cosmeticAsset.icon)
		{
			return;
		}
		iconLoading = true;
		_iconRequested = true;
		try
		{
			await SemiIconMaker.LoadBakedIcon("Cosmetics", cosmeticAsset.name, this, (Sprite _sprite) =>
			{
				generatedIcon = _sprite;
			});
			if (!this)
			{
				return;
			}
			if (!generatedIcon && cosmeticAsset.iconRef != null && cosmeticAsset.iconRef.RuntimeKeyIsValid())
			{
				try
				{
					_iconHandle = Addressables.LoadAssetAsync<Sprite>(cosmeticAsset.iconRef);
					_iconHandleValid = true;
					Sprite icon = await _iconHandle.Task;
					if (!this)
					{
						return;
					}
					if (_iconHandle.Status == AsyncOperationStatus.Succeeded)
					{
						cosmeticAsset.icon = icon;
					}
				}
				catch (Exception ex)
				{
					Debug.LogWarning("could not load cosmetic icon... " + ex.Message);
				}
			}
			if (!this)
			{
				return;
			}
			if (!generatedIcon && !cosmeticAsset.icon)
			{
				generatedIcon = await cosmeticAsset.GenerateIconAsync(this);
			}
			if (!this)
			{
				if ((bool)generatedIcon)
				{
					UnityEngine.Object.Destroy(generatedIcon.texture);
					UnityEngine.Object.Destroy(generatedIcon);
				}
			}
			else
			{
				if ((bool)generatedIcon)
				{
					cosmeticAsset.icon = generatedIcon;
				}
				UpdateIcon(_initial: true);
			}
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
		}
		finally
		{
			iconLoading = false;
			_iconRequested = false;
		}
	}

	private void UpdateIcon(bool _initial = false)
	{
		iconText.text = "";
		iconImage.material = materialMain;
		iconImageShadow.enabled = true;
		if (menuButton.disabled)
		{
			bgMain.color = bgColorMain;
			if ((bool)cosmeticAsset)
			{
				Color rarityColor = cosmeticAsset.GetRarityColor();
				Color color = rarityColor * 0.15f;
				color.a = rarityColor.a;
				SetBorderColor(color, _instant: true);
			}
			iconImage.color = bgBorder.color;
			iconImage.sprite = iconLocked;
			iconImage.gameObject.SetActive(value: true);
			tintableButton.gameObject.SetActive(value: false);
			return;
		}
		CosmeticTypeAsset cosmeticTypeAsset = null;
		if ((bool)cosmeticAsset)
		{
			iconImage.color = new Color(255f, 255f, 255f, 255f);
			iconImage.sprite = cosmeticAsset.icon;
			if ((bool)iconImage.sprite && (bool)iconImage.sprite.texture)
			{
				iconImage.sprite.texture.filterMode = FilterMode.Point;
			}
		}
		else
		{
			cosmeticTypeAsset = MetaManager.instance.cosmeticTypeAssets.FirstOrDefault((CosmeticTypeAsset x) => x.type == cosmeticSection.subCategory);
			if ((bool)cosmeticTypeAsset && (bool)cosmeticTypeAsset.defaultIcon)
			{
				iconImage.sprite = cosmeticTypeAsset.defaultIcon;
				iconImage.color = Color.white;
			}
			else
			{
				iconImage.color = Color.red;
			}
		}
		if (!hasBeenEquipped)
		{
			bgMain.color = Color.red;
			iconImage.color = Color.white;
			SetBorderColor(Color.white, _instant: true);
			iconImage.material = materialHighlight;
			iconImageShadow.enabled = true;
		}
		else if (IsEquipped())
		{
			bgMain.color = bgColorSelected;
			if ((bool)cosmeticAsset)
			{
				SetBorderColor(cosmeticAsset.GetRarityColor(), _initial);
			}
			else
			{
				SetBorderColor(iconImage.color, _initial);
			}
		}
		else if (wasHoveringNoCooldown)
		{
			bgMain.color = bgColorMain;
			if ((bool)cosmeticAsset)
			{
				Color rarityColor2 = cosmeticAsset.GetRarityColor();
				Color color2 = rarityColor2 * 0.65f;
				color2.a = rarityColor2.a;
				SetBorderColor(color2, _initial);
			}
			else
			{
				Color color3 = iconImage.color * 0.65f;
				color3.a = iconImage.color.a;
				SetBorderColor(color3, _initial);
				if (!cosmeticTypeAsset || !cosmeticTypeAsset.defaultIcon)
				{
					iconImage.color = color3;
				}
			}
		}
		else
		{
			bgMain.color = bgColorMain;
			if ((bool)cosmeticAsset)
			{
				Color rarityColor3 = cosmeticAsset.GetRarityColor();
				Color color4 = rarityColor3 * 0.3f;
				color4.a = rarityColor3.a;
				SetBorderColor(color4, _initial);
			}
			else
			{
				Color color5 = iconImage.color * 0.3f;
				color5.a = iconImage.color.a;
				SetBorderColor(color5, _initial);
				if (!cosmeticTypeAsset || !cosmeticTypeAsset.defaultIcon)
				{
					iconImage.color = color5;
				}
			}
		}
		sheenMask.sprite = iconImage.sprite;
		if ((bool)iconImage.sprite)
		{
			iconImage.gameObject.SetActive(value: true);
		}
		else
		{
			iconImage.gameObject.SetActive(value: false);
			if ((bool)cosmeticAsset && !_iconRequested)
			{
				iconText.text = cosmeticAsset.assetName;
			}
		}
		if (hasBeenEquipped)
		{
			Color color6 = borderColorNew * 0.5f;
			color6.a = borderColorNew.a;
			tintableBg.color = color6;
			if ((bool)cosmeticAsset)
			{
				tintableButton.gameObject.SetActive(cosmeticAsset.tintable);
				return;
			}
			bool active = false;
			PlayerCosmetics.CosmeticParent cosmeticParent = PlayerAvatar.instance.playerCosmetics.cosmeticParents.FirstOrDefault((PlayerCosmetics.CosmeticParent x) => x.cosmeticType == cosmeticSection.subCategory);
			if (cosmeticParent != null)
			{
				foreach (Transform baseMesh in cosmeticParent.baseMeshes)
				{
					PlayerMaterial playerMaterial = baseMesh?.GetComponent<PlayerMaterial>();
					if ((bool)playerMaterial && playerMaterial.tintable)
					{
						active = true;
						break;
					}
				}
			}
			tintableButton.gameObject.SetActive(active);
		}
		else
		{
			tintableButton.gameObject.SetActive(value: false);
		}
	}

	private bool DisableHighlight()
	{
		if (hasBeenEquipped)
		{
			return false;
		}
		MetaManager.instance.CosmeticHistoryAdd(cosmeticAsset);
		hasBeenEquipped = true;
		if (!firstUpdate)
		{
			soundReveal.Play(MenuManager.instance.soundPosition);
			semiUI.SemiUISpringScale(0.5f, 2f, 0.4f);
			tintableSemiUI.SemiUISpringScale(0.5f, 2f, 0.4f);
			bgFlash.gameObject.SetActive(value: true);
			flashLerp = 0f;
			SheenSet(0.1f, 0.05f);
		}
		cosmeticSection.UpdateHighlight();
		MenuElementButtonCosmeticCategory[] componentsInChildren = cosmeticSection.menuPageCosmetics.categoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>();
		foreach (MenuElementButtonCosmeticCategory menuElementButtonCosmeticCategory in componentsInChildren)
		{
			if (menuElementButtonCosmeticCategory.category == cosmeticSection.menuPageCosmetics.selectedCategory)
			{
				menuElementButtonCosmeticCategory.UpdateHighlight();
				break;
			}
		}
		componentsInChildren = cosmeticSection.menuPageCosmetics.subCategoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>();
		foreach (MenuElementButtonCosmeticCategory menuElementButtonCosmeticCategory2 in componentsInChildren)
		{
			if (menuElementButtonCosmeticCategory2.subCategory == cosmeticAsset.type)
			{
				menuElementButtonCosmeticCategory2.UpdateHighlight();
				break;
			}
		}
		if (SemiFunc.IsMainMenu())
		{
			MenuPageMain.instance.UpdateHighlight();
		}
		else if (SemiFunc.RunIsLobbyMenu())
		{
			MenuPageLobby.instance.UpdateHighlight();
		}
		return true;
	}

	private bool IsEquipped()
	{
		if (cosmeticIndex == -1)
		{
			return !MetaManager.instance.cosmeticEquipped.Any((int x) => cosmeticSection.cosmeticIndexes.Contains(x));
		}
		return MetaManager.instance.cosmeticEquipped.Contains(cosmeticIndex);
	}

	private bool IsPreviewing()
	{
		if (cosmeticIndex == -1)
		{
			return !MetaManager.instance.cosmeticEquippedPreview.Any((int x) => cosmeticSection.cosmeticIndexes.Contains(x));
		}
		return MetaManager.instance.cosmeticEquippedPreview.Contains(cosmeticIndex);
	}

	private void TriggerClickAnimations()
	{
		semiUI.SemiUISpringScale(-0.3f, 2f, 0.3f);
		tintableSemiUI.SemiUISpringScale(-0.3f, 2f, 0.3f);
		shakeAnimationX.Set(2f, 3f);
		shakeAnimationY.Set(2f, 3f);
		shakeAnimationRotation.Set(2f, 2f);
	}

	public void ToggleCosmetic()
	{
		if (MenuManager.instance.currentMenuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		SemiFunc.GamepadRumbleThockBigButton();
		soundClick.Play(MenuManager.instance.soundPosition);
		TriggerClickAnimations();
		bool flag = false;
		if ((bool)this.cosmeticAsset)
		{
			if (IsEquipped())
			{
				MetaManager.instance.CosmeticUnequip(this.cosmeticAsset, _isPreview: false, _resetColor: false);
			}
			else
			{
				MetaManager.instance.CosmeticEquip(this.cosmeticAsset, _isPreview: false);
				flag = true;
				DisableHighlight();
			}
			cosmeticSection.menuPageCosmetics.shouldSave = true;
		}
		else
		{
			for (int i = 0; i < MetaManager.instance.cosmeticAssets.Count; i++)
			{
				if (MetaManager.instance.cosmeticEquipped.Contains(i))
				{
					CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[i];
					if ((bool)cosmeticAsset && cosmeticSection.subCategory == cosmeticAsset.type)
					{
						MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: false, _resetColor: false);
						cosmeticSection.menuPageCosmetics.shouldSave = true;
					}
				}
			}
		}
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		cosmeticSection.UpdateColorButton(flag ? this.cosmeticAsset : null);
		UpdateIcon();
	}

	public void ChangeColorButton()
	{
		if (MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
		{
			if (!IsEquipped())
			{
				ToggleCosmetic();
			}
			else
			{
				SemiFunc.GamepadRumbleThockBigButton();
				soundClick.Play(MenuManager.instance.soundPosition);
				TriggerClickAnimations();
			}
			MenuManager.instance.PageOpenOnTop(MenuPageIndex.Color).GetComponent<MenuPageColor>().colorKey = (int)cosmeticSection.subCategory;
			cosmeticSection.menuPageCosmetics.HideAvatarControls(_state: true);
		}
	}

	private void DebugLogic()
	{
		if (!Application.isEditor || !cosmeticAsset)
		{
			return;
		}
		if (Input.GetKey(KeyCode.LeftControl))
		{
			if (!debugImageState)
			{
				float amount = UnityEngine.Random.Range(4.5f, 5.5f);
				float frequency = UnityEngine.Random.Range(1.5f, 2.5f);
				float time = UnityEngine.Random.Range(0.35f, 0.25f);
				semiUI.SemiUISpringShakeY(amount, frequency, time);
				tintableSemiUI.SemiUISpringShakeY(amount, frequency, time);
				Color statusColor = cosmeticAsset.GetStatusColor();
				debugImage.color = new Color(statusColor.r, statusColor.g, statusColor.b, 0.25f);
				debugImage.gameObject.SetActive(value: true);
				debugImageState = true;
			}
		}
		else if (debugImageState)
		{
			float amount2 = UnityEngine.Random.Range(4.5f, 5.5f);
			float frequency2 = UnityEngine.Random.Range(1.5f, 2.5f);
			float time2 = UnityEngine.Random.Range(0.35f, 0.25f);
			semiUI.SemiUISpringShakeY(amount2, frequency2, time2);
			tintableSemiUI.SemiUISpringShakeY(amount2, frequency2, time2);
			debugImage.gameObject.SetActive(value: false);
			debugImageState = false;
		}
	}

	private void ShakeLogic()
	{
		bool num = shakeAnimationX.lerp < 1f || shakeAnimationY.lerp < 1f;
		bool flag = shakeAnimationRotation.lerp < 1f;
		shakeAnimationX.UpdateShake();
		shakeAnimationY.UpdateShake();
		shakeAnimationRotation.UpdateShake();
		if (num)
		{
			shakeTransform.localPosition = new Vector2(shakeAnimationX.Get(), shakeAnimationY.Get());
			tintableShakeTransform.localPosition = shakeTransform.localPosition;
		}
		if (flag)
		{
			shakeTransform.localEulerAngles = new Vector3(0f, 0f, shakeAnimationRotation.Get());
			tintableShakeTransform.localEulerAngles = shakeTransform.localEulerAngles;
		}
	}

	private void SheenSet(float _time, float _timeBg)
	{
		sheenMask.gameObject.SetActive(value: true);
		sheenTimer = _time;
		sheenMaskBg.gameObject.SetActive(value: true);
		sheenParticle.gameObject.SetActive(value: true);
		sheenBgTimer = _timeBg;
	}

	private void SheenLogic()
	{
		if (sheenTimer > 0f)
		{
			sheenTimer -= Time.deltaTime;
			if (sheenTimer <= 0f)
			{
				sheenLerp = 0f;
			}
		}
		if (sheenBgTimer > 0f)
		{
			sheenBgTimer -= Time.deltaTime;
			if (sheenBgTimer <= 0f)
			{
				shakeAnimationX.Set(0.5f, 1f);
				shakeAnimationY.Set(0.5f, 1f);
				shakeAnimationRotation.Set(5f, 1f);
				sheenBgLerp = 0f;
				sheenParticle.Play();
			}
		}
		if (sheenLerp < 1f)
		{
			sheenLerp += 1f * Time.deltaTime;
			sheenTransform.localPosition = Vector2.Lerp(new Vector2(-40f, 0f), new Vector2(40f, 0f), sheenCurve.Evaluate(sheenLerp));
			if (sheenLerp >= 1f)
			{
				sheenMask.gameObject.SetActive(value: false);
			}
		}
		if (sheenBgLerp < 1f)
		{
			sheenBgLerp += 1.5f * Time.deltaTime;
			sheenTransformBg.localPosition = Vector2.Lerp(new Vector2(-50f, 0f), new Vector2(50f, 0f), sheenCurveBg.Evaluate(sheenBgLerp));
			if (sheenBgLerp >= 1f)
			{
				sheenMaskBg.gameObject.SetActive(value: false);
			}
		}
		if (!sheenParticle.isPlaying && sheenParticle.gameObject.activeSelf)
		{
			sheenParticle.gameObject.SetActive(value: false);
		}
	}

	private void OnGUI()
	{
		if (!Application.isEditor || !cosmeticAsset || !wasHoveringNoCooldown || !Input.GetKey(KeyCode.LeftControl))
		{
			return;
		}
		Vector2 vector = Input.mousePosition;
		vector.y = (float)Screen.height - vector.y;
		string text = cosmeticAsset.status.ToString();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(text[0]);
		for (int i = 1; i < text.Length; i++)
		{
			if (char.IsUpper(text[i]))
			{
				stringBuilder.Append(" ");
			}
			stringBuilder.Append(text[i]);
		}
		text = stringBuilder.ToString();
		Color statusColor = cosmeticAsset.GetStatusColor();
		Vector2 vector2 = GUI.skin.label.CalcSize(new GUIContent(text));
		Vector2 vector3 = GUI.skin.label.CalcSize(new GUIContent(cosmeticAsset.name));
		float width = Mathf.Max(vector2.x, vector3.x) + 6f;
		float height = vector2.y + vector3.y + 6f;
		Rect position = new Rect(vector.x + 10f, vector.y + 10f, width, height);
		GUIStyle gUIStyle = new GUIStyle();
		gUIStyle.normal.background = Texture2D.whiteTexture;
		Color color = GUI.color;
		GUI.color = Color.Lerp(new Color(statusColor.r, statusColor.g, statusColor.b, 0.8f), new Color(0f, 0f, 0f, 0.8f), 0.9f);
		GUI.Box(position, GUIContent.none, gUIStyle);
		GUI.color = color;
		GUI.color = statusColor;
		GUI.Label(new Rect(position.x + 3f, position.y + 3f, vector2.x, vector2.y), text);
		GUI.color = color;
		GUI.Label(new Rect(position.x + 3f, position.y + 3f + vector2.y, vector3.x, vector3.y), cosmeticAsset.name);
	}
}
