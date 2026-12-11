using System;
using System.Collections.Generic;
using UnityEngine;

public class SemiEyes : MonoBehaviour
{
	public enum Expression
	{
		Neutral = 0,
		Happy = 1,
		Sad = 2,
		Angry = 3,
		Scared = 4,
		Suspicious = 5,
		Surprised = 6,
		Tired = 7
	}

	public enum EyelidMode
	{
		Default = 0,
		Hidden = 1
	}

	[Serializable]
	public class PupilLimiterSettings
	{
		public bool enabled;

		[Range(0f, 90f)]
		public float up = 50f;

		[Range(0f, 90f)]
		public float down = 50f;

		[Range(0f, 90f)]
		public float left = 30f;

		[Range(0f, 90f)]
		public float right = 30f;

		[Range(0f, 1f)]
		public float leftPinch;

		[Range(0f, 1f)]
		public float rightPinch;

		[Range(-90f, 90f)]
		public float leftPinchUpDown;

		[Range(-90f, 90f)]
		public float rightPinchUpDown;

		[Range(0f, 1f)]
		public float leftPinchTaper = 1f;

		[Range(0f, 1f)]
		public float rightPinchTaper = 1f;

		public void CopyFrom(PupilLimiterSettings _settings)
		{
			if (_settings == null)
			{
				enabled = false;
				return;
			}
			enabled = _settings.enabled;
			up = Mathf.Clamp(_settings.up, 0f, 90f);
			down = Mathf.Clamp(_settings.down, 0f, 90f);
			left = Mathf.Clamp(_settings.left, 0f, 90f);
			right = Mathf.Clamp(_settings.right, 0f, 90f);
			leftPinch = Mathf.Clamp01(_settings.leftPinch);
			rightPinch = Mathf.Clamp01(_settings.rightPinch);
			leftPinchUpDown = Mathf.Clamp(_settings.leftPinchUpDown, -90f, 90f);
			rightPinchUpDown = Mathf.Clamp(_settings.rightPinchUpDown, -90f, 90f);
			leftPinchTaper = Mathf.Clamp01(_settings.leftPinchTaper);
			rightPinchTaper = Mathf.Clamp01(_settings.rightPinchTaper);
		}

		public void CopyMirroredFrom(PupilLimiterSettings _settings)
		{
			CopyFrom(_settings);
			if (_settings != null)
			{
				left = Mathf.Clamp(_settings.right, 0f, 90f);
				right = Mathf.Clamp(_settings.left, 0f, 90f);
				leftPinch = Mathf.Clamp01(_settings.rightPinch);
				rightPinch = Mathf.Clamp01(_settings.leftPinch);
				leftPinchUpDown = Mathf.Clamp(_settings.rightPinchUpDown, -90f, 90f);
				rightPinchUpDown = Mathf.Clamp(_settings.leftPinchUpDown, -90f, 90f);
				leftPinchTaper = Mathf.Clamp01(_settings.rightPinchTaper);
				rightPinchTaper = Mathf.Clamp01(_settings.leftPinchTaper);
			}
		}
	}

	[Serializable]
	public class SemiEye
	{
		public Transform eyeTransform;

		public SpringQuaternion lookSpring;

		[Space]
		public Transform pupilScale;

		public Transform pupilRotationOffset;

		public PupilLimiterSettings pupilLimiter = new PupilLimiterSettings();

		[Space]
		public Transform lidsScale;

		public Transform upperLidClosedRotationX;

		public Transform upperLidAngleRotationZ;

		public Transform lowerLidClosedRotationX;

		public Transform lowerLidAngleRotationZ;

		[Space]
		public int poseIndex;

		internal SpringFloat upperLidClosedSpring;

		internal SpringFloat upperLidAngleSpring;

		internal SpringFloat lowerLidClosedSpring;

		internal SpringFloat lowerLidAngleSpring;

		internal SpringFloat lidsScaleSpring;

		internal SpringFloat pupilSizeSpring;
	}

	[Serializable]
	public class SemiEyesExpression
	{
		public Expression expression;

		public List<SemiEyesPose> poses;

		internal float weight;

		internal float targetPercent;

		internal float overrideTimer;
	}

	[Serializable]
	public class SemiEyesPose
	{
		[Header("Upper Eyelid")]
		public float upperLidAngle;

		public float upperLidClosedAngle;

		[Header("Lower Eyelid")]
		public float lowerLidAngle;

