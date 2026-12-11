using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingUI : MonoBehaviour
{
	public static LoadingUI instance;

	public Image fadeImage;

	public Image fadeBehindImage;

	[Space]
	public TextMeshProUGUI levelNumberText;

	public TextMeshProUGUI levelNameText;

	[Space]
	public Image loadingGraphic01;

	public Image loadingGraphic02;

	public Image loadingGraphic03;

	private Animator animator;

	internal bool levelAnimationStarted;

	internal bool levelAnimationCompleted;

	internal bool debugDisableLevelAnimation;

	[Space]
	public Sound soundTurn;

	public Sound soundRevUp;

	public Sound soundCrash;

	public Sound soundtextLevel;

	public Sound soundtextName;

	[Space]
	public RectTransform stuckTransform;

	public TextMeshProUGUI stuckText;

	public LocalizedAsset loadingStuckLocalized;

	public LocalizedAsset shopLocalized;

	public LocalizedAsset levelLocalized;

	public LocalizedAsset gameOverLocalized;

	public Vector2 stuckPositionStart;

	public Vector2 stuckPositionEnd;

	public AnimationCurve stuckCurve;

	public AnimationCurve stuckCurveOutro;

	private float stuckLerp;

	internal bool stuckActive;

	private SpringFloat stuckTextSpring = new SpringFloat
	{
		damping = 0.4f,
		speed = 30f,
		lastPosition = 1f
	};

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		StuckReset();
		stuckTransform.SetAsLastSibling();
		fadeBehindImage.gameObject.SetActive(value: false);
		animator = GetComponent<Animator>();
		animator.enabled = false;
		animator.keepAnimatorStateOnDisable = true;
		if ((bool)RunManager.instance)
		{
			fadeImage.color = RunManager.instance.loadingFadeColor;
			animator.Play("Idle", 0, RunManager.instance.loadingAnimationTime);
		}
		InputGlyphs.OnGlyphsChanged += StuckTextGlyphsChanged;
	}

	private void OnDestroy()
	{
		InputGlyphs.OnGlyphsChanged -= StuckTextGlyphsChanged;
	}

	private void Start()
	{
		if ((bool)RunManager.instance)
		{
			animator.Update(0f);
		}
		StuckTextRefresh();
		StuckReset();
	}

	private void StuckUpdate()
	{
		stuckActive = (bool)NetworkManager.instance && NetworkManager.instance.StuckInLoading();
		float num = Mathf.Min(Time.deltaTime, 1f / 30f);
		if (stuckActive)
		{
			stuckLerp += 2f * num;
			stuckLerp = Mathf.Clamp01(stuckLerp);
			stuckTransform.anchoredPosition = Vector2.LerpUnclamped(stuckPositionStart, stuckPositionEnd, stuckCurve.Evaluate(stuckLerp));
		}
		else
		{
			stuckLerp -= 2f * num;
			stuckLerp = Mathf.Clamp01(stuckLerp);
			stuckTransform.anchoredPosition = Vector2.LerpUnclamped(stuckPositionStart, stuckPositionEnd, stuckCurveOutro.Evaluate(stuckLerp));
		}
		bool flag = stuckLerp > 0f;
		if (stuckTransform.gameObject.activeSelf != flag)
		{
			stuckTransform.gameObject.SetActive(flag);
		}
		float num2 = SemiFunc.SpringFloatGet(stuckTextSpring, 1f);
		stuckText.rectTransform.localScale = new Vector3(num2, num2, 1f);
	}

	private void LateUpdate()
	{
		if (RunManager.instance.skipLoadingUI)
		{
			StuckUpdate();
			return;
		}
		float num = Time.deltaTime;
		if (!levelAnimationStarted)
		{
			num = Mathf.Min(num, 0.01f);
		}
		animator.Update(num);
		if (GameDirector.instance.currentState == GameDirector.gameState.Load || GameDirector.instance.currentState == GameDirector.gameState.End || GameDirector.instance.currentState == GameDirector.gameState.EndWait || (GameDirector.instance.currentState == GameDirector.gameState.Start && !levelAnimationCompleted))
		{
			if (fadeImage.color != Color.clear)
			{
				fadeImage.color = Color.Lerp(fadeImage.color, Color.clear, 5f * num);
			}
		}
		else if (fadeImage.color != Color.black)
		{
			fadeImage.color = Color.Lerp(fadeImage.color, Color.black, 20f * num);
		}
		RunManager.instance.loadingFadeColor = fadeImage.color;
		RunManager.instance.loadingAnimationTime = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
		if (GameDirector.instance.PlayerList.Count > 0)
		{
			bool flag = true;
			foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
			{
				if (!player.levelAnimationCompleted)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				levelAnimationCompleted = true;
			}
		}
		StuckUpdate();
	}

	private void StuckReset()
	{
		stuckActive = false;
		stuckLerp = 0f;
		stuckTransform.anchoredPosition = stuckPositionStart;
		stuckTransform.gameObject.SetActive(value: false);
	}

	private void StuckTextRefresh()
	{
		string text = loadingStuckLocalized?.GetLocalizedString() ?? "Press [back] to exit to main menu";
		stuckText.text = "<color=white>" + SemiFunc.InputDisplayReplaceTags(text, "<color=#FF8500><u><b>", "</b></u></color>") + "</color>";
	}

	private void StuckTextGlyphsChanged()
	{
		StuckTextRefresh();
		if (stuckActive)
		{
			stuckTextSpring.springVelocity = 6f;
		}
	}

	public void StopLoading()
	{
		RunManager.instance.loadingFadeColor = Color.black;
		RunManager.instance.skipLoadingUI = false;
		StuckReset();
		base.gameObject.SetActive(value: false);
	}

	public void StartLoading()
	{
		levelAnimationStarted = false;
		StuckReset();
		base.gameObject.SetActive(value: true);
		fadeImage.color = RunManager.instance.loadingFadeColor;
		animator.Play("Idle", 0, RunManager.instance.loadingAnimationTime);
		animator.Update(0f);
	}

	public void LevelAnimationStart()
	{
		levelAnimationStarted = true;
		if (!RunManager.instance.skipLoadingUI)
		{
			Level level = LevelGenerator.Instance.Level;
			if (SemiFunc.RunIsLevel(level) || SemiFunc.IsLevelShop(level) || SemiFunc.IsLevelArena(level))
			{
				if (!debugDisableLevelAnimation)
				{
					loadingGraphic01.sprite = level.LoadingGraphic01.Prefab;
					if (!loadingGraphic01.sprite)
					{
						loadingGraphic01.color = Color.clear;
					}
					loadingGraphic02.sprite = level.LoadingGraphic02.Prefab;
					if (!loadingGraphic02.sprite)
					{
						loadingGraphic02.color = Color.clear;
					}
					loadingGraphic03.sprite = level.LoadingGraphic03.Prefab;
					if (!loadingGraphic03.sprite)
					{
						loadingGraphic03.color = Color.clear;
					}
					if (SemiFunc.IsLevelShop(level))
					{
						levelNumberText.text = shopLocalized?.GetLocalizedString() ?? "Shop";
					}
					else if (SemiFunc.IsLevelArena(level))
					{
						levelNumberText.text = gameOverLocalized?.GetLocalizedString() ?? "Game Over";
						levelNumberText.color = Color.red;
					}
					else
					{
						object[] parameters = new object[1]
						{
							new
							{
								number = RunManager.instance.levelsCompleted + 1
							}
						};
						levelNumberText.text = levelLocalized?.GetLocalizedString(parameters) ?? $"Level {RunManager.instance.levelsCompleted + 1}";
					}
					levelNameText.text = level.NarrativeNameLocalized?.GetLocalizedString() ?? level.NarrativeName;
					animator.SetTrigger("Level");
					return;
				}
				LevelAnimationComplete();
			}
		}
		levelAnimationCompleted = true;
	}

	public void LevelAnimationComplete()
	{
		PlayerController.instance.playerAvatarScript.LoadingLevelAnimationCompleted();
	}

	public void PlayTurn()
	{
		soundTurn.Play(base.transform.position);
	}

	public void PlayRevUp()
	{
		soundRevUp.Play(base.transform.position);
	}

	public void PlayCrash()
	{
		soundCrash.Play(base.transform.position);
	}

	public void PlayTextLevel()
	{
		soundtextLevel.Play(base.transform.position);
	}

	public void PlayTextName()
	{
		soundtextName.Play(base.transform.position);
	}
}
