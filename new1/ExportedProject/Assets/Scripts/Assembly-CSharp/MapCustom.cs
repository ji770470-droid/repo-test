using System.Collections;
using UnityEngine;

public class MapCustom : MonoBehaviour
{
	public bool autoAdd = true;

	[Space]
	public Sprite sprite;

	public Color color = new Color(0f, 1f, 0.92f);

	internal MapCustomEntity mapCustomEntity;

	public float fadeAlpha = 0.3f;

	private void Start()
	{
		if (autoAdd)
		{
			StartCoroutine(AddToMap());
		}
	}

	private IEnumerator AddToMap()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		Add();
	}

	public void Add()
	{
		Map.Instance.AddCustom(this, sprite, color);
	}

	public void Hide()
	{
		if ((bool)mapCustomEntity)
		{
			mapCustomEntity.Hide();
		}
	}
}