		public float lowerLidClosedAngle;

		[Header("Eyelid Extras")]
		public float lidsScale = 1f;

		public float lidJitterAmount;

		public float lidJitterSpeed;

		[Header("Pupil")]
		public float pupilSize = 1f;

		public float pupilSizeJitterAmount;

		public float pupilSizeJitterSpeed;

		public float pupilOffsetRotationX;

		public float pupilOffsetRotationY;
	}

	private static List<SemiEyes> instances = new List<SemiEyes>();

	public Transform targetIdle;

	public float lookClampAngle = 50f;

	public float lookClampAngleSide = 30f;

	public bool idleWander = true;

	public float idleWanderTimeMin = 1f;

	public float idleWanderTimeMax = 3f;

	public float idleWanderDistance = 0.5f;

	public bool eyeDarts = true;

	public float eyeDartTimeMin = 0.1f;

	public float eyeDartTimeMax = 0.75f;

	public float eyeDartDistance = 0.05f;

	public bool watchPlayers;

	public bool watchPlayersVisionCheck;

	public float watchPlayersRange = 4f;

	public float watchPlayersTimeMin = 2f;

	public float watchPlayersTimeMax = 4f;

	public float watchPlayersBreakTimeMin = 1f;

	public float watchPlayersBreakTimeMax = 3f;

	public bool reactToInvestigate = true;

	public float investigateRange = 10f;

	public float investigateGlanceTimeMin = 1f;

	public float investigateGlanceTimeMax = 2.5f;

	public bool blink = true;

	public float blinkTimeMin = 2f;

	public float blinkTimeMax = 6f;

	public float blinkDuration = 0.15f;

	public float blinkUpperLidClosedAngle = 60f;

	public float blinkLowerLidClosedAngle = 30f;

	public float expressionBlendSpeed = 5f;

	public List<SemiEyesExpression> expressions;

	public float springSpeed = 20f;

	public float springDamping = 0.5f;

	public EyelidMode eyelidMode;

	public List<SemiEye> eyes;

	internal bool lookAtActive;

	internal float pupilSizeMultiplier = 1f;

	private Vector3 lookAtPosition;

	private bool overrideActive;

	private float overrideTimer;

	private Vector3 overridePosition;

	private GameObject overrideObject;

	private bool overrideSoftActive;

	private float overrideSoftTimer;

	private Vector3 overrideSoftPosition;

	private GameObject overrideSoftObject;

	private float glanceTimer;

	private Vector3 glancePosition;

	private PlayerAvatar watchPlayer;

	private float watchTimer;

	private float watchBreakTimer;

	private Vector3 watchPosition;

	private float idleWanderTimer;

	private Vector3 idleWanderOffset;

	private float eyeDartTimer;

	private Vector3 eyeDartOffset;

	private float blinkTimer;

	private float blinkActiveTimer;

	private float blinkAmount;

	private bool isExpressing;

	private bool expressionsSettled;

	private SemiEyesExpression expressionNeutral;

	private float jitterSeed;

	private SemiEyesPose blendedPoseScratch = new SemiEyesPose();

	private EnemySnatcher enemySnatcher;

	private EnemySnatcherEyes enemySnatcherEyes;

