using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class EnemyOnScreen : MonoBehaviour
{
	private Enemy Enemy;

	public Transform[] points;

	[Space]
	public float maxDistance = 20f;

	[Space]
	public float paddingWidth = 0.1f;

	public float paddingHeight = 0.1f;

	[Space]
	[Tooltip("Whether the enemy is considered on-screen whilst the player's camera position override is active.")]
	public bool enableOnCameraOverride;

	private bool LogicActive;

	private float OnScreenTimer = 0.25f;

	internal bool OnScreenLocal;

	private bool OnScreenLocalPrevious;

	internal bool CulledLocal;

	private bool CulledLocalPrevious;

	private int masterActorNumberSent = -1;

	internal bool OnScreenAny;

	internal bool CulledAny;

	internal Dictionary<int, bool> OnScreenPlayer = new Dictionary<int, bool>();

	internal Dictionary<int, bool> CulledPlayer = new Dictionary<int, bool>();

	private void Awake()
	{
		Enemy = GetComponent<Enemy>();
		if (PhotonNetwork.MasterClient != null)
		{
			masterActorNumberSent = PhotonNetwork.MasterClient.ActorNumber;
		}
		if (points.Length == 0)
		{
			points = new Transform[1];
			points[0] = Enemy.CenterTransform;
		}
		LogicActive = true;
		StartCoroutine(Logic());
	}

	private void OnEnable()
	{
		if (!LogicActive)
		{
			LogicActive = true;
			StartCoroutine(Logic());
		}
	}

	private void OnDisable()
	{
		LogicActive = false;
		StopAllCoroutines();
	}

	private IEnumerator Logic()
	{
		while (OnScreenPlayer.Count == 0)
		{
			yield return new WaitForSeconds(OnScreenTimer);
		}
		while (true)
		{
			CulledLocal = true;
			CulledAny = true;
			OnScreenLocal = false;
			OnScreenAny = false;
			if ((bool)PlayerAvatar.instance)
			{
				bool overrideActive = PlayerAvatar.instance.localCamera.GetOverrideActive();
				if (enableOnCameraOverride || !overrideActive)
				{
					Transform transform = PlayerAvatar.instance.localCamera.transform;
					Transform[] array = points;
					foreach (Transform transform2 in array)
					{
						if (Vector3.Distance(transform2.position, transform.position) <= maxDistance && SemiFunc.OnScreen(transform2.position, paddingWidth, paddingHeight))
						{
							CulledLocal = false;
							CulledAny = false;
							Vector3 direction = transform.position - transform2.position;
							float num = Mathf.Min(Vector3.Distance(transform.position, transform2.position), 12f);
							if (!Physics.Raycast(transform2.position, direction, out var hitInfo, num, Enemy.VisionMask) || hitInfo.transform.CompareTag("Player") || (bool)hitInfo.transform.GetComponent<PlayerTumble>())
							{
								OnScreenLocal = true;
								OnScreenAny = true;
							}
						}
						if (OnScreenAny && !CulledAny)
						{
							break;
						}
					}
				}
			}
			if (GameManager.Multiplayer())
			{
				foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
				{
					if ((bool)player && !player.isDisabled && player.photonView.IsMine)
					{
						int num2 = ((PhotonNetwork.MasterClient != null) ? PhotonNetwork.MasterClient.ActorNumber : (-1));
						if (CulledLocal != CulledLocalPrevious || OnScreenLocal != OnScreenLocalPrevious || (num2 > 0 && masterActorNumberSent != num2))
						{
							CulledLocalPrevious = CulledLocal;
							OnScreenLocalPrevious = OnScreenLocal;
							masterActorNumberSent = num2;
							OnScreenPlayerUpdate(OnScreenLocal, CulledLocal);
						}
						break;
					}
				}
				foreach (PlayerAvatar player2 in GameDirector.instance.PlayerList)
				{
					if (!player2.isDisabled)
					{
						if (OnScreenPlayer.TryGetValue(player2.photonView.ViewID, out var value) & value)
						{
							OnScreenAny = true;
						}
						if (!CulledPlayer.TryGetValue(player2.photonView.ViewID, out var value2) || !value2)
						{
							CulledAny = false;
						}
					}
				}
			}
			yield return new WaitForSeconds(OnScreenTimer);
		}
	}

	public bool GetOnScreen(PlayerAvatar _playerAvatar)
	{
		if (!GameManager.Multiplayer())
		{
			return OnScreenLocal;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			bool value;
			if (player == _playerAvatar)
			{
				return OnScreenPlayer.TryGetValue(player.photonView.ViewID, out value) & value;
			}
		}
		return false;
	}

	private void OnScreenPlayerUpdate(bool onScreen, bool culled)
	{
		if (GameManager.instance.gameMode == 0)
		{
			OnScreenPlayerUpdateRPC(onScreen, culled);
			return;
		}
		Enemy.PhotonView.RPC("OnScreenPlayerUpdateRPC", RpcTarget.MasterClient, onScreen, culled);
	}

	[PunRPC]
	private void OnScreenPlayerUpdateRPC(bool onScreen, bool culled, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(_info.Sender);
		if ((bool)playerAvatar && (bool)playerAvatar.photonView && SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView))
		{
			CulledPlayer[playerAvatar.photonView.ViewID] = culled;
			OnScreenPlayer[playerAvatar.photonView.ViewID] = onScreen;
		}
	}

	public void PlayerAdded(int photonID)
	{
		OnScreenPlayer.TryAdd(photonID, value: false);
		CulledPlayer.TryAdd(photonID, value: false);
	}

	public void PlayerRemoved(int photonID)
	{
		OnScreenPlayer.Remove(photonID);
		CulledPlayer.Remove(photonID);
	}
}
