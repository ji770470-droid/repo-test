using System;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Rendering;

public class CrystalBallValuable : MonoBehaviour
{
	public enum States
	{
		Idle = 0,
		Active = 1
	}

	private PhysGrabObject physGrabObject;

	private PhotonView photonView;

	internal States currentState;

	private bool stateStart;

	public Sound soundLoop;

	public Transform cameraPositionTransform;

	private MeshRenderer[] meshRenderers;

	private bool activeLocal;

	private Transform forceGrabPoint;

	private Quaternion lastPlayerRotation;

	public GameObject aimTransform;

	private float aimHorizontal;

	private float aimVertical;

	private float lensDistortionMinIntensity = 67f;

	private float lensDistortionMaxIntensity = 73f;

	private float lensDistortionFrequency = 0.75f;

	private void StateActive()
	{
		if (stateStart)
		{
			stateStart = false;
		}
		if (physGrabObject.playerGrabbing.Count > 0)
		{
			if (physGrabObject.playerGrabbing.Contains(PlayerAvatar.instance.physGrabber))
			{
				if (!activeLocal)
				{
					activeLocal = true;
					MeshRenderer[] array = meshRenderers;
					for (int i = 0; i < array.Length; i++)
					{
						array[i].shadowCastingMode = ShadowCastingMode.ShadowsOnly;
					}
					aimHorizontal = CameraAim.Instance.transform.eulerAngles.y;
					aimVertical = CameraAim.Instance.transform.eulerAngles.x;
					if (aimVertical > 180f)
					{
						aimVertical -= 360f;
					}
				}
				foreach (PhysGrabber item in physGrabObject.playerGrabbing)
				{
					if (item.playerAvatar.voiceChatFetched)
					{
						item.playerAvatar.voiceChat.OverrideHearSelf(0.2f, 0.2f);
					}
				}
				float intensity = SineLerp();
				WorldSpaceUIParent.instance.Hide();
				AudioManager.instance.OverrideLowPassActive();
				PostProcessing.Instance.LensDistortionOverride(intensity, 5f, 50f, 0.1f, base.gameObject);
				PostProcessing.Instance.VignetteOverride(new Color(0.6f, 0f, 0.5f), 0.5f, 0.25f, 10f, 50f, 0.1f, base.gameObject);
				PlayerController.instance.playerAvatarScript.playerAvatarVisuals.ShowSelfOverride();
				if (PlayerController.instance.InputDisableTimer <= 0f && !PhysGrabber.instance.isRotating)
				{
					aimHorizontal += SemiFunc.InputMouseX();
					aimVertical += SemiFunc.InputMouseY();
					aimVertical = Mathf.Clamp(aimVertical, -70f, 80f);
				}
				aimTransform.transform.position = cameraPositionTransform.position;
				aimTransform.transform.rotation = Quaternion.Euler(aimVertical, aimHorizontal, 0f);
				PhysGrabber.instance.OverrideAimTransform(aimTransform.transform);
				SemiFunc.PlayerCameraPositionOverride(cameraPositionTransform);
				Transform headLookAtTransform = PlayerAvatar.instance.playerAvatarVisuals.headLookAtTransform;
				CameraAim.Instance.AimTargetSet(headLookAtTransform.position, 0.1f, 2f, headLookAtTransform.gameObject, 100);
				Vector3 forward = forceGrabPoint.position - headLookAtTransform.position;
				forward.y = 0f;
				if (forward.sqrMagnitude > 0.0001f)
				{
					Quaternion rotation = (lastPlayerRotation = Quaternion.LookRotation(forward));
					PlayerController.instance.OverrideTurnRotation(rotation);
				}
			}
			else if (activeLocal)
			{
				activeLocal = false;
				ResetEverything();
				CameraGlitch.Instance.PlayLong();
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && !physGrabObject.grabbed)
		{
			SetState(States.Idle);
		}
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateStart = false;
			if (activeLocal)
			{
				activeLocal = false;
				ResetEverything();
				CameraGlitch.Instance.PlayLong();
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && physGrabObject.grabbed)
		{
			SetState(States.Active);
		}
	}

	private float SineLerp()
	{
		float t = (Mathf.Sin(Time.time * lensDistortionFrequency * MathF.PI * 2f) + 1f) * 0.5f;
		return Mathf.Lerp(lensDistortionMinIntensity, lensDistortionMaxIntensity, t);
	}

	[PunRPC]
	public void SetStateRPC(States state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			currentState = state;
			stateStart = true;
		}
	}

	private void SetState(States state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (!SemiFunc.IsMultiplayer())
			{
				SetStateRPC(state);
				return;
			}
			photonView.RPC("SetStateRPC", RpcTarget.All, state);
		}
	}

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		photonView = GetComponent<PhotonView>();
		meshRenderers = GetComponentsInChildren<MeshRenderer>();
		forceGrabPoint = base.transform.Find("Force Grab Point");
	}

	private void Update()
	{
		switch (currentState)
		{
		case States.Active:
			StateActive();
			break;
		case States.Idle:
			StateIdle();
			break;
		}
		soundLoop.PlayLoop(activeLocal, 5f, 3f);
	}

	private void ResetCameraAim()
	{
		CameraAim.Instance.SetPlayerAim(lastPlayerRotation, _setRotation: true);
	}

	private void ResetEverything()
	{
		Invoke("ResetCameraAim", 0.15f);
		MeshRenderer[] array = meshRenderers;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].shadowCastingMode = ShadowCastingMode.On;
		}
	}
}
