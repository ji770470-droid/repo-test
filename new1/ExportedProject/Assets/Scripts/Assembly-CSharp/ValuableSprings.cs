using System;
using System.Collections.Generic;
using UnityEngine;

public class ValuableSprings : MonoBehaviour
{
	[Serializable]
	public class ValuableSpring
	{
		public string name;

		public SpringQuaternionSystem springSystem;

		public bool Setup(Cosmetic _cosmetic)
		{
			if (Debug.isDebugBuild && (springSystem.target == null || springSystem.transform == null))
			{
				Debug.LogError("<b><color=yellow>" + _cosmetic?.name.Replace("(Clone)", "") + "</color></b> has springs with missing transforms!", _cosmetic?.gameObject);
				return false;
			}
			return true;
		}
	}

	public List<ValuableSpring> springs;

	private void Update()
	{
		foreach (ValuableSpring spring in springs)
		{
			spring.springSystem.UpdateWorldSpace();
		}
	}
}
