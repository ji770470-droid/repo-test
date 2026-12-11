using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class RoundDirector : MonoBehaviour
{
	private PhotonView photonView;

	public AnimationCurve haulGoalCurve1;

	public AnimationCurve haulGoalCurve2;

	internal bool debugLowHaul;

	internal bool debugInfiniteBattery;

	internal int currentHaul;

	internal int totalHaul;

	internal int currentHaulMax;

	internal int haulGoal;

	internal int haulGoalMax;

	internal int deadPlayers;

	internal int extractionPoints;

	internal int extractionPointSurplus;

	internal int extractionPointsCompleted;

	internal int extractionHaulGoal;

	internal bool extractionPointActive;

	internal List<GameObject> extractionPointList = new List<GameObject>();

	internal ExtractionPoint extractionPointCurrent;

	internal bool extractionPointsFetched;

	[HideInInspector]
	public bool extractionPointDeductionDone;

	internal bool allExtractionPointsCompleted;

	public static RoundDirector instance;

	internal List<PhysGrabObject> physGrabObjects;

	public List<GameObject> dollarHaulList = new List<GameObject>();

	public List<ItemValuableBox> valuableBoxHaulList = new List<ItemValuableBox>();

	public List<CosmeticWorldObject> cosmeticWorldObjects = new List<CosmeticWorldObject>();

	internal List<SemiFunc.Rarity> cosmeticWorldObjectsExtracted = new List<SemiFunc.Rarity>();

	[Space]
	public Sound lightsTurnOffSound;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		physGrabObjects = new List<PhysGrabObject>();
	}

	private IEnumerator StartRound()
	{
		while (!LevelGenerator.Instance.Generated && haulGoalMax == 0)
		{
			yield return new WaitForSeconds(0.5f);
		}
		yield return new WaitForSeconds(0.1f);
		if (GameManager.instance.gameMode == 0 || PhotonNetwork.IsMasterClient)
		{
			float num = (float)haulGoalMax * 0.7f;
			num = ((!(SemiFunc.RunGetDifficultyMultiplier2() > 0f)) ? (num * haulGoalCurve1.Evaluate(SemiFunc.RunGetDifficultyMultiplier1())) : (num * haulGoalCurve2.Evaluate(SemiFunc.RunGetDifficultyMultiplier2())));
			if (debugLowHaul || SemiFunc.RunIsTutorial() || SemiFunc.RunIsRecording())
			{
				num = 1000 * extractionPoints;
			}
			StartRoundLogic((int)num);
			if (GameManager.instance.gameMode == 1)
			{
				photonView.RPC("StartRoundRPC", RpcTarget.All, haulGoal);
			}
		}
		extractionPointsFetched = true;
	}

	private void StartRoundLogic(int value)
	{
		currentHaul = 0;
		currentHaulMax = 0;
		deadPlayers = 0;
		haulGoal = value;
	}

	[PunRPC]
	private void StartRoundRPC(int value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			StartRoundLogic(value);
		}
	}

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		photonView.TransferOwnership(PhotonNetwork.MasterClient);
		extractionPointsFetched = false;
		StartCoroutine(StartRound());
	}

	public void PhysGrabObjectAdd(PhysGrabObject _physGrabObject)
	{
		if (!physGrabObjects.Contains(_physGrabObject))
		{
			physGrabObjects.Add(_physGrabObject);
		}
	}

	public void PhysGrabObjectRemove(PhysGrabObject _physGrabObject)
	{
		if (physGrabObjects.Contains(_physGrabObject))
		{
			physGrabObjects.Remove(_physGrabObject);
		}
	}

	private void Update()
	{
		currentHaulMax = (currentHaul = (extractionPointCurrent ? extractionPointCurrent.HalloweenRewardCredit() : 0));
		if (dollarHaulList.Count > 0)
		{
			for (int num = dollarHaulList.Count - 1; num >= 0; num--)
			{
				GameObject gameObject = dollarHaulList[num];
				if (!gameObject)
				{
					dollarHaulList.RemoveAt(num);
				}
				else
				{
					currentHaul += (int)gameObject.GetComponent<ValuableObject>().dollarValueCurrent;
					currentHaulMax += (int)gameObject.GetComponent<ValuableObject>().dollarValueOriginal;
				}
			}
		}
		if (valuableBoxHaulList.Count <= 0)
		{
			return;
		}
		for (int num2 = valuableBoxHaulList.Count - 1; num2 >= 0; num2--)
		{
			ItemValuableBox itemValuableBox = valuableBoxHaulList[num2];
			if (!itemValuableBox)
			{
				valuableBoxHaulList.RemoveAt(num2);
			}
			else
			{
				currentHaul += (int)itemValuableBox.CurrentValue;
			}
		}
	}

	public void RequestExtractionPointActivation(int photonViewID)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("RequestExtractionPointActivationRPC", RpcTarget.MasterClient, photonViewID);
		}
		else
		{
			RequestExtractionPointActivationRPC(photonViewID);
		}
	}

	[PunRPC]
	public void RequestExtractionPointActivationRPC(int photonViewID)
	{
		if (!extractionPointActive && SemiFunc.IsMasterClientOrSingleplayer())
		{
			extractionPointActive = true;
			photonView.RPC("ExtractionPointActivateRPC", RpcTarget.All, photonViewID);
		}
	}

	public void ExtractionPointActivate(int photonViewID)
	{
		if (!extractionPointActive && PhotonNetwork.IsMasterClient)
		{
			photonView.RPC("ExtractionPointActivateRPC", RpcTarget.All, photonViewID);
		}
	}

	[PunRPC]
	public void ExtractionPointActivateRPC(int photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			extractionPointDeductionDone = false;
			extractionPointActive = true;
			GameObject gameObject = PhotonView.Find(photonViewID)?.gameObject;
			if ((bool)gameObject)
			{
				extractionPointCurrent = gameObject.GetComponent<ExtractionPoint>();
				extractionPointCurrent.ButtonPress();
				ExtractionPointsLock(gameObject);
			}
		}
	}

	public void ExtractionPointsLock(GameObject _exceptMe)
	{
		foreach (GameObject extractionPoint in extractionPointList)
		{
			if (!(extractionPoint == _exceptMe))
			{
				extractionPoint.GetComponent<ExtractionPoint>().UpdateLock(locked: true);
			}
		}
	}

	public void ExtractionCompleted()
	{
		extractionPointsCompleted++;
		if (extractionPointsCompleted < extractionPoints && SemiFunc.RunIsLevel() && TutorialDirector.instance.TutorialSettingCheck(DataDirector.Setting.TutorialMultipleExtractions, 1))
		{
			TutorialDirector.instance.ActivateTip("Multiple Extractions", 2f, _interrupt: false);
		}
	}

	public void ExtractionCompletedAllCheck()
	{
		if (!SemiFunc.RunIsShop() && extractionPointsCompleted >= extractionPoints - 1 && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ExtractionCompletedAllRPC", RpcTarget.All);
			}
			else
			{
				ExtractionCompletedAllRPC();
			}
		}
	}

	public void CosmeticWorldObjectExtracted(SemiFunc.Rarity _rarity)
	{
		cosmeticWorldObjectsExtracted.Add(_rarity);
	}

	public void ExtractionPointsUnlock()
	{
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("ExtractionPointsUnlockRPC", RpcTarget.All);
			}
		}
		else
		{
			ExtractionPointsUnlockRPC();
		}
	}

	[PunRPC]
	public void ExtractionPointsUnlockRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		foreach (GameObject extractionPoint in extractionPointList)
		{
			extractionPoint.GetComponent<ExtractionPoint>().UpdateLock(locked: false);
		}
		extractionPointCurrent = null;
	}

	public void HaulCheck()
	{
		currentHaul = (extractionPointCurrent ? extractionPointCurrent.HalloweenRewardCredit() : 0);
		List<GameObject> list = new List<GameObject>();
		foreach (GameObject dollarHaul in dollarHaulList)
		{
			if (!dollarHaul)
			{
				list.Add(dollarHaul);
				continue;
			}
			ValuableObject component = dollarHaul.GetComponent<ValuableObject>();
			if ((bool)component)
			{
				component.roomVolumeCheck.CheckSet();
				if (!component.roomVolumeCheck.inExtractionPoint)
				{
					list.Add(dollarHaul);
					continue;
				}
				currentHaul += (int)component.dollarValueCurrent;
				component.committedToExtraction = true;
			}
		}
		foreach (GameObject item in list)
		{
			dollarHaulList.Remove(item);
		}
		for (int num = valuableBoxHaulList.Count - 1; num >= 0; num--)
		{
			ItemValuableBox itemValuableBox = valuableBoxHaulList[num];
			if (!itemValuableBox)
			{
				valuableBoxHaulList.RemoveAt(num);
			}
			else
			{
				currentHaul += (int)itemValuableBox.CurrentValue;
			}
		}
	}

	[PunRPC]
	private void ExtractionCompletedAllRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			allExtractionPointsCompleted = true;
			AudioScare.instance.PlayImpact();
			lightsTurnOffSound.Play(base.transform.position);
			GameDirector.instance.CameraShake.Shake(3f, 1f);
			GameDirector.instance.CameraImpact.Shake(5f, 0.1f);
			if (SemiFunc.RunIsLevel() && TutorialDirector.instance.TutorialSettingCheck(DataDirector.Setting.TutorialFinalExtraction, 1))
			{
				TutorialDirector.instance.ActivateTip("Final Extraction", 0.5f, _interrupt: false);
			}
		}
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			if (stream.IsWriting)
			{
				stream.SendNext(currentHaul);
				stream.SendNext(haulGoal);
			}
			else
			{
				currentHaul = (int)stream.ReceiveNext();
				haulGoal = (int)stream.ReceiveNext();
			}
		}
	}
}
