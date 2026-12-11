using System;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;

public class ItemWalkieTalkie : MonoBehaviour
{
	public Transform talkTopTransform;

	public Transform eyelidLeftTop;

	public Transform eyelidLeftBottom;

	public Transform eyelidRightTop;

	public Transform eyelidRightBottom;

	public Transform eyeL;

	public Transform eyeR;

	public Transform eyeTargetL;

	public Transform eyeTargetR;

	public ItemWalkieTalkie otherWalkie;

	public SpringQuaternion springQuaternionLeft;

	public SpringQuaternion springQuaternionRight;

	public SpringQuaternion springQuaternionArm;

	public Transform speaker;

	public Transform arm;

	public Transform armTarget;

	public Transform neck;

	public Transform cameraPosition;

	public Transform visuals;

	private float overrideVisualsDisableTimer;

	public Light usingLight;

	public LineRenderer lineRendererL;

	public LineRenderer lineRendererR;

	public float lineTextureScrollSpeed = 0.5f;

	public ParticleSystem sparkParticle;

	public ParticleSystem zapParticle;

	public TextMeshPro text;

	public GenericEyeLookAt genericEyeLookAt;

	[HideInInspector]
	public PlayerAvatar inThisWalkie;

	[HideInInspector]
	public bool someoneInThisWalkie;

	[HideInInspector]
	public bool walkiesBeingUsed;

	[HideInInspector]
	public ItemEquippable itemEquippable;

	private PlayerAvatar previouslyInthisWalkie;

	private PhysGrabObject physGrabObject;

	private ItemToggle itemToggle;

	public List<MeshRenderer> mshRenderersEmission;

	public List<MeshRenderer> mshRenderersColor;

	public List<MeshRenderer> mshRenderersEyes;

	public MeshRenderer antennaMS;

	public Material BlackMaterial;

	public Material NormalMaterial;

	public Sound tuneInSound;

	public Sound tuneOutSound;

	public Sound wireInSound;

	public Sound wireOutSound;

	public Sound eyeMovementSound;

	public Sound NeckMovementSound;

	public Sound armMovementSound;

	public Sound interferenceLoop;

	public Sound interferenceInsideLoop;

	public Sound interferenceBreaker;

	public Sound zapSound;

	public Sound ringToneSound;

	public Sound callingSound;

	public Sound denySound;

	public Sound denyBrokenSound;

	private bool previousGrabbed;

	private bool previousToggleState;

	private bool previousSomeoneInThisWalkie;

	private bool previousSomeoneInOtherWalkie;

	private bool previousAntennaGrabbed;

	private bool previousOtherWalkieEquipped;

	private bool disabled;

	private PhotonView photonView;

	private Vector3 eyeIdlePosition;

	private Vector3 eyeDartPosition;

	private Vector3 armRotation;

	private Vector3 neckRotation;

	private Quaternion originalNeckRot;

	private Quaternion originalArmRot;

	private PlayerAvatar previouslyInOtherWalkie;

	private float rotationTimer;

	private Quaternion prevEyeLRotation;

	private Quaternion prevEyeRRotation;

	private Quaternion prevNeckRotation;

	private Quaternion prevArmRotation;

	private float eyeSoundTimer;

	private float neckSoundTimer;

	private float armSoundTimer;

	private float spectatedLookAtCooldown;

	private float spectatedLookAtLerp;

	private float previousPlayerHealth;

	private float ringToneCooldown;

	public ItemLight itemLight;

