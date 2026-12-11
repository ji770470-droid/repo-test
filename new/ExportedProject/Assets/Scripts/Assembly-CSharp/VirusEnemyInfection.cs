using System.Collections.Generic;
using UnityEngine;

public class VirusEnemyInfection : MonoBehaviour
{
	private PlayerAvatar targetPlayer;

	private float virusLifeTime = 60f;

	private float virusLifeTimer;

	private float virusPopUpHeightVariation = 0.5f;

	private float popUpSpawnDistance;

	private float virusWindowPopDelay = 0.5f;

	private float virusWindowPopTimer;

	private int popUpWindowMaxAmount = 10;

	private int popUpsSpawned;

	public List<GameObject> popUpWindowTypes = new List<GameObject>();

	private Vector2 popUpSpawnTimeIntervalRange = new Vector2(1f, 3f);

	private float popUpSpawnTimer;

	private List<GameObject> instansiatedPopUpWindows = new List<GameObject>();

	private void Update()
	{
		virusLifeTimer += Time.deltaTime;
		instansiatedPopUpWindows.RemoveAll((GameObject _popUp) => !_popUp);
		if (virusLifeTimer >= virusLifeTime)
		{
			if (instansiatedPopUpWindows.Count <= 0)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			virusWindowPopTimer += Time.deltaTime;
			if (virusWindowPopTimer >= virusWindowPopDelay)
			{
				virusWindowPopTimer = 0f;
				GameObject obj = instansiatedPopUpWindows[0];
				instansiatedPopUpWindows.RemoveAt(0);
				obj.GetComponent<VirusPopUp>().DestroyPopUp();
			}
		}
		else if (instansiatedPopUpWindows.Count < popUpWindowMaxAmount)
		{
			if (popUpSpawnTimer <= 0f)
			{
				SpawnPopUpWindow();
				popUpSpawnTimer = Random.Range(popUpSpawnTimeIntervalRange.x, popUpSpawnTimeIntervalRange.y);
			}
			else
			{
				popUpSpawnTimer -= Time.deltaTime;
			}
		}
	}

	private void SpawnPopUpWindow()
	{
		if (popUpWindowTypes.Count > 0)
		{
			List<PlayerAvatar> list = SemiFunc.PlayerGetList();
			if (list.Count > 0)
			{
				float angle = Random.Range(0f, 360f);
				float yOffset = Random.Range(0f - virusPopUpHeightVariation, virusPopUpHeightVariation);
				PlayerAvatar playerAvatar = list[0];
				GameObject gameObject = Object.Instantiate(popUpWindowTypes[Random.Range(0, popUpWindowTypes.Count)], playerAvatar.playerAvatarVisuals.transform.position, Quaternion.identity);
				VirusPopUp component = gameObject.GetComponent<VirusPopUp>();
				component.SetUp(angle, yOffset, playerAvatar);
				component.AdjustDistance(popUpSpawnDistance);
				popUpSpawnDistance -= 0.05f;
				instansiatedPopUpWindows.Add(gameObject);
			}
		}
	}
}
