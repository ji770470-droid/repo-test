using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class SemiAreaOfEffect : MonoBehaviour
{
	public PrefabRef semiAffectPrefab;

	public float affectTimeMin;

	public float affectTimeMax;

	[Space]
	public bool useEnemyDifficulty;

	public float enemyHighestDifficultyTimeMin = 5f;

	public float enemyHighestDifficultyTimeMax = 5.5f;

	public float enemyLowestDifficultyTimeMin = 10f;

	public float enemyLowestDifficultyTimeMax = 12f;

	internal bool staffFeedback;

	private HurtCollider hurtCollider;

	private PhotonView photonView;

	private List<int> processedViewIDs = new List<int>();

	public Vector3 direction;

	public Vector3 position;

	private bool doingAreaOfEffect;

	private bool done;

	private List<PhysGrabObject> targetPhysObjectsForSingleplayer = new List<PhysGrabObject>();

	private List<PlayerAvatar> playerAvatars = new List<PlayerAvatar>();

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		hurtCollider = GetComponentInChildren<HurtCollider>(includeInactive: true);
	}

	public void DoAreaOfEffect(Vector3 _position, Vector3 _direction)
	{
		if (!done && SemiFunc.IsMasterClientOrSingleplayer())
		{
			base.transform.SetParent(null);
			base.transform.position = _position;
			base.transform.forward = _direction;
			position = _position;
			direction = _direction;
			hurtCollider.detectionOnly = true;
			hurtCollider.gameObject.SetActive(value: true);
			doingAreaOfEffect = true;
			Object.Destroy(base.gameObject, 10f);
		}
	}

	private void Update()
	{
		if (!doingAreaOfEffect || done || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (hurtCollider.hits.Count <= 0)
		{
			processedViewIDs.Clear();
			return;
		}
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		List<int> list3 = new List<int>();
		List<double> list4 = new List<double>();
		foreach (HurtCollider.Hit hit in hurtCollider.hits)
		{
			if (!hit.hitObject)
			{
				continue;
			}
			PhotonView photonView = hit.hitObject.GetComponent<PhotonView>();
			if (!photonView)
			{
				photonView = hit.hitObject.GetComponentInParent<PhotonView>();
			}
			if (!photonView)
			{
				continue;
			}
			if (!SemiFunc.IsMultiplayer())
			{
				PhysGrabObject componentInParent = hit.hitObject.GetComponentInParent<PhysGrabObject>();
				if (componentInParent != null)
				{
					if (targetPhysObjectsForSingleplayer.Contains(componentInParent))
					{
						continue;
					}
					targetPhysObjectsForSingleplayer.Add(componentInParent);
				}
				PlayerAvatar playerAvatar = hit.hitObject.GetComponentInParent<PlayerAvatar>();
				if (!playerAvatar)
				{
					PlayerController componentInParent2 = hit.hitObject.GetComponentInParent<PlayerController>();
					if ((bool)componentInParent2)
					{
						playerAvatar = componentInParent2.playerAvatarScript;
					}
				}
				if ((bool)playerAvatar)
				{
					if (playerAvatars.Contains(playerAvatar))
					{
						continue;
					}
					playerAvatars.Add(playerAvatar);
				}
			}
			if (!processedViewIDs.Contains(photonView.ViewID))
			{
				float affectTime = GetAffectTime(hit.hitObject);
				processedViewIDs.Add(photonView.ViewID);
				list.Add(photonView.ViewID);
				list2.Add(affectTime);
				list3.Add((SemiFunc.IsMultiplayer() && (bool)PunManager.instance) ? PunManager.instance.SemiAffectNetworkIDGet() : 0);
				list4.Add(SemiFunc.IsMultiplayer() ? (PhotonNetwork.Time + (double)affectTime) : 0.0);
			}
		}
		if (list.Count > 0)
		{
			int[] array = list.ToArray();
			float[] array2 = list2.ToArray();
			int[] array3 = list3.ToArray();
			double[] array4 = list4.ToArray();
			if (SemiFunc.IsMultiplayer())
			{
				this.photonView.RPC("CreateAffectsRPC", RpcTarget.All, array, array2, array3, array4, position, direction);
				done = true;
			}
			else
			{
				CreateAffectsRPC(array, array2, array3, array4, position, direction);
				done = true;
			}
			doingAreaOfEffect = false;
		}
	}

	private float GetAffectTime(GameObject _target)
	{
		if (useEnemyDifficulty && (bool)_target)
		{
			EnemyParent componentInParent = _target.GetComponentInParent<EnemyParent>();
			if ((bool)componentInParent)
			{
				float t = (float)componentInParent.difficulty / 2f;
				float minInclusive = Mathf.Lerp(enemyLowestDifficultyTimeMin, enemyHighestDifficultyTimeMin, t);
				float maxInclusive = Mathf.Lerp(enemyLowestDifficultyTimeMax, enemyHighestDifficultyTimeMax, t);
				return Random.Range(minInclusive, maxInclusive);
			}
		}
		return Random.Range(affectTimeMin, affectTimeMax);
	}

	[PunRPC]
	private void CreateAffectsRPC(int[] photonViewIDs, float[] affectTimes, int[] _affectIDs, double[] _affectEndTimes, Vector3 _pos, Vector3 _dir, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		position = _pos;
		direction = _dir;
		Object.Destroy(base.gameObject, 8f);
		if (!SemiFunc.IsMultiplayer())
		{
			foreach (PhysGrabObject item in targetPhysObjectsForSingleplayer)
			{
				SemiAffect component = Object.Instantiate(semiAffectPrefab.Prefab, item.transform.position, Quaternion.identity).GetComponent<SemiAffect>();
				component.staffFeedback = staffFeedback;
				component.direction = direction;
				component.positionOfOriginalAreaOfEffect = position;
				component.SetupSingleplayer(item.transform, item, GetAffectTime(item.gameObject));
			}
			{
				foreach (PlayerAvatar playerAvatar in playerAvatars)
				{
					SemiAffect component2 = Object.Instantiate(semiAffectPrefab.Prefab, playerAvatar.transform.position, Quaternion.identity).GetComponent<SemiAffect>();
					component2.staffFeedback = staffFeedback;
					component2.direction = direction;
					component2.positionOfOriginalAreaOfEffect = position;
					component2.SetupSingleplayer(playerAvatar.transform, playerAvatar.tumble.physGrabObject, GetAffectTime(playerAvatar.gameObject), playerAvatar);
				}
				return;
			}
		}
		for (int i = 0; i < photonViewIDs.Length; i++)
		{
			PhotonView photonView = PhotonView.Find(photonViewIDs[i]);
			if (!(photonView == null))
			{
				string resourcePath = semiAffectPrefab.ResourcePath;
				SemiAffect component3 = Object.Instantiate(semiAffectPrefab.Prefab, photonView.transform.position, Quaternion.identity).GetComponent<SemiAffect>();
				component3.staffFeedback = staffFeedback;
				component3.direction = direction;
				component3.positionOfOriginalAreaOfEffect = position;
				component3.Setup(photonViewIDs[i], affectTimes[i], _affectIDs[i], _affectEndTimes[i], resourcePath);
			}
		}
	}
}
