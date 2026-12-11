using System.Collections.Generic;
using UnityEngine;

public class MineCartRailTrack : MonoBehaviour
{
	public struct RailFrame
	{
		public Vector3 position;

		public Vector3 tangent;

		public Vector3 up;

		public Vector3 right;

		public float distance;

		public float bank;

		public float radius;

		public bool curl;
	}

	public List<MineCartRailTrackPoint> points = new List<MineCartRailTrackPoint>();

	[Tooltip("loops the last point back to the first.")]
	public bool closedLoop;

	public float railWidth = 0.1f;

	public float railHeight = 0.2f;

	public float railSpacing = 0.6f;

	public float railY;

	[Tooltip("longest a segment can be on straights. lower = more, shorter pieces. meters.")]
	public float maxSegmentLength = 1f;

	[Tooltip("most a segment can turn before it splits. lower = denser through turns. degrees.")]
	public float maxSegmentAngle = 8f;

	[Tooltip("overall detail. above 1 = finer, below 1 = coarser.")]
	public float resolutionMultiplier = 1f;

	[Tooltip("hard cap on segments per span so a crazy curve can't blow up the count.")]
	public int maxSegmentsPerSpan = 256;

	[Tooltip("global curve roundness. keep at 1 so a point's 1x = the natural curve.")]
	public float tangentStrength = 1f;

	[Tooltip("rounds any corner too tight for the rails so they can't overlap. tight corners bow off the point a bit, gentle ones don't. cart follows the same path.")]
	public bool limitTurnRadius = true;

	[Tooltip("extra room between the inner rail's inner edge and the turn center. min centerline radius = railSpacing + railWidth/2 + this. bigger = rounder corners. also the rail-pair backstop margin.")]
	public float minTurnRadiusClearance = 0.05f;

	private readonly List<int> sampledPointFrameIndices = new List<int>();

	private List<RailFrame> queryCenterline;

	private float playerCameraCheckTime;

	private bool playerCameraLocal;

	private const float playerCameraCheckInterval = 1f / 15f;

	private const float playerCameraFogDistanceMargin = 5f;

	public bool InPlayerCameraLocal()
	{
		if (Time.unscaledTime < playerCameraCheckTime)
		{
			return playerCameraLocal;
		}
		playerCameraCheckTime = Time.unscaledTime + 1f / 15f;
		playerCameraLocal = false;
		if (!SemiFunc.PlayerCameraLocalGet(out var _camera))
		{
			return false;
		}
		float num = _camera.farClipPlane;
		if (RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogEndDistance > 0f)
		{
			num = Mathf.Min(num, RenderSettings.fogEndDistance + 5f);
		}
		if (!float.IsFinite(num) || num <= 0f)
		{
			return false;
		}
		foreach (MineCartRailTrackPoint point in points)
		{
			if ((bool)point && SemiFunc.InPlayerCameraLocalFrustum(_camera, point.transform.position, num))
			{
				playerCameraLocal = true;
				break;
			}
		}
		return playerCameraLocal;
	}

	private int SpanCount()
	{
		if (points.Count < 2)
		{
			return 0;
		}
		if (!closedLoop)
		{
			return points.Count - 1;
		}
		return points.Count;
	}

	private MineCartRailTrackPoint PointAt(int _index)
	{
		int count = points.Count;
		if (closedLoop)
		{
			return points[(_index % count + count) % count];
		}
		return points[Mathf.Clamp(_index, 0, count - 1)];
	}

	public bool AnyPointMissing()
	{
		foreach (MineCartRailTrackPoint point in points)
		{
			if (!point)
			{
				return true;
			}
		}
		return false;
	}

	private Vector3 CatmullRomRaw(int _spanIndex, float _t)
	{
		Vector3 position = PointAt(_spanIndex - 1).transform.position;
		Vector3 position2 = PointAt(_spanIndex).transform.position;
		Vector3 position3 = PointAt(_spanIndex + 1).transform.position;
		Vector3 position4 = PointAt(_spanIndex + 2).transform.position;
		float num = PointReach(_spanIndex) * tangentStrength * PointAt(_spanIndex).outroMultiplier;
		float num2 = PointReach(_spanIndex + 1) * tangentStrength * PointAt(_spanIndex + 1).introMultiplier;
		Vector3 vector = TangentDir(position3 - position, position3 - position2) * num;
		Vector3 vector2 = TangentDir(position4 - position2, position3 - position2) * num2;
		float num3 = _t * _t;
		float num4 = num3 * _t;
		float num5 = 2f * num4 - 3f * num3 + 1f;
		float num6 = num4 - 2f * num3 + _t;
		float num7 = -2f * num4 + 3f * num3;
		float num8 = num4 - num3;
		return num5 * position2 + num6 * vector + num7 * position3 + num8 * vector2;
	}

