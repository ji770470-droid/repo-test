using System.Collections.Generic;
using UnityEngine;

public class LighterValuable : MonoBehaviour
{
	public GameObject candleLight;

	public Transform lid;

	[Header("Face Player")]
	public Vector3 faceRotationX = new Vector3(0f, -180f, 0f);

	public Vector3 faceRotationY = Vector3.zero;

	public Vector3 faceRotationZ = Vector3.zero;

	public float torqueStrength = 2f;

	public AnimationCurve animationCurve;

	public float openSpeed = 6f;

	public float candleLightDelay = 0.3f;

	private PhysGrabObject physGrabObject;

	private float openProgress;

	private float grabbedTimer;

	private bool grabbed;

	public Sound lighterOpen;

	public Sound lighterClose;

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
	}

	private void Update()
	{
		if (physGrabObject.grabbed)
		{
			grabbedTimer += Time.deltaTime;
			if (!grabbed)
			{
				grabbed = true;
				lighterOpen.Play(base.transform.position);
			}
		}
		else
		{
			grabbedTimer = 0f;
			if (grabbed)
			{
				grabbed = false;
				lighterClose.Play(base.transform.position);
			}
		}
		candleLight.SetActive(grabbedTimer >= candleLightDelay);
		float target = (physGrabObject.grabbed ? 1f : 0f);
		openProgress = Mathf.MoveTowards(openProgress, target, Time.deltaTime * openSpeed);
		float t = animationCurve.Evaluate(openProgress);
		lid.localRotation = Quaternion.SlerpUnclamped(Quaternion.Euler(0f, 0f, 0f), Quaternion.Euler(0f, -80f, 0f), t);
	}

	private void FixedUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		List<PhysGrabber> playerGrabbing = physGrabObject.playerGrabbing;
		bool flag = false;
		foreach (PhysGrabber item in playerGrabbing)
		{
			if (item.isRotating)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			Quaternion turnX = Quaternion.Euler(faceRotationX);
			Quaternion turnY = Quaternion.Euler(faceRotationY);
			Quaternion turnZ = Quaternion.Euler(faceRotationZ);
			physGrabObject.TurnXYZ(turnX, turnY, turnZ);
			physGrabObject.OverrideTorqueStrength(torqueStrength + physGrabObject.massOriginal);
		}
	}
}
