using UnityEngine;

public class LobbyObjectScroller : MonoBehaviour
{
	public float scrollSpeed = 12f;

	public float maxDistanceX = 80f;

	internal Renderer recycleVisibilityRenderer;

	private Plane[] recyclePlanes;

	private float offsetX = -22f;

	private TruckLandscapeScroller truck;

	private void Start()
	{
		truck = GetComponentInParent<TruckLandscapeScroller>();
		if (truck != null)
		{
			scrollSpeed *= truck.truckSpeed;
		}
	}

	private void Update()
	{
		base.transform.position += Vector3.right * scrollSpeed * Time.deltaTime;
		if (base.transform.position.x > maxDistanceX + offsetX && RecyclePositionGet(out var _position))
		{
			base.transform.position = _position;
		}
	}

	private bool RecyclePositionGet(out Vector3 _position)
	{
		_position = new Vector3(0f - maxDistanceX + offsetX, base.transform.position.y, base.transform.position.z);
		if (!recycleVisibilityRenderer)
		{
			return true;
		}
		Camera camera = SemiFunc.MainCamera();
		if (!camera)
		{
			return false;
		}
		if (recyclePlanes == null)
		{
			recyclePlanes = new Plane[6];
		}
		GeometryUtility.CalculateFrustumPlanes(camera, recyclePlanes);
		Bounds bounds = recycleVisibilityRenderer.bounds;
		bounds.Expand(4f);
		if (GeometryUtility.TestPlanesAABB(recyclePlanes, bounds))
		{
			return false;
		}
		float num = float.NegativeInfinity;
		Plane[] array = recyclePlanes;
		for (int i = 0; i < array.Length; i++)
		{
			Plane plane = array[i];
			if (!(plane.normal.x <= 0.0001f))
			{
				Vector3 normal = plane.normal;
				float num2 = Mathf.Abs(normal.x) * bounds.extents.x + Mathf.Abs(normal.y) * bounds.extents.y + Mathf.Abs(normal.z) * bounds.extents.z;
				float num3 = base.transform.position.x - (plane.GetDistanceToPoint(bounds.center) + num2) / normal.x;
				num = Mathf.Max(num, num3);
			}
		}
		_position.x = Mathf.Min(_position.x, num - 1f);
		return true;
	}
}
