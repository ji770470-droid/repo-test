using Photon.Pun;
using UnityEngine;

public class ExtractionHalloweenPumpkin : MonoBehaviour, IPunInstantiateMagicCallback
{
	public int defaultValue = 250;

	internal float spawnUpVelocity;

	private Rigidbody rb;

	private void Awake()
	{
		rb = GetComponent<Rigidbody>();
		ValueSet(defaultValue);
	}

	private void FixedUpdate()
	{
		if (!(spawnUpVelocity <= 0f))
		{
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				spawnUpVelocity = 0f;
			}
			else if (!rb.isKinematic)
			{
				rb.AddForce(Vector3.up * spawnUpVelocity, ForceMode.VelocityChange);
				spawnUpVelocity = 0f;
			}
		}
	}

	public void OnPhotonInstantiate(PhotonMessageInfo _info)
	{
		object[] instantiationData = GetComponent<PhotonView>().InstantiationData;
		if (instantiationData == null || instantiationData.Length != 6 || !(instantiationData[3] is int value))
		{
			return;
		}
		ValueSet(value);
		if (instantiationData[4] is int viewID && instantiationData[5] is double acceptedTime)
		{
			PhotonView photonView = PhotonView.Find(viewID);
			ExtractionHalloweenTower extractionHalloweenTower = (photonView ? photonView.GetComponent<ExtractionHalloweenTower>() : null);
			if ((bool)extractionHalloweenTower)
			{
				extractionHalloweenTower.RewardPumpkinReceived(GetComponent<ValuableObject>(), value, acceptedTime, _info);
			}
		}
	}

	internal void ValueSet(int _value)
	{
		ValuableObject component = GetComponent<ValuableObject>();
		component.dollarValueOverride = Mathf.Max(1, _value);
		component.halloweenTowerRewarded = true;
	}
}
