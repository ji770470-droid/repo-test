using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Enemy - _____", menuName = "Other/Enemy Setup", order = 0)]
public class EnemySetup : ScriptableObject
{
	public enum Status
	{
		WIP = 0,
		Finalized = 1
	}

	public Status status;

	public List<PrefabRef> spawnObjects;

	public bool levelsCompletedCondition;

	[Range(0f, 10f)]
	public int levelsCompletedMin;

	[Range(0f, 10f)]
	public int levelsCompletedMax = 10;

	[Space]
	public RarityPreset rarityPreset;

	[Space]
	public int runsPlayed;

	internal Color GetStatusColor()
	{
		return status switch
		{
			Status.WIP => new Color32(byte.MaxValue, 16, 0, byte.MaxValue), 
			Status.Finalized => new Color32(0, byte.MaxValue, 2, byte.MaxValue), 
			_ => Color.white, 
		};
	}
}
