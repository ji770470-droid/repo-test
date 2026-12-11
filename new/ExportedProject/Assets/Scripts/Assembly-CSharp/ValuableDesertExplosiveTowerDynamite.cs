using Photon.Pun;
using UnityEngine;

public class ValuableDesertExplosiveTowerDynamite : MonoBehaviour
{
	private PhotonView photonView;

	private EnemyBangFuse enemyBangFuse;

	private void Awake()
	{
		photonView = GetComponentInParent<PhotonView>();
		enemyBangFuse = GetComponentInChildren<EnemyBangFuse>();
	}

	public void StandaloneSetup(float _speed)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("StandaloneSetupRPC", RpcTarget.All, _speed);
		}
		else
		{
			StandaloneSetupRPC(_speed);
		}
	}

	[PunRPC]
	private void StandaloneSetupRPC(float _speed, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			enemyBangFuse.standaloneFuseSpeed = _speed;
		}
	}

	public void Explode()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ExplodeRPC", RpcTarget.All);
		}
		else
		{
			ExplodeRPC();
		}
	}

	[PunRPC]
	private void ExplodeRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			GetComponentInParent<ParticleScriptExplosion>().Spawn(enemyBangFuse.standalonePhysObject.centerPoint, 0.75f, 15, 10, 1.5f);
			EnemyDirector.instance.SetInvestigate(enemyBangFuse.standalonePhysObject.centerPoint, 40f);
			Object.Destroy(enemyBangFuse.standalonePhysObject.gameObject);
		}
	}
}