	private float PointReach(int _index)
	{
		Vector3 position = PointAt(_index).transform.position;
		float num = Vector3.Distance(PointAt(_index - 1).transform.position, position);
		float num2 = Vector3.Distance(position, PointAt(_index + 1).transform.position);
		if (num < 1E-06f)
		{
			return num2;
		}
		if (num2 < 1E-06f)
		{
			return num;
		}
		return Mathf.Min(num, num2);
	}

	private Vector3 TangentDir(Vector3 _neighborDir, Vector3 _chordDir)
	{
		Vector3 vector = _neighborDir;
		if (vector.sqrMagnitude < 1E-06f)
		{
			vector = _chordDir;
		}
		if (vector.sqrMagnitude < 1E-06f)
		{
			return Vector3.zero;
		}
		return vector.normalized;
	}

	public Vector3 EvaluateSpline(int _spanIndex, float _t)
	{
		return CatmullRomRaw(_spanIndex, _t);
	}

	private float CircumRadius(Vector3 _a, Vector3 _b, Vector3 _c)
	{
		float num = Vector3.Distance(_a, _b);
		float num2 = Vector3.Distance(_b, _c);
		float num3 = Vector3.Distance(_c, _a);
		float num4 = Vector3.Cross(_b - _a, _c - _a).magnitude * 0.5f;
		if (num4 < 1E-07f)
		{
			return float.MaxValue;
		}
		return num * num2 * num3 / (4f * num4);
	}

	private Vector3 EvaluateTangent(int _spanIndex, float _t)
	{
		float num = 0.001f;
		float t = Mathf.Clamp01(_t - num);
		float t2 = Mathf.Clamp01(_t + num);
		Vector3 vector = EvaluateSpline(_spanIndex, t2) - EvaluateSpline(_spanIndex, t);
		if (vector.sqrMagnitude < 1E-06f)
		{
			return base.transform.forward;
		}
		return vector.normalized;
	}

	private float SpanBank(int _span, float _t)
	{
		float bankAngle = PointAt(_span).bankAngle;
		float bankAngle2 = PointAt(_span + 1).bankAngle;
		float t = _t * _t * (3f - 2f * _t);
		return Mathf.Lerp(bankAngle, bankAngle2, t);
	}

	private RailFrame BuildFrame(int _span, float _t, float _distance)
	{
		RailFrame result = default;
		result.position = EvaluateSpline(_span, _t);
		result.tangent = EvaluateTangent(_span, _t);
		result.distance = _distance;
		result.radius = AnalyticHorizontalRadius(_span, _t);
		result.right = Vector3.Cross(Vector3.up, result.tangent);
		if (result.right.sqrMagnitude < 1E-06f)
		{
			result.right = Vector3.Cross(result.tangent, Vector3.forward);
		}
		result.right.Normalize();
		result.up = Vector3.Cross(result.tangent, result.right).normalized;
		float num = (result.bank = SpanBank(_span, _t));
		if (Mathf.Abs(num) > 0.001f)
		{
			Quaternion quaternion = Quaternion.AngleAxis(num, result.tangent);
			result.right = quaternion * result.right;
			result.up = quaternion * result.up;
		}
		return result;
	}

	private float AnalyticHorizontalRadius(int _span, float _t)
	{
		float num = 0.01f;
		Vector3 vector = EvaluateSpline(_span, Mathf.Clamp01(_t - num));
		Vector3 vector2 = EvaluateSpline(_span, _t);
		Vector3 vector3 = EvaluateSpline(_span, Mathf.Clamp01(_t + num));
		vector.y = 0f;
		vector2.y = 0f;
		vector3.y = 0f;
		return CircumRadius(vector, vector2, vector3);
	}

