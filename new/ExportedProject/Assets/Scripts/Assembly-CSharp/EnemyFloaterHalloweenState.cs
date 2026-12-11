using System;
using Photon.Pun;
using UnityEngine;

public class EnemyFloaterHalloweenState : MonoBehaviour, IPunInstantiateMagicCallback
{
	private EnemyFloater controller;

	private string identity;

	internal static object[] SpawnData(PrefabRef _prefab)
	{
		if (!SemiFunc.GameEventIsHalloween() || !_prefab.Prefab.GetComponent<EnemyFloaterHalloweenState>())
		{
			return null;
		}
		return new object[2]
		{
			"floater.halloween",
			Guid.NewGuid().ToString("N")
		};
	}

	private void Awake()
	{
		if (SemiFunc.GameEventIsHalloween())
		{
			controller = GetComponentInChildren<EnemyFloater>(includeInactive: true);
		}
	}

	public void OnPhotonInstantiate(PhotonMessageInfo _info)
	{
		if ((bool)controller)
		{
			object[] instantiationData = _info.photonView.InstantiationData;
			if (instantiationData == null || instantiationData.Length != 2 || !(instantiationData[0] is string text) || text != "floater.halloween" || !(instantiationData[1] is string input) || !Guid.TryParseExact(input, "N", out var _))
			{
				Debug.LogError("floater halloween is missing its spawn identity", this);
				return;
			}
			identity = input;
			controller.HalloweenIdentity(identity);
		}
	}

	private void Update()
	{
		if ((bool)controller)
		{
			controller.HalloweenNetworkTick();
		}
	}

	private void OnDestroy()
	{
		if ((bool)controller)
		{
			controller.HalloweenDestroy();
		}
	}
}