	private List<InputKey> keysToDisable = new List<InputKey>
	{
		InputKey.Movement,
		InputKey.Jump,
		InputKey.Push,
		InputKey.Pull,
		InputKey.Map,
		InputKey.Grab,
		InputKey.Rotate,
		InputKey.Crouch,
		InputKey.Tumble,
		InputKey.Sprint,
		InputKey.Inventory1,
		InputKey.Inventory2,
		InputKey.Inventory3
	};

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		itemToggle = GetComponent<ItemToggle>();
		photonView = GetComponent<PhotonView>();
		itemEquippable = GetComponent<ItemEquippable>();
		inThisWalkie = null;
		text.text = "";
		originalNeckRot = neck.localRotation;
		originalArmRot = arm.localRotation;
		usingLight.enabled = false;
	}

	[PunRPC]
	private void UpdateInThisWalkiePlayerRPC(int photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			previouslyInthisWalkie = inThisWalkie;
			inThisWalkie = SemiFunc.PlayerAvatarGetFromPhotonID(photonViewID);
			someoneInThisWalkie = inThisWalkie != null;
			text.text = (inThisWalkie ? inThisWalkie.playerName : "");
		}
	}

	public void UpdateInThisWalkiePlayer(PlayerAvatar _player)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (_player != null)
		{
			previousPlayerHealth = _player.playerHealth.health;
		}
		if (SemiFunc.IsMultiplayer())
		{
			int num = -1;
			if ((bool)_player)
			{
				num = _player.photonView.ViewID;
			}
			photonView.RPC("UpdateInThisWalkiePlayerRPC", RpcTarget.All, num);
		}
		else
		{
			int photonViewID = -1;
			if ((bool)_player)
			{
				photonViewID = _player.photonView.ViewID;
			}
			UpdateInThisWalkiePlayerRPC(photonViewID);
		}
	}

	[PunRPC]
	private void PlayDenyBrokenSoundRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			denyBrokenSound.Play(base.transform.position);
		}
	}

	private void PlayDenyBrokenSound()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.rb.AddTorque(UnityEngine.Random.insideUnitSphere * 0.05f, ForceMode.Impulse);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("PlayDenyBrokenSoundRPC", RpcTarget.All);
			}
			else
			{
				PlayDenyBrokenSoundRPC();
			}
		}
	}

	[PunRPC]
	private void PlayCallingSoundRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			callingSound.Play(base.transform.position);
		}
	}

	private void PlayCallingSound()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.rb.AddTorque(UnityEngine.Random.insideUnitSphere * 0.05f, ForceMode.Impulse);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("PlayCallingSoundRPC", RpcTarget.All);
			}
			else
			{
				PlayCallingSoundRPC();
			}
		}
	}

	private void Update()
	{
		if (overrideVisualsDisableTimer > 0f)
		{
			overrideVisualsDisableTimer -= Time.deltaTime;
			if (overrideVisualsDisableTimer <= 0f)
			{
				visuals.gameObject.SetActive(value: true);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (someoneInThisWalkie && (!inThisWalkie || !SemiFunc.PlayerGetList().Contains(inThisWalkie) || !inThisWalkie.isActiveAndEnabled))
			{
				UpdateInThisWalkiePlayer(null);
			}
			if (itemEquippable.isEquipped || !otherWalkie || otherWalkie.itemEquippable.isEquipped)
			{
				if (someoneInThisWalkie)
				{
					UpdateInThisWalkiePlayer(null);
				}
				if ((bool)otherWalkie && otherWalkie.someoneInThisWalkie)
				{
					otherWalkie.UpdateInThisWalkiePlayer(null);
				}
			}
			if (WasLetGo() && (bool)otherWalkie && otherWalkie.someoneInThisWalkie)
			{
				otherWalkie.UpdateInThisWalkiePlayer(null);
			}
			if (someoneInThisWalkie && (float)inThisWalkie.playerHealth.health < previousPlayerHealth)
			{
				UpdateInThisWalkiePlayer(null);
			}
			if (someoneInThisWalkie && (bool)otherWalkie && Vector3.Distance(inThisWalkie.transform.position, otherWalkie.transform.position) > 3f)
			{
				UpdateInThisWalkiePlayer(null);
			}
			if (!otherWalkie && !disabled)
			{
				UpdateInThisWalkiePlayer(null);
			}
		}
		if ((bool)inThisWalkie && inThisWalkie.isLocal)
		{
			inThisWalkie.physGrabber.OverrideDiscoverSkipListSet(physGrabObject.transform);
		}
		float z = ((someoneInThisWalkie || ((bool)otherWalkie && otherWalkie.someoneInThisWalkie)) ? (-80f) : 0f);
		float z2 = ((someoneInThisWalkie || ((bool)otherWalkie && otherWalkie.someoneInThisWalkie)) ? 80f : 0f);
		eyelidLeftTop.localRotation = Quaternion.Slerp(eyelidLeftTop.localRotation, Quaternion.Euler(0f, 0f, z), 10f * Time.deltaTime);
		eyelidLeftBottom.localRotation = Quaternion.Slerp(eyelidLeftBottom.localRotation, Quaternion.Euler(0f, 0f, z2), 10f * Time.deltaTime);
		eyelidRightTop.localRotation = Quaternion.Slerp(eyelidRightTop.localRotation, Quaternion.Euler(0f, 0f, z), 10f * Time.deltaTime);
		eyelidRightBottom.localRotation = Quaternion.Slerp(eyelidRightBottom.localRotation, Quaternion.Euler(0f, 0f, z2), 10f * Time.deltaTime);
		if ((!otherWalkie && !disabled) || SomeoneInTheOtherWalkieChanged())
		{
			if (!otherWalkie || (!someoneInThisWalkie && !otherWalkie.someoneInThisWalkie))
			{
				foreach (MeshRenderer mshRenderersEye in mshRenderersEyes)
				{
					mshRenderersEye.material = NormalMaterial;
					mshRenderersEye.material.SetColor("_EmissionColor", Color.black);
				}
				foreach (MeshRenderer item in mshRenderersColor)
				{
					item.material.SetColor("_EmissionColor", Color.black);
				}
			}
			if (!someoneInThisWalkie && (bool)otherWalkie && otherWalkie.someoneInThisWalkie)
			{
				previouslyInOtherWalkie = otherWalkie.inThisWalkie;
				foreach (MeshRenderer mshRenderersEye2 in mshRenderersEyes)
				{
					if ((bool)mshRenderersEye2)
					{
						mshRenderersEye2.material = BlackMaterial;
					}
				}
			}
			foreach (MeshRenderer item2 in mshRenderersColor)
			{
				item2.material.SetColor("_EmissionColor", Color.black);
			}
			text.text = (((bool)otherWalkie && otherWalkie.someoneInThisWalkie) ? otherWalkie.inThisWalkie.playerName : "");
			if (!otherWalkie)
			{
				disabled = true;
			}
		}
		if (SomeoneInThisWalkieChanged())
		{
			if (someoneInThisWalkie)
			{
				sparkParticle.Play(withChildren: true);
				tuneInSound.Play(base.transform.position);
				wireInSound.Play(base.transform.position);
				Color color = SemiFunc.PlayerGetColorMain(inThisWalkie);
				if (!inThisWalkie.isLocal)
				{
					foreach (MeshRenderer item3 in mshRenderersColor)
					{
						item3.material.SetColor("_EmissionColor", color * 2f);
					}
					foreach (MeshRenderer mshRenderersEye3 in mshRenderersEyes)
					{
						mshRenderersEye3.material.SetColor("_EmissionColor", Color.white * 1f);
					}
				}
				else
				{
					CameraGlitch.Instance.PlayLong();
					GameDirector.instance.CameraImpact.Shake(1f, 0.1f);
					visuals.gameObject.SetActive(value: false);
				}
				if ((bool)otherWalkie)
				{
					foreach (MeshRenderer item4 in otherWalkie.mshRenderersColor)
					{
						item4.material.SetColor("_EmissionColor", color * 2f);
					}
				}
				usingLight.color = color;
				usingLight.enabled = true;
			}
			else
			{
				sparkParticle.Play(withChildren: true);
				tuneOutSound.Play(base.transform.position);
				wireOutSound.Play(base.transform.position);
				usingLight.enabled = false;
				foreach (MeshRenderer mshRenderersEye4 in mshRenderersEyes)
				{
					mshRenderersEye4.material.SetColor("_EmissionColor", Color.black);
				}
				if ((bool)previouslyInthisWalkie && previouslyInthisWalkie.isLocal)
				{
					CameraGlitch.Instance.PlayLong();
					GameDirector.instance.CameraImpact.Shake(1f, 0.1f);
					PlayerController.instance.playerAvatarScript.playerAvatarVisuals.ShowSelfOverride(0f);
					SemiFunc.PlayerCameraPositionOverride(cameraPosition, 0f);
					PlayerController.instance.OverrideDisableTurn(0f);
					OverrideDisableVisuals(0f);
				}
				else
				{
					foreach (MeshRenderer item5 in mshRenderersColor)
					{
						item5.material.SetColor("_EmissionColor", Color.black);
					}
					if ((bool)otherWalkie)
					{
						foreach (MeshRenderer item6 in otherWalkie.mshRenderersColor)
						{
							item6.material.SetColor("_EmissionColor", Color.black);
						}
					}
				}
			}
		}
		bool grabbed = physGrabObject.grabbed;
		bool flag = (bool)otherWalkie && otherWalkie.itemEquippable.isEquipped;
		if (((grabbed != previousAntennaGrabbed || flag != previousOtherWalkieEquipped) && !someoneInThisWalkie && (!otherWalkie || !otherWalkie.someoneInThisWalkie)) || (grabbed != previousAntennaGrabbed && !otherWalkie))
		{
			previousAntennaGrabbed = grabbed;
			previousOtherWalkieEquipped = flag;
			if (grabbed)
			{
				if (!otherWalkie)
				{
					antennaMS.material.SetColor("_EmissionColor", Color.red * 5f);
				}
				else if (flag)
				{
					antennaMS.material.SetColor("_EmissionColor", Color.yellow * 5f);
				}
				else
				{
					antennaMS.material.SetColor("_EmissionColor", Color.green * 5f);
				}
			}
			else
			{
				antennaMS.material.SetColor("_EmissionColor", Color.black);
			}
		}
		interferenceLoop.PlayLoop(someoneInThisWalkie && !inThisWalkie.isLocal, 1f, 1f);
		interferenceInsideLoop.PlayLoop(someoneInThisWalkie && inThisWalkie.isLocal, 1f, 1f);
		if (SemiFunc.IsMultiplayer() && someoneInThisWalkie && inThisWalkie.voiceChatFetched)
		{
			inThisWalkie.voiceChat.OverrideVoiceDistortion();
		}
		if (someoneInThisWalkie && physGrabObject.playerGrabbing.Count > 0 && !physGrabObject.playerGrabbing[0].playerAvatar.isLocal)
		{
			SemiFunc.PlayerEyesOverride(physGrabObject.playerGrabbing[0].playerAvatar, cameraPosition.position, 0.1f, base.gameObject);
		}
		if (someoneInThisWalkie && !inThisWalkie.isLocal)
		{
			if (!genericEyeLookAt.isActiveAndEnabled)
			{
				genericEyeLookAt.gameObject.SetActive(value: true);
			}
			if (physGrabObject.playerGrabbing.Count > 0)
			{
				genericEyeLookAt.SetTargetPlayer(physGrabObject.playerGrabbing[0].playerAvatar);
			}
			ArmHeadRotationLogic();
			TurnSoundLogic();
			if (SemiFunc.PerSecond(5f, this) && !SemiFunc.Photosensitivity())
			{
				if (UnityEngine.Random.Range(0, 10) == 0)
				{
					interferenceBreaker.Play(base.transform.position);
				}
				if (UnityEngine.Random.Range(0, 20) == 0)
				{
					zapParticle.Play(withChildren: true);
					zapSound.Play(base.transform.position);
				}
			}
		}
		else if (someoneInThisWalkie && inThisWalkie.isLocal)
		{
			if (SemiFunc.PerSecond(5f, this) && !SemiFunc.Photosensitivity() && UnityEngine.Random.Range(0, 10) == 0)
			{
				CameraGlitch.Instance.PlayTiny();
				GameDirector.instance.CameraImpact.Shake(1f, 0.1f);
			}
			PostProcessing.Instance.SaturationOverride(-100f, 15f, 5f, 0.1f, base.gameObject);
			PostProcessing.Instance.ContrastOverride(-40f, 15f, 15f, 0.1f, base.gameObject);
			CameraZoom.Instance.OverrideZoomSet(95f, 0.1f, 15f, 100f, base.gameObject, 10);
			PostProcessing.Instance.VignetteOverride(Color.white, 0.3f, 1f, 15f, 15f, 0.1f, base.gameObject);
			PostProcessing.Instance.ResolutionOverride(0.6f, 0.1f);
			PostProcessing.Instance.GrainIntensityOverride(1.1f, 15f, 15f, 0.1f, base.gameObject);
			PostProcessing.Instance.LensDistortionOverride(45f, 15f, 15f, 0.1f, base.gameObject);
		}
		else
		{
			if (genericEyeLookAt.isActiveAndEnabled)
			{
				genericEyeLookAt.gameObject.SetActive(value: false);
			}
			eyeL.localRotation = Quaternion.Slerp(eyeL.localRotation, Quaternion.identity, 0.2f);
			eyeR.localRotation = Quaternion.Slerp(eyeR.localRotation, Quaternion.identity, 0.2f);
			neck.localRotation = Quaternion.Slerp(neck.localRotation, originalNeckRot, 0.2f);
			arm.localRotation = Quaternion.Slerp(arm.localRotation, originalArmRot, 0.2f);
		}
		if (someoneInThisWalkie)
		{
			itemLight.OverrideActive(_active: false);
		}
		if ((bool)otherWalkie && otherWalkie.someoneInThisWalkie)
		{
			DrawEyeLines(otherWalkie.inThisWalkie);
			SemiFunc.PlayerEyesOverride(otherWalkie.inThisWalkie, cameraPosition.position, 0.2f, base.gameObject);
			otherWalkie.inThisWalkie.OverridePupilSize(3f, 4, 3f, 1f, 15f, 0.3f);
		}
		else
		{
			FadeLineOut(lineRendererL);
			FadeLineOut(lineRendererR);
		}
		float num = 0f;
		if ((bool)inThisWalkie && inThisWalkie.voiceChatFetched)
		{
			inThisWalkie.voiceChat.OverrideNoTalkAnimation(0.2f);
			inThisWalkie.voiceChat.OverridePosition(physGrabObject.centerPoint, 0.2f);
			if (!inThisWalkie.isLocal)
			{
				inThisWalkie.voiceChat.OverridePitch(1.15f, 0.1f, 0.1f, 0.2f, 0.05f, 100f);
				inThisWalkie.OverrideTTSPosition();
				inThisWalkie.voiceChat.OverridePitch(1.5f, 0.1f, 0.1f);
				if (inThisWalkie.voiceChat.clipLoudness > 0.005f)
				{
					num += inThisWalkie.voiceChat.clipLoudness;
				}
			}
		}
		if (!inThisWalkie || ((bool)inThisWalkie && !inThisWalkie.isLocal))
		{
			float x = Mathf.Lerp(0f, -90f, num * 4f);
			talkTopTransform.localRotation = Quaternion.Slerp(talkTopTransform.localRotation, Quaternion.Euler(x, 0f, 0f), 50f * Time.deltaTime);
			float num2 = Mathf.Lerp(1f, 1.5f, num * 4f);
			speaker.localScale = Vector3.Slerp(speaker.localScale, Vector3.one * num2, 50f * Time.deltaTime);
		}
		if (someoneInThisWalkie && inThisWalkie.isLocal)
		{
			PlayerController.instance.playerAvatarScript.playerAvatarVisuals.ShowSelfOverride();
			SemiFunc.PlayerCameraPositionOverride(cameraPosition);
			PlayerController.instance.OverrideDisableTurn(0.1f, _reset: true);
			InputManager.instance.DisableControlsSpecific(0.1f, keysToDisable);
			if ((bool)otherWalkie)
			{
				inThisWalkie.physGrabber.OverrideGrab(otherWalkie.physGrabObject);
			}
			OverrideDisableVisuals();
		}
		if (!physGrabObject.grabbed || !SemiFunc.IsMasterClientOrSingleplayer() || !EPressed())
		{
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(itemToggle.playerTogglePhotonID);
		if ((bool)otherWalkie && otherWalkie.itemEquippable.isEquipped && ringToneCooldown <= 0f)
		{
			PlayCallingSound();
			otherWalkie.itemEquippable.SendPing(5f, 8f, 0.7f);
		}
		if (itemToggle.toggleState)
		{
			if (!otherWalkie)
			{
				PlayDenyBrokenSound();
				itemToggle.ToggleItem(toggle: false);
			}
			else if (someoneInThisWalkie || !otherWalkie || otherWalkie.itemEquippable.isEquipped)
			{
				itemToggle.ToggleItem(toggle: false);
			}
			else if (!otherWalkie.someoneInThisWalkie && (bool)playerAvatar && physGrabObject.playerGrabbing.Contains(playerAvatar.physGrabber))
			{
				otherWalkie.UpdateInThisWalkiePlayer(playerAvatar);
			}
		}
		else if ((bool)otherWalkie && otherWalkie.someoneInThisWalkie)
		{
			if (otherWalkie.inThisWalkie == playerAvatar)
			{
				otherWalkie.UpdateInThisWalkiePlayer(null);
			}
			else
			{
				itemToggle.ToggleItem(toggle: true, itemToggle.playerTogglePhotonID);
			}
		}
	}

	private void FixedUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (someoneInThisWalkie)
		{
			if (spectatedLookAtCooldown <= 0f)
			{
				float num = 0f;
				if ((bool)inThisWalkie && inThisWalkie.voiceChatFetched)
				{
					num = inThisWalkie.voiceChat.clipLoudnessNoTTS + inThisWalkie.voiceChat.clipLoudnessTTS * 0.2f;
				}
				Transform transform = inThisWalkie.localCamera.transform;
				Quaternion targetRotation = Quaternion.Euler(transform.rotation.eulerAngles.x - Mathf.Min(num * 100f, 40f), transform.rotation.eulerAngles.y, transform.rotation.eulerAngles.z);
				float num2 = 10f * spectatedLookAtLerp;
				if (physGrabObject.playerGrabbing.Count <= 0 && physGrabObject.rb.linearVelocity.magnitude >= 2f)
				{
					num2 = 10f - physGrabObject.rb.linearVelocity.magnitude * 20f;
					spectatedLookAtLerp = 0f;
				}
				else
				{
					spectatedLookAtLerp += 0.25f * Time.fixedDeltaTime;
					spectatedLookAtLerp = Mathf.Clamp01(spectatedLookAtLerp);
				}
				Vector3 vector = SemiFunc.PhysFollowRotation(base.transform, targetRotation, physGrabObject.rb, 5f);
				vector = Vector3.Lerp(Vector3.zero, vector, num2 * Time.fixedDeltaTime);
				physGrabObject.rb.AddTorque(vector, ForceMode.Impulse);
				physGrabObject.OverrideTorqueStrength(0f);
			}
			else
			{
				spectatedLookAtCooldown -= Time.fixedDeltaTime;
			}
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
			Quaternion turnX = Quaternion.Euler(0f, -180f, 0f);
			Quaternion turnY = Quaternion.Euler(0f, 0f, 0f);
			Quaternion identity = Quaternion.identity;
			physGrabObject.TurnXYZ(turnX, turnY, identity);
			physGrabObject.OverrideTorqueStrength(physGrabObject.massOriginal);
		}
		spectatedLookAtCooldown = 1f;
	}

	private bool EPressed()
	{
		if (itemToggle.toggleState != previousToggleState)
		{
			previousToggleState = itemToggle.toggleState;
			return true;
		}
		return false;
	}

	private bool WasLetGo()
	{
		if (!physGrabObject.grabbed && previousGrabbed)
		{
			previousGrabbed = false;
			return true;
		}
		previousGrabbed = physGrabObject.grabbed;
		return false;
	}

	private bool SomeoneInThisWalkieChanged()
	{
		if (someoneInThisWalkie != previousSomeoneInThisWalkie)
		{
			previousSomeoneInThisWalkie = someoneInThisWalkie;
			return true;
		}
		return false;
	}

	private bool SomeoneInTheOtherWalkieChanged()
	{
		if (!otherWalkie)
		{
			return false;
		}
		bool flag = otherWalkie.someoneInThisWalkie;
		if (flag != previousSomeoneInOtherWalkie)
		{
			previousSomeoneInOtherWalkie = flag;
			return true;
		}
		return false;
	}

	private void ArmHeadRotationLogic()
	{
		if (rotationTimer <= 0f)
		{
			if (UnityEngine.Random.Range(0, 4) == 0)
			{
				rotationTimer = UnityEngine.Random.Range(0.1f, 0.75f);
				armRotation = new Vector3(UnityEngine.Random.Range(-15, 15), 0f, 0f);
				neckRotation = new Vector3(0f, UnityEngine.Random.Range(-10, 10), 0f);
			}
		}
		else
		{
			rotationTimer -= Time.deltaTime;
		}
		armTarget.localRotation = Quaternion.Euler(armRotation);
		arm.localRotation = SemiFunc.SpringQuaternionGet(springQuaternionArm, armTarget.localRotation);
		neck.localRotation = Quaternion.Lerp(neck.localRotation, Quaternion.Euler(neckRotation), 10f * Time.deltaTime);
	}

	private void TurnSoundLogic()
	{
		if (SemiFunc.PerSecond(5f, this))
		{
			if (Quaternion.Angle(prevEyeLRotation, eyeL.rotation) > 15f && eyeSoundTimer <= 0f)
			{
				eyeMovementSound.Play(eyeL.position);
				prevEyeLRotation = eyeL.rotation;
				eyeSoundTimer = 0.2f;
			}
			if (Quaternion.Angle(prevEyeRRotation, eyeR.rotation) > 15f && eyeSoundTimer <= 0f)
			{
				eyeMovementSound.Play(eyeR.position);
				prevEyeRRotation = eyeR.rotation;
				eyeSoundTimer = 0.2f;
			}
			if (Quaternion.Angle(prevNeckRotation, neck.rotation) > 5f && neckSoundTimer <= 0f)
			{
				NeckMovementSound.Play(neck.position);
				prevNeckRotation = neck.rotation;
				neckSoundTimer = 0.3f;
			}
			if (Quaternion.Angle(prevArmRotation, arm.rotation) > 8f && armSoundTimer <= 0f)
			{
				armMovementSound.Play(arm.position);
				prevArmRotation = arm.rotation;
				armSoundTimer = 0.3f;
			}
			prevEyeLRotation = eyeL.rotation;
			prevEyeRRotation = eyeR.rotation;
			prevNeckRotation = neck.rotation;
			prevArmRotation = arm.rotation;
		}
		if (eyeSoundTimer > 0f)
		{
			eyeSoundTimer -= Time.deltaTime;
		}
		if (neckSoundTimer > 0f)
		{
			neckSoundTimer -= Time.deltaTime;
		}
		if (armSoundTimer > 0f)
		{
			armSoundTimer -= Time.deltaTime;
		}
	}

	private void DrawEyeLines(PlayerAvatar _targetPlayer)
	{
		if ((bool)_targetPlayer)
		{
			PlayerEyes playerEyes = _targetPlayer.playerAvatarVisuals.playerEyes;
			DrawLine(lineRendererL, eyeL.position, playerEyes.pupilRight.position);
			DrawLine(lineRendererR, eyeR.position, playerEyes.pupilLeft.position);
		}
	}

	private void DrawLine(LineRenderer _lineRenderer, Vector3 _startPoint, Vector3 _endPoint)
	{
		FadeLineIn(_lineRenderer);
		Vector3[] array = new Vector3[20];
		for (int i = 0; i < 20; i++)
		{
			float num = (float)i / 19f;
			array[i] = Vector3.Lerp(_startPoint, _endPoint, num) - Vector3.up * Mathf.Sin(num * MathF.PI) * 0.1f;
			float num2 = 1f - Mathf.Abs(num - 0.5f) * 2f;
			array[i] += Vector3.right * Mathf.Sin(Time.time * 2f + (float)i) * 0.02f * num2;
			array[i] += Vector3.forward * Mathf.Cos(Time.time * 2f + (float)i) * 0.02f * num2;
		}
		_lineRenderer.material.mainTextureOffset = new Vector2(Time.time * lineTextureScrollSpeed, 0f);
		_lineRenderer.positionCount = 20;
		_lineRenderer.SetPositions(array);
	}

	private void FadeLineIn(LineRenderer _lineRenderer)
	{
		if (_lineRenderer.widthMultiplier < 0.195f)
		{
			_lineRenderer.widthMultiplier = Mathf.Lerp(_lineRenderer.widthMultiplier, 0.2f, Time.deltaTime * 2f);
		}
		else
		{
			_lineRenderer.widthMultiplier = 0.2f;
		}
	}

	private void FadeLineOut(LineRenderer _lineRenderer)
	{
		if (_lineRenderer.widthMultiplier > 0.005f)
		{
			_lineRenderer.widthMultiplier = Mathf.Lerp(_lineRenderer.widthMultiplier, 0f, Time.deltaTime * 15f);
		}
		else
		{
			_lineRenderer.widthMultiplier = 0f;
		}
	}

	public void SetMaterial(Material _material)
	{
		foreach (MeshRenderer item in mshRenderersColor)
		{
			if ((bool)item)
			{
				item.material = _material;
			}
		}
	}

	public void OverrideDisableVisuals(float _time = 0.1f)
	{
		if (_time <= 0f)
		{
			overrideVisualsDisableTimer = _time;
			if (!visuals.gameObject.activeSelf)
			{
				visuals.gameObject.SetActive(value: true);
			}
		}
		else
		{
			if (visuals.gameObject.activeSelf)
			{
				visuals.gameObject.SetActive(value: false);
			}
			overrideVisualsDisableTimer = _time;
		}
	}
}