	private void StabilizeFrames(List<RailFrame> _frames)
	{
		if (_frames.Count == 0)
		{
			return;
		}
		Vector3 vector = Vector3.zero;
		bool flag = false;
		for (int i = 0; i < _frames.Count; i++)
		{
			Vector3 normalized = _frames[i].tangent.normalized;
			if (!(normalized.sqrMagnitude < 0.5f))
			{
				Vector3 vector2 = Vector3.Cross(Vector3.up, normalized);
				if (vector2.sqrMagnitude < 0.001f)
				{
					vector2 = (flag ? Vector3.ProjectOnPlane(vector, normalized) : Vector3.Cross(normalized, Vector3.forward));
				}
				vector2 = vector2.normalized;
				if (flag && Vector3.Dot(vector2, vector) < 0f)
				{
					vector2 = -vector2;
				}
				vector = vector2;
				flag = true;
				Vector3 normalized2 = Vector3.Cross(normalized, vector2).normalized;
				Vector3 right = vector2;
				Vector3 up = normalized2;
				float bank = _frames[i].bank;
				if (Mathf.Abs(bank) > 0.01f)
				{
					Quaternion quaternion = Quaternion.AngleAxis(bank, normalized);
					right = (quaternion * vector2).normalized;
					up = (quaternion * normalized2).normalized;
				}
				RailFrame value = _frames[i];
				value.right = right;
				value.up = up;
				_frames[i] = value;
			}
		}
	}

	private int SpanSegmentCount(int _span)
	{
		float num = Mathf.Max(0.0001f, resolutionMultiplier);
		float num2 = Mathf.Max(0.01f, maxSegmentLength / num);
		float num3 = Mathf.Max(0.5f, maxSegmentAngle / num);
		int num4 = 16;
		float num5 = 0f;
		float num6 = 0f;
		Vector3 vector = EvaluateSpline(_span, 0f);
		Vector3 vector2 = EvaluateTangent(_span, 0f);
		for (int i = 1; i <= num4; i++)
		{
			float t = (float)i / (float)num4;
			Vector3 vector3 = EvaluateSpline(_span, t);
			Vector3 vector4 = EvaluateTangent(_span, t);
			num5 += Vector3.Distance(vector, vector3);
			num6 += Vector3.Angle(vector2, vector4);
			vector = vector3;
			vector2 = vector4;
		}
		int num7 = Mathf.CeilToInt(num5 / num2);
		int num8 = Mathf.CeilToInt(num6 / num3);
		return Mathf.Clamp(Mathf.Max(num7, num8), 1, maxSegmentsPerSpan);
	}

	private List<RailFrame> SampleCenterline()
	{
		List<RailFrame> list = new List<RailFrame>();
		sampledPointFrameIndices.Clear();
		int num = SpanCount();
		if (num == 0 || AnyPointMissing())
		{
			return list;
		}
		float num2 = 0f;
		RailFrame item = BuildFrame(0, 0f, 0f);
		list.Add(item);
		sampledPointFrameIndices.Add(0);
		for (int i = 0; i < num; i++)
		{
			int num3 = SpanSegmentCount(i);
			for (int j = 1; j <= num3; j++)
			{
				float t = (float)j / (float)num3;
				RailFrame railFrame = BuildFrame(i, t, 0f);
				num2 = (railFrame.distance = num2 + Vector3.Distance(item.position, railFrame.position));
				list.Add(railFrame);
				item = railFrame;
			}
			sampledPointFrameIndices.Add(list.Count - 1);
		}
		bool flag = ApplyBrokenElevation(list);
		if (LimitCurvature(list) | flag)
		{
			RebuildFrameDerivatives(list);
		}
		StabilizeFrames(list);
		return list;
	}

	private float MinTurnRadius()
	{
		return railSpacing + railWidth * 0.5f + Mathf.Max(0f, minTurnRadiusClearance);
	}

	private int NeighborBefore(int _i, int _count)
	{
		if (_i > 0)
		{
			return _i - 1;
		}
		if (!closedLoop)
		{
			return 0;
		}
		return _count - 2;
	}

	private int NeighborAfter(int _i, int _count)
	{
		if (_i < _count - 1)
		{
			return _i + 1;
		}
		if (!closedLoop)
		{
			return _count - 1;
		}
		return 1;
	}

	private float HorizontalCircumRadius(Vector3 _a, Vector3 _b, Vector3 _c)
	{
		_a.y = 0f;
		_b.y = 0f;
		_c.y = 0f;
		return CircumRadius(_a, _b, _c);
	}

