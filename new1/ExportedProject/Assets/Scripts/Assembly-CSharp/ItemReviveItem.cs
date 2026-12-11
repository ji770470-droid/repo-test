using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ItemReviveItem : MonoBehaviour
{
	[Header("Mesh renderers")]
	public List<MeshRenderer> frameMeshRenderers;

	public MeshRenderer lampMeshRenderer;

	public MeshRenderer FaceMeshRenderer;

	[Header("Hands")]
	public Transform handL;

	public Transform handR;

	public Transform handsParent;

	[Header("Light")]
	public Transform lightTransform;

	public Light spotLight;

	public Light pointLight;

	[Header("Propeller")]
	public Transform propeller;

	[Header("Face")]
	public GameObject face;

	public AnimationCurve faceBounceCurve;

	[Header("Physic Materials")]
	public PhysicsMaterial physicMaterialSlippery;

	[Header("Line renderers")]
	public LineRenderer lineRendererL;

	public LineRenderer lineRendererR;

	[Header("Shockwave")]
	public GameObject shockwavePrefab;

	[Header("Particles")]
	public Transform reviveParticles;

	public Transform handChangeParticles;

	public Light healingLight;

	public GameObject teleportParticles;

	[Header("Revive Screen Effect")]
	public GameObject reviveScreenEffect;

	[Header("Sounds")]
	public Sound wiresOutSound;

	public Sound wiresInSound;

	public Sound expressionChangeSound;

	public Sound propellerLoopStart;

	public Sound propellerLoopEnd;

	public Sound propellerLoop;

	public Sound reviveSound;

	public Sound ReviveChargeUpSound;

	public Sound ReviveChargeUpInterruptedSound;

	public Sound screenOnSound;

	public Sound screenOffSound;

	public Sound teleportSound;

	[Header("Expression Sounds")]
	public Sound happyClosedSound;

	public Sound surprisedSound;

	public Sound sadOpenSound;

	public Sound sadClosedSound;

	public Sound neutralSound;

	public Sound sleepSound;

	public Sound strainSound;

	public Sound happyOpenSound;

	public Sound hiSound;

	public Sound byeSound;

	private bool hasTarget;

	private bool previousEquippedState;

	private bool previousHeldState;

	private bool emission;

	private PhotonView photonView;

	private ItemEquippable itemEquippable;

	private PhysGrabObject physGrabObject;

	private PhysGrabObjectImpactDetector impactDetector;

	private ItemAttributes itemAttributes;

	private Rigidbody rb;

	private PlayerAvatar playerTarget;

	private PlayerAvatar previousPlayerTarget;

	private PlayerAvatar lastEquipper;

	private PhysGrabObjectImpactDetector physGrabObjectImpactDetector;

	private float reviveTime = 5f;

	private float reviveTimer;

	private float visualTimer;

	private float handDistance = 2f;

	private float hoverHeight = 1f;

	private float hoverBobAmount = 0.3f;

	private float hoverBobSpeed = 0.2f;

	private float desiredDistance = 0.8f;

	private float springConstant = 30f;

	private float dampingCoefficient = 15f;

	private float failSafeReviveTime = 15f;

	private float teleportSpotTimer;

	private float heldTimer;

	private float hasTargetTimer;

	private float lostTargetTimer;

	private float releaseTimer;

	private float lastExpressionBeforeRelease;

	private float notMovingTimer;

	private bool isInReleaseSequence;

	private float happyClosed = 0.023f;

	private float surprised = 0.101f;

	private float sadOpen = 0.179f;

	private float sadClosed = 0.257f;

	private float neutral = 0.335f;

	private float sleep = 0.413f;

	private float strain = 0.491f;

	private float happyOpen = 0.569f;

	private float hi = 0.647f;

	private float bye = 0.728f;

	private float currentExpressionOffset;

	private float faceBounceTimer;

	private float faceBaseYOffset = 1.24f;

	private float propellerSpeed;

	private float propellerMaxSpeed = 2000f;

	private float propellerSpeedUpRate = 8f;

	private float propellerSlowDownRate = 2f;

	private bool wiresOut;

	private bool wasCharging;

	private AudioSource chargeUpAudioSource;

	private AudioSource strainSoundAudioSource;

	private Vector3 handsParentOriginalPosition;

	private Vector3 handLOriginalPosition;

	private Vector3 handROriginalPosition;

	private Vector3 lightOriginalRotation;

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		itemEquippable = GetComponent<ItemEquippable>();
		physGrabObject = GetComponent<PhysGrabObject>();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		itemAttributes = GetComponent<ItemAttributes>();
		rb = GetComponent<Rigidbody>();
		physGrabObjectImpactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		handsParentOriginalPosition = handsParent.localPosition;
		handLOriginalPosition = handL.localPosition;
		handROriginalPosition = handR.localPosition;
		lightOriginalRotation = lightTransform.localEulerAngles;
		ToggleFrameEmission(_emission: false);
	}

	private void Update()
	{
		bool flag = EquipChanged();
		bool flag2 = PlayerTargetChanged();
		bool num = HeldChanged();
		bool flag3 = EveryOneDead();
		bool flag4 = physGrabObject.playerGrabbing.Count > 0;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (hasTarget && (!playerTarget.isDisabled || (playerTarget.playerDeathHead.inExtractionPoint && (bool)RoundDirector.instance.extractionPointCurrent && RoundDirector.instance.extractionPointCurrent.currentState != ExtractionPoint.State.Idle && RoundDirector.instance.extractionPointCurrent.currentState != ExtractionPoint.State.Active)))
			{
				UpdatePlayerTarget(null);
			}
			if (hasTarget && (flag4 || itemEquippable.isEquipped))
			{
				UpdatePlayerTarget(null);
			}
			if (SemiFunc.PerSecond(5f, this) && !flag4 && !itemEquippable.isEquipped)
			{
				float range = (flag3 ? 6f : 3f);
				PlayerAvatar playerAvatar = FindClosestDeadPlayer(range);
				if ((bool)playerAvatar && playerAvatar != playerTarget)
				{
					if (!hasTarget)
					{
						UpdatePlayerTarget(playerAvatar);
					}
					else
					{
						float num2 = Vector3.Distance(base.transform.position, playerTarget.playerDeathHead.transform.position);
						if (Vector3.Distance(base.transform.position, playerAvatar.playerDeathHead.transform.position) < num2 - 1.5f)
						{
							UpdatePlayerTarget(playerAvatar);
						}
					}
				}
			}
			if (hasTarget && !SemiFunc.RunIsShop() && (bool)playerTarget.playerDeathHead)
			{
				if (EveryOneDead() && (bool)SpectateCamera.instance)
				{
					SpectateCamera.instance.OverrideDeathDelay();
				}
				reviveTimer -= Time.deltaTime;
				if (playerTarget.playerDeathHead.physGrabObject.rb.linearVelocity.magnitude < 0.15f)
				{
					notMovingTimer += Time.deltaTime;
				}
				else
				{
					notMovingTimer = 0f;
				}
				bool flag5 = notMovingTimer >= 2.5f;
				bool flag6 = reviveTimer <= reviveTime - failSafeReviveTime;
				if (((reviveTimer <= 0f) & flag5) | flag6)
				{
					ReviveAndDestroy(flag6);
				}
			}
			if (flag)
			{
				if (itemEquippable.isEquipped)
				{
					PlayerAvatar ownerPlayerAvatar = itemEquippable.GetOwnerPlayerAvatar();
					if ((bool)ownerPlayerAvatar)
					{
						lastEquipper = ownerPlayerAvatar;
					}
				}
				else
				{
					if ((bool)lastEquipper && lastEquipper.isDisabled)
					{
						UpdatePlayerTarget(lastEquipper);
					}
					lastEquipper = null;
				}
			}
		}
		FacialExpressionLogic(flag4);
		bool flag7 = Vector3.Distance(handsParent.localPosition, handsParentOriginalPosition) >= 0.1f;
		if (flag7 && !wiresOut)
		{
			wiresOutSound.Play(base.transform.position);
		}
		else if (!flag7 && wiresOut)
		{
			wiresInSound.Play(base.transform.position);
		}
		wiresOut = flag7;
		if (!flag7)
		{
			FadeHandLineOut(lineRendererL);
			FadeHandLineOut(lineRendererR);
		}
		else
		{
			DrawHandLines();
		}
		if (!spotLight.enabled && hasTarget)
		{
			spotLight.enabled = true;
			pointLight.enabled = true;
		}
		else if (spotLight.enabled && !hasTarget)
		{
			spotLight.enabled = false;
			pointLight.enabled = false;
		}
		if (flag2 && !flag4)
		{
			ToggleFrameEmission(hasTarget);
		}
		if ((num & flag4) && !emission)
		{
			ToggleFrameEmission(_emission: true);
		}
		if ((bool)propeller)
		{
			float num3 = (hasTarget ? propellerMaxSpeed : 0f);
			float num4 = (hasTarget ? propellerSpeedUpRate : propellerSlowDownRate);
			propellerSpeed = Mathf.Lerp(propellerSpeed, num3, Time.deltaTime * num4);
			propeller.Rotate(Vector3.up, propellerSpeed * Time.deltaTime);
			if (flag2)
			{
				if (hasTarget)
				{
					propellerLoopStart.Play(base.transform.position);
				}
				else
				{
					propellerLoopEnd.Play(base.transform.position);
				}
			}
			propellerLoop.PlayLoop(hasTarget, 1f, 1f);
		}
		if (hasTarget && !itemEquippable.isEquipped)
		{
			visualTimer += Time.deltaTime;
			lightTransform.rotation = Quaternion.Slerp(lightTransform.rotation, Quaternion.LookRotation(playerTarget.playerDeathHead.transform.position - lightTransform.position), Time.deltaTime * 5f);
			if (visualTimer > 2f)
			{
				MoveHandsAroundHead();
			}
			else
			{
				MoveHandsBack();
			}
			return;
		}
		if (flag)
		{
			HardResetVisuals();
		}
		visualTimer = 0f;
		MoveHandsBack();
		lightTransform.localRotation = Quaternion.Slerp(lightTransform.localRotation, Quaternion.Euler(lightOriginalRotation), Time.deltaTime * 5f);
	}

	private void FixedUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || itemEquippable.isEquipped)
		{
			return;
		}
		if (hasTarget)
		{
			Transform transform = playerTarget.playerDeathHead.transform;
			if (Vector3.Distance(base.transform.position, transform.position) > 4f)
			{
				FindTeleportSpot(transform);
			}
			physGrabObject.OverrideMaterial(physicMaterialSlippery);
			Rigidbody rigidbody = playerTarget.playerDeathHead.physGrabObject.rb;
			Vector3 vector = (rigidbody ? rigidbody.linearVelocity : Vector3.zero);
			float magnitude = vector.magnitude;
			float num = Mathf.Sin(Time.time * hoverBobSpeed) * hoverBobAmount;
			Vector3 vector2 = base.transform.position - transform.position;
			vector2.y = 0f;
			if (vector2.magnitude < 0.1f)
			{
				vector2 = Vector3.forward;
			}
			vector2 = vector2.normalized;
			Vector3 vector3 = transform.position + vector2 * desiredDistance + Vector3.up * (hoverHeight + num) - base.transform.position;
			Vector3 vector4 = springConstant * vector3;
			Vector3 vector5 = (0f - dampingCoefficient) * rb.linearVelocity;
			Vector3 force = Vector3.ClampMagnitude(vector4 + vector5, 20f);
			rb.AddForce(force);
			if (magnitude > 2f)
			{
				Vector3 vector6 = vector - rb.linearVelocity;
				float num2 = Mathf.Clamp01((magnitude - 2f) / 8f) * 15f;
				rb.AddForce(vector6 * num2);
			}
			float num3 = ((transform.position.y < base.transform.position.y - 0.5f && vector.y < -2f) ? 0.5f : 1.1f);
			rb.AddForce(Vector3.up * rb.mass * Physics.gravity.magnitude * num3);
			Quaternion targetRotation = Quaternion.LookRotation(transform.position - base.transform.position);
			Vector3 vector7 = SemiFunc.PhysFollowRotation(base.transform, targetRotation, rb, 2f);
			vector7 = Vector3.Lerp(Vector3.zero, vector7, 0.8f * Time.fixedDeltaTime);
			rb.AddTorque(vector7, ForceMode.Impulse);
			physGrabObject.OverrideTorqueStrength(0f);
		}
		else
		{
			if (physGrabObject.playerGrabbing.Count <= 0)
			{
				return;
			}
			bool flag = false;
			foreach (PhysGrabber item in physGrabObject.playerGrabbing)
			{
				if (item.isRotating)
				{
					flag = true;
					break;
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
		}
	}

	[PunRPC]
	private void ReviveParticlesRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			UnityEngine.Object.Instantiate(shockwavePrefab, playerTarget.playerDeathHead.transform.position, Quaternion.identity);
			reviveParticles.parent = null;
			reviveParticles.position = playerTarget.playerDeathHead.transform.position;
			reviveParticles.GetComponent<ParticleSystem>().Play(withChildren: true);
			reviveSound.Play(reviveParticles.position);
		}
	}

	private void ReviveParticles()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ReviveParticlesRPC", RpcTarget.All);
			}
			else
			{
				ReviveParticlesRPC();
			}
		}
	}

	private void UpdatePlayerTarget(PlayerAvatar _player)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || _player == playerTarget || SemiFunc.RunIsShop() || ((bool)_player && (!_player.isDisabled || (_player.playerDeathHead.inExtractionPoint && (bool)RoundDirector.instance.extractionPointCurrent && RoundDirector.instance.extractionPointCurrent.currentState != ExtractionPoint.State.Idle && RoundDirector.instance.extractionPointCurrent.currentState != ExtractionPoint.State.Active))))
		{
			return;
		}
		playerTarget = _player;
		hasTarget = playerTarget != null;
		reviveTimer = reviveTime;
		notMovingTimer = 0f;
		if (SemiFunc.IsMultiplayer())
		{
			int num = -1;
			if ((bool)_player)
			{
				num = _player.photonView.ViewID;
			}
			photonView.RPC("UpdatePlayerTargetRPC", RpcTarget.All, num);
		}
	}

	[PunRPC]
	private void UpdatePlayerTargetRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			playerTarget = SemiFunc.PlayerAvatarGetFromPhotonID(_photonViewID);
			hasTarget = playerTarget != null;
		}
	}

	private void ReviveScreenEffectSpawn()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				int viewID = playerTarget.photonView.ViewID;
				photonView.RPC("ReviveScreenEffectSpawnRPC", RpcTarget.All, viewID);
			}
			else
			{
				ReviveScreenEffectSpawnRPC(playerTarget.photonView.ViewID);
			}
		}
	}

	[PunRPC]
	private void ReviveScreenEffectSpawnRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_photonViewID);
		if ((bool)playerAvatar && playerAvatar.isLocal)
		{
			Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
			GameObject obj = UnityEngine.Object.Instantiate(reviveScreenEffect, overrideTransform);
			obj.transform.localPosition = Vector3.zero;
			obj.transform.localRotation = Quaternion.identity;
			ReviveScreenEffect component = obj.GetComponent<ReviveScreenEffect>();
			if ((bool)component)
			{
				component.Active();
			}
		}
	}

	[PunRPC]
	public void TeleportEffectRPC(Vector3 startPosition, Vector3 endPosition, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (teleportSound != null)
			{
				teleportSound.Play(startPosition);
				teleportSound.Play(endPosition);
			}
			if (teleportParticles != null)
			{
				UnityEngine.Object.Instantiate(teleportParticles, startPosition, Quaternion.identity);
				UnityEngine.Object.Instantiate(teleportParticles, endPosition, Quaternion.identity);
			}
		}
	}

	private void TeleportEffect(Vector3 startPosition, Vector3 endPosition)
	{
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("TeleportEffectRPC", RpcTarget.All, startPosition, endPosition);
			}
		}
		else
		{
			TeleportEffectRPC(startPosition, endPosition);
		}
	}

	private PlayerAvatar FindClosestDeadPlayer(float _range = 3f)
	{
		PlayerAvatar result = null;
		float num = float.MaxValue;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!(item == null) && item.isDisabled && (bool)item.playerDeathHead)
			{
				float num2 = Vector3.Distance(base.transform.position, item.playerDeathHead.transform.position);
				if (num2 < num)
				{
					num = num2;
					result = item;
				}
			}
		}
		if (num > _range)
		{
			return null;
		}
		return result;
	}

	private void MoveHandsAroundHead()
	{
		if (hasTarget)
		{
			Vector3 vector = playerTarget.playerDeathHead.transform.position + Vector3.up * 0.2f;
			float num = Vector3.Distance(handsParent.position, vector);
			float num2 = Vector3.Distance(base.transform.position, vector);
			float num3 = Mathf.Clamp01((num2 - num) / Mathf.Max(num2, 0.01f));
			float num4 = 4f * num3 * (1f - num3);
			float num5 = 1f + num4 * 5f;
			handsParent.position = Vector3.Lerp(handsParent.position, vector, Time.deltaTime * 0.6f * num5);
			handsParent.localRotation = Quaternion.Slerp(handsParent.localRotation, Quaternion.Euler(0f, 180f, 0f), Time.deltaTime * 5f);
			float num6 = Mathf.Sin(Time.time * 1.2f) * 0.6f;
			float num7 = Mathf.Sin(Time.time * 1.2f + MathF.PI) * 0.6f;
			Vector3 vector2 = handLOriginalPosition + Vector3.up * num6 + Vector3.left * handDistance / 2f;
			Vector3 vector3 = handROriginalPosition + Vector3.up * num7 - Vector3.left * handDistance / 2f;
			handL.localPosition = Vector3.Lerp(handL.localPosition, vector2, Time.deltaTime * 3f);
			handR.localPosition = Vector3.Lerp(handR.localPosition, vector3, Time.deltaTime * 3f);
		}
	}

	private void MoveHandsBack()
	{
		handsParent.localPosition = Vector3.Lerp(handsParent.localPosition, handsParentOriginalPosition, Time.deltaTime * 5f);
		handL.localPosition = Vector3.Lerp(handL.localPosition, handLOriginalPosition, Time.deltaTime * 5f);
		handR.localPosition = Vector3.Lerp(handR.localPosition, handROriginalPosition, Time.deltaTime * 5f);
	}

	private void ReviveAndDestroy(bool _failSafe = false)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && hasTarget)
		{
			ReviveParticles();
			ReviveScreenEffectSpawn();
			playerTarget.Revive();
			playerTarget.playerHealth.HealOther(49, effect: true);
			StatsManager.instance.ItemRemove(itemAttributes.instanceName);
			physGrabObjectImpactDetector.destroyDisable = false;
			if (_failSafe && (bool)TruckSafetySpawnPoint.instance)
			{
				playerTarget.tumble.TumbleSet(_isTumbling: true, _playerInput: false);
				playerTarget.tumble.physGrabObject.Teleport(TruckSafetySpawnPoint.instance.transform.position, TruckSafetySpawnPoint.instance.transform.rotation);
				playerTarget.tumble.physGrabObject.rb.linearVelocity = Vector3.zero;
				playerTarget.tumble.physGrabObject.rb.angularVelocity = Vector3.zero;
			}
			UpdatePlayerTarget(null);
			impactDetector.DestroyObject();
		}
	}

	private void HardResetVisuals()
	{
		lineRendererL.widthMultiplier = 0f;
		lineRendererR.widthMultiplier = 0f;
		handsParent.localPosition = handsParentOriginalPosition;
		handL.localPosition = handLOriginalPosition;
		handR.localPosition = handROriginalPosition;
		spotLight.enabled = false;
		ToggleFrameEmission(_emission: false);
	}

	private bool EquipChanged()
	{
		if (itemEquippable.isEquipped != previousEquippedState)
		{
			previousEquippedState = itemEquippable.isEquipped;
			return true;
		}
		return false;
	}

	private bool PlayerTargetChanged()
	{
		if (playerTarget != previousPlayerTarget)
		{
			previousPlayerTarget = playerTarget;
			return true;
		}
		return false;
	}

	private void FindTeleportSpot(Transform _target)
	{
		if (!hasTarget || !_target)
		{
			return;
		}
		if (teleportSpotTimer <= 0f)
		{
			for (int i = 0; i < 10; i++)
			{
				Vector3 vector = _target.position + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f));
				float num = Vector3.Distance(vector, _target.position);
				float maxDistance = Mathf.Max(0f, num - 0.2f);
				RaycastHit[] array = Physics.RaycastAll(vector, _target.position - vector, maxDistance, SemiFunc.LayerMaskGetVisionObstruct());
				bool flag = false;
				RaycastHit[] array2 = array;
				for (int j = 0; j < array2.Length; j++)
				{
					RaycastHit raycastHit = array2[j];
					if (raycastHit.transform.GetComponentInParent<Rigidbody>() != _target.GetComponentInParent<Rigidbody>() && raycastHit.transform != base.transform)
					{
						flag = true;
						break;
					}
				}
				if (!flag && Physics.OverlapBox(vector, new Vector3(0.2f, 0.2f, 0.2f), base.transform.rotation, SemiFunc.LayerMaskGetVisionObstruct()).Length == 0)
				{
					TeleportEffect(base.transform.position, vector);
					if (SemiFunc.IsMultiplayer())
					{
						physGrabObject.photonTransformView.Teleport(vector, base.transform.rotation);
					}
					else
					{
						base.transform.position = vector;
					}
					rb.linearVelocity = Vector3.zero;
					rb.angularVelocity = Vector3.zero;
					break;
				}
			}
			teleportSpotTimer = 0.2f;
		}
		else
		{
			teleportSpotTimer -= Time.fixedDeltaTime;
		}
	}

	private void ToggleFrameEmission(bool _emission)
	{
		Color value = (_emission ? Color.white : Color.black);
		foreach (MeshRenderer frameMeshRenderer in frameMeshRenderers)
		{
			frameMeshRenderer.material.SetColor("_EmissionColor", value);
		}
		if (_emission && !emission)
		{
			screenOnSound.Play(base.transform.position);
		}
		else if (!_emission && emission)
		{
			screenOffSound.Play(base.transform.position);
		}
		emission = _emission;
		if (hasTarget)
		{
			lampMeshRenderer.material.SetColor("_EmissionColor", Color.white);
		}
		else
		{
			lampMeshRenderer.material.SetColor("_EmissionColor", Color.black);
		}
		face.SetActive(_emission);
	}

	private bool EveryOneDead()
	{
		foreach (PlayerAvatar item in new List<PlayerAvatar>(SemiFunc.PlayerGetList()))
		{
			if (item == null || !item.isDisabled)
			{
				return false;
			}
		}
		return true;
	}

	private bool HeldChanged()
	{
		if (physGrabObject.playerGrabbing.Count > 0 != previousHeldState)
		{
			previousHeldState = physGrabObject.playerGrabbing.Count > 0;
			return true;
		}
		return false;
	}

	private void FacialExpressionLogic(bool _isHeld)
	{
		bool flag = false;
		if (hasTarget)
		{
			hasTargetTimer += Time.deltaTime;
			lostTargetTimer = 0f;
			if (hasTargetTimer < 1f)
			{
				SetFacialExpression(surprised);
			}
			else if (hasTargetTimer < 2.5f)
			{
				SetFacialExpression(happyOpen);
			}
			else if (hasTargetTimer < 4.7f)
			{
				SetFacialExpression(strain);
				flag = true;
				handChangeParticles.GetComponent<ParticleSystem>().Play(withChildren: true);
				healingLight.intensity = Mathf.Lerp(healingLight.intensity, 5f, Time.deltaTime * 3f);
				healingLight.transform.position = playerTarget.playerDeathHead.transform.position;
			}
			else
			{
				SetFacialExpression(bye);
				healingLight.intensity = Mathf.Lerp(healingLight.intensity, 0f, Time.deltaTime * 5f);
			}
			if (flag && !wasCharging)
			{
				chargeUpAudioSource = ReviveChargeUpSound.Play(base.transform.position);
			}
			wasCharging = flag;
			return;
		}
		if (hasTargetTimer > 0f)
		{
			if (wasCharging)
			{
				if (chargeUpAudioSource != null && chargeUpAudioSource.isPlaying)
				{
					chargeUpAudioSource.Stop();
				}
				if (strainSoundAudioSource != null && strainSoundAudioSource.isPlaying)
				{
					strainSoundAudioSource.Stop();
				}
				ReviveChargeUpInterruptedSound.Play(base.transform.position);
			}
			lostTargetTimer = 3f;
			if ((bool)healingLight)
			{
				healingLight.intensity = 0f;
			}
		}
		hasTargetTimer = 0f;
		wasCharging = false;
		if (lostTargetTimer > 0f)
		{
			handChangeParticles.GetComponent<ParticleSystem>().Stop(withChildren: true);
			healingLight.intensity = 0f;
			lostTargetTimer -= Time.deltaTime;
			if (lostTargetTimer > 1.5f)
			{
				SetFacialExpression(sadOpen);
			}
			else
			{
				SetFacialExpression(sadClosed);
			}
			if (_isHeld)
			{
				heldTimer = 5f;
				releaseTimer = 0f;
				isInReleaseSequence = false;
			}
			if (lostTargetTimer <= 0f && !_isHeld)
			{
				isInReleaseSequence = true;
				releaseTimer = 0f;
				lastExpressionBeforeRelease = currentExpressionOffset;
			}
			return;
		}
		if (_isHeld)
		{
			heldTimer += Time.deltaTime;
			releaseTimer = 0f;
			isInReleaseSequence = false;
			if (heldTimer < 2f)
			{
				SetFacialExpression(neutral);
			}
			else if (heldTimer < 4f)
			{
				SetFacialExpression(happyClosed);
			}
			else if (heldTimer < 5f)
			{
				SetFacialExpression(hi);
			}
			else
			{
				SetFacialExpression(happyClosed);
			}
			lastExpressionBeforeRelease = currentExpressionOffset;
			return;
		}
		if (heldTimer > 0f)
		{
			isInReleaseSequence = true;
			heldTimer = 0f;
		}
		if (!isInReleaseSequence)
		{
			return;
		}
		releaseTimer += Time.deltaTime;
		if (releaseTimer < 1f)
		{
			SetFacialExpression(lastExpressionBeforeRelease);
			return;
		}
		if (releaseTimer < 2f)
		{
			SetFacialExpression(sleep);
			return;
		}
		isInReleaseSequence = false;
		if (emission && !hasTarget)
		{
			ToggleFrameEmission(_emission: false);
		}
	}

	private void SetFacialExpression(float _expressionOffset)
	{
		if (currentExpressionOffset == _expressionOffset)
		{
			UpdateFaceBounce();
			return;
		}
		currentExpressionOffset = _expressionOffset;
		faceBounceTimer = 0f;
		expressionChangeSound.Play(base.transform.position);
		UpdateFaceBounce();
		int num = UnityEngine.Random.Range(0, 9);
		if (_expressionOffset <= 0.335f)
		{
			if (_expressionOffset <= 0.101f)
			{
				if (_expressionOffset != 0.023f && _expressionOffset == 0.101f)
				{
					surprisedSound.Play(base.transform.position);
				}
			}
			else if (_expressionOffset != 0.179f)
			{
				if (_expressionOffset != 0.257f)
				{
					if (_expressionOffset == 0.335f)
					{
						neutralSound.Play(base.transform.position);
					}
				}
				else
				{
					sadClosedSound.Play(base.transform.position);
				}
			}
			else
			{
				sadOpenSound.Play(base.transform.position);
			}
		}
		else if (_expressionOffset <= 0.491f)
		{
			if (_expressionOffset != 0.413f)
			{
				if (_expressionOffset == 0.491f)
				{
					strainSoundAudioSource = strainSound.Play(base.transform.position);
				}
			}
			else if (num < 2)
			{
				sleepSound.Play(base.transform.position);
			}
		}
		else if (_expressionOffset != 0.569f)
		{
			if (_expressionOffset != 0.647f)
			{
				if (_expressionOffset == 0.728f)
				{
					byeSound.Play(base.transform.position);
				}
			}
			else
			{
				hiSound.Play(base.transform.position);
			}
		}
		else
		{
			happyOpenSound.Play(base.transform.position);
		}
	}

	private void UpdateFaceBounce()
	{
		float num = 0f;
		if (faceBounceCurve != null && faceBounceCurve.length > 0)
		{
			float time = faceBounceCurve.keys[faceBounceCurve.length - 1].time;
			if (faceBounceTimer < time)
			{
				num = faceBounceCurve.Evaluate(faceBounceTimer);
				faceBounceTimer += Time.deltaTime * 10f;
			}
		}
		FaceMeshRenderer.material.mainTextureOffset = new Vector2(currentExpressionOffset, faceBaseYOffset + num);
	}

	private void DrawHandLines()
	{
		if ((bool)lineRendererL && (bool)lineRendererR)
		{
			Vector3 position = lineRendererL.transform.position;
			Vector3 position2 = lineRendererR.transform.position;
			DrawHandLine(lineRendererL, position, handL.position);
			DrawHandLine(lineRendererR, position2, handR.position);
		}
	}

	private void DrawHandLine(LineRenderer _lineRenderer, Vector3 _startPoint, Vector3 _endPoint)
	{
		if ((bool)_lineRenderer)
		{
			FadeHandLineIn(_lineRenderer);
			Vector3[] array = new Vector3[20];
			for (int i = 0; i < 20; i++)
			{
				float num = (float)i / 19f;
				array[i] = Vector3.Lerp(_startPoint, _endPoint, num) - Vector3.up * Mathf.Sin(num * MathF.PI) * 0.1f;
				float num2 = 1f - Mathf.Abs(num - 0.5f) * 2f;
				array[i] += Vector3.right * Mathf.Sin(Time.time * 2f + (float)i) * 0.02f * num2;
				array[i] += Vector3.forward * Mathf.Cos(Time.time * 2f + (float)i) * 0.02f * num2;
			}
			_lineRenderer.material.mainTextureOffset = new Vector2(Time.time, 0f);
			_lineRenderer.positionCount = 20;
			_lineRenderer.SetPositions(array);
		}
	}

	private void FadeHandLineIn(LineRenderer _lineRenderer)
	{
		if ((bool)_lineRenderer)
		{
			if (_lineRenderer.widthMultiplier < 0.195f)
			{
				_lineRenderer.widthMultiplier = Mathf.Lerp(_lineRenderer.widthMultiplier, 0.2f, Time.deltaTime * 4f);
			}
			else
			{
				_lineRenderer.widthMultiplier = 0.2f;
			}
		}
	}

	private void FadeHandLineOut(LineRenderer _lineRenderer)
	{
		if ((bool)_lineRenderer)
		{
			if (_lineRenderer.widthMultiplier > 0.005f)
			{
				_lineRenderer.widthMultiplier = Mathf.Lerp(_lineRenderer.widthMultiplier, 0f, Time.deltaTime * 40f);
			}
			else
			{
				_lineRenderer.widthMultiplier = 0f;
			}
		}
	}
}
