using UnityEngine;

public class WizardAquaHabitatEffect : MonoBehaviour
{
	internal WizardAquaHabitat parent;

	internal PhysGrabObject physGrabObject;

	private void Update()
	{
		if (SemiFunc.PerSecond(5f, this) && parent.effectObjects.Find((WizardAquaHabitat.EffectObject x) => x.physGrabObject == physGrabObject) == null)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
