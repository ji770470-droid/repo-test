using System;
using System.Collections.Generic;
using UnityEngine;

public class SnatcherFacePoseSwitcher : MonoBehaviour
{
	public SemiEyes semiEyes;

	public Transform eyesLeftPivot;

	public Transform eyesRightPivot;

	public int eyesLeftSemiEyesIndex;

	public int eyesRightSemiEyesIndex = 1;

	[Space]
	public Transform faceBounceTransform;

	public float faceBounceTime = 0.25f;

	[Range(0f, 0.3f)]
	public float faceBounceSquish = 0.13f;

	[Range(0f, 0.2f)]
	public float faceBounceStretch = 0.07f;

	[Range(0f, 1f)]
	public float faceBounceSettle = 0.3f;

	[Space]
	public MeshFilter faceSurfaceMeshFilter;

	public Mesh[] faceSurfacePoses;

	[Space]
	public MeshFilter eyesLeftMeshFilter;

	public MeshFilter eyesRightMeshFilter;

	public Mesh[] eyesLeftPoses;

	public Mesh[] eyesRightPoses;

	[HideInInspector]
	public string[] eyesPoseNames;

	[HideInInspector]
	public int eyesPose;

	[Space]
	[HideInInspector]
	public string[] mouthPoseNames;

	[HideInInspector]
	public int mouthPose;

	private float faceBounceTimer;

	private EnemySnatcher enemySnatcher;

	private EnemySnatcherEyes enemySnatcherEyes;

	private readonly Dictionary<string, int> eyesPoseLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, int> mouthPoseLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private void Awake()
	{
		enemySnatcher = GetComponentInParent<EnemySnatcher>(includeInactive: true);
		enemySnatcherEyes = GetComponentInParent<EnemySnatcherEyes>(includeInactive: true);
		EnemySnatcherFind();
		SemiEyesFind();
		PoseLookupBuild();
		PoseApply();
	}

	private void Update()
	{
		EnemySnatcherFind();
		FaceBounceTick();
	}

	private void LateUpdate()
	{
		EyesLookUpdate();
	}

	private void OnDisable()
	{
		faceBounceTimer = 0f;
		if ((bool)faceBounceTransform)
		{
			faceBounceTransform.localScale = Vector3.one;
		}
	}

	public bool FacePoseSet(int eyesPoseIndex, int mouthPoseIndex)
	{
		if (eyesPoseNames == null || eyesPoseNames.Length == 0)
		{
			return false;
		}
		if (mouthPoseNames == null || mouthPoseNames.Length == 0)
		{
			return false;
		}
		int num = Mathf.Clamp(eyesPoseIndex, 0, eyesPoseNames.Length - 1);
		int num2 = Mathf.Clamp(mouthPoseIndex, 0, mouthPoseNames.Length - 1);
		if (eyesPose == num && mouthPose == num2)
		{
			return false;
		}
		eyesPose = num;
		mouthPose = num2;
		PoseApply();
		FaceBounce();
		return true;
	}

	public bool FacePoseSet(string eyesPoseName, string mouthPoseName)
	{
		int num = EyesPoseIndex(eyesPoseName);
		int num2 = MouthPoseIndex(mouthPoseName);
		if (num < 0 || num2 < 0)
		{
			return false;
		}
		return FacePoseSet(num, num2);
	}

	public void EyesPoseSet(int poseIndex)
	{
		FacePoseSet(poseIndex, mouthPose);
	}

	public void EyesPoseSet(string poseName)
	{
		int num = EyesPoseIndex(poseName);
		if (num >= 0)
		{
			EyesPoseSet(num);
		}
	}

	public void MouthPoseSet(int poseIndex)
	{
		FacePoseSet(eyesPose, poseIndex);
	}

	public void MouthPoseSet(string poseName)
	{
		int num = MouthPoseIndex(poseName);
		if (num >= 0)
		{
			MouthPoseSet(num);
		}
	}

	public int EyesPoseIndex(string poseName)
	{
		if (string.IsNullOrEmpty(poseName))
		{
			return -1;
		}
		if (!eyesPoseLookup.TryGetValue(poseName, out var value))
		{
			return -1;
		}
		return value;
	}

	public int MouthPoseIndex(string poseName)
	{
		if (string.IsNullOrEmpty(poseName))
		{
			return -1;
		}
		if (!mouthPoseLookup.TryGetValue(poseName, out var value))
		{
			return -1;
		}
		return value;
	}

	public string EyesPoseName()
	{
		if (eyesPoseNames == null || eyesPose < 0 || eyesPose >= eyesPoseNames.Length)
		{
			return string.Empty;
		}
		return eyesPoseNames[eyesPose];
	}

	public string MouthPoseName()
	{
		if (mouthPoseNames == null || mouthPose < 0 || mouthPose >= mouthPoseNames.Length)
		{
			return string.Empty;
		}
		return mouthPoseNames[mouthPose];
	}

	public void FaceBounce()
	{
		if (Application.isPlaying && (bool)faceBounceTransform)
		{
			faceBounceTimer = Mathf.Max(faceBounceTime, 0.01f);
			FaceBounceScaleApply(0f);
		}
	}

