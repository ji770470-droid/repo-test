using UnityEngine;

public class ReviveScreenEffect : MonoBehaviour
{
	private float activeTimer;

	public SpriteRenderer spriteRenderer;

	public float fadeInSpeed = 1f;

	public float fadeOutSpeed = 1.5f;

	private void Start()
	{
		MakeTransparent();
	}

	private void Update()
	{
		if (activeTimer > 0f)
		{
			activeTimer -= Time.deltaTime;
			FadeIn();
			return;
		}
		FadeOut();
		if (spriteRenderer.material.color.a <= 0f)
		{
			Object.Destroy(base.gameObject);
		}
	}

	public void Active()
	{
		activeTimer = 0.4f;
	}

	private void FadeIn()
	{
		Color color = spriteRenderer.material.color;
		color.a = Mathf.MoveTowards(color.a, 1f, Time.deltaTime * fadeInSpeed);
		spriteRenderer.material.color = color;
	}

	private void FadeOut()
	{
		Color color = spriteRenderer.material.color;
		color.a = Mathf.MoveTowards(color.a, 0f, Time.deltaTime * fadeOutSpeed);
		spriteRenderer.material.color = color;
	}

	private void MakeTransparent()
	{
		Color color = spriteRenderer.material.color;
		color.a = 0f;
		spriteRenderer.material.color = color;
	}
}
