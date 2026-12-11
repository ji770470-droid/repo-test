using UnityEngine;
using UnityEngine.Rendering;

public class PlayerAvatarVisuals : MonoBehaviour
{
	public enum Pose
	{
		Stand = 0,
		Crouch = 1,
		Crawl = 2,
		Tumble = 3
	}

	public bool isMenuAvatar;

	public PlayerAvatarMenu playerAvatarMenu;

	[Space]
	public PlayerAvatar playerAvatar;

	public PlayerCosmetics playerCosmetics;

	public GameObject meshParent;

	public Pose currentPose;

	internal Animator animator;

	private bool animSprinting;

	private bool animSliding;

	private bool animSlidingImpulse;

	private bool animJumping;

	private bool animJumpingImpulse;

	private float animJumpTimer;

	private float animJumpedTimer;

	private float animFallingTimer;

	internal bool animFallingOverrideSet;

	internal bool animInCrawl;

	internal bool animTumbling;

	private float animTumbleMoveDisableTimer;

	internal PlayerAvatarTalkAnimation playerAvatarTalkAnimation;

	internal PlayerAvatarRightArm playerAvatarRightArm;

	[Space]
	public Transform headUpTransform;

	public Transform headSideTransform;

	public Transform TTSTransform;

	[Space]
	public Transform bodyTopUpTransform;

	public Transform bodyTopSideTransform;

	[Space]
	public GameObject PhysRiderPoint;

	public PlayerEyes playerEyes;

	private GameObject PhysRiderPointInstance;

	[Space]
	public ParticleSystem[] powerupJumpEffect;

	public ParticleSystem[] tumbleBreakFreeEffect;

	[Space]
	public Transform effectGetIntoTruck;

	[Space]
	public Transform headBottomFlatTransform;

	public Transform bodyTopFlatTransform;

	private float effectGetIntoTruckTimer;

	[Space]
	public GameObject animBotRoot;

	public Transform leanTransform;

	public SpringQuaternion leanSpring;

	private Vector3 leanSpringTargetPrevious;

	[Space]
	public Transform tiltTransform;

	public SpringQuaternion tiltSpring;

	private bool tiltSprinting;

	private float tiltTimer;

	private Vector3 tiltTarget;

	[Space]
	public SpringQuaternion bodySpring;

	[HideInInspector]
	public Quaternion bodySpringTarget;

	public Transform legTwistTransform;

	public SpringQuaternion legTwistSpring;

	private bool legTwistActive;

	public Transform headLookAtTransform;

	public SpringFloat lookUpSpring;

	public SpringQuaternion lookSideSpring;

	public Transform attachPointJawTop;

	public Transform attachPointJawBottom;

	public Transform attachPointTopHeadMiddle;

	public Transform attachNeck;

	private Vector3 positionLast;

	internal Vector3 visualPosition = Vector3.zero;

	private float visualFollowLerp;

	private float visualTumbleFollowLerp;

	private float physRideBlend;

	private Vector3 physRideLocalOffset;

	internal float turnDifference;

	private float turnDifferenceResetTimer;

	internal float turnDirection;

	private float turnPrevious;

	private float headSideSteer;

	internal float upDifference;

	internal float upDirection;

	private float upPrevious;

	private float headTiltOverrideAmount;

	private float headTiltOverrideTimer;

	private float leanTwitchOverrideDegrees;

	private float leanTwitchOverrideTimer;

	private float leanTwitchSwitchTimer;

	private Vector3 leanTwitchTarget;

	internal float animationSpeedMultiplier = 1f;

	internal float deltaTime;

	internal bool expressionAvatar;

	internal float showSelfOverrideTimer;

	internal ShadowCastingMode localVisibility = ShadowCastingMode.ShadowsOnly;

	internal bool localVisibilityChanged;

	private bool overrideHeadBottomFlat;

	private bool overrideBodyTopFlat;

	private float mountOffsetOverrideTimer;

	private Vector3 mountOffsetPosition;

	private Quaternion mountOffsetRotation = Quaternion.identity;

	private Vector3 mountOffsetCenter;

	private Vector3 mountOffsetPositionEaseFrom;

	private Quaternion mountOffsetRotationEaseFrom = Quaternion.identity;

	private Vector3 mountOffsetCenterEaseFrom;

	private float mountOffsetEaseOutTimer;

	private float mountOffsetEaseOutDuration = 0.2f;

	private float mountSeatVisualTimer;

	private Vector3 mountSeatVisualPosition;

	private Quaternion mountSeatVisualRotation = Quaternion.identity;

	private void Awake()
	{
		playerAvatarRightArm = GetComponentInChildren<PlayerAvatarRightArm>();
		playerAvatarTalkAnimation = GetComponentInChildren<PlayerAvatarTalkAnimation>();
	}

	private void Start()
	{
		animator = GetComponent<Animator>();
		animator.keepAnimatorStateOnDisable = true;
		if (isMenuAvatar)
		{
			localVisibility = ShadowCastingMode.On;
		}
	}

