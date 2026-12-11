using UnityEngine;

public class HealthDrainerPopUp : MonoBehaviour
{
	private VirusPopUp virusPopUp;

	private PlayerAvatar targetPlayer;

	private float drainInterval = 1f;

	private float drainTimer;

	private int drainAmount = 1;

	private void Start()
	{
		virusPopUp = GetComponentInParent<VirusPopUp>();
		targetPlayer = virusPopUp.GetPlayerTarget();
	}

	private void Update()
	{
		if ((bool)targetPlayer && targetPlayer.isLocal)
		{
			drainTimer += Time.deltaTime;
			if (drainTimer >= drainInterval)
			{
				drainTimer = 0f;
				targetPlayer.playerHealth.Hurt(drainAmount, savingGrace: false);
			}
		}
	}
}
