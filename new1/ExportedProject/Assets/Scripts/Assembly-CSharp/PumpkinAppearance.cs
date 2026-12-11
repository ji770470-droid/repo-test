using System;
using UnityEngine;

public class PumpkinAppearance : MonoBehaviour
{
	[Serializable]
	public class Variant
	{
		public Mesh mesh;

		public Material material;

		public Vector3 localPosition;

		public Quaternion localRotation = Quaternion.identity;

		public Vector3 localScale = Vector3.one;
	}

	public MeshFilter meshFilter;

	public MeshRenderer meshRenderer;

	public Variant[] variants;

	private int currentVariant;

	private void Awake()
	{
		VariantSet(currentVariant);
	}

	public void VariantSet(int index)
	{
		if (variants == null || index < 0 || index >= variants.Length)
		{
			return;
		}
		Variant variant = variants[index];
		if (variant != null && (bool)variant.mesh && (bool)variant.material)
		{
			currentVariant = index;
			if (!meshFilter)
			{
				meshFilter = GetComponent<MeshFilter>();
			}
			if (!meshRenderer)
			{
				meshRenderer = GetComponent<MeshRenderer>();
			}
			if ((bool)meshFilter && (bool)meshRenderer)
			{
				base.transform.localPosition = variant.localPosition;
				base.transform.localRotation = variant.localRotation;
				base.transform.localScale = variant.localScale;
				meshFilter.sharedMesh = variant.mesh;
				meshRenderer.sharedMaterial = variant.material;
			}
		}
	}
}
