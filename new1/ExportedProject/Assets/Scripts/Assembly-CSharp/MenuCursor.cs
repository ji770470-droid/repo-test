using UnityEngine;

public class MenuCursor : MonoBehaviour
{
	private float showTimer;

	private float hideTimer;

	private GameObject mesh;

	public static MenuCursor instance;

	private float overridePosTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		mesh = base.transform.GetChild(0).gameObject;
		base.transform.localScale = Vector3.zero;
		mesh.SetActive(value: false);
		instance = this;
	}

	public void OverridePosition(Vector3 _position)
	{
		base.transform.localPosition = new Vector3(_position.x, _position.y, 0f);
		overridePosTimer = 0.1f;
	}

	private void Update()
	{
		if (hideTimer > 0f)
		{
			hideTimer = Mathf.Max(0f, hideTimer - Time.unscaledDeltaTime);
			Hide();
			return;
		}
		if (overridePosTimer <= 0f)
		{
			if (Cursor.lockState == CursorLockMode.None)
			{
				Vector2 vector = SemiFunc.UIMousePosToUIPos();
				base.transform.localPosition = new Vector3(vector.x, vector.y, 0f);
			}
		}
		else
		{
			overridePosTimer -= Time.deltaTime;
		}
		if (showTimer > 0f)
		{
			if (!mesh.activeSelf)
			{
				mesh.SetActive(value: true);
			}
			base.transform.localScale = Vector3.Lerp(base.transform.localScale, Vector3.one, Time.deltaTime * 30f);
			showTimer -= Time.deltaTime;
		}
		else if (mesh.activeSelf)
		{
			base.transform.localScale = Vector3.Lerp(base.transform.localScale, Vector3.zero, Time.deltaTime * 30f);
			if (base.transform.localScale.magnitude < 0.1f && mesh.activeSelf)
			{
				mesh.SetActive(value: false);
			}
		}
	}

	public void Show()
	{
		showTimer = 0.01f;
	}

	public void OverrideHide(float time = 0.1f)
	{
		hideTimer = Mathf.Max(hideTimer, time);
		Hide();
	}

	public void OverrideHideReset()
	{
		hideTimer = 0f;
	}

	private void Hide()
	{
		showTimer = 0f;
		base.transform.localScale = Vector3.zero;
		if ((bool)mesh)
		{
			mesh.SetActive(value: false);
		}
	}
}
