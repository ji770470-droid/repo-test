using UnityEngine;

public class ProgressionManager : MonoBehaviour
{
	public static ProgressionManager instance;

	public float roundPointsHauling;

	public float roundPointsScouting;

	public float roundPointsCombat;

	public float roundPointsSupport;

	public float roundPointsTotalHaul;

	public bool roundPointsBonusAllSurvived;

	public bool roundPointsBonusNoDeaths = true;

	public float penaltyDeath;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		if (instance == null)
		{
			instance = this;
		}
		else if (instance != this)
		{
			Object.Destroy(base.gameObject);
		}
	}

	public void BonusNoDeathsFailed()
	{
		roundPointsBonusNoDeaths = false;
	}

	public void BonusAllSurvivedAchieved()
	{
		roundPointsBonusAllSurvived = true;
	}

	public void ResetAllPointsAtStartOfRound()
	{
		roundPointsHauling = 0f;
		roundPointsScouting = 0f;
		roundPointsCombat = 0f;
		roundPointsSupport = 0f;
		roundPointsTotalHaul = 0f;
		roundPointsBonusAllSurvived = false;
		roundPointsBonusNoDeaths = true;
	}
}
