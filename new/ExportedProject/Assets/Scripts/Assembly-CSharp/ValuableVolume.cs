using System.Collections;
using UnityEngine;

public class ValuableVolume : MonoBehaviour
{
	public enum Type
	{
		Tiny = 0,
		Small = 1,
		Medium = 2,
		Big = 3,
		Wide = 4,
		Tall = 5,
		VeryTall = 6
	}

	public Type VolumeType;

	[HideInInspector]
	public Module Module;

	[SerializeField]
	private DebugValuableMeshes debugValuableMeshes;

	private void Start()
	{
		Module = GetComponentInParent<Module>();
	}

	public void Setup()
	{
		ValuablePropSwitch componentInParent = GetComponentInParent<ValuablePropSwitch>();
		if ((bool)componentInParent && base.transform.parent != componentInParent.ValuableParent.transform)
		{
			Debug.LogError("Valuable Volume: Child of ValuablePropSwitch but not valuable parent...", base.gameObject);
		}
		if (!base.isActiveAndEnabled)
		{
			return;
		}
		if (Debug.isDebugBuild)
		{
			StartCoroutine(SafetyCheck());
		}
		foreach (ValuableObject valuable in ValuableDirector.instance.valuableList)
		{
			if ((bool)valuable && valuable.volumeType == VolumeType && Vector3.Distance(valuable.spawnPosition, base.transform.position) < 0.1f)
			{
				valuable.transform.parent = base.transform.parent;
				return;
			}
		}
		foreach (CosmeticWorldObject cosmeticWorldObject in RoundDirector.instance.cosmeticWorldObjects)
		{
			if ((bool)cosmeticWorldObject && cosmeticWorldObject.valuableVolumeDebugDisplay.VolumeType == VolumeType && Vector3.Distance(cosmeticWorldObject.spawnPosition, base.transform.position) < 0.1f)
			{
				cosmeticWorldObject.transform.parent = base.transform.parent;
				break;
			}
		}
	}

	public Collider[] OverlapBoxCheck(LayerMask _layerMask)
	{
		OverlapBoxDataGet(out var _position, out var _halfExtents);
		return Physics.OverlapBox(_position, _halfExtents, base.transform.rotation, _layerMask, QueryTriggerInteraction.Ignore);
	}

	private void OverlapBoxDataGet(out Vector3 _position, out Vector3 _halfExtents)
	{
		Mesh mesh = null;
		if ((bool)debugValuableMeshes)
		{
			mesh = VolumeType switch
			{
				Type.Tiny => debugValuableMeshes.tiny, 
				Type.Small => debugValuableMeshes.small, 
				Type.Medium => debugValuableMeshes.medium, 
				Type.Big => debugValuableMeshes.big, 
				Type.Wide => debugValuableMeshes.wide, 
				Type.Tall => debugValuableMeshes.tall, 
				Type.VeryTall => debugValuableMeshes.veryTall, 
				_ => null, 
			};
		}
		Vector3 vector = (mesh ? mesh.bounds.size : Vector3.one);
		_position = base.transform.position + base.transform.forward * vector.z / 2f + base.transform.up * vector.y / 2f + Vector3.up * 0.01f;
		_halfExtents = vector / 2f;
	}

	private IEnumerator SafetyCheck()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return null;
		}
		Collider[] array = OverlapBoxCheck(LayerMask.GetMask("Default"));
		if (array.Length == 0)
		{
			yield break;
		}
		string text = "not found";
		Module componentInParent = GetComponentInParent<Module>();
		if ((bool)componentInParent)
		{
			text = componentInParent.gameObject.name;
		}
		Debug.LogError("Valuable Volume: Overlapping colliders:");
		Debug.LogError("     Volume Name: " + base.gameObject.name, base.gameObject);
		Debug.LogError("     Volume Module: " + text, componentInParent?.gameObject);
		if ((bool)componentInParent)
		{
			Debug.LogError("     Volume Local Position: " + componentInParent.transform.InverseTransformPoint(base.transform.position));
		}
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			text = "not found";
			componentInParent = collider.gameObject.GetComponentInParent<Module>();
			if ((bool)componentInParent)
			{
				text = componentInParent.gameObject.name;
			}
			Debug.LogError("          Collider: " + collider.gameObject.name, collider.gameObject);
			Debug.LogError("          Collider Module: " + text, componentInParent?.gameObject);
			if ((bool)componentInParent)
			{
				Debug.LogError("          Collider Local Position: " + componentInParent.transform.InverseTransformPoint(collider.transform.position));
			}
			Debug.LogError(" ");
		}
	}
}