	private void Update()
	{
		if (!LevelGenerator.Instance.Generated)
		{
			return;
		}
		DeltaTimeUpdate();
		if (isMenuAvatar)
		{
			MenuAvatarGetRealAvatar();
		}
		if (!isMenuAvatar && playerAvatar.isDisabled)
		{
			base.gameObject.SetActive(value: false);
			return;
		}
		bool flag = !GameManager.Multiplayer() || playerAvatar.photonView.IsMine;
		if (!isMenuAvatar)
		{
			if (playerAvatar.clientPhysRiding && SemiFunc.PerSecond(30f, this) && (bool)playerAvatar.clientPhysRidingObject)
			{
				ItemEquippable component = playerAvatar.clientPhysRidingObject.GetComponent<ItemEquippable>();
				if ((bool)component && (component.isUnequipping || component.isEquipped))
				{
					playerAvatar.clientPhysRiding = false;
				}
			}
			if (playerAvatar.isTumbling && (bool)playerAvatar.tumble)
			{
				visualFollowLerp = 0f;
				physRideBlend = 0f;
				if (!flag && mountSeatVisualTimer > 0f)
				{
					visualPosition = mountSeatVisualPosition;
					bodySpringTarget = mountSeatVisualRotation;
				}
				else
				{
					visualPosition = playerAvatar.tumble.followPosition.position;
					bodySpringTarget = playerAvatar.tumble.followPosition.rotation;
				}
				if (!flag)
				{
					playerAvatar.clientPosition = visualPosition;
					playerAvatar.clientPositionCurrent = visualPosition;
				}
			}
			else if (!playerAvatar.clientPhysRiding || !PhysRiderPointInstance)
			{
				physRideBlend = 0f;
				float num = Mathf.Lerp(0f, 25f, visualFollowLerp);
				visualFollowLerp = Mathf.Clamp01(visualFollowLerp + 2f * deltaTime);
				Vector3 vector = playerAvatar.transform.position;
				if (!flag)
				{
					vector = playerAvatar.clientPositionCurrent;
				}
				visualPosition = Vector3.Lerp(visualPosition, vector, num * deltaTime);
			}
			else if ((bool)PhysRiderPointInstance)
			{
				if (flag)
				{
					float num2 = Mathf.Lerp(0f, 25f, visualFollowLerp);
					visualFollowLerp = Mathf.Clamp01(visualFollowLerp + 2f * deltaTime);
					visualPosition = Vector3.Lerp(visualPosition, playerAvatar.transform.position, num2 * deltaTime);
				}
				else
				{
					visualFollowLerp = Mathf.Clamp01(visualFollowLerp + 2f * deltaTime);
					if (physRideBlend == 0f)
					{
						physRideLocalOffset = playerAvatar.clientPhysRidingPosition;
					}
					physRideLocalOffset = Vector3.Lerp(physRideLocalOffset, playerAvatar.clientPhysRidingPosition, 25f * deltaTime);
					PhysRiderPointInstance.transform.localPosition = physRideLocalOffset;
					physRideBlend = Mathf.Clamp01(physRideBlend + 8f * deltaTime);
					visualPosition = Vector3.Lerp(visualPosition, PhysRiderPointInstance.transform.position, physRideBlend);
					playerAvatar.clientPosition = visualPosition;
					playerAvatar.clientPositionCurrent = visualPosition;
				}
			}
			if (!playerAvatar.isTumbling)
			{
				if (animSliding)
				{
					if (animSlidingImpulse && playerAvatar.rbVelocity.magnitude > 0.1f)
					{
						bodySpringTarget = Quaternion.LookRotation(base.transform.TransformDirection(playerAvatar.rbVelocity).normalized, Vector3.up);
					}
				}
				else if (!flag)
				{
					bodySpringTarget = playerAvatar.clientRotationCurrent;
				}
				else
				{
					bodySpringTarget = playerAvatar.transform.rotation;
				}
				base.transform.rotation = SemiFunc.SpringQuaternionGet(bodySpring, bodySpringTarget, deltaTime);
				visualTumbleFollowLerp = 0f;
			}
			else if (playerAvatar.tumble.tumbleSetTimer <= 0f)
			{
				float num3 = Mathf.Lerp(0f, 50f, visualTumbleFollowLerp);
				visualTumbleFollowLerp = Mathf.Clamp01(visualTumbleFollowLerp + 2f * deltaTime);
				bodySpring.lastRotation = bodySpringTarget;
				base.transform.rotation = Quaternion.Lerp(base.transform.rotation, bodySpringTarget, num3 * deltaTime);
			}
			base.transform.position = visualPosition;
			MountSeatVisualTick();
			MountOffsetOverrideTick();
			bool flag2 = !flag && mountSeatVisualTimer > 0f;
			if (mountOffsetOverrideTimer > 0f && !flag2)
			{
				Vector3 vector2 = base.transform.position - mountOffsetCenter;
				Vector3 vector3 = mountOffsetRotation * vector2 - vector2;
				base.transform.position += mountOffsetPosition + vector3;
				base.transform.rotation = mountOffsetRotation * base.transform.rotation;
			}
			else if (mountOffsetEaseOutTimer > 0f && !flag2)
			{
				float num4 = 1f - Mathf.Clamp01(mountOffsetEaseOutTimer / mountOffsetEaseOutDuration);
				float t = num4 * num4 * (3f - 2f * num4);
				Quaternion quaternion = Quaternion.Slerp(mountOffsetRotationEaseFrom, Quaternion.identity, t);
				Vector3 vector4 = base.transform.position - mountOffsetCenterEaseFrom;
				Vector3 vector5 = quaternion * vector4 - vector4;
				base.transform.position += Vector3.Lerp(mountOffsetPositionEaseFrom, Vector3.zero, t) + vector5;
				base.transform.rotation = quaternion * base.transform.rotation;
			}
			if (flag2)
			{
				base.transform.position = mountSeatVisualPosition;
				base.transform.rotation = mountSeatVisualRotation;
				bodySpring.lastRotation = mountSeatVisualRotation;
			}
			if (playerAvatar.playerHealth.hurtFreeze)
			{
				animator.speed = 0f;
				return;
			}
			if (turnDifferenceResetTimer > 0f)
			{
				turnDifferenceResetTimer -= Time.deltaTime;
				if (turnDifferenceResetTimer <= 0f)
				{
					turnDifference = 0f;
				}
			}
			float num5 = (flag ? base.transform.eulerAngles.y : bodySpringTarget.eulerAngles.y);
			float num6 = Quaternion.Angle(Quaternion.Euler(0f, turnPrevious, 0f), Quaternion.Euler(0f, num5, 0f));
			if (num6 != 0f)
			{
				turnDifferenceResetTimer = 0.2f;
				turnDifference = num6;
			}
			float num7 = turnPrevious - num5;
			if (Mathf.Abs(num7) < 180f && num7 != 0f)
			{
				turnDirection = Mathf.Sign(num7);
			}
			if (playerAvatar.isTumbling)
			{
				turnDifference = 0f;
			}
			turnPrevious = num5;
		}
		float t2 = HeadLookBlendGet();
		if ((bool)playerEyes && playerEyes.lookAtActive && GameDirector.instance.currentState == GameDirector.gameState.Main && (bool)playerAvatar && (bool)playerAvatar.PlayerVisionTarget && (bool)playerAvatar.PlayerVisionTarget.VisionTransform)
		{
			Vector3 position = playerAvatar.PlayerVisionTarget.VisionTransform.position;
			Vector3 forward = playerAvatar.localCamera.GetOverrideTransform().forward;
			if ((bool)playerAvatar.tumble && playerAvatar.tumble.isTumbling)
			{
				forward = playerAvatar.tumble.transform.forward;
			}
			if (isMenuAvatar)
			{
				position = headLookAtTransform.position;
				forward = base.transform.forward;
			}
			Vector3 direction = playerEyes.lookAt.position - position;
			direction = SemiFunc.ClampDirection(direction, forward, 40f);
			headLookAtTransform.rotation = Quaternion.Slerp(headLookAtTransform.rotation, Quaternion.LookRotation(direction), t2);
		}
		else
		{
			headLookAtTransform.localRotation = Quaternion.Slerp(headLookAtTransform.localRotation, Quaternion.identity, t2);
		}
		float num8 = 0f;
		if (!playerAvatar.isTumbling && !isMenuAvatar && !playerAvatar.rotationDisabled && !playerAvatar.rotationOverrideActive)
		{
			num8 = playerAvatar.localCamera.GetOverrideTransform().eulerAngles.x;
		}
		if (headTiltOverrideTimer > 0f)
		{
			num8 += headTiltOverrideAmount;
			headTiltOverrideAmount = 0f;
		}
		if (num8 > 90f)
		{
			num8 -= 360f;
		}
		if (playerAvatar.isCrawling)
		{
			num8 *= 0.4f;
		}
		else if (playerAvatar.isCrouching)
		{
			num8 *= 0.75f;
		}
		float num9 = headLookAtTransform.localEulerAngles.x;
		if (num9 > 90f)
		{
			num9 -= 360f;
		}
		num8 += num9;
		num8 = (playerAvatar.isCrouching ? Mathf.Clamp(num8, -40f, 40f) : ((!playerCosmetics.ConditionCustomCheck(CosmeticCustomCondition.Type.Player_LookDown_Restrict)) ? Mathf.Clamp(num8, -75f, 85f) : Mathf.Clamp(num8, -75f, 30f)));
		float num10 = SemiFunc.SpringFloatGet(lookUpSpring, num8, deltaTime);
		headUpTransform.localRotation = Quaternion.Euler(num10 * 0.5f, 0f, 0f);
		bodyTopUpTransform.localRotation = Quaternion.Euler(num10 * 0.25f, 0f, 0f);
		upDifference = Quaternion.Angle(Quaternion.Euler(upPrevious, 0f, 0f), Quaternion.Euler(headUpTransform.eulerAngles.x, 0f, 0f));
		float f = upPrevious - headUpTransform.eulerAngles.x;
		if (Mathf.Abs(f) < 180f)
		{
			upDirection = Mathf.Sign(f);
		}
		upPrevious = headUpTransform.eulerAngles.x;
		headTiltOverrideTimer -= deltaTime;
		float value = 0f;
		if (turnDifference > 1f)
		{
			value = turnDifference * 5f * (0f - turnDirection);
		}
		value = Mathf.Clamp(value, -100f, 100f);
		headSideSteer = Mathf.Lerp(headSideSteer, value, 20f * deltaTime);
		Quaternion quaternion2 = Quaternion.Euler(0f, headLookAtTransform.localRotation.eulerAngles.y + headSideSteer, 0f);
		quaternion2 = Quaternion.Slerp(Quaternion.identity, quaternion2, 0.5f);
		Quaternion localRotation = SemiFunc.SpringQuaternionGet(lookSideSpring, quaternion2, deltaTime);
		headSideTransform.localRotation = localRotation;
		bodyTopSideTransform.localRotation = Quaternion.Slerp(Quaternion.identity, localRotation, 0.5f);
		Vector3 zero = Vector3.zero;
		if (isMenuAvatar)
		{
			if ((bool)playerAvatarMenu && (bool)playerAvatarMenu.rb && Mathf.Abs(playerAvatarMenu.rb.angularVelocity.magnitude) > 1f)
			{
				zero.z = playerAvatarMenu.rb.angularVelocity.y * 0.01f;
			}
		}
		else if (playerAvatar.rbVelocity.magnitude > 0.1f)
		{
			Vector3 vector6 = base.transform.TransformDirection(playerAvatar.rbVelocity);
			if (Vector3.Dot(vector6.normalized, base.transform.forward) < -0.5f)
			{
				zero.x = -3f;
			}
			if (Vector3.Dot(vector6.normalized, base.transform.forward) > 0.5f)
			{
				zero.x = 3f;
			}
			if (Vector3.Dot(vector6.normalized, base.transform.right) > 0.5f)
			{
				zero.z = -3f;
			}
			if (Vector3.Dot(vector6.normalized, base.transform.right) < -0.5f)
			{
				zero.z = 3f;
			}
		}
		if (tiltSprinting != animSprinting)
		{
			if (tiltSprinting)
			{
				tiltTimer = 0.25f;
				tiltTarget = leanSpringTargetPrevious * 2f;
			}
			else
			{
				tiltTimer = 0.25f;
				tiltTarget = zero * 3f;
			}
			tiltSprinting = animSprinting;
		}
		float num11 = headLookAtTransform.localRotation.eulerAngles.y;
		if (num11 > 180f)
		{
			num11 -= 360f;
		}
		float num12 = playerAvatarRightArm.grabberReachResult * 20f;
		if (playerAvatar.isCrouching)
		{
			num12 *= 2f;
		}
		zero = new Vector3(zero.x + num8 * 0.05f + num12, zero.y, zero.z + num11 * 0.03f);
		LeanTwitchOverrideTick();
		zero += leanTwitchTarget;
		leanTransform.localRotation = SemiFunc.SpringQuaternionGet(leanSpring, Quaternion.Euler(zero), deltaTime);
		tiltTransform.localRotation = SemiFunc.SpringQuaternionGet(tiltSpring, Quaternion.Euler(tiltTarget), deltaTime);
		if (tiltTimer > 0f)
		{
			tiltTimer -= deltaTime;
			if (tiltTimer <= 0f)
			{
				tiltTarget = Vector3.zero;
			}
		}
		leanSpringTargetPrevious = zero;
		bool flag3 = false;
		float speed = 15f;
		float damping = 0.5f;
		Vector3 vector7 = Vector3.zero;
		if (isMenuAvatar)
		{
			if ((bool)playerAvatarMenu && (bool)playerAvatarMenu.rb && Mathf.Abs(playerAvatarMenu.rb.angularVelocity.magnitude) > 1f)
			{
				flag3 = true;
				speed = 10f;
				damping = 0.7f;
				Vector3 vector8 = Quaternion.Euler(0f, (0f - playerAvatarMenu.rb.angularVelocity.y) * 0.1f, 0f) * Vector3.forward;
				vector8.y = 0f;
				vector7 = vector8;
			}
		}
		else if (playerAvatar.isMoving && !animJumping && playerAvatar.rbVelocity.magnitude > 0.1f)
		{
			flag3 = true;
			speed = 10f;
			damping = 0.7f;
			Vector3 normalized = playerAvatar.rbVelocity.normalized;
			normalized.y = 0f;
			vector7 = normalized;
		}
		if (legTwistActive != flag3)
		{
			legTwistActive = flag3;
			legTwistSpring.speed = speed;
			legTwistSpring.damping = damping;
		}
		else
		{
			legTwistSpring.speed = Mathf.Lerp(legTwistSpring.speed, speed, deltaTime * 5f);
			legTwistSpring.damping = Mathf.Lerp(legTwistSpring.damping, damping, deltaTime * 5f);
		}
		Quaternion targetRotation = Quaternion.identity;
		if (vector7 != Vector3.zero)
		{
			targetRotation = Quaternion.LookRotation(vector7, Vector3.up);
		}
		legTwistTransform.localRotation = SemiFunc.SpringQuaternionGet(legTwistSpring, targetRotation, deltaTime);
		AnimationLogic();
		if (showSelfOverrideTimer > 0f)
		{
			showSelfOverrideTimer -= deltaTime;
		}
		if (!isMenuAvatar & flag)
		{
			ShadowCastingMode newVisibility = ShadowCastingMode.ShadowsOnly;
			if ((bool)RecordingDirector.instance)
			{
				newVisibility = ShadowCastingMode.Off;
				bool flag4 = showSelfOverrideTimer > 0f;
				if (meshParent.activeSelf != flag4)
				{
					meshParent.SetActive(flag4);
				}
				if (playerAvatarRightArm.grabberTransform.gameObject.activeSelf != flag4)
				{
					playerAvatarRightArm.grabberTransform.gameObject.SetActive(flag4);
				}
			}
			else
			{
				if (!meshParent.activeSelf)
				{
					meshParent.SetActive(value: true);
				}
				if (showSelfOverrideTimer > 0f)
				{
					newVisibility = ShadowCastingMode.On;
				}
			}
			ApplyLocalVisibility(newVisibility);
		}
		if (headBottomFlatTransform.gameObject.activeInHierarchy)
		{
			playerCosmetics.ConditionCustomSet(CosmeticCustomCondition.Type.HeadBottom_State_Flat);
		}
		if (bodyTopFlatTransform.gameObject.activeInHierarchy)
		{
			playerCosmetics.ConditionCustomSet(CosmeticCustomCondition.Type.BodyTop_State_Flat);
		}
	}