	private bool LimitCurvature(List<RailFrame> _frames)
	{
		if (!limitTurnRadius)
		{
			return false;
		}
		int count = _frames.Count;
		if (count < 3)
		{
			return false;
		}
		float num = MinTurnRadius();
		if (num <= 0f)
		{
			return false;
		}
		bool result = false;
		for (int i = 0; i < 32; i++)
		{
			bool flag = false;
			for (int j = 0; j < count; j++)
			{
				if ((!closedLoop && (j <= 0 || j >= count - 1)) || (closedLoop && j == count - 1))
				{
					continue;
				}
				int index = NeighborBefore(j, count);
				int index2 = NeighborAfter(j, count);
				Vector3 _b = _frames[j].position;
				if (LimitVertex(ref _b, _frames[index].position, _frames[index2].position, num))
				{
					RailFrame value = _frames[j];
					value.position = _b;
					_frames[j] = value;
					if (closedLoop && j == 0)
					{
						RailFrame value2 = _frames[count - 1];
						value2.position = _b;
						_frames[count - 1] = value2;
					}
					flag = true;
					result = true;
				}
			}
			if (!flag)
			{
				break;
			}
		}
		return result;
	}

	private bool LimitVertex(ref Vector3 _b, Vector3 _a, Vector3 _c, float _minRadius)
	{
		Vector3 vector = new Vector3(_a.x, 0f, _a.z);
		Vector3 vector2 = new Vector3(_b.x, 0f, _b.z);
		Vector3 vector3 = new Vector3(_c.x, 0f, _c.z);
		if (HorizontalCircumRadius(vector, vector2, vector3) >= _minRadius)
		{
			return false;
		}
		Vector3 vector4 = (vector + vector3) * 0.5f;
		Vector3 vector5 = vector2 - vector4;
		float magnitude = vector5.magnitude;
		if (magnitude < 1E-06f)
		{
			return false;
		}
		Vector3 vector6 = vector5 / magnitude;
		float num = Vector3.Distance(vector, vector3) * 0.5f;
		float num2 = _minRadius * _minRadius - num * num;
		float num3 = ((num2 <= 0f) ? 0f : (_minRadius - Mathf.Sqrt(num2)));
		if (num3 >= magnitude)
		{
			return false;
		}
		Vector3 vector7 = vector4 + vector6 * num3;
		_b = new Vector3(vector7.x, _b.y, vector7.z);
		return true;
	}

	private void RebuildFrameDerivatives(List<RailFrame> _frames)
	{
		int count = _frames.Count;
		if (count == 0)
		{
			return;
		}
		float num = 0f;
		for (int i = 0; i < count; i++)
		{
			int index = NeighborBefore(i, count);
			int index2 = NeighborAfter(i, count);
			Vector3 tangent = _frames[index2].position - _frames[index].position;
			if (tangent.sqrMagnitude < 1E-06f)
			{
				tangent = _frames[i].tangent;
			}
			else
			{
				tangent.Normalize();
			}
			if (i > 0)
			{
				num += Vector3.Distance(_frames[i - 1].position, _frames[i].position);
			}
			float radius = float.MaxValue;
			if (i > 0 && i < count - 1)
			{
				radius = HorizontalCircumRadius(_frames[i - 1].position, _frames[i].position, _frames[i + 1].position);
			}
			RailFrame value = _frames[i];
			value.tangent = tangent;
			value.distance = num;
			value.radius = radius;
			_frames[i] = value;
		}
	}

	private bool ApplyBrokenElevation(List<RailFrame> _frames)
	{
		if (_frames.Count < 2)
		{
			return false;
		}
		List<float> list = new List<float>();
		List<MineCartRailTrackPoint> list2 = new List<MineCartRailTrackPoint>();
		for (int i = 0; i < points.Count; i++)
		{
			MineCartRailTrackPoint mineCartRailTrackPoint = points[i];
			if ((bool)mineCartRailTrackPoint && mineCartRailTrackPoint.broken && (mineCartRailTrackPoint.backElevation != 0f || mineCartRailTrackPoint.frontElevation != 0f))
			{
				int index = sampledPointFrameIndices[Mathf.Clamp(i, 0, sampledPointFrameIndices.Count - 1)];
				list.Add(_frames[index].distance);
				list2.Add(mineCartRailTrackPoint);
			}
		}
		if (list2.Count == 0)
		{
			return false;
		}
		float distance = _frames[_frames.Count - 1].distance;
		for (int j = 0; j < _frames.Count; j++)
		{
			float distance2 = _frames[j].distance;
			float num = 0f;
			for (int k = 0; k < list2.Count; k++)
			{
				num += SideElevation(distance2, list[k], list2[k]);
				if (closedLoop && distance > 0f)
				{
					num += SideElevation(distance2, list[k] + distance, list2[k]);
					num += SideElevation(distance2, list[k] - distance, list2[k]);
				}
			}
			if (num != 0f)
			{
				RailFrame value = _frames[j];
				value.position += Vector3.up * num;
				_frames[j] = value;
			}
		}
		return true;
	}

