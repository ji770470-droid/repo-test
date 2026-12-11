using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemDuckBucket : MonoBehaviour
{
	public SphereCollider sphereCollider;

	private bool active;

	private bool activePrevious;

	private PlayerAvatar playerAvatar;

	public GameObject lowPassParent;

	private List<DuckBucketCollider> duckBucketColliders = new List<DuckBucketCollider>();

	private void Start()
	{
		StartCoroutine(DuckFinder());
	}

	private IEnumerator DuckFinder()
	{
		while (true)
		{
			active = false;
			playerAvatar = null;
			duckBucketColliders.Clear();
			Collider[] array = Physics.OverlapSphere(sphereCollider.transform.position, sphereCollider.radius, LayerMask.GetMask("PhysGrabObject"));
			for (int i = 0; i < array.Length; i++)
			{
				DuckBucketCollider component = array[i].GetComponent<DuckBucketCollider>();
				if ((bool)component)
				{
					duckBucketColliders.Add(component);
					active = true;
				}
			}
			array = Physics.OverlapSphere(sphereCollider.transform.position, sphereCollider.radius, SemiFunc.LayerMaskGetPlayersAndPhysObjects());
			foreach (Collider collider in array)
			{
				if (collider.transform.gameObject.layer == LayerMask.NameToLayer("Player"))
				{
					PlayerController componentInParent = collider.transform.GetComponentInParent<PlayerController>();
					if ((bool)componentInParent)
					{
						playerAvatar = componentInParent.playerAvatarScript;
					}
					else
					{
						playerAvatar = collider.transform.GetComponentInParent<PlayerAvatar>();
					}
					active = true;
					break;
				}
				PlayerTumble componentInParent2 = collider.transform.GetComponentInParent<PlayerTumble>();
				if ((bool)componentInParent2)
				{
					playerAvatar = componentInParent2.playerAvatar;
					active = true;
					break;
				}
			}
			yield return new WaitForSeconds(1f);
		}
	}

	private void Update()
	{
		if (active)
		{
			foreach (DuckBucketCollider duckBucketCollider in duckBucketColliders)
			{
				duckBucketCollider.OverrideBucketActive(0.5f);
			}
			if ((bool)playerAvatar && playerAvatar.isLocal)
			{
				PlayerController.instance.OverrideJumpCooldown(0.5f);
			}
		}
		if (active != activePrevious)
		{
			activePrevious = active;
			if (active)
			{
				lowPassParent.SetActive(value: true);
			}
			else
			{
				lowPassParent.SetActive(value: false);
			}
		}
	}
}