	private void LateUpdate()
	{
		if (!isMenuAvatar && LevelGenerator.Instance.Generated && !playerAvatar.isDisabled && !playerAvatar.isTumbling && GameManager.Multiplayer() && !playerAvatar.photonView.IsMine && playerAvatar.clientPhysRiding && (bool)PhysRiderPointInstance)
		{
			visualPosition = Vector3.Lerp(visualPosition, PhysRiderPointInstance.transform.position, physRideBlend);
			base.transform.position = visualPosition;
			playerAvatar.clientPosition = visualPosition;
			playerAvatar.clientPositionCurrent = visualPosition;
		}
	}

	public void HeadTiltOverride(float _amount)
	{
		headTiltOverrideAmount += _amount;
		headTiltOverrideTimer = 0.1f;
	}

	public void LeanTwitchOverride(float _degrees)
	{
		leanTwitchOverrideDegrees = _degrees;
		leanTwitchOverrideTimer = 0.1f;
	}

	private void LeanTwitchOverrideTick()
	{
		if (leanTwitchOverrideTimer <= 0f && leanTwitchTarget != Vector3.zero)
		{
			leanTwitchTarget = Vector3.zero;
		}
		if (leanTwitchOverrideTimer > 0f)
		{
			leanTwitchSwitchTimer -= deltaTime;
			if (leanTwitchSwitchTimer <= 0f)
			{
				leanTwitchSwitchTimer = Random.Range(0.1f, 0.4f);
				leanTwitchTarget = new Vector3(Random.Range(0f - leanTwitchOverrideDegrees, leanTwitchOverrideDegrees), 0f, Random.Range(0f - leanTwitchOverrideDegrees, leanTwitchOverrideDegrees));
			}
			leanTwitchOverrideTimer -= deltaTime;
		}
	}

