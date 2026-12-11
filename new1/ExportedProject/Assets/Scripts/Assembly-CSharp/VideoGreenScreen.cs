using UnityEngine;

public class VideoGreenScreen : MonoBehaviour
{
	private float distFromPlayer = 2f;

	private Vector3 flatForward = Vector3.forward;

	public Transform greenScreenFloor;

	public static VideoGreenScreen instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		instance = this;
	}

	private void Update()
	{
		if (Input.GetKeyUp(KeyCode.KeypadMultiply))
		{
			if (greenScreenFloor.GetComponent<Renderer>().material.color == Color.green)
			{
				greenScreenFloor.GetComponent<Renderer>().material.color = Color.blue;
				GetComponentInChildren<Renderer>().material.color = Color.blue;
			}
			else
			{
				greenScreenFloor.GetComponent<Renderer>().material.color = Color.green;
				GetComponentInChildren<Renderer>().material.color = Color.green;
			}
		}
		PostProcessing.Instance.VignetteOverride(Color.black, 0f, 1f, 10f, 10f, 0.2f, base.gameObject);
		PostProcessing.Instance.BloomDisable(0.2f);
		PostProcessing.Instance.GrainDisable(0.2f);
		GameplayManager.instance.OverrideCameraAnimation(0f, 0.2f);
		GameplayManager.instance.OverrideCameraNoise(0f, 0.2f);
		GameplayManager.instance.OverrideCameraShake(0f, 0.2f);
		Vector3 position = PlayerAvatar.instance.localCamera.transform.position;
		Vector3 vector = Vector3.ProjectOnPlane(PlayerAvatar.instance.localCamera.transform.forward, Vector3.up);
		if (vector.sqrMagnitude > 0.001f)
		{
			flatForward = vector.normalized;
		}
		base.transform.position = position + flatForward * distFromPlayer;
		base.transform.rotation = Quaternion.LookRotation(-flatForward, Vector3.up);
		RaycastHit[] array = Physics.RaycastAll(base.transform.position, Vector3.down, 100f, LayerMask.GetMask("Default"));
		float num = float.MaxValue;
		RaycastHit[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (raycastHit.collider.CompareTag("Wall") && raycastHit.distance < num)
			{
				num = raycastHit.distance;
				greenScreenFloor.position = raycastHit.point + Vector3.up * 0.01f;
			}
		}
		if (Input.GetAxis("Mouse ScrollWheel") < 0f)
		{
			distFromPlayer -= 0.1f;
		}
		if (Input.GetAxis("Mouse ScrollWheel") > 0f)
		{
			distFromPlayer += 0.1f;
		}
		distFromPlayer = Mathf.Clamp(distFromPlayer, 1f, 10f);
	}
}
