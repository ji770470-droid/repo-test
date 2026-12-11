using UnityEngine;

public class BreakableFloorCondition : MonoBehaviour
{
	internal bool conditionCheck;

	public virtual void BreakImpulse()
	{
	}

	public virtual bool ConditionCheck()
	{
		return true;
	}
}
