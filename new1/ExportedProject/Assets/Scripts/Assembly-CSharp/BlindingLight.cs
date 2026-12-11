using UnityEngine;
using UnityEngine.Serialization;

public class BlindingLight : MonoBehaviour
{
	[FormerlySerializedAs("light")]
	public GameObject lightObject;

	private PropLight lightComponent;

	public float maxDistance = 6f;

	public bool rayCast;

	public float rayCastOffset;

	private bool lineOfSight;

	private int layerMask;

	private bool blinding;

	[Tooltip("Disables blinding effect if player has bloom off in settings")]
	public bool bloomOverrideDisable;

	private bool bloomDisabled;

	private void Start()
	{
		lightComponent = lightObject.GetComponentInChildren<PropLight>();
		layerMask = (int)SemiFunc.LayerMaskGetVisionObstruct() & ~LayerMask.GetMask("Player");
		bloomDisabled = bloomOverrideDisable && DataDirector.instance.SettingValueFetch(DataDirector.Setting.Bloom) == 0;
	}

	private void Update()
	{
		if (SemiFunc.PerSecond(0.1f, this))
		{
			bloomDisabled = bloomOverrideDisable && DataDirector.instance.SettingValueFetch(DataDirector.Setting.Bloom) == 0;
		}
		if (lightObject.activeSelf && !lightComponent.turnedOff && !bloomDisabled)
		{
			blinding = SemiFunc.BlindingLightBloomEffect(blinding, lightObject.transform, base.gameObject, maxDistance, !rayCast || lineOfSight);
			if (rayCast && blinding && SemiFunc.PerSecond(15f, this))
			{
				Vector3 vector = lightObject.transform.position + lightObject.transform.forward * rayCastOffset;
				Vector3 vector2 = CameraUtils.Instance.MainCamera.transform.position - vector;
				float magnitude = vector2.magnitude;
				lineOfSight = !Physics.Raycast(vector, vector2 / magnitude, magnitude, layerMask, QueryTriggerInteraction.Ignore);
			}
		}
	}
}
