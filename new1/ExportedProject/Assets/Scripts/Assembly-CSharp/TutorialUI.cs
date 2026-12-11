using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class TutorialUI : SemiUI
{
	public TextMeshProUGUI Text;

	public Transform progressBar;

	public AnimationCurve scaleInCurve;

	public static TutorialUI instance;

	private string messagePrev = "prev";

	private Color bigMessageColor = Color.white;

	private Color bigMessageFlashColor = Color.white;

	private float messageTimer;

	private float progressBarTarget;

	internal float progressBarCurrent;

	[HideInInspector]
	public float animationCurveEval;

	public VideoPlayer videoPlayer;

	public VideoClip staticVideo;

	public VideoClip nextVideo;

	private string nextText;

	private float bigVideoTimer = 5f;

	public Transform videoTransform;

	public RawImage videoImage;

	public TextMeshProUGUI dummyText;

	public TextMeshProUGUI dummyTextExclamation;

	public RectTransform dummyTextTransform;

	public RectTransform mainTextContainer;

	private float dummyTextAnimationEval;

	private float dummyTextTransformOffsetY;

	private const float DummyTextWaitTime = 30f;

	private float dummyTextTimer = 30f;

	private string currentDummyText;

	private float hideAllTimer;

	private bool scaleDown;

	public LocalizedAsset localizedTransitionText;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		uiText = Text;
		base.Start();
		instance = this;
		videoPlayer.clip = staticVideo;
		dummyTextTransform.gameObject.SetActive(value: false);
		dummyTextTimer = 30f;
		videoTransform.gameObject.SetActive(value: false);
		videoPlayer.gameObject.SetActive(value: false);
		base.transform.localScale = new Vector3(0f, 1f, 1f);
	}

	public void TutorialText(string message)
	{
		if (!(messageTimer > 0f))
		{
			messageTimer = 0.2f;
			if (!(message == messagePrev))
			{
				Text.text = message;
				Vector2 vector = SemiFunc.PreferredAutoscaledTextSize(Text, 400f, float.PositiveInfinity);
				mainTextContainer.sizeDelta = new Vector2(mainTextContainer.sizeDelta.x, Mathf.Max(vector.y, 42f));
				SemiUISpringShakeY(20f, 10f, 0.3f);
				SemiUISpringScale(0.4f, 5f, 0.2f);
				messagePrev = message;
			}
		}
	}

	public void SetPage(VideoClip video, string text, string dummyTextString, bool transition = true, bool isRightToLeft = false)
	{
		SemiUISpringShakeY(10f, 8f, 0.5f);
		dummyText.alignment = (isRightToLeft ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
		Text.alignment = (isRightToLeft ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
		dummyTextTimer = 30f;
		dummyTextAnimationEval = 0f;
		if (transition)
		{
			string text2 = localizedTransitionText?.GetLocalizedString() ?? "Good job!";
			Text.text = text2 + " <sprite name=creepycrying>";
			videoPlayer.clip = staticVideo;
			videoPlayer.gameObject.SetActive(value: true);
			videoPlayer.Play();
			videoTransform.transform.localScale = new Vector3(1f, 1f, 1f);
			videoImage.color = new Color(1f, 1f, 1f, 1f);
			bigVideoTimer = 7f;
			dummyTextTransform.gameObject.SetActive(value: false);
		}
		else
		{
			Text.text = text;
			videoPlayer.clip = video;
		}
		nextVideo = video;
		nextText = text;
		Vector2 vector = SemiFunc.PreferredAutoscaledTextSize(Text, 400f, float.PositiveInfinity);
		mainTextContainer.sizeDelta = new Vector2(mainTextContainer.sizeDelta.x, Mathf.Max(vector.y, 42f));
		currentDummyText = dummyTextString;
		dummyText.text = dummyTextString;
		vector = SemiFunc.PreferredAutoscaledTextSize(dummyText, 400f, float.PositiveInfinity);
		dummyTextTransform.sizeDelta = new Vector2(dummyTextTransform.sizeDelta.x, Mathf.Max(vector.y, 35f));
		StartCoroutine(SwitchPage());
	}

	public void SetTipPage(VideoClip video, string text, bool _scaleDown)
	{
		videoTransform.gameObject.SetActive(value: true);
		videoPlayer.gameObject.SetActive(value: true);
		videoPlayer.clip = video;
		Text.text = text;
		Vector2 vector = SemiFunc.PreferredAutoscaledTextSize(Text, 400f, float.PositiveInfinity);
		mainTextContainer.sizeDelta = new Vector2(mainTextContainer.sizeDelta.x, Mathf.Max(vector.y, 42f));
		videoPlayer.time = 0.0;
		videoPlayer.Play();
		videoTransform.transform.localScale = new Vector3(1f, 1f, 1f);
		videoImage.color = new Color(1f, 1f, 1f, 1f);
		bigVideoTimer = 6f;
		currentDummyText = "";
		dummyText.text = "";
		dummyTextTimer = 30f;
		dummyTextAnimationEval = 0f;
		dummyTextTransform.gameObject.SetActive(value: false);
		scaleDown = _scaleDown;
	}

	private IEnumerator SwitchPage()
	{
		yield return new WaitForSeconds(2f);
		if (videoPlayer.clip != nextVideo)
		{
			SemiUISpringShakeY(10f, 8f, 0.5f);
		}
		videoPlayer.clip = nextVideo;
		videoPlayer.gameObject.SetActive(value: true);
		videoPlayer.Play();
		Text.text = nextText;
		Vector2 vector = SemiFunc.PreferredAutoscaledTextSize(Text, 400f, float.PositiveInfinity);
		mainTextContainer.sizeDelta = new Vector2(mainTextContainer.sizeDelta.x, Mathf.Max(vector.y, 42f));
		dummyTextTransformOffsetY = (mainTextContainer.sizeDelta.y + dummyTextTransform.sizeDelta.y) / 2f;
	}

	protected override void Update()
	{
		base.Update();
		if (hideTimer > 0f && showTimer <= 0f)
		{
			if (hideAllTimer > 0f)
			{
				hideAllTimer -= Time.deltaTime;
				return;
			}
			dummyTextTransform.gameObject.SetActive(value: false);
			dummyTextTimer = 30f;
			videoTransform.gameObject.SetActive(value: false);
			videoPlayer.gameObject.SetActive(value: false);
			return;
		}
		float num = -20f;
		if (BatteryUI.instance.showTimer > 0f)
		{
			num += 20f;
		}
		if (Inventory.instance.InventorySpotsOccupied() > 0)
		{
			num += 15f;
		}
		if (ItemInfoUI.instance.messageTimer > 0f)
		{
			num += 20f;
		}
		num = Mathf.Max(0f, num);
		SemiUIScoot(new Vector2(0f, num));
		videoTransform.gameObject.SetActive(value: true);
		videoPlayer.gameObject.SetActive(value: true);
		hideAllTimer = 2f;
		if (dummyTextTimer <= 0f)
		{
			if (currentDummyText != "" && !dummyTextTransform.gameObject.activeSelf)
			{
				dummyTextTransform.gameObject.SetActive(value: true);
				dummyText.text = currentDummyText;
				dummyTextAnimationEval = 0f;
				bigVideoTimer = 1f;
			}
			if (dummyTextAnimationEval < 1f)
			{
				dummyTextAnimationEval += Time.deltaTime * 3f;
				dummyTextAnimationEval = Mathf.Clamp01(dummyTextAnimationEval);
				float t = scaleInCurve.Evaluate(dummyTextAnimationEval);
				dummyTextTransform.localPosition = new Vector3(dummyTextTransform.localPosition.x, Mathf.LerpUnclamped(0f, dummyTextTransformOffsetY, t), dummyTextTransform.localPosition.z);
			}
		}
		else
		{
			dummyTextTimer -= Time.deltaTime;
		}
		if (!SemiFunc.RunIsTutorial())
		{
			if (bigVideoTimer > 0f)
			{
				if (scaleDown)
				{
					bigVideoTimer -= Time.deltaTime;
				}
				float num2 = 1f;
				if (Math.Abs(videoTransform.transform.localScale.x - num2) > 0.001f || Math.Abs(videoTransform.transform.localScale.y - num2) > 0.001f || Math.Abs(videoTransform.transform.localScale.z - num2) > 0.001f)
				{
					videoTransform.transform.localScale = new Vector3(Mathf.Lerp(videoTransform.transform.localScale.x, num2, Time.deltaTime * 20f), Mathf.Lerp(videoTransform.transform.localScale.y, num2, Time.deltaTime * 20f), Mathf.Lerp(videoTransform.transform.localScale.z, num2, Time.deltaTime * 20f));
				}
				float num3 = 1f;
				if (Math.Abs(videoImage.color.a - num3) > 0.001f)
				{
					Color white = Color.white;
					white.a = Mathf.Lerp(videoImage.color.a, num3, Time.deltaTime * 20f);
					videoImage.color = white;
				}
			}
			else
			{
				float num4 = 0.7f;
				if (Math.Abs(videoTransform.transform.localScale.x - num4) > 0.001f || Math.Abs(videoTransform.transform.localScale.y - num4) > 0.001f || Math.Abs(videoTransform.transform.localScale.z - num4) > 0.001f)
				{
					videoTransform.transform.localScale = new Vector3(Mathf.Lerp(videoTransform.transform.localScale.x, num4, Time.deltaTime * 20f), Mathf.Lerp(videoTransform.transform.localScale.y, num4, Time.deltaTime * 20f), Mathf.Lerp(videoTransform.transform.localScale.z, num4, Time.deltaTime * 20f));
				}
				float num5 = 0.5f;
				if (Math.Abs(videoImage.color.a - num5) > 0.001f)
				{
					Color white2 = Color.white;
					white2.a = Mathf.Lerp(videoImage.color.a, num5, Time.deltaTime * 20f);
					videoImage.color = white2;
				}
			}
		}
		progressBarTarget = TutorialDirector.instance.tutorialProgress;
		animationCurveEval += Time.deltaTime * 3f;
		animationCurveEval = Mathf.Clamp(animationCurveEval, 0f, 1f);
		float y = scaleInCurve.Evaluate(animationCurveEval);
		base.transform.localScale = new Vector3(1f, y, 1f);
		progressBarCurrent = progressBar.localScale.x;
		progressBar.localScale = new Vector3(Mathf.Lerp(progressBar.localScale.x, progressBarTarget, Time.deltaTime * 20f), 1f, 1f);
		if (currentDummyText == "" || dummyTextTimer > 0f)
		{
			dummyTextTransform.gameObject.SetActive(value: false);
		}
	}
}
