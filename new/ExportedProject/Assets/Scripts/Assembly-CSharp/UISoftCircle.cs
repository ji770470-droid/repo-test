using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Graphic))]
public class UISoftCircle : UIBehaviour, IMaterialModifier
{
	private Graphic image;

	private Material circleMaterial;

	private Vector2 circleCenter;

	private float circleRadius;

	private float circleFeather;

	private float circleBlend;

	private static readonly int imageRectID = Shader.PropertyToID("_ImageRect");

	private static readonly int imageUVID = Shader.PropertyToID("_ImageUV");

	private static readonly int circleID = Shader.PropertyToID("_Circle");

	private static readonly int circleBlendID = Shader.PropertyToID("_CircleBlend");

	protected override void Awake()
	{
		base.Awake();
		image = GetComponent<Graphic>();
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		if (!image)
		{
			image = GetComponent<Graphic>();
		}
		image.SetMaterialDirty();
	}

	protected override void OnDisable()
	{
		if ((bool)image)
		{
			image.SetMaterialDirty();
		}
		if ((bool)circleMaterial)
		{
			Object.Destroy(circleMaterial);
		}
		circleMaterial = null;
		base.OnDisable();
	}

	protected override void OnRectTransformDimensionsChange()
	{
		base.OnRectTransformDimensionsChange();
		CircleMaterialUpdate();
	}

	public void CircleSet(Vector2 center, float radius, float feather, float blend)
	{
		circleCenter = center;
		circleRadius = Mathf.Max(0f, radius);
		circleFeather = Mathf.Max(0.001f, feather);
		circleBlend = Mathf.Clamp01(blend);
		CircleMaterialUpdate();
	}

	public Material GetModifiedMaterial(Material baseMaterial)
	{
		if (!IsActive())
		{
			return baseMaterial;
		}
		if (!circleMaterial)
		{
			Shader shader = Resources.Load<Shader>("UI Soft Circle");
			if (!shader)
			{
				return baseMaterial;
			}
			circleMaterial = new Material(shader)
			{
				name = "UI Soft Circle",
				hideFlags = HideFlags.HideAndDontSave
			};
		}
		circleMaterial.CopyPropertiesFromMaterial(baseMaterial);
		CircleMaterialUpdate();
		return circleMaterial;
	}

	private void CircleMaterialUpdate()
	{
		if ((bool)circleMaterial && (bool)image)
		{
			Rect rect = image.rectTransform.rect;
			Rect rect2 = ((image is RawImage rawImage) ? rawImage.uvRect : new Rect(0f, 0f, 1f, 1f));
			float z = Mathf.Lerp(rect.size.magnitude, circleRadius, circleBlend);
			circleMaterial.SetVector(imageRectID, new Vector4(rect.x, rect.y, rect.width, rect.height));
			circleMaterial.SetVector(imageUVID, new Vector4(rect2.x, rect2.y, rect2.width, rect2.height));
			circleMaterial.SetVector(circleID, new Vector4(circleCenter.x, circleCenter.y, z, circleFeather));
			circleMaterial.SetFloat(circleBlendID, (circleBlend > 0f) ? 1f : 0f);
		}
	}
}
