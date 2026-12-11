using UnityEngine;

public class AssetManager : MonoBehaviour
{
	public PhysicsMaterial physicMaterialStickyExtreme;

	public PhysicsMaterial physicMaterialSlipperyExtreme;

	public PhysicsMaterial physicMaterialSlippery;

	public PhysicsMaterial physicMaterialDefault;

	public PhysicsMaterial physicMaterialPlayerMove;

	public PhysicsMaterial physicMaterialPlayerIdle;

	public PhysicsMaterial physicMaterialPhysGrabObject;

	public PhysicsMaterial physicMaterialSlipperyPlus;

	public AnimationCurve animationCurveImpact;

	public AnimationCurve animationCurveWooshAway;

	public AnimationCurve animationCurveWooshIn;

	public AnimationCurve animationCurveInOut;

	public AnimationCurve animationCurveClickInOut;

	public AnimationCurve animationCurveEaseInOut;

	public AnimationCurve animationCurvePopOut;

	public Sound soundEquip;

	public Sound soundUnequip;

	public Sound soundDeviceTurnOn;

	public Sound soundDeviceTurnOff;

	public Sound batteryChargeSound;

	public Sound batteryDrainSound;

	public Sound batteryLowBeep;

	public Sound batteryLowWarning;

	public GameObject enemyValuableSmall;

	public GameObject enemyValuableMedium;

	public GameObject enemyValuableBig;

	public GameObject surplusValuableSmall;

	public GameObject surplusValuableMedium;

	public GameObject surplusValuableBig;

	public GameObject prefabTeleportEffect;

	public GameObject debugEnemyInvestigate;

	public GameObject debugLevelPointError;

	public GameObject debugCube;

	public GameObject debugSphere;

	public GameObject deathPitSaveEffect;

	public GameObject debugNavMeshError;

	public GameObject physImpactEffect;

	public Sound physImpactEffectSound;

	internal Color colorYellow = new Color(1f, 0.55f, 0f);

	internal Camera mainCamera;

	internal Vector3 physDisabledPosition = new Vector3(0f, 3000f, 0f);

	public static AssetManager instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		if (instance == null)
		{
			instance = this;
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
		mainCamera = Camera.main;
	}

	public void PhysImpactEffect(Vector3 _position)
	{
		physImpactEffectSound.Play(_position);
		Object.Instantiate(physImpactEffect, _position, Quaternion.identity);
	}
}
