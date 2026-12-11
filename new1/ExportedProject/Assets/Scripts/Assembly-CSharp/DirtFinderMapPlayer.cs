using System.Collections;
using UnityEngine;

public class DirtFinderMapPlayer : MonoBehaviour
{
	public static DirtFinderMapPlayer Instance;

	private Transform PlayerTransform;

	private Vector3 StartOffset;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
		StartOffset = base.transform.position;
	}

	private void OnEnable()
	{
		PlayerTransform = null;
		StartCoroutine(FindPlayer());
	}

	private IEnumerator FindPlayer()
	{
		yield return new WaitForSeconds(0.1f);
		while (!PlayerTransform)
		{
			if ((bool)PlayerController.instance)
			{
				PlayerTransform = PlayerController.instance.transform;
				StartCoroutine(Logic());
			}
			yield return new WaitForSeconds(0.1f);
		}
	}

	private IEnumerator Logic()
	{
		while (true)
		{
			if (!SemiFunc.RunIsShop() && !SemiFunc.RunIsArena() && !SemiFunc.RunIsLobby())
			{
				base.transform.position = PlayerTransform.transform.position * Map.Instance.Scale + Map.Instance.OverLayerParent.position + StartOffset;
				base.transform.rotation = PlayerTransform.rotation;
			}
			else
			{
				base.transform.position = Map.Instance.OverLayerParent.position + StartOffset;
				base.transform.rotation = Quaternion.identity;
			}
			base.transform.localPosition = new Vector3(base.transform.localPosition.x, 0f, base.transform.localPosition.z);
			MapLayer layerParent = Map.Instance.GetLayerParent(PlayerTransform.position.y + 0.01f);
			Map.Instance.PlayerLayer = layerParent.layer;
			yield return new WaitForSeconds(0.1f);
		}
	}
}