	private void DeltaTimeUpdate()
	{
		float num = Time.deltaTime * animationSpeedMultiplier;
		float num2 = (expressionAvatar ? Time.unscaledDeltaTime : num);
		deltaTime = Mathf.Max(num2, 0f);
	}

	private float HeadLookBlendGet()
	{
		if (!expressionAvatar)
		{
			return deltaTime * 15f;
		}
		float num = 0.25f;
		float p = deltaTime * 60f;
		return 1f - Mathf.Pow(1f - num, p);
	}

	public void HeadTiltImpulse(float _amount)
	{
		lookUpSpring.springVelocity += _amount;
	}

	private void MenuAvatarGetRealAvatar()
	{
		if (isMenuAvatar && !playerAvatar)
		{
			playerAvatar = PlayerAvatar.instance;
		}
	}

	private void OnDestroy()
	{
		Object.Destroy(PhysRiderPointInstance);
	}

	private void AnimationLogic()
	{
		bool flag = false;
		if (playerCosmetics.ConditionCustomCheck(CosmeticCustomCondition.Type.HeadBottom_OverrideFlat))
		{
			animator.SetLayerWeight(1, 1f);
			flag = true;
		}
		else
		{
			animator.SetLayerWeight(1, 0f);
		}
		if (overrideHeadBottomFlat != flag)
		{
			playerCosmetics.cosmeticParents.Find((PlayerCosmetics.CosmeticParent x) => x.cosmeticType == SemiFunc.CosmeticType.HeadBottomMesh).springImpulse.Impulse(_inverted: true);
			overrideHeadBottomFlat = flag;
		}
		bool flag2 = false;
		if (playerCosmetics.ConditionCustomCheck(CosmeticCustomCondition.Type.BodyTop_OverrideFlat))
		{
			animator.SetLayerWeight(2, 1f);
			flag2 = true;
		}
		else
		{
			animator.SetLayerWeight(2, 0f);
		}
		if (overrideBodyTopFlat != flag2)
		{
			playerCosmetics.cosmeticParents.Find((PlayerCosmetics.CosmeticParent x) => x.cosmeticType == SemiFunc.CosmeticType.BodyTopMesh).springImpulse.Impulse(_inverted: true);
			overrideBodyTopFlat = flag2;
		}
		if (isMenuAvatar)
		{
			if (!expressionAvatar && (bool)playerAvatarMenu)
			{
				if (playerAvatarRightArm.poseNew == playerAvatarRightArm.grabberPose)
				{
					animator.SetBool("Grabbing", value: true);
				}
				else
				{
					animator.SetBool("Grabbing", value: false);
				}
				if ((bool)playerAvatarMenu.rb && Mathf.Abs(playerAvatarMenu.rb.angularVelocity.magnitude) > 1f)
				{
					animator.SetBool("Turning", value: true);
				}
				else
				{
					animator.SetBool("Turning", value: false);
				}
				if (playerAvatarMenu.iconMakerAvatar)
				{
					animator.Update(0f);
				}
			}
			return;
		}
		bool flag3 = false;
		if (playerAvatar.isTumbling)
		{
			if (!animSprinting && !animTumbling)
			{
				animator.SetTrigger("TumblingImpulse");
				animTumbling = true;
			}
			if (animTumbleMoveDisableTimer <= 0f && ((playerAvatar.tumble.physGrabObject.rbVelocity.magnitude > 1f && !playerAvatar.tumble.physGrabObject.impactDetector.inCart) || playerAvatar.tumble.physGrabObject.rbAngularVelocity.magnitude > 1f))
			{
				animator.SetBool("TumblingMove", value: true);
				flag3 = true;
			}
			else
			{
				animator.SetBool("TumblingMove", value: false);
			}
			animator.SetBool("Tumbling", value: true);
			playerAvatarRightArm.forceBasePoseTimer = 0.5f;
		}
		else
		{
			animator.SetBool("Tumbling", value: false);
			animator.SetBool("TumblingMove", value: false);
			animTumbling = false;
		}
		if (animTumbleMoveDisableTimer > 0f)
		{
			animTumbleMoveDisableTimer -= Time.deltaTime;
		}
		if (playerAvatarRightArm.poseNew == playerAvatarRightArm.grabberPose || playerAvatarRightArm.mapToolController.Active)
		{
			animator.SetBool("Grabbing", value: true);
		}
		else
		{
			animator.SetBool("Grabbing", value: false);
		}
		if (playerAvatar.isCrouching || playerAvatar.isTumbling)
		{
			animator.SetBool("Crouching", value: true);
		}
		else
		{
			animator.SetBool("Crouching", value: false);
		}
		if (playerAvatar.isCrawling || playerAvatar.isTumbling)
		{
			animator.SetBool("Crawling", value: true);
		}
		else
		{
			animator.SetBool("Crawling", value: false);
		}
		if (animator.GetCurrentAnimatorStateInfo(0).IsName("Crouch to Crawl") || animator.GetCurrentAnimatorStateInfo(0).IsName("Crawl") || animator.GetCurrentAnimatorStateInfo(0).IsName("Crawl Turn") || animator.GetCurrentAnimatorStateInfo(0).IsName("Crawl Move") || animator.GetCurrentAnimatorStateInfo(0).IsName("Slide"))
		{
			animInCrawl = true;
		}
		else
		{
			animInCrawl = false;
		}
		if (playerAvatar.isMoving && !animJumping)
		{
			animator.SetBool("Moving", value: true);
		}
		else
		{
			animator.SetBool("Moving", value: false);
		}
		if (!playerAvatar.isMoving && !animJumping && Mathf.Abs(turnDifference) > 0.5f)
		{
			animator.SetBool("Turning", value: true);
		}
		else
		{
			animator.SetBool("Turning", value: false);
		}
		if (playerAvatar.isSprinting && !animJumping && !animTumbling)
		{
			if (!animSprinting && !animSliding)
			{
				animator.SetTrigger("SprintingImpulse");
				animSprinting = true;
			}
			animator.SetBool("Sprinting", value: true);
		}
		else
		{
			animator.SetBool("Sprinting", value: false);
			animSprinting = false;
		}
		animSlidingImpulse = false;
		if (playerAvatar.isSliding && !animJumping && !animTumbling)
		{
			if (!animSliding)
			{
				animSlidingImpulse = true;
				animator.SetTrigger("SlidingImpulse");
			}
			animator.SetBool("Sliding", value: true);
			animSliding = true;
		}
		else
		{
			animator.SetBool("Sliding", value: false);
			animSliding = false;
		}
		if (animJumping)
		{
			if (animJumpingImpulse)
			{
				animJumpTimer = 0.2f;
				animJumpingImpulse = false;
				animator.SetTrigger("JumpingImpulse");
				animator.SetBool("Jumping", value: true);
				animator.SetBool("Falling", value: false);
			}
			else if (playerAvatar.rbVelocityRaw.y < -0.5f && animJumpTimer <= 0f)
			{
				animator.SetBool("Falling", value: true);
			}
			if (playerAvatar.isGrounded && animJumpTimer <= 0f)
			{
				animJumpedTimer = 0.5f;
				animJumping = false;
			}
			animJumpTimer -= deltaTime;
		}
		else
		{
			animator.SetBool("Jumping", value: false);
			animator.SetBool("Falling", value: false);
		}
		if (animJumpedTimer > 0f)
		{
			animJumpedTimer -= deltaTime;
		}
		if (animFallingOverrideSet)
		{
			animFallingOverrideSet = false;
			animFallingTimer = Mathf.Max(animFallingTimer, 0.5f);
		}
		else if (!playerAvatar.isGrounded)
		{
			animFallingTimer += deltaTime;
		}
		else
		{
			animFallingTimer = 0f;
		}
		if (!playerAvatar.isCrawling && !animJumping && !animSliding && !animTumbling && animFallingTimer > 0.25f && animJumpedTimer <= 0f)
		{
			playerCosmetics.CosmeticSpringLand();
			animJumpTimer = 0.2f;
			animJumping = true;
			animJumpingImpulse = false;
			animator.SetTrigger("FallingImpulse");
			animator.SetBool("Jumping", value: true);
			animator.SetBool("Falling", value: true);
		}
		if (flag3)
		{
			float value = Mathf.Max(playerAvatar.tumble.physGrabObject.rbVelocity.magnitude, playerAvatar.tumble.physGrabObject.rbAngularVelocity.magnitude) * 0.5f;
			value = Mathf.Clamp(value, 0.5f, 1.25f);
			animator.speed = value * animationSpeedMultiplier;
			playerAvatar.tumble.TumbleMoveSoundSet(flag3, value);
		}
		else if (animator.GetCurrentAnimatorStateInfo(0).IsName("Sprint"))
		{
			StatsManager.instance.playerUpgradeSpeed.TryGetValue(playerAvatar.steamID, out var value2);
			float num = 1f + (float)value2 * 0.1f;
			animator.speed = num * playerAvatar.InputAnalogAmount * animationSpeedMultiplier;
		}
		else if (playerAvatar.isMoving && playerAvatar.mapToolController.Active)
		{
			animator.speed = 0.5f * animationSpeedMultiplier;
		}
		else
		{
			float num2 = (playerAvatar.isMoving ? playerAvatar.InputAnalogAmount : 1f);
			animator.speed = num2 * animationSpeedMultiplier;
		}
	}

