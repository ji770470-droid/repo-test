using UnityEngine;

public class CosmeticWorldObjectHealth : MonoBehaviour
{
	public Transform ringTransform;

	public Transform rotationHelperTransform;

	public Transform forwardTransform;

	[Space]
	public Transform healthTransform;

	public MeshRenderer healthRenderer;

	internal Material healthMaterial;

	[Space]
	public MeshRenderer grabIconRenderer;

	[ColorUsage(true, true)]
	public Color grabIconColorInactive;

	[ColorUsage(true, true)]
	public Color grabIconColorActive;

	internal Material grabIconMaterial;

	[Space]
	public Transform buttonTransform;

	private void Awake()
	{
		healthMaterial = healthRenderer.material;
		grabIconMaterial = grabIconRenderer.material;
	}
}
