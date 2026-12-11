using UnityEngine;
using UnityEngine.UI;

public class CosmeticTokenUIElement : MonoBehaviour
{
	internal int index;

	internal SemiFunc.Rarity rarity;

	public Color[] rarityColors;

	public Gradient[] sheenParticleColors;

	[Space]
	public ShakeAnimation shakeAnimationX;

	public ShakeAnimation shakeAnimationY;

	public ShakeAnimation shakeAnimationRotation;

	public RectTransform shakeTransform;

	[Space]
	public GameObject destroyObject;

	public AnimationCurve sheenCurve;

	public RectTransform sheenTransform;

	public ParticleSystem sheenParticle;

	internal float sheenLerp = 1f;

	internal float sheenTimer;

	public AnimationCurve blinkCurve;

	public RawImage blinkImage;

	private float blinkLerp;

	public RectTransform positionTransform;

	public RectTransform positionTransformTargetNext;

	public SpringFloat positionSpring;

	internal float positionTarget;

	internal RectTransform positionTargetNext;

	internal float positionMultRandom;

	public RectTransform jumpTransform;

	public AnimationCurve jumpCurve;

	public AnimationCurve jumpRotationCurve;

	private float jumpLerp = 1f;

	private float jumpAmount;

	private float jumpRotationAmount;

	private bool quitting;

	private void Awake()
	{
		positionMultRandom = Random.Range(-0.05f, 0.2f);
		positionSpring.lastPosition = Random.Range(5f, 10f);
		if (Random.Range(0f, 1f) < 0.5f)
		{
			positionSpring.lastPosition *= -1f;
		}
	}

	private void Update()
	{
		SheenLogic();
		BlinkLogic();
		PositionLogic();
		JumpLogic();
		ShakeLogic();
	}

	private void OnApplicationQuit()
	{
		quitting = true;
	}

	private void OnDestroy()
	{
		if (!quitting && base.gameObject.scene.isLoaded && GameDirector.instance.currentState == GameDirector.gameState.Main)
		{
			GameObject gameObject = Object.Instantiate(destroyObject, shakeTransform.position, Quaternion.identity);
			gameObject.transform.SetParent(base.transform.parent);
			gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, gameObject.transform.localPosition.y + 10f, gameObject.transform.localPosition.z);
			gameObject.GetComponent<CosmeticTokenUIElementDestroy>().mainImage.color = rarityColors[(int)rarity];
		}
	}

	public void Setup(CosmeticTokenUIElement _previousElement)
	{
		GetComponentInChildren<RawImage>().color = rarityColors[(int)rarity];
		base.name = "Cosmetic Token UI Element - " + rarity;
		base.transform.localPosition = new Vector3(0f, 6f * (float)index, 0f);
		if ((bool)_previousElement)
		{
			positionTargetNext = _previousElement.positionTransformTargetNext;
		}
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = sheenParticle.colorOverLifetime;
		colorOverLifetime.color = sheenParticleColors[(int)rarity];
	}

	public void SheenSet(float _time)
	{
		sheenTimer = _time;
	}

	private void SheenLogic()
	{
		if (GameDirector.instance.currentState < GameDirector.gameState.Main)
		{
			return;
		}
		if (sheenTimer > 0f)
		{
			sheenTimer -= Time.deltaTime;
			if (sheenTimer <= 0f)
			{
				shakeAnimationX.Set(1f, 1f);
				shakeAnimationY.Set(1f, 1f);
				shakeAnimationRotation.Set(5f, 1f);
				sheenLerp = 0f;
				sheenParticle.Play();
			}
		}
		if (sheenLerp < 1f)
		{
			sheenLerp += 1.5f * Time.deltaTime;
			sheenTransform.localPosition = Vector2.Lerp(new Vector2(100f, sheenTransform.localPosition.y), new Vector2(-100f, sheenTransform.localPosition.y), sheenCurve.Evaluate(sheenLerp));
		}
	}

	private void BlinkLogic()
	{
		if (blinkLerp < 1f)
		{
			blinkLerp += 5f * Time.deltaTime;
			blinkImage.color = new Color(1f, 1f, 1f, 1f - blinkCurve.Evaluate(blinkLerp));
		}
	}

	private void PositionLogic()
	{
		if ((bool)positionTargetNext)
		{
			float x = SemiFunc.SpringFloatGet(positionSpring, positionTargetNext.localPosition.x);
			positionTransform.localPosition = new Vector2(x, 0f);
		}
	}

	private void JumpLogic()
	{
		if (jumpLerp < 1f)
		{
			jumpLerp += 2f * Time.deltaTime;
			jumpTransform.localPosition = new Vector2(0f, jumpCurve.Evaluate(jumpLerp) * jumpAmount);
			jumpTransform.localRotation = Quaternion.Euler(0f, 0f, jumpRotationCurve.Evaluate(jumpLerp) * jumpRotationAmount);
		}
	}

	public void JumpSet(float _amount)
	{
		jumpLerp = 0f;
		jumpAmount = _amount;
		jumpRotationAmount = _amount * 0.5f;
		if (Random.Range(0, 2) == 0)
		{
			jumpRotationAmount *= -1f;
		}
		positionSpring.springVelocity += jumpRotationAmount;
	}

	private void ShakeLogic()
	{
		shakeAnimationX.UpdateShake();
		shakeAnimationY.UpdateShake();
		shakeAnimationRotation.UpdateShake();
		shakeTransform.localPosition = new Vector2(shakeAnimationX.Get(), shakeAnimationY.Get());
		shakeTransform.localEulerAngles = new Vector3(0f, 0f, shakeAnimationRotation.Get());
	}
}