	public void JumpImpulse()
	{
		if (!playerAvatar.isCrawling && !animTumbling)
		{
			animJumpingImpulse = true;
			animJumping = true;
		}
	}

	public void PhysRidingCheck()
	{
		bool flag = PhysRiderPointInstance != null;
		if (flag && PhysRiderPointInstance.transform.parent != playerAvatar.clientPhysRidingTransform)
		{
			Object.Destroy(PhysRiderPointInstance);
			flag = false;
		}
		if (!flag)
		{
			PhysRiderPointInstance = Object.Instantiate(PhysRiderPoint, Vector3.zero, Quaternion.identity, playerAvatar.clientPhysRidingTransform);
		}
		PhysRiderPointInstance.transform.localPosition = playerAvatar.clientPhysRidingPosition;
	}

	public void Revive()
	{
		bodySpringTarget = playerAvatar.clientRotationCurrent;
		bodySpring.lastRotation = bodySpringTarget;
		turnPrevious = bodySpringTarget.eulerAngles.y;
		playerAvatar.isCrawling = true;
		playerAvatar.isCrouching = true;
		playerAvatar.isTumbling = false;
		playerAvatar.isMoving = false;
		playerAvatar.isSprinting = false;
		visualFollowLerp = 1f;
		animator.Play("Crawl");
		animInCrawl = true;
		animator.SetBool("Crouching", value: true);
		animator.SetBool("Crawling", value: true);
		animator.SetBool("Moving", value: false);
		animator.SetBool("Sprinting", value: false);
		animator.SetBool("Sliding", value: false);
		animator.SetBool("Jumping", value: false);
		animator.SetBool("Falling", value: false);
		animator.SetBool("Turning", value: false);
		animator.SetBool("Tumbling", value: false);
	}

