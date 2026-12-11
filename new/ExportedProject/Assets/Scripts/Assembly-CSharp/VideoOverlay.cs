using UnityEngine;
using UnityEngine.UI;

public class VideoOverlay : MonoBehaviour
{
	public static VideoOverlay Instance;

	public RawImage RawImage;

	[Space]
	public AnimationCurve IntroCurve;

	public float IntroSpeed;

	private float IntroLerp;

	[Space]
	public float IdleAlpha;

	public float IdleCooldownMin;

	public float IdleCooldownMax;

	private float IdleCooldown;

	public float IdleTimeMin;

	public float IdleTimeMax;

	private float IdleTimer = 0.1f;

	private float OverrideTimer;

	private float OverrideAmount;

	private float OverrideSpeed;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
	}

	public void Override(float time, float amount, float speed)
	{
		OverrideTimer = time;
		OverrideAmount = amount;
		OverrideSpeed = speed;
	}

	private void Update()
	{
		if (GameDirector.instance.currentState == GameDirector.gameState.Result)
		{
			RawImage.color = Color.Lerp(RawImage.color, new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, 5), 5f * Time.deltaTime);
			return;
		}
		if (GameDirector.instance.currentState == GameDirector.gameState.Load || GameDirector.instance.currentState == GameDirector.gameState.End || GameDirector.instance.currentState == GameDirector.gameState.EndWait)
		{
			byte b2 = 5;
			if (((Color32)RawImage.color).a != b2)
			{
				RawImage.color = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, b2);
			}
			return;
		}
		if ((GameDirector.instance.currentState == GameDirector.gameState.Start && LoadingUI.instance.levelAnimationCompleted) || GameDirector.instance.currentState == GameDirector.gameState.Outro)
		{
			byte b3 = 50;
			if (((Color32)RawImage.color).a != b3)
			{
				RawImage.color = Color.Lerp(RawImage.color, new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, b3), Time.deltaTime * 20f);
			}
			return;
		}
		if (IntroLerp < 1f)
		{
			IntroLerp += Time.deltaTime * 0.5f;
			float num = IntroCurve.Evaluate(IntroLerp);
			byte b4 = (byte)(5f * num);
			if (((Color32)RawImage.color).a != b4)
			{
				RawImage.color = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, b4);
			}
			return;
		}
		if (OverrideTimer > 0f)
		{
			OverrideTimer -= Time.deltaTime;
			byte b5 = (byte)(255f * OverrideAmount);
			if (((Color32)RawImage.color).a != b5)
			{
				RawImage.color = Color.Lerp(RawImage.color, new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, b5), Time.deltaTime * OverrideSpeed);
			}
			return;
		}
		float num2 = 0f;
		if (IdleTimer > 0f)
		{
			IdleTimer -= Time.deltaTime;
			num2 = IdleAlpha;
			if (!GraphicsManager.instance.glitchLoop || (bool)VideoGreenScreen.instance)
			{
				num2 = 0f;
			}
			if (IdleTimer <= 0f)
			{
				IdleCooldown = Random.Range(IdleCooldownMin, IdleCooldownMax);
			}
		}
		else if (IdleCooldown > 0f)
		{
			IdleCooldown -= Time.deltaTime;
		}
		else
		{
			IdleTimer = Random.Range(IdleTimeMin, IdleTimeMax);
		}
		byte b6 = (byte)(100f * num2);
		if (((Color32)RawImage.color).a != b6)
		{
			RawImage.color = Color.Lerp(RawImage.color, new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, b6), Time.deltaTime * 1f);
		}
	}
}