	private float SideElevation(float _distance, float _pointDistance, MineCartRailTrackPoint _point)
	{
		float num = _pointDistance - _point.backGapDistance;
		float num2 = _pointDistance + _point.forwardGapDistance;
		if (_distance <= num)
		{
			return RampElevation(_distance, num - _point.backElevationTransition, num, _point.backElevation);
		}
		if (_distance >= num2)
		{
			return RampElevation(_distance, num2 + _point.frontElevationTransition, num2, _point.frontElevation);
		}
		if (_distance < _pointDistance)
		{
			return RampElevation(num, num - _point.backElevationTransition, num, _point.backElevation);
		}
		return RampElevation(num2, num2 + _point.frontElevationTransition, num2, _point.frontElevation);
	}

	private float RampElevation(float _distance, float _zeroAt, float _fullAt, float _elevation)
	{
		if (_elevation == 0f)
		{
			return 0f;
		}
		float num = _fullAt - _zeroAt;
		if (Mathf.Abs(num) < 0.0001f)
		{
			return 0f;
		}
		float num2 = Mathf.Clamp01((_distance - _zeroAt) / num);
		return _elevation * num2 * num2 * (3f - 2f * num2);
	}

	private List<RailFrame> QueryCenterline()
	{
		if (queryCenterline != null && queryCenterline.Count >= 2)
		{
			return queryCenterline;
		}
		queryCenterline = SampleCenterline();
		return queryCenterline;
	}

	public bool GetNearestFrame(Vector3 _worldPosition, out Vector3 _position, out Vector3 _tangent, out Vector3 _up)
	{
		_position = _worldPosition;
		_tangent = Vector3.forward;
		_up = Vector3.up;
		List<RailFrame> list = QueryCenterline();
		if (list.Count < 2)
		{
			return false;
		}
		int num = -1;
		float num2 = float.MaxValue;
		for (int i = 0; i < list.Count; i++)
		{
			float sqrMagnitude = (list[i].position - _worldPosition).sqrMagnitude;
			if (sqrMagnitude < num2)
			{
				num2 = sqrMagnitude;
				num = i;
			}
		}
		if (num < 0)
		{
			return false;
		}
		RailFrame _result = list[num];
		float _resultSqr = num2;
		ProjectOntoSegment(list, num - 1, num, _worldPosition, ref _result, ref _resultSqr);
		ProjectOntoSegment(list, num, num + 1, _worldPosition, ref _result, ref _resultSqr);
		_position = _result.position;
		_tangent = _result.tangent;
		_up = _result.up;
		return true;
	}

	private void ProjectOntoSegment(List<RailFrame> _frames, int _i0, int _i1, Vector3 _worldPosition, ref RailFrame _result, ref float _resultSqr)
	{
		if (_i0 < 0 || _i1 >= _frames.Count)
		{
			return;
		}
		Vector3 position = _frames[_i0].position;
		Vector3 vector = _frames[_i1].position - position;
		float sqrMagnitude = vector.sqrMagnitude;
		if (!(sqrMagnitude < 1E-06f))
		{
			float num = Mathf.Clamp01(Vector3.Dot(_worldPosition - position, vector) / sqrMagnitude);
			Vector3 vector2 = position + vector * num;
			float sqrMagnitude2 = (vector2 - _worldPosition).sqrMagnitude;
			if (!(sqrMagnitude2 >= _resultSqr))
			{
				_resultSqr = sqrMagnitude2;
				_result.position = vector2;
				_result.tangent = Vector3.Slerp(_frames[_i0].tangent, _frames[_i1].tangent, num).normalized;
				_result.up = Vector3.Slerp(_frames[_i0].up, _frames[_i1].up, num).normalized;
			}
		}
	}
}
