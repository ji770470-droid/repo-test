using TMPro;
using UnityEngine;

public class WorldSpaceUITTS : WorldSpaceUIChild
{
	internal enum Source
	{
		PlayerVoice = 0,
		WorldText = 1
	}

	internal Source source;

	internal SemiWorldText worldText;

	internal float displayTimer;

	internal TextMeshProUGUI text;

	internal float wordTime;

	internal TTSVoice ttsVoice;

	internal Transform followTransform;

	internal PlayerAvatar playerAvatar;

	internal Vector3 offsetPosition;

	private float flashTimer = 0.1f;

	private Color textColor = Color.yellow;

	private Color textColorTarget = Color.white;

	private bool flashDone;

	public AnimationCurve curveIntro;

	private float curveLerp;

	internal Vector3 followPosition;

	private float alphaCheckTimer;

	private float textAlphaTarget;

	private float textAlpha;

	private Camera cameraMain;

	private void Awake()
	{
		text = GetComponent<TextMeshProUGUI>();
		text.OnPreRenderText += WrappedRowsOffset;
		text.color = new Color(textColor.r, textColor.g, textColor.b, 0f);
		cameraMain = Camera.main;
	}

	private void OnDestroy()
	{
		if ((bool)text)
		{
			text.OnPreRenderText -= WrappedRowsOffset;
		}
	}

	private void WrappedRowsOffset(TMP_TextInfo _textInfo)
	{
		if (source != Source.WorldText || !worldText || _textInfo.lineCount <= 1 || worldText.rowGrowth == SemiWorldText.RowGrowth.Middle)
		{
			return;
		}
		TMP_LineInfo tMP_LineInfo = _textInfo.lineInfo[0];
		TMP_LineInfo tMP_LineInfo2 = _textInfo.lineInfo[_textInfo.lineCount - 1];
		float num = Mathf.Max(0f, tMP_LineInfo.baseline - tMP_LineInfo2.baseline) * 0.5f;
		if (worldText.rowGrowth == SemiWorldText.RowGrowth.Downwards)
		{
			num = 0f - num;
		}
		for (int i = 0; i < _textInfo.meshInfo.Length; i++)
		{
			TMP_MeshInfo tMP_MeshInfo = _textInfo.meshInfo[i];
			for (int j = 0; j < tMP_MeshInfo.vertexCount; j++)
			{
				tMP_MeshInfo.vertices[j].y += num;
			}
		}
	}

	private bool SourceActive()
	{
		if (!followTransform)
		{
			return false;
		}
		if (source == Source.WorldText)
		{
			if ((bool)worldText && worldText.isActiveAndEnabled)
			{
				return displayTimer > 0f;
			}
			return false;
		}
		if ((bool)ttsVoice && ttsVoice.isSpeaking && (bool)playerAvatar)
		{
			if (playerAvatar.isDisabled)
			{
				return playerAvatar.playerDeathHead.spectated;
			}
			return true;
		}
		return false;
	}

	protected override void Update()
	{
		base.Update();
		if (alphaCheckTimer <= 0f)
		{
			textAlphaTarget = 1f;
			alphaCheckTimer = 0.1f;
			if (!SpectateCamera.instance || !SpectateCamera.instance.CheckState(SpectateCamera.State.Death))
			{
				float num = 5f;
				float num2 = 20f;
				float num3 = Vector3.Distance(cameraMain.transform.position, worldPosition);
				if (num3 > num)
				{
					num3 = Mathf.Clamp(num3, num, num2);
					textAlphaTarget = 1f - (num3 - num) / (num2 - num);
				}
				if ((bool)ttsVoice && ttsVoice.playerAvatar.voiceChat.lowPassLogicTTS.LowPass)
				{
					textAlphaTarget *= 0.5f;
				}
			}
		}
		else
		{
			alphaCheckTimer -= Time.deltaTime;
		}
		if (!SourceActive())
		{
			textAlphaTarget = 0f;
			if (textAlpha < 0.01f)
			{
				Object.Destroy(base.gameObject);
				return;
			}
		}
		textAlpha = Mathf.Lerp(textAlpha, textAlphaTarget, 30f * Time.deltaTime);
		if (source == Source.WorldText && displayTimer > 0f)
		{
			displayTimer = Mathf.Max(0f, displayTimer - Time.deltaTime);
		}
		if (!flashDone)
		{
			flashTimer -= Time.deltaTime;
			if (flashTimer <= 0f)
			{
				if (textColor != textColorTarget)
				{
					textColor = Color.Lerp(textColor, textColorTarget, 20f * Time.deltaTime);
				}
				else
				{
					flashDone = true;
				}
			}
		}
		text.color = new Color(textColor.r, textColor.g, textColor.b, textAlpha);
		if ((bool)followTransform)
		{
			followPosition = Vector3.Lerp(followPosition, followTransform.position + offsetPosition, 10f * Time.deltaTime);
		}
		worldPosition = followPosition + curveIntro.Evaluate(curveLerp) * Vector3.up * 0.025f;
		curveLerp += Time.deltaTime * 4f;
		curveLerp = Mathf.Clamp01(curveLerp);
		if (source == Source.PlayerVoice && (bool)ttsVoice && ttsVoice.currentWordTime != wordTime)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