	public void PowerupJumpEffect()
	{
		ParticleSystem[] array = powerupJumpEffect;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Play();
		}
	}

	public void TumbleBreakFreeEffect()
	{
		ParticleSystem[] array = tumbleBreakFreeEffect;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Play();
		}
	}

	public void DisableTumbleMoveAnimation(float _time = 0.1f)
	{
		animTumbleMoveDisableTimer = _time;
	}

	public void FootstepLight()
	{
		if (!isMenuAvatar && (bool)playerAvatar && (!playerAvatar.isLocal || !(showSelfOverrideTimer <= 0f)))
		{
			playerAvatar.Footstep(Materials.SoundType.Light);
		}
	}

	public void FootstepMedium()
	{
		if (!isMenuAvatar && (bool)playerAvatar && (!playerAvatar.isLocal || !(showSelfOverrideTimer <= 0f)))
		{
			playerAvatar.Footstep(Materials.SoundType.Medium);
		}
	}

	public void FootstepHeavy()
	{
		if (!isMenuAvatar && (bool)playerAvatar && (!playerAvatar.isLocal || !(showSelfOverrideTimer <= 0f)))
		{
			playerAvatar.Footstep(Materials.SoundType.Heavy);
		}
	}

	public void StandToCrouch()
	{
		if ((bool)playerAvatar && (expressionAvatar || (!isMenuAvatar && (!playerAvatar.isLocal || !(showSelfOverrideTimer <= 0f)))))
		{
			playerAvatar.StandToCrouch();
		}
	}

	public void CrouchToStand()
	{
		if ((bool)playerAvatar && (expressionAvatar || (!isMenuAvatar && (!playerAvatar.isLocal || !(showSelfOverrideTimer <= 0f)))))
		{
			playerAvatar.CrouchToStand();
		}
	}

	public void CrouchToCrawl()
	{
		if (!isMenuAvatar && (bool)playerAvatar && (!playerAvatar.isLocal || !(showSelfOverrideTimer <= 0f)))
		{
			playerAvatar.CrouchToCrawl();
		}
	}

	public void CrawlToCrouch()
	{
		if (!isMenuAvatar && (bool)playerAvatar && (!playerAvatar.isLocal || !(showSelfOverrideTimer <= 0f)))
		{
			playerAvatar.CrawlToCrouch();
		}
	}

	public void RightFootUp()
	{
		playerCosmetics.CosmeticSpringFootRightUp();
	}

	public void RightFootUpSlow()
	{
		playerCosmetics.CosmeticSpringFootRightUpSlow();
	}

	public void RightFootDown()
	{
		playerCosmetics.CosmeticSpringFootRightDown();
	}

	public void RightFootDownSlow()
	{
		playerCosmetics.CosmeticSpringFootRightDownSlow();
	}

	public void LeftFootUp()
	{
		playerCosmetics.CosmeticSpringFootLeftUp();
	}

	public void LeftFootUpSlow()
	{
		playerCosmetics.CosmeticSpringFootLeftUpSlow();
	}

	public void LeftFootDown()
	{
		playerCosmetics.CosmeticSpringFootLeftDown();
	}

	public void LeftFootDownSlow()
	{
		playerCosmetics.CosmeticSpringFootLeftDownSlow();
	}

	private void ApplyLocalVisibility(ShadowCastingMode newVisibility)
	{
		if (!localVisibilityChanged)
		{
			localVisibilityChanged = true;
		}
		else if (localVisibility == newVisibility)
		{
			return;
		}
		localVisibility = newVisibility;
		ApplyLocalVisibilityBody();
		if (!playerAvatar)
		{
			return;
		}
		if ((bool)playerAvatar.mapToolController)
		{
			Transform[] componentsInChildren = playerAvatar.mapToolController.VisualTransform.GetComponentsInChildren<Transform>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = LayerMask.NameToLayer((localVisibility == ShadowCastingMode.On) ? "Triggers" : "TopLayer");
			}
			playerAvatar.mapToolController.ToggleLocalShadows(localVisibility != ShadowCastingMode.On);
		}
		playerAvatarRightArm.grabberOrb.gameObject.SetActive(localVisibility == ShadowCastingMode.On);
		playerAvatar.SoundsSetup();
		playerAvatar.flashlightController?.SoundsSetup();
		playerAvatar.mapToolController?.SoundsSetup();
		playerAvatar.playerDeathHead?.SoundsSetup();
		playerAvatar.physGrabber?.SoundsSetup();
		playerAvatar.tumble?.SoundsSetup();
	}

	public void ApplyLocalVisibilityBody()
	{
		if (isMenuAvatar)
		{
			return;
		}
		LayerMask layerMask = LayerMask.NameToLayer("PlayerVisualsLocal");
		Renderer[] componentsInChildren = animBotRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if ((bool)renderer)
			{
				renderer.gameObject.layer = layerMask;
				renderer.shadowCastingMode = localVisibility;
			}
		}
		if ((bool)playerAvatarRightArm && (bool)playerAvatarRightArm.grabberClawParent)
		{
			PlayerMaterial[] componentsInChildren2 = playerAvatarRightArm.grabberClawParent.GetComponentsInChildren<PlayerMaterial>(includeInactive: true);
			foreach (PlayerMaterial playerMaterial in componentsInChildren2)
			{
				if ((bool)playerMaterial)
				{
					Renderer component = playerMaterial.GetComponent<Renderer>();
					if ((bool)component)
					{
						component.gameObject.layer = layerMask;
						component.shadowCastingMode = localVisibility;
					}
				}
			}
		}
		if (!playerCosmetics || !playerCosmetics.playerCrown)
		{
			return;
		}
		componentsInChildren = playerCosmetics.playerCrown.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer2 in componentsInChildren)
		{
			if ((bool)renderer2)
			{
				renderer2.gameObject.layer = layerMask;
				renderer2.shadowCastingMode = localVisibility;
			}
		}
	}

	public void ShowSelfOverride(float _time = 0.1f)
	{
		showSelfOverrideTimer = _time;
		if (_time <= 0f)
		{
			bool flag = !GameManager.Multiplayer() || playerAvatar.photonView.IsMine;
			if (!isMenuAvatar & flag)
			{
				ApplyLocalVisibility(ShadowCastingMode.ShadowsOnly);
			}
		}
	}

	public bool ShowSelfCheck()
	{
		return showSelfOverrideTimer > 0f;
	}

	public void MountOffsetOverride(Vector3 _positionOffset, Quaternion _rotationOffset, Vector3 _mountCenter)
	{
		mountOffsetOverrideTimer = 0.1f;
		mountOffsetPosition = _positionOffset;
		mountOffsetRotation = _rotationOffset;
		mountOffsetCenter = _mountCenter;
	}

	private void MountOffsetOverrideTick()
	{
		if (mountOffsetOverrideTimer > 0f)
		{
			mountOffsetOverrideTimer -= deltaTime;
			if (mountOffsetOverrideTimer <= 0f)
			{
				mountOffsetEaseOutTimer = mountOffsetEaseOutDuration;
				mountOffsetPositionEaseFrom = mountOffsetPosition;
				mountOffsetRotationEaseFrom = mountOffsetRotation;
				mountOffsetCenterEaseFrom = mountOffsetCenter;
			}
		}
		if (mountOffsetEaseOutTimer > 0f)
		{
			mountOffsetEaseOutTimer -= deltaTime;
		}
	}

	public void MountSeatVisualOverride(Vector3 _seatWorldPosition, Quaternion _seatWorldRotation)
	{
		mountSeatVisualTimer = 0.1f;
		mountSeatVisualPosition = _seatWorldPosition;
		mountSeatVisualRotation = _seatWorldRotation;
	}

	public void MountSeatVisualClear()
	{
		mountSeatVisualTimer = 0f;
	}

	public bool MountSeatVisualActive()
	{
		return mountSeatVisualTimer > 0f;
	}

	public Vector3 MountSeatVisualPosition()
	{
		return mountSeatVisualPosition;
	}

	public Quaternion MountSeatVisualRotation()
	{
		return mountSeatVisualRotation;
	}

	private void MountSeatVisualTick()
	{
		if (mountSeatVisualTimer > 0f)
		{
			mountSeatVisualTimer -= deltaTime;
		}
	}
}