	private void PoseLookupBuild()
	{
		eyesPoseLookup.Clear();
		mouthPoseLookup.Clear();
		PoseLookupBuild(eyesPoseNames, eyesPoseLookup);
		PoseLookupBuild(mouthPoseNames, mouthPoseLookup);
	}

	private void PoseLookupBuild(string[] _poseNames, Dictionary<string, int> _lookup)
	{
		if (_poseNames == null)
		{
			return;
		}
		for (int i = 0; i < _poseNames.Length; i++)
		{
			string text = _poseNames[i];
			if (!string.IsNullOrEmpty(text) && !_lookup.ContainsKey(text))
			{
				_lookup.Add(text, i);
			}
		}
	}

	private void PoseApply()
	{
		if (eyesPoseNames != null && eyesPoseNames.Length != 0 && mouthPoseNames != null && mouthPoseNames.Length != 0)
		{
			eyesPose = Mathf.Clamp(eyesPose, 0, eyesPoseNames.Length - 1);
			mouthPose = Mathf.Clamp(mouthPose, 0, mouthPoseNames.Length - 1);
			int poseIndex = eyesPose * mouthPoseNames.Length + mouthPose;
			MeshPoseSet(faceSurfaceMeshFilter, faceSurfacePoses, poseIndex);
			MeshPoseSet(eyesLeftMeshFilter, eyesLeftPoses, eyesPose);
			MeshPoseSet(eyesRightMeshFilter, eyesRightPoses, eyesPose);
		}
	}

	private void FaceBounceTick()
	{
		if (!faceBounceTransform)
		{
			return;
		}
		if (faceBounceTimer <= 0f)
		{
			if (faceBounceTransform.localScale != Vector3.one)
			{
				faceBounceTransform.localScale = Vector3.one;
			}
		}
		else
		{
			faceBounceTimer = Mathf.Max(0f, faceBounceTimer - Time.deltaTime);
			float time = 1f - faceBounceTimer / Mathf.Max(faceBounceTime, 0.01f);
			FaceBounceScaleApply(time);
		}
	}

	private void FaceBounceScaleApply(float time)
	{
		Vector3 vector = new Vector3(1f + faceBounceSquish, 1f - faceBounceSquish * 0.2f, 1f - faceBounceSquish);
		Vector3 vector2 = new Vector3(1f - faceBounceStretch, 1f + faceBounceStretch * 0.2f, 1f + faceBounceStretch);
		Vector3 vector3 = Vector3.LerpUnclamped(Vector3.one, vector, faceBounceSettle);
		if (time < 0.36f)
		{
			float t = Mathf.SmoothStep(0f, 1f, time / 0.36f);
			faceBounceTransform.localScale = Vector3.LerpUnclamped(vector, vector2, t);
		}
		else if (time < 0.72f)
		{
			float t2 = Mathf.SmoothStep(0f, 1f, (time - 0.36f) / 0.36f);
			faceBounceTransform.localScale = Vector3.LerpUnclamped(vector2, vector3, t2);
		}
		else
		{
			float t3 = Mathf.SmoothStep(0f, 1f, (time - 0.72f) / 0.28f);
			faceBounceTransform.localScale = Vector3.LerpUnclamped(vector3, Vector3.one, t3);
		}
	}

	private void SemiEyesFind()
	{
		if (!semiEyes)
		{
			Transform parent = base.transform.parent;
			while ((bool)parent && !semiEyes)
			{
				semiEyes = parent.GetComponentInChildren<SemiEyes>(includeInactive: true);
				parent = parent.parent;
			}
		}
	}

	private void EnemySnatcherFind()
	{
		if (!enemySnatcher)
		{
			if (!enemySnatcherEyes)
			{
				enemySnatcherEyes = GetComponentInParent<EnemySnatcherEyes>(includeInactive: true);
			}
			if ((bool)enemySnatcherEyes)
			{
				enemySnatcher = enemySnatcherEyes.enemySnatcher;
			}
		}
	}

	private void EyesLookUpdate()
	{
		if ((bool)semiEyes)
		{
			EyeLookApply(eyesLeftPivot, eyesLeftSemiEyesIndex);
			EyeLookApply(eyesRightPivot, eyesRightSemiEyesIndex);
		}
	}

	private void EyeLookApply(Transform _pivot, int _semiEyesIndex)
	{
		if ((bool)_pivot)
		{
			Transform transform = semiEyes.EyeTransformGet(_semiEyesIndex);
			if ((bool)transform)
			{
				Quaternion localRotation = base.transform.localRotation;
				_pivot.localRotation = Quaternion.Inverse(localRotation) * transform.localRotation * localRotation;
			}
		}
	}

	private void MeshPoseSet(MeshFilter _meshFilter, Mesh[] _poses, int _poseIndex)
	{
		if ((bool)_meshFilter && _poses != null && _poseIndex >= 0 && _poseIndex < _poses.Length && !(_meshFilter.sharedMesh == _poses[_poseIndex]))
		{
			_meshFilter.sharedMesh = _poses[_poseIndex];
		}
	}
}
