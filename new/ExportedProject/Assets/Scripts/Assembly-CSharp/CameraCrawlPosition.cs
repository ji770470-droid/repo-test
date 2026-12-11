using UnityEngine;

public class CameraCrawlPosition : MonoBehaviour
{
	public static CameraCrawlPosition instance;

	public CameraCrouchPosition CrouchPosition;

	[Space]
	public float Position;

	public float PositionSpeed;

	public AnimationCurve AnimationCurve;

	private float Lerp;

	[Space]
	public Sound IntroSound;

	[Space]
	public Sound OutroSound;

	[HideInInspector]
	public bool Active;

	private bool ActivePrev;

	private PlayerController Player;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Start()
	{
		Player = PlayerController.instance;
	}

	private void Update()
	{
		if (Player.Crawling || Player.Sliding)
		{
			Active = true;
		}
		else
		{
			Active = false;
		}
		if (Active != ActivePrev)
		{
			if ((bool)Player.playerAvatarScript && Player.playerAvatarScript.playerAvatarVisuals.showSelfOverrideTimer <= 0f)
			{
				if (Active)
				{
					Player.playerAvatarScript.CrouchToCrawl();
				}
				else
				{
					Player.playerAvatarScript.CrawlToCrouch();
				}
				GameDirector.instance.CameraShake.Shake(1f, 0.1f);
			}
			ActivePrev = Active;
		}
		float num = PositionSpeed;
		if (Player.Sliding)
		{
			num *= 2f;
		}
		if (Active)
		{
			Lerp += Time.deltaTime * num;
		}
		else
		{
			Lerp -= Time.deltaTime * num;
		}
		Lerp = Mathf.Clamp01(Lerp);
		float time = Lerp;
		if ((bool)Player.playerAvatarScript && Player.playerAvatarScript.localCamera.GetOverrideActive())
		{
			time = 0f;
		}
		base.transform.localPosition = new Vector3(0f, AnimationCurve.Evaluate(time) * Position, 0f);
	}
}
