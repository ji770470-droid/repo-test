using System;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;

public class CosmeticShopMachine : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Interact = 1,
		FetchReward = 2,
		FetchRewardDone = 3,
		TokenOutro = 4,
		RewardCurrencyIntro = 5,
		RewardCurrency = 6,
		RewardCurrencyOutro = 7,
		RewardCosmeticIntro = 8,
		RewardCosmeticConfetti = 9,
		RewardCosmeticFrame = 10,
		RewardCosmeticFrameOutro = 11,
		RewardCosmeticOutro = 12
	}

	[Serializable]
	public class PlayerPose
	{
		public string debugName;

		internal Transform playerTransform;

		public Vector3 position;

		public Quaternion rotation;

		public Vector3 scale;

		[Space]
		public List<SemiFunc.CosmeticType> cosmeticTypes;

		private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
		{
			return SemiFunc.CosmeticGetTypes();
		}
	}

	public static CosmeticShopMachine instance;

	internal State stateCurrent;

	private bool stateImpulse = true;

	private float stateTimer;

	private PhotonView photonView;

	private InfoTextTrigger infoTextTrigger;

	internal PlayerAvatar interactingPlayer;

	private bool interactingPlayerStuck;

	private float interactingPlayerStuckTimer;

	internal SemiFunc.Rarity interactingRarity;

	internal int interactingReward;

	private CosmeticAsset interactingCosmeticAsset;

	public bool debugCosmetic;

	public CosmeticAsset debugCosmeticAsset;

	public Transform cameraTransform;

	[Space]
	public AnimationCurve cosmeticTransformCurveIn;

	public AnimationCurve cosmeticTransformCurveOut;

	public Transform cosmeticTransform;

	private float cosmeticTransformLerp = 0.1f;

	public PlayerAvatarMenu playerAvatarMenu;

	public Transform playerTransform;

	[Space]
	public List<Light> playerLights;

	[Space]
	public List<PlayerPose> playerPoses;

	[Space]
	public AnimationCurve playerPoseCurveIn;

	public AnimationCurve playerPoseCurveOut;

	private float playerPoseLerp = 0.01f;

	public Transform playerSpinTransform;

	public AnimationCurve playerSpinCurve;

	private float playerSpinLerp = 1f;

	private float playerSpinSpeed;

	private PlayerPose playerPoseCurrent;

	[Space]
	public List<TextMeshPro> screenCosmeticTexts;

	public List<TextMeshPro> screenCosmeticTextsNew;

	public LocalizedAsset screenCosmeticTextsNewLocalizedAsset;

	public Transform screenBaseIconTransform;

	public AnimationCurve screenBaseIconTransformCurveIn;

	public AnimationCurve screenBaseIconTransformCurveOut;

	private float screenBaseIconTransformLerp = 0.1f;

	private bool screenBaseIconState;

	public Transform screenCurrencyIconTransform;

	public AnimationCurve screenCurrencyIconTransformCurveIn;

	public AnimationCurve screenCurrencyIconTransformCurveOut;

	private float screenCurrencyIconTransformLerp = 0.1f;

	private bool screenCurrencyIconState;

	[Space]
	public GameObject screenCurrencyParticles;

	[Space]
	public Transform screenCurrencyIconImpulseTransform;

	public AnimationCurve screenCurrencyIconImpulseCurve;

	private float screenCurrencyIconImpulseLerp = 0.1f;

	public Transform screenSpinTransform;

	public Transform screenSpinSettleTransform;

	public AnimationCurve screenSpinSettleCurve;

	private float screenSpinTime;

	private bool screenSpinStopped;

	private bool screenSpinStarted;

	internal bool screenSpinningFast;

	private float screenSpinSpeed;

	private float screenSpinSettleLerp;

	public CosmeticShopMachineAnimator animator;

	[Space]
	public Transform playerTumbleTarget;

	public Transform playerCameraTarget;

	private float hideTokenUITimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		photonView = GetComponent<PhotonView>();
		infoTextTrigger = GetComponentInChildren<InfoTextTrigger>();
		if (!Application.isEditor)
		{
			debugCosmetic = false;
		}
	}

	private void Update()
	{
		StateMachine();
		InfoTextTriggerLogic();
		ScreenBaseIconAnimation();
		ScreenCurrencyIconAnimation();
		ScreenCosmeticAnimation();
		InteractingPlayerLogic();
		ScreenSpinLogic();
		if (hideTokenUITimer > 0f)
		{
			hideTokenUITimer -= Time.deltaTime;
		}
		else if (GameDirector.instance.currentState < GameDirector.gameState.Result || ResultScreenUI.instance.stateCurrent < ResultScreenUI.State.FadeOut)
		{
			CosmeticTokenUI.instance.Show();
		}
	}

	private void FixedUpdate()
	{
		InteractingPlayerLogicFixed();
	}

	private void StateIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
			interactingPlayer = null;
			interactingPlayerStuck = false;
			interactingPlayerStuckTimer = 0f;
		}
		stateTimer -= Time.deltaTime;
		if (infoTextTrigger.active && stateTimer <= 0f && SemiFunc.InputDown(InputKey.Interact) && MetaManager.instance.cosmeticTokens.Count > 0)
		{
			stateTimer = 1f;
			Interact();
		}
	}

	private void StateInteract()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			if (interactingPlayer == SemiFunc.PlayerGetLocal())
			{
				CosmeticTokenUI.instance.Setup();
				int num = CosmeticTokenUI.instance.tokenObjects.Count - 1;
				if (num >= 0)
				{
					if ((bool)CosmeticTokenUI.instance.tokenObjects[num])
					{
						UnityEngine.Object.Destroy(CosmeticTokenUI.instance.tokenObjects[num].gameObject);
					}
					CosmeticTokenUI.instance.tokenObjects.RemoveAt(num);
					CosmeticTokenUI.instance.RemovedToken();
				}
				CameraJump.instance.Land();
				interactingPlayer.Land();
			}
			if ((bool)interactingPlayer)
			{
				interactingPlayer.playerAvatarVisuals.animFallingOverrideSet = true;
			}
			stateTimer = 0.1f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.FetchReward);
			}
		}
	}

	private void StateFetchReward()
	{
		if (!stateImpulse)
		{
			return;
		}
		stateImpulse = false;
		if (interactingPlayer == SemiFunc.PlayerGetLocal())
		{
			int num = -1;
			CosmeticAsset cosmeticAsset = MetaManager.instance.CosmeticLockedGet(interactingRarity);
			if ((bool)cosmeticAsset)
			{
				num = MetaManager.instance.cosmeticAssets.IndexOf(cosmeticAsset);
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("RewardFetchClientRPC", RpcTarget.MasterClient, num);
			}
			else
			{
				RewardFetchClientRPC(num);
			}
		}
	}

	private void StateFetchRewardDone()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0.1f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && animator.tokenIntroDone)
		{
			stateTimer -= Time.deltaTime;
			UpdateState(State.TokenOutro);
		}
	}

	private void StateTokenOutro()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			if (interactingReward <= -1)
			{
				UpdateState(State.RewardCurrencyIntro);
			}
			else
			{
				UpdateState(State.RewardCosmeticIntro);
			}
		}
	}

	private void StateRewardCurrencyIntro()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.RewardCurrency);
			}
		}
	}

	private void StateRewardCurrency()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			screenCurrencyParticles.SetActive(value: true);
			animator.EventScreenCurrencyReward();
			RewardSet();
			int num = 0;
			switch (interactingRarity)
			{
			case SemiFunc.Rarity.Common:
				num = 2;
				break;
			case SemiFunc.Rarity.Uncommon:
				num = 4;
				break;
			case SemiFunc.Rarity.Rare:
				num = 8;
				break;
			case SemiFunc.Rarity.UltraRare:
				num = 15;
				break;
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + num);
				if ((bool)RoundDirector.instance.extractionPointCurrent)
				{
					RoundDirector.instance.extractionPointCurrent.UpdateHaulTextShop();
				}
				CurrencyUI.instance.FetchCurrency();
			}
			ShopIncreaseUI.instance.ShowIncrease(num, 3f);
			stateTimer = 1f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.RewardCurrencyOutro);
			}
		}
	}

	private void StateRewardCurrencyOutro()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0.5f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.Idle);
			}
		}
	}

	private void StateRewardCosmeticIntro()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			animator.EventScreenCosmeticIntro();
			if (interactingReward >= 0 && interactingReward < MetaManager.instance.cosmeticAssets.Count)
			{
				interactingCosmeticAsset = MetaManager.instance.cosmeticAssets[interactingReward];
			}
			else
			{
				interactingCosmeticAsset = null;
			}
			if ((bool)interactingCosmeticAsset)
			{
				RewardSet();
				List<int> list = new List<int>();
				int[] array = new int[MetaManager.instance.colorsEquipped.Length];
				int num = 0;
				if ((bool)interactingCosmeticAsset.defaultColor)
				{
					num = MetaManager.instance.colors.FindIndex((SemiColor x) => x.color == interactingCosmeticAsset.defaultColor.color);
					if (num == -1)
					{
						num = 0;
					}
				}
				list.Add(interactingReward);
				array[(int)interactingCosmeticAsset.type] = num;
				playerAvatarMenu.playerCosmetics.SetupCosmetics(_synced: false, _forced: true, list);
				playerAvatarMenu.playerCosmetics.SetupColors(_synced: false, array);
				playerAvatarMenu.playerVisuals.playerAvatarRightArm.grabberTransform.gameObject.SetActive(value: true);
				foreach (PlayerMaterial playerMaterial in playerAvatarMenu.playerCosmetics.playerMaterials)
				{
					playerMaterial.gameObject.layer = LayerMask.NameToLayer("DirtFinderMap");
				}
				CosmeticTypeAsset cosmeticTypeAsset = MetaManager.instance.cosmeticTypeAssets.Find((CosmeticTypeAsset x) => x.type == interactingCosmeticAsset.type);
				foreach (TextMeshPro screenCosmeticText in screenCosmeticTexts)
				{
					if ((bool)cosmeticTypeAsset.localizedName)
					{
						screenCosmeticText.text = cosmeticTypeAsset.localizedName.GetLocalizedString() ?? cosmeticTypeAsset.typeName;
						continue;
					}
					Debug.LogError("Cosmetic type localized name not found for: " + cosmeticTypeAsset.name);
					screenCosmeticText.text = cosmeticTypeAsset.typeName;
				}
				if ((bool)screenCosmeticTextsNewLocalizedAsset)
				{
					string localizedString = screenCosmeticTextsNewLocalizedAsset.GetLocalizedString();
					foreach (TextMeshPro item in screenCosmeticTextsNew)
					{
						item.text = localizedString;
					}
				}
			}
			PlayerSpinSet(0.5f);
			stateTimer = 1.5f;
		}
		if ((bool)interactingCosmeticAsset && interactingCosmeticAsset.type == SemiFunc.CosmeticType.GrabberMesh)
		{
			playerAvatarMenu.playerVisuals.playerAvatarRightArm.GrabberPoseOverride();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.RewardCosmeticConfetti);
			}
		}
	}

	private void StateRewardCosmeticConfetti()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			animator.EventScreenCosmeticReward();
			stateTimer = 1.5f;
		}
		if ((bool)interactingCosmeticAsset && interactingCosmeticAsset.type == SemiFunc.CosmeticType.GrabberMesh)
		{
			playerAvatarMenu.playerVisuals.playerAvatarRightArm.GrabberPoseOverride();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.RewardCosmeticFrame);
			}
		}
	}

	private void StateRewardCosmeticFrame()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			animator.EventScreenCosmeticFrameIntro();
			playerPoseCurrent = null;
			foreach (PlayerPose playerPose in playerPoses)
			{
				if ((bool)interactingCosmeticAsset && playerPose.cosmeticTypes.Contains(interactingCosmeticAsset.type))
				{
					playerPoseCurrent = playerPose;
					break;
				}
			}
			if ((bool)interactingCosmeticAsset && playerPoseCurrent == null)
			{
				Debug.LogError("Missing Player Pose for Cosmetic Type: " + interactingCosmeticAsset.type);
			}
			stateTimer = 2f;
		}
		if ((bool)interactingCosmeticAsset)
		{
			if (interactingCosmeticAsset.type == SemiFunc.CosmeticType.GrabberMesh)
			{
				playerAvatarMenu.playerVisuals.playerAvatarRightArm.GrabberPoseOverride();
			}
			else if (interactingCosmeticAsset.type == SemiFunc.CosmeticType.EyeLidLeftMesh || interactingCosmeticAsset.type == SemiFunc.CosmeticType.EyeLidRightMesh)
			{
				playerAvatarMenu.playerExpression.OverrideExpressionSet(3, 100f);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.RewardCosmeticFrameOutro);
			}
		}
	}

	private void StateRewardCosmeticFrameOutro()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			animator.EventScreenCosmeticFrameOutro();
			PlayerSpinSet(1.5f);
			stateTimer = 1f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.RewardCosmeticOutro);
			}
		}
	}

	private void StateRewardCosmeticOutro()
	{
		if (stateImpulse)
		{
			animator.EventScreenCosmeticOutro();
			stateImpulse = false;
			stateTimer = 0.5f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.Idle);
			}
		}
	}

	private void StateMachine()
	{
		switch (stateCurrent)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Interact:
			StateInteract();
			break;
		case State.FetchReward:
			StateFetchReward();
			break;
		case State.FetchRewardDone:
			StateFetchRewardDone();
			break;
		case State.TokenOutro:
			StateTokenOutro();
			break;
		case State.RewardCurrencyIntro:
			StateRewardCurrencyIntro();
			break;
		case State.RewardCurrency:
			StateRewardCurrency();
			break;
		case State.RewardCurrencyOutro:
			StateRewardCurrencyOutro();
			break;
		case State.RewardCosmeticIntro:
			StateRewardCosmeticIntro();
			break;
		case State.RewardCosmeticConfetti:
			StateRewardCosmeticConfetti();
			break;
		case State.RewardCosmeticFrame:
			StateRewardCosmeticFrame();
			break;
		case State.RewardCosmeticFrameOutro:
			StateRewardCosmeticFrameOutro();
			break;
		case State.RewardCosmeticOutro:
			StateRewardCosmeticOutro();
			break;
		}
	}

	private void UpdateState(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != stateCurrent)
		{
			if (GameManager.Multiplayer())
			{
				photonView.RPC("UpdateStateRPC", RpcTarget.All, _state);
			}
			else
			{
				UpdateStateRPC(_state);
			}
		}
	}

	private void Interact()
	{
		int num = MetaManager.instance.cosmeticTokens[MetaManager.instance.cosmeticTokens.Count - 1];
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			InteractSet(SemiFunc.PlayerGetLocal(), num);
			return;
		}
		photonView.RPC("InteractClientRPC", RpcTarget.MasterClient, num);
	}

	private void InteractSet(PlayerAvatar _player, int _rarity)
	{
		interactingPlayer = _player;
		interactingRarity = (SemiFunc.Rarity)_rarity;
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("InteractingPlayerSetRPC", RpcTarget.Others, interactingPlayer.photonView.ViewID, _rarity);
		}
		UpdateState(State.Interact);
	}

	private void InfoTextTriggerLogic()
	{
		if (stateCurrent != State.Idle || MetaManager.instance.cosmeticTokens.Count <= 0)
		{
			infoTextTrigger.Disable();
		}
	}

	private void ScreenCosmeticAnimation()
	{
		if (stateCurrent == State.RewardCosmeticIntro || stateCurrent == State.RewardCosmeticConfetti || stateCurrent == State.RewardCosmeticFrame || stateCurrent == State.RewardCosmeticFrameOutro)
		{
			if (cosmeticTransformLerp <= 1f)
			{
				cosmeticTransformLerp += Time.deltaTime * 1.5f;
				cosmeticTransformLerp = Mathf.Clamp01(cosmeticTransformLerp);
				cosmeticTransform.localPosition = Vector3.LerpUnclamped(new Vector3(0f, 0f, 5f), Vector3.zero, cosmeticTransformCurveIn.Evaluate(cosmeticTransformLerp));
			}
		}
		else if (cosmeticTransformLerp > 0f)
		{
			cosmeticTransformLerp -= Time.deltaTime * 2f;
			cosmeticTransformLerp = Mathf.Clamp01(cosmeticTransformLerp);
			cosmeticTransform.localPosition = Vector3.LerpUnclamped(new Vector3(0f, 0f, 5f), Vector3.zero, cosmeticTransformCurveOut.Evaluate(cosmeticTransformLerp));
		}
		if (stateCurrent == State.RewardCosmeticIntro || stateCurrent == State.RewardCosmeticConfetti || stateCurrent == State.RewardCosmeticFrame || stateCurrent == State.RewardCosmeticFrameOutro || stateCurrent == State.RewardCosmeticOutro)
		{
			foreach (Light playerLight in playerLights)
			{
				playerLight.range = 1.75f * playerTransform.localScale.x;
			}
		}
		if (stateCurrent == State.RewardCosmeticFrame && playerPoseCurrent != null)
		{
			if (playerPoseLerp < 1f)
			{
				playerPoseLerp += 1.5f * Time.deltaTime;
				float t = playerPoseCurveIn.Evaluate(playerPoseLerp);
				playerTransform.localPosition = Vector3.LerpUnclamped(Vector3.zero, playerPoseCurrent.position, t);
				playerTransform.localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, playerPoseCurrent.rotation, t);
				playerTransform.localScale = Vector3.LerpUnclamped(Vector3.one, playerPoseCurrent.scale, t);
			}
		}
		else if (playerPoseLerp > 0f)
		{
			playerPoseLerp -= 1.5f * Time.deltaTime;
			float t2 = playerPoseCurveOut.Evaluate(playerPoseLerp);
			if (playerPoseCurrent != null)
			{
				playerTransform.localPosition = Vector3.LerpUnclamped(Vector3.zero, playerPoseCurrent.position, t2);
				playerTransform.localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, playerPoseCurrent.rotation, t2);
				playerTransform.localScale = Vector3.LerpUnclamped(Vector3.one, playerPoseCurrent.scale, t2);
			}
			else
			{
				playerTransform.localPosition = Vector3.zero;
				playerTransform.localRotation = Quaternion.identity;
				playerTransform.localScale = Vector3.one;
				playerPoseLerp = 0f;
			}
		}
		if (stateCurrent == State.RewardCosmeticIntro || stateCurrent == State.RewardCosmeticConfetti || stateCurrent == State.RewardCosmeticFrame || stateCurrent == State.RewardCosmeticFrameOutro)
		{
			playerAvatarMenu.playerVisuals.animator.SetBool("Crouching", value: false);
		}
		else
		{
			playerAvatarMenu.playerVisuals.animator.SetBool("Crouching", value: true);
		}
		if (playerSpinLerp < 1f)
		{
			playerSpinLerp += playerSpinSpeed * Time.deltaTime;
			playerSpinTransform.localEulerAngles = Vector3.LerpUnclamped(new Vector3(0f, 360f, 0f), new Vector3(0f, 0f, 0f), playerSpinCurve.Evaluate(playerSpinLerp));
		}
		if (stateCurrent != State.RewardCosmeticFrame)
		{
			playerAvatarMenu.playerExpression.OverrideExpressionSet(4, 100f);
		}
		playerAvatarMenu.playerVisuals.playerEyes.Override(cameraTransform.position, 0.1f, base.gameObject);
	}

	private void InteractingPlayerLogic()
	{
		if (!interactingPlayer || interactingPlayerStuck)
		{
			return;
		}
		if ((stateCurrent == State.TokenOutro && interactingReward > -1) || stateCurrent == State.RewardCosmeticIntro || stateCurrent == State.RewardCosmeticConfetti || stateCurrent == State.RewardCosmeticFrame || stateCurrent == State.RewardCosmeticFrameOutro || stateCurrent == State.RewardCosmeticOutro)
		{
			animator.PlateSet(interactingPlayer);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				interactingPlayer.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				interactingPlayer.tumble.TumbleOverrideTime(1f);
				interactingPlayer.tumble.OverrideLookAtCamera(0.1f);
			}
			if (interactingPlayer.isLocal)
			{
				CameraAim.Instance.AimTargetSet(playerCameraTarget.position, 0.5f, 5f, base.gameObject, 50);
				if (stateCurrent == State.RewardCosmeticFrame)
				{
					CameraZoom.Instance.OverrideZoomSet(50f, 0.1f, 2f, 2f, playerTumbleTarget.gameObject, 40);
				}
				else
				{
					CameraZoom.Instance.OverrideZoomSet(70f, 0.1f, 0.5f, 0.5f, cameraTransform.gameObject, 50);
				}
				SemiFunc.UIHideAim();
				SemiFunc.UIHideCurrency();
				SemiFunc.UIHideEnergy();
				SemiFunc.UIHideGoal();
				SemiFunc.UIHideHaul();
				SemiFunc.UIHideHealth();
				SemiFunc.UIHideOvercharge();
				SemiFunc.UIHideInventory();
				SemiFunc.UIHideShopCost();
				SemiFunc.UIHideTumble();
				HideTokenUI();
			}
		}
		else if (stateCurrent == State.Interact || stateCurrent == State.FetchReward || stateCurrent == State.FetchRewardDone)
		{
			animator.PlateSet(null);
		}
	}

	private void InteractingPlayerLogicFixed()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !interactingPlayer || interactingPlayerStuck || ((stateCurrent != State.TokenOutro || interactingReward <= -1) && stateCurrent != State.RewardCosmeticIntro && stateCurrent != State.RewardCosmeticConfetti && stateCurrent != State.RewardCosmeticFrame && stateCurrent != State.RewardCosmeticFrameOutro && stateCurrent != State.RewardCosmeticOutro))
		{
			return;
		}
		PhysGrabObject physGrabObject = interactingPlayer.tumble.physGrabObject;
		if (!physGrabObject)
		{
			return;
		}
		physGrabObject.OverrideZeroGravity();
		Vector3 vector = SemiFunc.PhysFollowPosition(physGrabObject.transform.position, playerTumbleTarget.position, physGrabObject.rb.linearVelocity, 10f) * physGrabObject.rb.mass;
		physGrabObject.rb.AddForce(vector * 10f, ForceMode.Acceleration);
		if (Vector3.Distance(physGrabObject.transform.position, playerTumbleTarget.position) > 1f)
		{
			interactingPlayerStuckTimer += Time.deltaTime;
			if (interactingPlayerStuckTimer > 2f)
			{
				interactingPlayerStuck = true;
			}
		}
		else
		{
			interactingPlayerStuckTimer = 0f;
		}
	}

	private void ScreenSpinLogic()
	{
		if (stateCurrent < State.Interact || stateCurrent == State.RewardCosmeticOutro || stateCurrent == State.RewardCurrencyOutro)
		{
			screenSpinStopped = false;
			screenSpinningFast = false;
			screenSpinSpeed = Mathf.Lerp(screenSpinSpeed, 30f, 1f * Time.deltaTime);
			screenSpinTransform.Rotate(0f, screenSpinSpeed * Time.deltaTime, 0f);
			screenSpinTime = 0f;
		}
		else if (!screenSpinStopped)
		{
			if (!screenSpinStarted)
			{
				animator.EventScreensSpeedUp();
				screenSpinStarted = true;
			}
			screenSpinSpeed += 600f * Time.deltaTime;
			screenSpinSpeed = Mathf.Min(screenSpinSpeed, 600f);
			screenSpinningFast = true;
			screenSpinTransform.Rotate(0f, screenSpinSpeed * Time.deltaTime, 0f);
			screenSpinTime += Time.deltaTime;
			if (animator.tokenImpactDone && screenSpinTransform.localEulerAngles.y > -45f && screenSpinTransform.localEulerAngles.y < 45f)
			{
				animator.EventScreensStop();
				screenSpinSpeed = 0f;
				screenSpinStopped = true;
				screenSpinStarted = false;
				screenSpinningFast = false;
			}
		}
		else
		{
			screenSpinTime = 0f;
			screenSpinTransform.localRotation = Quaternion.Lerp(screenSpinTransform.localRotation, Quaternion.identity, 20f * Time.deltaTime);
		}
		if (screenSpinStopped)
		{
			if (screenSpinSettleLerp == 0f)
			{
				GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 5f, base.transform.position, 0.1f);
				GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 5f, base.transform.position, 0.05f);
			}
			screenSpinSettleLerp += 2f * Time.deltaTime;
			screenSpinSettleTransform.localEulerAngles = new Vector3(0f, Mathf.LerpUnclamped(screenSpinTransform.localEulerAngles.y, 20f, screenSpinSettleCurve.Evaluate(screenSpinSettleLerp)), 0f);
		}
		else
		{
			screenSpinSettleLerp = 0f;
		}
	}

	private void ScreenBaseIconAnimation()
	{
		if (stateCurrent == State.Idle || stateCurrent == State.Interact || stateCurrent == State.FetchReward || stateCurrent == State.FetchRewardDone)
		{
			if (!screenBaseIconState)
			{
				animator.EventScreenIconSwitchIntro();
				screenBaseIconState = true;
			}
			if (screenBaseIconTransformLerp <= 1f)
			{
				screenBaseIconTransformLerp += Time.deltaTime * 1.5f;
				screenBaseIconTransformLerp = Mathf.Clamp01(screenBaseIconTransformLerp);
				screenBaseIconTransform.localPosition = Vector3.LerpUnclamped(new Vector3(0f, 0f, -4f), Vector3.zero, screenBaseIconTransformCurveIn.Evaluate(screenBaseIconTransformLerp));
			}
		}
		else
		{
			if (screenBaseIconState)
			{
				animator.EventScreenIconSwitchOutro();
				screenBaseIconState = false;
			}
			if (screenBaseIconTransformLerp > 0f)
			{
				screenBaseIconTransformLerp -= Time.deltaTime * 2f;
				screenBaseIconTransformLerp = Mathf.Clamp01(screenBaseIconTransformLerp);
				screenBaseIconTransform.localPosition = Vector3.LerpUnclamped(new Vector3(0f, 0f, -4f), Vector3.zero, screenBaseIconTransformCurveOut.Evaluate(screenBaseIconTransformLerp));
			}
		}
	}

	private void ScreenCurrencyIconAnimation()
	{
		if (stateCurrent == State.RewardCurrencyIntro || stateCurrent == State.RewardCurrency)
		{
			if (!screenCurrencyIconState)
			{
				animator.EventScreenIconSwitchIntro();
				screenCurrencyIconState = true;
			}
			if (screenCurrencyIconTransformLerp <= 1f)
			{
				screenCurrencyIconTransformLerp += Time.deltaTime * 1.5f;
				screenCurrencyIconTransformLerp = Mathf.Clamp01(screenCurrencyIconTransformLerp);
				screenCurrencyIconTransform.localPosition = Vector3.LerpUnclamped(new Vector3(0f, 0f, 5f), Vector3.zero, screenCurrencyIconTransformCurveIn.Evaluate(screenCurrencyIconTransformLerp));
			}
		}
		else
		{
			if (screenCurrencyIconState)
			{
				animator.EventScreenIconSwitchOutro();
				screenCurrencyIconState = false;
			}
			if (screenCurrencyIconTransformLerp > 0f)
			{
				screenCurrencyIconTransformLerp -= Time.deltaTime * 2f;
				screenCurrencyIconTransformLerp = Mathf.Clamp01(screenCurrencyIconTransformLerp);
				screenCurrencyIconTransform.localPosition = Vector3.LerpUnclamped(new Vector3(0f, 0f, 5f), Vector3.zero, screenCurrencyIconTransformCurveOut.Evaluate(screenCurrencyIconTransformLerp));
			}
		}
		if (stateCurrent == State.RewardCurrency)
		{
			if (screenCurrencyIconImpulseLerp <= 1f)
			{
				screenCurrencyIconImpulseLerp += Time.deltaTime * 1.5f;
				screenCurrencyIconImpulseLerp = Mathf.Clamp01(screenCurrencyIconImpulseLerp);
				screenCurrencyIconImpulseTransform.localScale = Vector3.LerpUnclamped(Vector3.one, new Vector3(0.7f, 1f, 1.3f), screenCurrencyIconImpulseCurve.Evaluate(screenCurrencyIconImpulseLerp));
				screenCurrencyIconImpulseTransform.localPosition = Vector3.LerpUnclamped(Vector3.zero, new Vector3(0f, 0f, -4f), screenCurrencyIconImpulseCurve.Evaluate(screenCurrencyIconImpulseLerp));
			}
		}
		else
		{
			screenCurrencyIconImpulseLerp = 0f;
		}
	}

	private void RewardSet()
	{
		if (!(interactingPlayer == SemiFunc.PlayerGetLocal()))
		{
			return;
		}
		if (stateCurrent == State.RewardCosmeticIntro)
		{
			CosmeticAsset cosmeticAsset = interactingCosmeticAsset;
			if ((bool)cosmeticAsset && MetaManager.instance.cosmeticTokens.Count > 0 && cosmeticAsset.rarity == (SemiFunc.Rarity)MetaManager.instance.cosmeticTokens[MetaManager.instance.cosmeticTokens.Count - 1])
			{
				MetaManager.instance.CosmeticUnlock(cosmeticAsset);
			}
		}
		MetaManager.instance.CosmeticTokenRemove();
	}

	private void PlayerSpinSet(float _speed)
	{
		playerSpinSpeed = _speed;
		playerSpinLerp = 0f;
	}

	private void HideTokenUI()
	{
		hideTokenUITimer = 0.1f;
	}

	[PunRPC]
	private void UpdateStateRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			stateCurrent = _state;
			stateImpulse = true;
			stateTimer = 0f;
			StateMachine();
		}
	}

	[PunRPC]
	private void InteractClientRPC(int _rarity, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || stateCurrent != State.Idle)
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (_info.Sender == item.photonView.Owner)
			{
				InteractSet(item, _rarity);
				break;
			}
		}
	}

	[PunRPC]
	private void RewardFetchClientRPC(int _rewardIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateCurrent == State.FetchReward)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("RewardFetchMasterRPC", RpcTarget.All, _rewardIndex);
			}
			else
			{
				RewardFetchMasterRPC(_rewardIndex);
			}
			UpdateState(State.FetchRewardDone);
		}
	}

	[PunRPC]
	private void RewardFetchMasterRPC(int _rewardIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			interactingReward = _rewardIndex;
			if (debugCosmetic)
			{
				interactingReward = MetaManager.instance.cosmeticAssets.IndexOf(debugCosmeticAsset);
			}
		}
	}

	[PunRPC]
	private void InteractingPlayerSetRPC(int _photonViewID, int _rarity, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (item.photonView.ViewID == _photonViewID)
			{
				interactingPlayer = item;
				interactingRarity = (SemiFunc.Rarity)_rarity;
				break;
			}
		}
	}
}
