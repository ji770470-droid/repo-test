using UnityEngine;

public class TextureScroller : MonoBehaviour
{
	public float scrollSpeed = 0.5f;

	private Renderer rend;

	private Material scrollMaterial;

	private Vector2 savedOffset;

	private TruckLandscapeScroller truck;

	private void Start()
	{
		rend = GetComponent<Renderer>();
		scrollMaterial = rend.material;
		savedOffset = scrollMaterial.mainTextureOffset;
		truck = GetComponentInParent<TruckLandscapeScroller>();
		if (truck != null)
		{
			scrollSpeed *= truck.truckSpeed;
		}
	}

	private void Update()
	{
		float x = Mathf.Repeat(Time.time * scrollSpeed, 1f);
		Vector2 mainTextureOffset = new Vector2(x, savedOffset.y);
		scrollMaterial.mainTextureOffset = mainTextureOffset;
	}

	private void OnDisable()
	{
		if ((bool)scrollMaterial)
		{
			scrollMaterial.mainTextureOffset = savedOffset;
		}
	}
}