	private bool enemySnatcherPresentationOff;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instances = new List<SemiEyes>();
	}

	private void Awake()
	{
		enemySnatcher = GetComponentInParent<EnemySnatcher>(includeInactive: true);
		enemySnatcherEyes = GetComponentInParent<EnemySnatcherEyes>(includeInactive: true);
		jitterSeed = (float)(GetInstanceID() & 0x3FF) * 0.37f;
		ExpressionNeutralSetup();
		EyeSpringsSetup();
		EyelidModeApply();
	}

	private void OnEnable()
	{
		instances.Add(this);
	}

	private void OnDisable()
	{
		instances.Remove(this);
	}

	private void Update()
	{
		if (!enemySnatcher && (bool)enemySnatcherEyes)
		{
			enemySnatcher = enemySnatcherEyes.enemySnatcher;
		}
		ExpressionsTick();
		WatchPlayersLogic();
		IdleWanderLogic();
		EyeDartLogic();
		BlinkLogic();
		LookAtTargetLogic();
		LookAtTimersTick();
		if ((bool)enemySnatcher && enemySnatcher.presentationTier == EnemySnatcher.PresentationTier.Off)
		{
			enemySnatcherPresentationOff = true;
			return;
		}
		if (enemySnatcherPresentationOff)
		{
			enemySnatcherPresentationOff = false;
			EyeSpringsWake();
		}
		EyesUpdate();
	}

	public void OverrideLookAt(Vector3 _position, float _time = 0.1f, GameObject _obj = null)
	{
		if (!overrideActive || !(_obj != overrideObject))
		{
			overrideActive = true;
			overrideObject = _obj;
			overridePosition = _position;
			overrideTimer = _time;
		}
	}

	public void OverrideLookAtForce(Vector3 _position, float _time = 0.1f, GameObject _obj = null)
	{
		overrideActive = true;
		overrideObject = _obj;
		overridePosition = _position;
		overrideTimer = _time;
	}

	public void OverrideLookAtSoft(Vector3 _position, float _time = 0.1f, GameObject _obj = null)
	{
		if (!overrideSoftActive || !(_obj != overrideSoftObject))
		{
			overrideSoftActive = true;
			overrideSoftObject = _obj;
			overrideSoftPosition = _position;
			overrideSoftTimer = _time;
		}
	}

	public void OverrideLookAtPlayer(PlayerAvatar _playerAvatar, float _time = 0.1f)
	{
		OverrideLookAt(PlayerLookPositionGet(_playerAvatar), _time, _playerAvatar.gameObject);
	}

	public static void Investigate(Vector3 _position, float _radius, bool _pathfindOnly = false)
	{
		if (_pathfindOnly)
		{
			return;
		}
		foreach (SemiEyes instance in instances)
		{
			instance.InvestigateGlance(_position, _radius);
		}
	}

	private void InvestigateGlance(Vector3 _position, float _radius)
	{
		if (reactToInvestigate)
		{
			float num = Vector3.Distance(targetIdle.position, _position);
			if (!(num > _radius) && !(num > investigateRange))
			{
				glancePosition = _position;
				glanceTimer = UnityEngine.Random.Range(investigateGlanceTimeMin, investigateGlanceTimeMax);
			}
		}
	}

	private void WatchPlayersLogic()
	{
		if (!watchPlayers)
		{
			return;
		}
		if (watchBreakTimer > 0f)
		{
			watchBreakTimer -= Time.deltaTime;
		}
		else if (watchTimer <= 0f)
		{
			if (SemiFunc.PerSecond(5f, this))
			{
				PlayerAvatar playerAvatar = SemiFunc.PlayerGetNearestPlayerAvatarWithinRange(watchPlayersRange, targetIdle.position, watchPlayersVisionCheck, SemiFunc.LayerMaskGetVisionObstruct());
				if ((bool)playerAvatar)
				{
					watchPlayer = playerAvatar;
					watchTimer = UnityEngine.Random.Range(watchPlayersTimeMin, watchPlayersTimeMax);
				}
			}
		}
		else if (!watchPlayer || watchPlayer.isDisabled || Vector3.Distance(targetIdle.position, watchPlayer.transform.position) > watchPlayersRange * 1.5f)
		{
			WatchPlayersStop();
		}
		else
		{
			watchPosition = PlayerLookPositionGet(watchPlayer);
			watchTimer -= Time.deltaTime;
			if (watchTimer <= 0f)
			{
				WatchPlayersStop();
			}
		}
	}

	private void WatchPlayersStop()
	{
		watchPlayer = null;
		watchTimer = 0f;
		watchBreakTimer = UnityEngine.Random.Range(watchPlayersBreakTimeMin, watchPlayersBreakTimeMax);
	}

	private void IdleWanderLogic()
	{
		if (!idleWander)
		{
			return;
		}
		if (idleWanderTimer <= 0f)
		{
			idleWanderTimer = UnityEngine.Random.Range(idleWanderTimeMin, idleWanderTimeMax);
			if (UnityEngine.Random.Range(0, 2) == 0)
			{
				idleWanderOffset = Vector3.zero;
			}
			else
			{
				idleWanderOffset = new Vector3(UnityEngine.Random.Range(0f - idleWanderDistance, idleWanderDistance), UnityEngine.Random.Range(0f - idleWanderDistance, idleWanderDistance), 0f);
			}
		}
		if (idleWanderTimer > 0f)
		{
			idleWanderTimer -= Time.deltaTime;
		}
	}

	private void EyeDartLogic()
	{
		if (eyeDarts)
		{
			if (eyeDartTimer <= 0f && UnityEngine.Random.Range(0, 4) == 0)
			{
				eyeDartTimer = UnityEngine.Random.Range(eyeDartTimeMin, eyeDartTimeMax);
				eyeDartOffset = new Vector3(UnityEngine.Random.Range(0f - eyeDartDistance, eyeDartDistance), UnityEngine.Random.Range(0f - eyeDartDistance, eyeDartDistance), 0f);
			}
			if (eyeDartTimer > 0f)
			{
				eyeDartTimer -= Time.deltaTime;
			}
		}
	}

	private void LookAtTargetLogic()
	{
		lookAtActive = true;
		if (overrideActive)
		{
			lookAtPosition = overridePosition;
		}
		else if (overrideSoftActive)
		{
			lookAtPosition = overrideSoftPosition;
		}
		else if (glanceTimer > 0f)
		{
			lookAtPosition = glancePosition;
		}
		else if (watchTimer > 0f)
		{
			lookAtPosition = watchPosition;
		}
		else
		{
			lookAtActive = false;
			lookAtPosition = targetIdle.position + targetIdle.right * idleWanderOffset.x + targetIdle.up * idleWanderOffset.y;
		}
		lookAtPosition += targetIdle.right * eyeDartOffset.x + targetIdle.up * eyeDartOffset.y;
	}

	private void LookAtTimersTick()
	{
		if (overrideTimer > 0f)
		{
			overrideTimer -= Time.deltaTime;
			if (overrideTimer <= 0f)
			{
				overrideActive = false;
			}
		}
		if (overrideSoftTimer > 0f)
		{
			overrideSoftTimer -= Time.deltaTime;
			if (overrideSoftTimer <= 0f)
			{
				overrideSoftActive = false;
			}
		}
		if (glanceTimer > 0f)
		{
			glanceTimer -= Time.deltaTime;
		}
	}

	private Vector3 PlayerLookPositionGet(PlayerAvatar _playerAvatar)
	{
		if (_playerAvatar.isLocal)
		{
			return _playerAvatar.localCamera.GetOverrideTransform().position;
		}
		return _playerAvatar.PlayerVisionTarget.VisionTransform.position;
	}

	public void OverrideExpression(Expression _expression, float _percent = 100f)
	{
		foreach (SemiEyesExpression expression in expressions)
		{
			if (expression.expression == _expression)
			{
				expression.targetPercent = _percent;
				expression.overrideTimer = 0.2f;
				expressionsSettled = false;
				return;
			}
		}
		if (SemiFunc.PerSecond(1f, this))
		{
			Debug.LogWarning("semi eyes on " + base.name + " has no " + _expression.ToString() + " expression set up", this);
		}
	}

	public void OverrideExpressionHappy(float _percent = 100f)
	{
		OverrideExpression(Expression.Happy, _percent);
	}

	public void OverrideExpressionSad(float _percent = 100f)
	{
		OverrideExpression(Expression.Sad, _percent);
	}

	public void OverrideExpressionAngry(float _percent = 100f)
	{
		OverrideExpression(Expression.Angry, _percent);
	}

	public void OverrideExpressionScared(float _percent = 100f)
	{
		OverrideExpression(Expression.Scared, _percent);
	}

	public void OverrideExpressionSuspicious(float _percent = 100f)
	{
		OverrideExpression(Expression.Suspicious, _percent);
	}

	public void OverrideExpressionSurprised(float _percent = 100f)
	{
		OverrideExpression(Expression.Surprised, _percent);
	}

	public void OverrideExpressionTired(float _percent = 100f)
	{
		OverrideExpression(Expression.Tired, _percent);
	}

	private void ExpressionsTick()
	{
		if (expressionsSettled)
		{
			return;
		}
		isExpressing = false;
		bool flag = true;
		foreach (SemiEyesExpression expression in expressions)
		{
			if (expression == expressionNeutral)
			{
				continue;
			}
			if (expression.overrideTimer <= 0f)
			{
				if (expression.weight <= 0.001f)
				{
					expression.weight = 0f;
					continue;
				}
				expression.weight = Mathf.Lerp(expression.weight, 0f, Time.deltaTime * expressionBlendSpeed);
				if (expression.weight <= 0.001f)
				{
					expression.weight = 0f;
				}
				else
				{
					flag = false;
				}
			}
			if (expression.overrideTimer > 0f)
			{
				expression.weight = Mathf.Lerp(expression.weight, expression.targetPercent, Time.deltaTime * expressionBlendSpeed);
				expression.overrideTimer -= Time.deltaTime;
				isExpressing = true;
				flag = false;
			}
		}
		float num = (isExpressing ? 0f : 100f);
		expressionNeutral.weight = Mathf.Lerp(expressionNeutral.weight, num, Time.deltaTime * expressionBlendSpeed);
		if (Mathf.Abs(expressionNeutral.weight - num) <= 0.001f)
		{
			expressionNeutral.weight = num;
		}
		else
		{
			flag = false;
		}
		expressionsSettled = flag;
	}

	private void ExpressionNeutralSetup()
	{
		foreach (SemiEyesExpression expression in expressions)
		{
			if (expression.expression == Expression.Neutral)
			{
				expressionNeutral = expression;
				break;
			}
		}
		if (expressionNeutral == null)
		{
			expressionNeutral = new SemiEyesExpression();
			expressionNeutral.expression = Expression.Neutral;
			expressionNeutral.poses = new List<SemiEyesPose>
			{
				new SemiEyesPose()
			};
			expressions.Insert(0, expressionNeutral);
		}
		expressionNeutral.weight = 100f;
	}

	private SemiEyesPose BlendedPoseGet(SemiEye _eye)
	{
		SemiEyesPose semiEyesPose = blendedPoseScratch;
		semiEyesPose.upperLidAngle = 0f;
		semiEyesPose.upperLidClosedAngle = 0f;
		semiEyesPose.lowerLidAngle = 0f;
		semiEyesPose.lowerLidClosedAngle = 0f;
		semiEyesPose.lidsScale = 0f;
		semiEyesPose.lidJitterAmount = 0f;
		semiEyesPose.lidJitterSpeed = 0f;
		semiEyesPose.pupilSize = 0f;
		semiEyesPose.pupilSizeJitterAmount = 0f;
		semiEyesPose.pupilSizeJitterSpeed = 0f;
		semiEyesPose.pupilOffsetRotationX = 0f;
		semiEyesPose.pupilOffsetRotationY = 0f;
		float num = 0f;
		foreach (SemiEyesExpression expression in expressions)
		{
			if (!(expression.weight <= 0.01f) && expression.poses.Count > 0)
			{
				int index = Mathf.Clamp(_eye.poseIndex, 0, expression.poses.Count - 1);
				SemiEyesPose semiEyesPose2 = expression.poses[index];
				float weight = expression.weight;
				num += weight;
				semiEyesPose.upperLidAngle += semiEyesPose2.upperLidAngle * weight;
				semiEyesPose.upperLidClosedAngle += semiEyesPose2.upperLidClosedAngle * weight;
				semiEyesPose.lowerLidAngle += semiEyesPose2.lowerLidAngle * weight;
				semiEyesPose.lowerLidClosedAngle += semiEyesPose2.lowerLidClosedAngle * weight;
				semiEyesPose.lidsScale += semiEyesPose2.lidsScale * weight;
				semiEyesPose.lidJitterAmount += semiEyesPose2.lidJitterAmount * weight;
				semiEyesPose.lidJitterSpeed += semiEyesPose2.lidJitterSpeed * weight;
				semiEyesPose.pupilSize += semiEyesPose2.pupilSize * weight;
				semiEyesPose.pupilSizeJitterAmount += semiEyesPose2.pupilSizeJitterAmount * weight;
				semiEyesPose.pupilSizeJitterSpeed += semiEyesPose2.pupilSizeJitterSpeed * weight;
				semiEyesPose.pupilOffsetRotationX += semiEyesPose2.pupilOffsetRotationX * weight;
				semiEyesPose.pupilOffsetRotationY += semiEyesPose2.pupilOffsetRotationY * weight;
			}
		}
		if (num > 0f)
		{
			semiEyesPose.upperLidAngle /= num;
			semiEyesPose.upperLidClosedAngle /= num;
			semiEyesPose.lowerLidAngle /= num;
			semiEyesPose.lowerLidClosedAngle /= num;
			semiEyesPose.lidsScale /= num;
			semiEyesPose.lidJitterAmount /= num;
			semiEyesPose.lidJitterSpeed /= num;
			semiEyesPose.pupilSize /= num;
			semiEyesPose.pupilSizeJitterAmount /= num;
			semiEyesPose.pupilSizeJitterSpeed /= num;
			semiEyesPose.pupilOffsetRotationX /= num;
			semiEyesPose.pupilOffsetRotationY /= num;
		}
		else
		{
			semiEyesPose.lidsScale = 1f;
			semiEyesPose.pupilSize = 1f;
		}
		return semiEyesPose;
	}

	private void BlinkLogic()
	{
		if (!blink)
		{
			blinkAmount = 0f;
			return;
		}
		if (blinkTimer <= 0f)
		{
			blinkTimer = UnityEngine.Random.Range(blinkTimeMin, blinkTimeMax);
			blinkActiveTimer = blinkDuration;
		}
		if (blinkTimer > 0f)
		{
			blinkTimer -= Time.deltaTime;
		}
		blinkAmount = 0f;
		if (blinkActiveTimer > 0f)
		{
			float num = 1f - Mathf.Clamp01(blinkActiveTimer / blinkDuration);
			blinkAmount = 1f - Mathf.Abs(num * 2f - 1f);
			blinkActiveTimer -= Time.deltaTime;
		}
	}

	private void EyesUpdate()
	{
		foreach (SemiEye eye in eyes)
		{
			SemiEyesPose pose = BlendedPoseGet(eye);
			if (eyelidMode == EyelidMode.Default)
			{
				EyeApplyLids(eye, pose);
			}
			EyeApplyPupil(eye, pose);
			EyeApplyLook(eye);
		}
	}

	private void EyeSpringsWake()
	{
		foreach (SemiEye eye in eyes)
		{
			if (eye != null)
			{
				EyeSpringFloatWake(eye.upperLidClosedSpring);
				EyeSpringFloatWake(eye.upperLidAngleSpring);
				EyeSpringFloatWake(eye.lowerLidClosedSpring);
				EyeSpringFloatWake(eye.lowerLidAngleSpring);
				EyeSpringFloatWake(eye.lidsScaleSpring);
				EyeSpringFloatWake(eye.pupilSizeSpring);
				if (eye.lookSpring != null && (bool)eye.eyeTransform)
				{
					eye.lookSpring.springVelocity = Vector3.zero;
					eye.lookSpring.lastRotation = eye.eyeTransform.localRotation;
					eye.lookSpring.setup = true;
				}
			}
		}
	}

	private void EyeSpringFloatWake(SpringFloat _spring)
	{
		if (_spring != null)
		{
			_spring.springVelocity = 0f;
		}
	}

	public Transform EyeTransformGet(int eyeIndex)
	{
		if (eyes == null || eyeIndex < 0 || eyeIndex >= eyes.Count)
		{
			return null;
		}
		return eyes[eyeIndex].eyeTransform;
	}

	public float BlinkAmountGet()
	{
		return blinkAmount;
	}

	public int PupilLimiterCountGet()
	{
		if (eyes != null)
		{
			return eyes.Count;
		}
		return 0;
	}

	public PupilLimiterSettings PupilLimiterGet(int _eyeIndex)
	{
		if (eyes == null || _eyeIndex < 0 || _eyeIndex >= eyes.Count)
		{
			return null;
		}
		SemiEye semiEye = eyes[_eyeIndex];
		if (semiEye.pupilLimiter == null)
		{
			semiEye.pupilLimiter = new PupilLimiterSettings();
		}
		return semiEye.pupilLimiter;
	}

	public void PupilLimiterSet(int _eyeIndex, PupilLimiterSettings _settings)
	{
		PupilLimiterGet(_eyeIndex)?.CopyFrom(_settings);
	}

	public void PupilLimiterMirror(int _sourceEyeIndex, int _targetEyeIndex)
	{
		if (_sourceEyeIndex != _targetEyeIndex)
		{
			PupilLimiterSettings pupilLimiterSettings = PupilLimiterGet(_sourceEyeIndex);
			PupilLimiterSettings pupilLimiterSettings2 = PupilLimiterGet(_targetEyeIndex);
			if (pupilLimiterSettings != null)
			{
				pupilLimiterSettings2?.CopyMirroredFrom(pupilLimiterSettings);
			}
		}
	}

	public void PupilLimiterDefaultsSet()
	{
		for (int i = 0; i < PupilLimiterCountGet(); i++)
		{
			PupilLimiterSettings pupilLimiterSettings = PupilLimiterGet(i);
			pupilLimiterSettings.enabled = true;
			pupilLimiterSettings.up = Mathf.Clamp(lookClampAngle, 0f, 90f);
			pupilLimiterSettings.down = Mathf.Clamp(lookClampAngle, 0f, 90f);
			pupilLimiterSettings.left = Mathf.Clamp(lookClampAngleSide, 0f, 90f);
			pupilLimiterSettings.right = Mathf.Clamp(lookClampAngleSide, 0f, 90f);
			pupilLimiterSettings.leftPinch = 0f;
			pupilLimiterSettings.rightPinch = 0f;
			pupilLimiterSettings.leftPinchUpDown = 0f;
			pupilLimiterSettings.rightPinchUpDown = 0f;
			pupilLimiterSettings.leftPinchTaper = 1f;
			pupilLimiterSettings.rightPinchTaper = 1f;
		}
	}

	private void EyelidModeApply()
	{
		if (eyes == null)
		{
			return;
		}
		bool flag = eyelidMode == EyelidMode.Default;
		foreach (SemiEye eye in eyes)
		{
			if ((bool)eye.lidsScale && eye.lidsScale.gameObject.activeSelf != flag)
			{
				eye.lidsScale.gameObject.SetActive(flag);
			}
		}
	}

	private void EyeApplyLids(SemiEye _eye, SemiEyesPose _pose)
	{
		float num = JitterGet(_pose.lidJitterAmount, _pose.lidJitterSpeed, 0f);
		float num2 = SemiFunc.SpringFloatGet(_eye.upperLidClosedSpring, _pose.upperLidClosedAngle + num);
		float num3 = SemiFunc.SpringFloatGet(_eye.lowerLidClosedSpring, _pose.lowerLidClosedAngle + num);
		num2 = Mathf.Lerp(num2, blinkUpperLidClosedAngle, blinkAmount);
		num3 = Mathf.Lerp(num3, blinkLowerLidClosedAngle, blinkAmount);
		if ((bool)_eye.upperLidClosedRotationX)
		{
			_eye.upperLidClosedRotationX.localRotation = Quaternion.Euler(num2, 0f, 0f);
		}
		if ((bool)_eye.lowerLidClosedRotationX)
		{
			_eye.lowerLidClosedRotationX.localRotation = Quaternion.Euler(num3, 0f, 0f);
		}
		float z = SemiFunc.SpringFloatGet(_eye.upperLidAngleSpring, _pose.upperLidAngle);
		float z2 = SemiFunc.SpringFloatGet(_eye.lowerLidAngleSpring, _pose.lowerLidAngle);
		if ((bool)_eye.upperLidAngleRotationZ)
		{
			_eye.upperLidAngleRotationZ.localRotation = Quaternion.Euler(0f, 0f, z);
		}
		if ((bool)_eye.lowerLidAngleRotationZ)
		{
			_eye.lowerLidAngleRotationZ.localRotation = Quaternion.Euler(0f, 0f, z2);
		}
		float num4 = SemiFunc.SpringFloatGet(_eye.lidsScaleSpring, _pose.lidsScale);
		if ((bool)_eye.lidsScale)
		{
			_eye.lidsScale.localScale = Vector3.one * num4;
		}
	}

	private void EyeApplyPupil(SemiEye _eye, SemiEyesPose _pose)
	{
		float num = JitterGet(_pose.pupilSizeJitterAmount, _pose.pupilSizeJitterSpeed, 100f);
		float num2 = SemiFunc.SpringFloatGet(_eye.pupilSizeSpring, _pose.pupilSize + num);
		num2 = Mathf.Clamp(num2 * pupilSizeMultiplier, 0.25f, 2.5f);
		if ((bool)_eye.pupilScale)
		{
			_eye.pupilScale.localScale = Vector3.one * num2;
		}
		if ((bool)_eye.pupilRotationOffset)
		{
			Quaternion quaternion = Quaternion.Euler(_pose.pupilOffsetRotationX, _pose.pupilOffsetRotationY, 0f);
			_eye.pupilRotationOffset.localRotation = Quaternion.Lerp(_eye.pupilRotationOffset.localRotation, quaternion, Time.deltaTime * 10f);
		}
	}

	private void EyeApplyLook(SemiEye _eye)
	{
		Quaternion localRotation = _eye.eyeTransform.localRotation;
		Vector3 forward = SemiFunc.ClampDirection(lookAtPosition - _eye.eyeTransform.position, targetIdle.forward, lookClampAngle);
		_eye.eyeTransform.rotation = Quaternion.LookRotation(forward);
		float num = _eye.eyeTransform.localEulerAngles.y;
		if (num > lookClampAngleSide && num < 180f)
		{
			num = lookClampAngleSide;
		}
		else if (num < 360f - lookClampAngleSide && num > 180f)
		{
			num = 360f - lookClampAngleSide;
		}
		_eye.eyeTransform.localEulerAngles = new Vector3(_eye.eyeTransform.localEulerAngles.x, num, _eye.eyeTransform.localEulerAngles.z);
		Quaternion targetRotation = PupilLimiterRotationClamp(_eye, _eye.eyeTransform.localRotation);
		_eye.eyeTransform.localRotation = localRotation;
		Quaternion rotation = SemiFunc.SpringQuaternionGet(_eye.lookSpring, targetRotation);
		_eye.eyeTransform.localRotation = PupilLimiterRotationClamp(_eye, rotation);
	}

	private Quaternion PupilLimiterRotationClamp(SemiEye _eye, Quaternion _rotation)
	{
		PupilLimiterSettings pupilLimiter = _eye.pupilLimiter;
		if (pupilLimiter == null || !pupilLimiter.enabled)
		{
			return _rotation;
		}
		PupilLimiterAnglesGet(_rotation, out var _pitch, out var _yaw);
		_yaw = Mathf.Clamp(_yaw, 0f - Mathf.Clamp(pupilLimiter.left, 0f, 90f), Mathf.Clamp(pupilLimiter.right, 0f, 90f));
		PupilLimiterPitchLimitsGet(pupilLimiter, _yaw, out var _pitchMin, out var _pitchMax);
		_pitch = Mathf.Clamp(_pitch, _pitchMin, _pitchMax);
		return Quaternion.Euler(_pitch, _yaw, 0f);
	}

	private void PupilLimiterAnglesGet(Quaternion _rotation, out float _pitch, out float _yaw)
	{
		Vector3 vector = _rotation * Vector3.forward;
		float magnitude = new Vector2(vector.x, vector.z).magnitude;
		_pitch = (0f - Mathf.Atan2(vector.y, magnitude)) * 57.29578f;
		_yaw = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
	}

	private void PupilLimiterPitchLimitsGet(PupilLimiterSettings _limiter, float _yaw, out float _pitchMin, out float _pitchMax)
	{
		float num = ((_yaw < 0f) ? _limiter.left : _limiter.right);
		float value = ((_yaw < 0f) ? _limiter.leftPinch : _limiter.rightPinch);
		float value2 = ((_yaw < 0f) ? _limiter.leftPinchUpDown : _limiter.rightPinchUpDown);
		float num2 = ((_yaw < 0f) ? _limiter.leftPinchTaper : _limiter.rightPinchTaper);
		float num3 = ((num <= 0.001f) ? 0f : Mathf.Clamp01(Mathf.Abs(_yaw) / num));
		float num4 = 1f - Mathf.Clamp01(num2);
		float t = ((!(num2 <= 0.001f)) ? Mathf.InverseLerp(num4, 1f, num3) : ((num3 >= 0.999f) ? 1f : 0f));
		float t2 = Mathf.Clamp01(value) * Mathf.SmoothStep(0f, 1f, t);
		float num5 = 0f - Mathf.Clamp(_limiter.up, 0f, 90f);
		float num6 = Mathf.Clamp(_limiter.down, 0f, 90f);
		float num7 = 0f - Mathf.Clamp(value2, 0f - num6, 0f - num5);
		_pitchMin = Mathf.Lerp(num5, num7, t2);
		_pitchMax = Mathf.Lerp(num6, num7, t2);
	}

	private float JitterGet(float _amount, float _speed, float _seedOffset)
	{
		if (_amount <= 0f)
		{
			return 0f;
		}
		return (Mathf.PerlinNoise(Time.time * _speed, jitterSeed + _seedOffset) - 0.5f) * 2f * _amount;
	}

	private void EyeSpringsSetup()
	{
		foreach (SemiEye eye in eyes)
		{
			eye.upperLidClosedSpring = SpringFloatNew();
			eye.upperLidAngleSpring = SpringFloatNew();
			eye.lowerLidClosedSpring = SpringFloatNew();
			eye.lowerLidAngleSpring = SpringFloatNew();
			eye.lidsScaleSpring = SpringFloatNew();
			eye.pupilSizeSpring = SpringFloatNew();
		}
	}

	private SpringFloat SpringFloatNew()
	{
		return new SpringFloat
		{
			damping = springDamping,
			speed = springSpeed
		};
	}
}
