using System;
using System.Collections.Generic;
using UnityEngine;

public class CosmeticSwitchCondition : MonoBehaviour
{
	[Serializable]
	public class Setup
	{
		public string setupName;

		private bool active;

		private bool spawned;

		private bool initialized;

		[Space]
		public Transform transformActive;

		public Transform transformInactive;

		[Space]
		public List<SemiFunc.CosmeticType> cosmeticTypes;

		[Space]
		public List<CosmeticCustomCondition.Type> customTypes;

		[Space]
		public List<PlayerAvatarVisuals.Pose> playerPoses;

		public List<CosmeticAsset> cosmetics;

		public void SpawnedSet()
		{
			spawned = true;
		}

		public void SetActive(bool _active)
		{
			if (!initialized)
			{
				if ((bool)transformActive && transformActive.gameObject.activeInHierarchy)
				{
					active = true;
				}
				initialized = true;
			}
			if (active == _active)
			{
				return;
			}
			active = _active;
			if (active)
			{
				if ((bool)transformActive)
				{
					transformActive.gameObject.SetActive(value: true);
				}
				if ((bool)transformInactive)
				{
					transformInactive.gameObject.SetActive(value: false);
				}
			}
			else
			{
				if ((bool)transformActive)
				{
					transformActive.gameObject.SetActive(value: false);
				}
				if ((bool)transformInactive)
				{
					transformInactive.gameObject.SetActive(value: true);
				}
			}
		}

		private IEnumerable<CosmeticCustomCondition.Type> GetCosmeticCustomConditionTypes()
		{
			return CosmeticCustomCondition.GetTypes();
		}

		private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
		{
			return SemiFunc.CosmeticGetTypes();
		}
	}

	public List<Setup> setups;

	internal PlayerCosmetics playerCosmetics;

	private void Awake()
	{
		foreach (Setup setup in setups)
		{
			setup.SpawnedSet();
		}
		if (Debug.isDebugBuild && GetComponents<CosmeticSwitchCondition>().Length > 1)
		{
			Cosmetic componentInParent = GetComponentInParent<Cosmetic>();
			Debug.LogError("<b><color=yellow>" + componentInParent.name.Replace("(Clone)", "") + "</color></b> has multiple <b>Switch Conditions</b> on the same game object!", base.gameObject);
		}
	}
}
