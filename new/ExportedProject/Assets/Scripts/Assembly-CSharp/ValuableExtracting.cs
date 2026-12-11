using UnityEngine;

public class ValuableExtracting : MonoBehaviour
{
	private MeshFilter meshFilter;

	private MeshRenderer meshRenderer;

	private float upwardSpeed;

	private float rotationSpeed;

	private float maxDistance;

	private Vector3 startPosition;

	private bool initialized;

	public void Initialize(Mesh mesh, Material[] materials, Vector3 scale, float upwardSpeed, float rotationSpeed, float maxDistance)
	{
		meshFilter = GetComponent<MeshFilter>();
		meshRenderer = GetComponent<MeshRenderer>();
		if ((bool)meshFilter)
		{
			meshFilter.sharedMesh = mesh;
		}
		if ((bool)meshRenderer)
		{
			meshRenderer.sharedMaterials = materials;
		}
		base.transform.localScale = scale;
		this.upwardSpeed = upwardSpeed;
		this.rotationSpeed = rotationSpeed;
		this.maxDistance = maxDistance;
		startPosition = base.transform.position;
		initialized = true;
	}

	private void Update()
	{
		if (initialized)
		{
			base.transform.position += Vector3.up * upwardSpeed * Time.deltaTime;
			base.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
			if (Vector3.Distance(startPosition, base.transform.position) >= maxDistance)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}
}
