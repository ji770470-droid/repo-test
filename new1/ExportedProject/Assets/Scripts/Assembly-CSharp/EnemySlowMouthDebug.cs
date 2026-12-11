using UnityEngine;

public class EnemySlowMouthDebug : MonoBehaviour
{
	public PlayerAvatarVisuals playerAvatarVisuals;

	public GameObject localPlayerJaw;

	private bool spawned;

	private void Start()
	{
		if (!DebugComputerCheck.instance || DebugComputerCheck.instance.DebugDisable || !DebugComputerCheck.instance.PlayerDebug || !DebugComputerCheck.instance.DebugSlowMouth)
		{
			Object.Destroy(this);
		}
	}

	private void Update()
	{
		if (!spawned)
		{
			GameObject obj = Object.Instantiate(localPlayerJaw, base.transform.position, Quaternion.identity, playerAvatarVisuals.transform);
			obj.transform.localPosition = Vector3.zero;
			obj.transform.localRotation = Quaternion.identity;
			EnemySlowMouthAttached component = obj.GetComponent<EnemySlowMouthAttached>();
			component.showDebug = true;
			component.playerTarget = playerAvatarVisuals.playerAvatar;
			Transform attachPointJawTop = playerAvatarVisuals.attachPointJawTop;
			component.otherTopJawTransform.parent = attachPointJawTop;
			component.otherTopJawTransform.localPosition = Vector3.zero;
			component.otherTopJawTransform.rotation = Quaternion.identity;
			component.otherTopJawTransform.localRotation = Quaternion.identity;
			Transform attachPointJawBottom = playerAvatarVisuals.attachPointJawBottom;
			component.otherBotJawTransform.parent = attachPointJawBottom;
			component.otherBotJawTransform.localPosition = Vector3.zero;
			component.otherBotJawTransform.rotation = Quaternion.identity;
			component.otherBotJawTransform.localRotation = Quaternion.identity;
			component.debug = true;
			spawned = true;
		}
		playerAvatarVisuals.playerCosmetics.ConditionCustomSet(CosmeticCustomCondition.Type.Enemy_SlowMouth);
	}
}
