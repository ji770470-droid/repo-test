using System.Collections.Generic;
using UnityEngine;

public class VirusPopUp : MonoBehaviour
{
	[Header("Static Grab Objects")]
	public StaticGrabObject staticGrabObjectClose;

	public StaticGrabObject staticGrabObjectMove;

	[Header("References")]
	public Transform window;

	public Transform moveCloseTransform;

	[Header("Collision Checking")]
	public Transform collisionCheckfar;

	public Transform collisionCheckClose;

	[Header("Frame Animation")]
	public MeshRenderer frameMeshRenderer;

	public int frameAmount;

	public float frameLength = 1f;

	private PlayerAvatar targetPlayer;

	private float frameTimer;

	private int currentFrame;

	private float windowLowerLimit = 0.5f;

	private float windowUpperLimit = 2.5f;

	private float angle;

	private float playerHeight = 1.3f;

	private float originalXDistance;

	private float previousMoveYaw;

	private float previousMovePitch;

	private float crouchOffset;

	private bool wasMovingLastFrame;

	private bool clippingNear;

	private bool clippingFar;

	private Vector3 yPos;

	private void Start()
	{
		if (targetPlayer == null)
		{
			List<PlayerAvatar> list = SemiFunc.PlayerGetList();
			if (list.Count > 0)
			{
				targetPlayer = list[0];
			}
		}
		if (moveCloseTransform != null)
		{
			originalXDistance = moveCloseTransform.localPosition.x;
		}
	}

	public void SetUp(float _angle, float _yOffset, PlayerAvatar _target)
	{
		angle = _angle;
		targetPlayer = _target;
		yPos = Vector3.up * playerHeight + Vector3.up * _yOffset;
	}

	public PlayerAvatar GetPlayerTarget()
	{
		return targetPlayer;
	}

	private void Update()
	{
		if (targetPlayer == null || !targetPlayer.isLocal)
		{
			return;
		}
		if (staticGrabObjectClose.playerGrabbing.Count > 0)
		{
			DestroyPopUp();
			return;
		}
		if (staticGrabObjectMove.playerGrabbing.Count > 0)
		{
			MoveWindow();
		}
		else
		{
			wasMovingLastFrame = false;
		}
		if (base.transform.rotation.eulerAngles.y != angle)
		{
			base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.Euler(0f, angle, 0f), Time.deltaTime * 3f);
		}
		Follow();
		CollisionCheck();
		AnimateFrames();
	}

	private void AnimateFrames()
	{
		if (!(frameMeshRenderer == null) && frameAmount > 0 && !(frameLength <= 0f) && !SemiFunc.Photosensitivity())
		{
			frameTimer += Time.deltaTime;
			if (!(frameTimer < frameLength))
			{
				frameTimer -= frameLength;
				currentFrame = (currentFrame + 1) % frameAmount;
				float x = (float)currentFrame / (float)frameAmount;
				Vector2 mainTextureOffset = frameMeshRenderer.material.mainTextureOffset;
				frameMeshRenderer.material.mainTextureOffset = new Vector2(x, mainTextureOffset.y);
			}
		}
	}

	public void DestroyPopUp()
	{
		Object.Destroy(base.gameObject);
	}

	private void Follow()
	{
		if (targetPlayer == null)
		{
			return;
		}
		float num = (targetPlayer.isCrouching ? (-0.5f) : 0f);
		crouchOffset = Mathf.Lerp(crouchOffset, num, Time.deltaTime * 5f);
		Vector3 position = targetPlayer.playerAvatarVisuals.transform.position;
		position += yPos;
		position.y += crouchOffset;
		base.transform.position = Vector3.Lerp(base.transform.position, position, 10f * Time.deltaTime);
		if (!(moveCloseTransform == null))
		{
			if (clippingNear)
			{
				float x = Mathf.Lerp(moveCloseTransform.localPosition.x, originalXDistance - 1.4f, Time.deltaTime * 5f);
				moveCloseTransform.localPosition = new Vector3(x, moveCloseTransform.localPosition.y, moveCloseTransform.localPosition.z);
			}
			else if (clippingFar)
			{
				float x2 = Mathf.Lerp(moveCloseTransform.localPosition.x, originalXDistance - 0.7f, Time.deltaTime * 5f);
				moveCloseTransform.localPosition = new Vector3(x2, moveCloseTransform.localPosition.y, moveCloseTransform.localPosition.z);
			}
			else
			{
				float x3 = Mathf.Lerp(moveCloseTransform.localPosition.x, originalXDistance, Time.deltaTime * 5f);
				moveCloseTransform.localPosition = new Vector3(x3, moveCloseTransform.localPosition.y, moveCloseTransform.localPosition.z);
			}
		}
	}

	private void CollisionCheck()
	{
		if (collisionCheckfar == null || collisionCheckClose == null || moveCloseTransform == null || !SemiFunc.PerSecond(3f, this))
		{
			return;
		}
		clippingFar = false;
		clippingNear = false;
		int num = LayerMask.NameToLayer("Player");
		int num2 = LayerMask.NameToLayer("Triggers");
		Collider[] array = Physics.OverlapBox(collisionCheckClose.position, collisionCheckClose.lossyScale / 2f, collisionCheckClose.rotation, SemiFunc.LayerMaskGetVisionObstruct());
		foreach (Collider collider in array)
		{
			if (!(collider.GetComponentInParent<VirusPopUp>() != null) && !(collider.GetComponent<PlayerHealthGrab>() != null) && collider.gameObject.layer != num && collider.gameObject.layer != num2)
			{
				clippingNear = true;
				SemiLogger.LogMonika("clipping with " + collider.gameObject.name);
				break;
			}
		}
		if (clippingNear)
		{
			return;
		}
		array = Physics.OverlapBox(collisionCheckfar.position, collisionCheckfar.lossyScale / 2f, collisionCheckfar.rotation, SemiFunc.LayerMaskGetVisionObstruct());
		foreach (Collider collider2 in array)
		{
			if (!(collider2.GetComponentInParent<VirusPopUp>() != null) && collider2.gameObject.layer != num && collider2.gameObject.layer != num2)
			{
				clippingFar = true;
				break;
			}
		}
	}

	public void AdjustDistance(float _delta)
	{
		if (!(window == null))
		{
			window.localPosition = new Vector3(window.localPosition.x, window.localPosition.y, window.localPosition.z + _delta);
		}
	}

	public void MoveWindow()
	{
		PhysGrabber physGrabber = staticGrabObjectMove.playerGrabbing[0];
		if (physGrabber == null || physGrabber.playerAvatar == null || physGrabber.playerAvatar.localCamera == null)
		{
			wasMovingLastFrame = false;
			return;
		}
		Transform overrideTransform = physGrabber.playerAvatar.localCamera.GetOverrideTransform();
		float y = physGrabber.playerAvatar.transform.eulerAngles.y;
		float x = overrideTransform.eulerAngles.x;
		if (wasMovingLastFrame)
		{
			float num = Mathf.DeltaAngle(previousMoveYaw, y);
			float num2 = Mathf.DeltaAngle(previousMovePitch, x);
			angle += num;
			Vector3 vector = new Vector3(0f, yPos.y - num2 * 0.01f, 0f);
			if (vector.y > windowUpperLimit)
			{
				vector.y = windowUpperLimit;
			}
			if (vector.y < windowLowerLimit)
			{
				vector.y = windowLowerLimit;
			}
			yPos = vector;
		}
		previousMoveYaw = y;
		previousMovePitch = x;
		wasMovingLastFrame = true;
	}
}
