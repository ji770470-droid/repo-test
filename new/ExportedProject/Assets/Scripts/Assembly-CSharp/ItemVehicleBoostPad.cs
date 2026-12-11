using UnityEngine;

public class ItemVehicleBoostPad : MonoBehaviour
{
	[Range(1f, 3f)]
	public int boostLevel = 1;

	public Transform quadMain;

	public Transform quadOverlay;

	public Transform quadBackground;

	public Sound boostSound;

	private bool isALoopPad;

	public float loopPadDuration = 1f;

	internal Color level1ColorMain = new Color(1f, 0.5f, 0f);

	internal Color level1ColorOverlay = new Color(1f, 0.1f, 0f);

	internal Color level1ColorBackground = new Color(0.6f, 0.3f, 0f);

	internal Color level2ColorMain = new Color(0.7f, 0f, 1f);

	internal Color level2ColorOverlay = new Color(0f, 0.2f, 1f);

	internal Color level2ColorBackground = new Color(0.4f, 0f, 0.6f);

	internal Color level3ColorMain = new Color(0f, 0.9f, 1f);

	internal Color level3ColorOverlay = new Color(0f, 1f, 0.4f);

	internal Color level3ColorBackground = new Color(0f, 0.5f, 0.6f);

	internal float scrollSpeed = 2f;

	private Material materialMain;

	private Material materialOverlay;

	private Material materialBackground;

	private float scrollOffset;

	private float scrollOffsetOverlay;

	private Color baseColorMain;

	private Color baseColorOverlay;

	private void Start()
	{
		materialMain = quadMain.GetComponent<Renderer>().material;
		materialOverlay = quadOverlay.GetComponent<Renderer>().material;
		materialBackground = quadBackground.GetComponent<Renderer>().material;
		isALoopPad = false;
		switch (boostLevel)
		{
		case 1:
			materialMain.color = level1ColorMain;
			materialOverlay.color = level1ColorOverlay;
			materialBackground.color = level1ColorBackground;
			break;
		case 2:
			materialMain.color = level2ColorMain;
			materialOverlay.color = level2ColorOverlay;
			materialBackground.color = level2ColorBackground;
			break;
		case 3:
			materialMain.color = level3ColorMain;
			materialOverlay.color = level3ColorOverlay;
			materialBackground.color = level3ColorBackground;
			break;
		}
		baseColorMain = materialMain.color;
		baseColorOverlay = materialOverlay.color;
	}

	private void Update()
	{
		UpdateQuad(quadMain, materialMain, baseColorMain, ref scrollOffset, 0.6f, 0.6f, 0.5f, 1f, 2f);
		UpdateQuad(quadOverlay, materialOverlay, baseColorOverlay, ref scrollOffsetOverlay, 1f, 1f, 0.25f, 1f, 1f);
	}

	private void UpdateQuad(Transform _quad, Material _material, Color _baseColor, ref float _scrollOffset, float _scaleMultX, float _scaleMultY, float _speedMult, float _pulseMax, float _pulseSpeed)
	{
		float num = Mathf.Sin(Time.time * _pulseSpeed) * 0.5f + 0.5f;
		num *= _pulseMax;
		_scrollOffset -= Time.deltaTime * scrollSpeed * _speedMult * Mathf.Lerp(1f, 2f, num);
		_material.mainTextureScale = new Vector2(_quad.lossyScale.x * Mathf.Lerp(1f, 1.4f, num) * _scaleMultX, (_quad.lossyScale.y + Mathf.Lerp(0.25f, 0.1f, num) * -1f) * _scaleMultY);
		_material.mainTextureOffset = new Vector2(_quad.lossyScale.x * (1f - Mathf.Lerp(1f, 1.4f, num) * _scaleMultX) * 0.5f, _quad.lossyScale.y * (1f - _scaleMultY) * 0.5f + _scrollOffset);
		_material.color = _baseColor * Mathf.Lerp(10f, 5f, num);
	}

	private void OnTriggerEnter(Collider _other)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		ItemVehicle componentInParent = _other.GetComponentInParent<ItemVehicle>();
		if ((bool)componentInParent)
		{
			Vector3 forward = base.transform.forward;
			float angle = Mathf.Asin(forward.y) * 57.29578f;
			forward.y = 0f;
			forward.Normalize();
			componentInParent.OverrideYaw(forward, 0.25f, boostLevel);
			componentInParent.OverridePitch(angle, 1f);
			if (isALoopPad)
			{
				componentInParent.OverrideLoopMode(loopPadDuration);
				componentInParent.OverrideCameraLookForward(loopPadDuration);
			}
		}
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = Color.yellow;
		Vector3 vector = base.transform.position + base.transform.forward * 5f;
		Gizmos.DrawLine(base.transform.position, vector);
		Gizmos.DrawLine(vector, vector - base.transform.forward * 1.5f + base.transform.right * 0.8f);
		Gizmos.DrawLine(vector, vector - base.transform.forward * 1.5f - base.transform.right * 0.8f);
	}
}
