using UnityEngine;

public class ValuableVolumeDebugDisplay : MonoBehaviour
{
	public ValuableVolume.Type VolumeType;

	[SerializeField]
	private DebugValuableMeshes debugValuableMeshes;

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.92f, 0.02f, 0.3f);
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Mesh mesh = null;
		if ((bool)debugValuableMeshes)
		{
			mesh = VolumeType switch
			{
				ValuableVolume.Type.Tiny => debugValuableMeshes.tiny, 
				ValuableVolume.Type.Small => debugValuableMeshes.small, 
				ValuableVolume.Type.Medium => debugValuableMeshes.medium, 
				ValuableVolume.Type.Big => debugValuableMeshes.big, 
				ValuableVolume.Type.Wide => debugValuableMeshes.wide, 
				ValuableVolume.Type.Tall => debugValuableMeshes.tall, 
				ValuableVolume.Type.VeryTall => debugValuableMeshes.veryTall, 
				_ => null, 
			};
		}
		Gizmos.DrawMesh(mesh, Vector3.zero, Quaternion.identity, Vector3.one);
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.yellow;
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Mesh mesh = null;
		if ((bool)debugValuableMeshes)
		{
			mesh = VolumeType switch
			{
				ValuableVolume.Type.Tiny => debugValuableMeshes.tiny, 
				ValuableVolume.Type.Small => debugValuableMeshes.small, 
				ValuableVolume.Type.Medium => debugValuableMeshes.medium, 
				ValuableVolume.Type.Big => debugValuableMeshes.big, 
				ValuableVolume.Type.Wide => debugValuableMeshes.wide, 
				ValuableVolume.Type.Tall => debugValuableMeshes.tall, 
				ValuableVolume.Type.VeryTall => debugValuableMeshes.veryTall, 
				_ => null, 
			};
		}
		Gizmos.DrawWireMesh(mesh, Vector3.zero, Quaternion.identity, Vector3.one);
	}
}
