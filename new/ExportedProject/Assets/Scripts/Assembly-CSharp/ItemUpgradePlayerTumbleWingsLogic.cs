using System.Collections;
using UnityEngine;

public class ItemUpgradePlayerTumbleWingsLogic : MonoBehaviour
{
	private enum State
	{
		Intro = 0,
		Outro = 1,
		Active = 2,
		Inactive = 3
	}

	private PhysGrabObject physGrabObject;

	private PlayerTumble playerTumble;

	public PlayerAvatar playerAvatar;

	private string steamID = "";

	private bool stateStart;

	public Transform transformWings;

	public Transform transformWingLeft;

	public Transform transformWingRight;

	private bool isLocal;

	public Sound soundWingsLoop;

	private Vector3 posPrev;

	private Vector3 posCurrent;

	private float targetSpeed;

	private float currentSpeed;

	public AudioSource localAudioSource;

	private bool lateStartDone;

	private float pitchSpeed = 1f;

	private bool fetchComplete;

	private float wingsSwitchCooldown;

	public Light lightWings;

	internal float tumbleWingTimer;

	private bool hasBeenGrounded = true;

	private MeshRenderer wing1MeshRenderer;

	private MeshRenderer wing2MeshRenderer;

	private Color originalWingBaseColor;

	private Color originalWingFresnelColor;

	private Color lightOriginalColor;

	private State currentState;

	private void Start()
	{
		lightOriginalColor = lightWings.color;
		wing1MeshRenderer = transformWingLeft.GetComponentInChildren<MeshRenderer>();
		wing2MeshRenderer = transformWingRight.GetComponentInChildren<MeshRenderer>();
		originalWingBaseColor = wing1MeshRenderer.material.GetColor("_BaseColor");
		originalWingFresnelColor = wing1MeshRenderer.material.GetColor("_FresnelColor");
		tumbleWingTimer = 1f;
		if ((bool)playerAvatar && playerAvatar.upgradeTumbleWingsVisualsPink)
		{
			WingsSetPinkColors();
		}
		currentState = State.Inactive;
		stateStart = true;
		StartCoroutine(LateStart());
	}

	private IEnumerator LateStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		if (!SemiFunc.RunIsLobbyMenu())
		{
			lateStartDone = true;
		}
	}

	private void StateMachine()
	{
		if (fetchComplete)
		{
			switch (currentState)
			{
			case State.Intro:
				StateIntro();
				break;
			case State.Outro:
				StateOutro();
				break;
			case State.Active:
				StateActive();
				break;
			case State.Inactive:
				StateInactive();
				break;
			}
		}
	}

	private void LoopSound()
	{
		if (soundWingsLoop == null || !soundWingsLoop.Source)
		{
			return;
		}
		if (!playerAvatar || !playerTumble)
		{
			if (soundWingsLoop != null && (bool)soundWingsLoop.Source)
			{
				soundWingsLoop.Stop();
			}
			return;
		}
		bool playing = playerAvatar.upgradeTumbleWings > 0f && playerAvatar.upgradeTumbleWingsVisualsActive && !playerAvatar.isDisabled && !playerAvatar.deadSet && playerAvatar.playerAvatarVisuals.isActiveAndEnabled;
		if (SemiFunc.PerSecond(30f, this))
		{
			posPrev = posCurrent;
			posCurrent = base.transform.position;
			targetSpeed = Vector3.Distance(posPrev, posCurrent) * 5f;
		}
		currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * 2f);
		pitchSpeed = Mathf.Clamp(currentSpeed * 2f, 1f, 4f);
		soundWingsLoop.PlayLoop(playing, 2f, 2f, pitchSpeed);
	}

	private void Update()
	{
		if (!lateStartDone)
		{
			return;
		}
		bool flag = (bool)playerAvatar && playerAvatar.upgradeTumbleWingsVisualsActive && !playerAvatar.isDisabled && !playerAvatar.deadSet;
		if (fetchComplete)
		{
			if (flag && (currentState == State.Inactive || currentState == State.Outro))
			{
				StateSet(State.Intro);
			}
			else if (!flag && (currentState == State.Intro || currentState == State.Active))
			{
				StateSet(State.Outro);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && wingsSwitchCooldown > 0f)
		{
			wingsSwitchCooldown -= Time.deltaTime;
		}
		if (fetchComplete && (bool)playerAvatar && (SemiFunc.IsMasterClientOrSingleplayer() || isLocal) && playerAvatar.upgradeTumbleWingsVisualsActive && tumbleWingTimer > 0f)
		{
			float num = 1f + playerAvatar.upgradeTumbleWings / 4f;
			tumbleWingTimer = Mathf.Max(0f, tumbleWingTimer - Time.deltaTime / num);
		}
		StateMachine();
		LoopSound();
		if (fetchComplete || !SemiFunc.PerSecond(1f, this) || (bool)playerTumble || !playerAvatar)
		{
			return;
		}
		playerTumble = playerAvatar.tumble;
		if ((bool)playerTumble)
		{
			steamID = playerAvatar.steamID;
			physGrabObject = playerTumble.physGrabObject;
			if (playerAvatar.isLocal)
			{
				isLocal = true;
			}
			playerAvatar.upgradeTumbleWingsLogic = this;
			fetchComplete = true;
			StateSet(State.Inactive);
			if (isLocal)
			{
				localAudioSource.enabled = true;
				TumbleWingsUI.instance.itemUpgradePlayerTumbleWingsLogic = this;
				soundWingsLoop.Source = localAudioSource;
			}
		}
	}

	public void WingsSetOriginalColors()
	{
		if ((bool)wing1MeshRenderer && (bool)wing2MeshRenderer)
		{
			wing1MeshRenderer.material.SetColor("_FresnelColor", originalWingFresnelColor);
			wing2MeshRenderer.material.SetColor("_FresnelColor", originalWingFresnelColor);
			wing1MeshRenderer.material.SetColor("_BaseColor", originalWingBaseColor);
			wing2MeshRenderer.material.SetColor("_BaseColor", originalWingBaseColor);
			lightWings.color = lightOriginalColor;
		}
	}

	public void WingsSetPinkColors()
	{
		if ((bool)wing1MeshRenderer && (bool)wing2MeshRenderer)
		{
			wing1MeshRenderer.material.SetColor("_FresnelColor", new Color(1f, 0.1f, 0.4f, 1f));
			wing2MeshRenderer.material.SetColor("_FresnelColor", new Color(1f, 0.1f, 0.4f, 1f));
			wing1MeshRenderer.material.SetColor("_BaseColor", new Color(0.5f, 0.1f, 0.4f, 1f));
			wing2MeshRenderer.material.SetColor("_BaseColor", new Color(0.5f, 0.1f, 0.4f, 1f));
			lightWings.color = new Color(1f, 0.3f, 0.8f, 1f);
		}
	}

	private void OnDisable()
	{
		tumbleWingTimer = 0f;
		wingsSwitchCooldown = 0f;
		hasBeenGrounded = true;
		currentState = State.Inactive;
		stateStart = true;
		if ((bool)transformWings)
		{
			transformWings.gameObject.SetActive(value: false);
		}
		if ((bool)lightWings)
		{
			lightWings.intensity = 0f;
		}
		if (soundWingsLoop != null && (bool)soundWingsLoop.Source)
		{
			soundWingsLoop.Stop();
		}
	}

	private void FixedUpdate()
	{
		if (!fetchComplete || !lateStartDone || !SemiFunc.IsMasterClientOrSingleplayer() || !playerAvatar || playerAvatar.isDisabled || playerAvatar.deadSet || !playerTumble || !physGrabObject || playerAvatar.upgradeTumbleWingsVisualsPink || physGrabObject.timerZeroGravity > 0f)
		{
			return;
		}
		float upgradeTumbleWings = playerAvatar.upgradeTumbleWings;
		if (upgradeTumbleWings <= 0f)
		{
			return;
		}
		upgradeTumbleWings += 6f;
		if (!playerTumble.isTumbling || (!playerTumble.isPlayerInputTriggered && playerTumble.tumbleOverride) || physGrabObject.playerGrabbing.Count > 0)
		{
			hasBeenGrounded = true;
			return;
		}
		if (SemiFunc.OnGroundCheck(playerTumble.transform.position, 1f, physGrabObject))
		{
			if (!hasBeenGrounded && tumbleWingTimer > 0f && wingsSwitchCooldown > 0f)
			{
				playerAvatar.OverrideTumbleWings(pink: false, 0.2f);
			}
			else
			{
				hasBeenGrounded = true;
			}
			return;
		}
		Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
		Quaternion targetRotation = Quaternion.LookRotation(overrideTransform.forward, Vector3.up);
		Vector3 torque = SemiFunc.PhysFollowRotation(physGrabObject.transform, targetRotation, physGrabObject.rb, 20f);
		physGrabObject.rb.AddTorque(torque, ForceMode.Impulse);
		if (!playerAvatar.upgradeTumbleWingsVisualsActive && wingsSwitchCooldown <= 0f && hasBeenGrounded)
		{
			tumbleWingTimer = 1f;
			hasBeenGrounded = false;
			wingsSwitchCooldown = 2f;
		}
		if (tumbleWingTimer <= 0f)
		{
			wingsSwitchCooldown = Mathf.Max(wingsSwitchCooldown, 0.5f);
		}
		else if (!hasBeenGrounded)
		{
			playerAvatar.OverrideTumbleWings(pink: false, 0.2f);
			if (upgradeTumbleWings <= 15f)
			{
				physGrabObject.rb.AddForceAtPosition(Vector3.up * (1.9f * upgradeTumbleWings), transformWings.position, ForceMode.Force);
			}
			else
			{
				physGrabObject.OverrideZeroGravity();
			}
			physGrabObject.rb.AddForceAtPosition(overrideTransform.forward * (0.02f * upgradeTumbleWings), transformWings.position, ForceMode.Impulse);
		}
	}

	private void StateIntro()
	{
		if (stateStart)
		{
			transformWings.gameObject.SetActive(value: true);
			transformWings.localScale = Vector3.zero;
			lightWings.intensity = 0f;
			transformWingLeft.localRotation = Quaternion.Euler(0f, 0f, 0f);
			transformWingRight.localRotation = Quaternion.Euler(0f, 0f, 0f);
			stateStart = false;
		}
		transformWings.localScale = Vector3.Lerp(transformWings.localScale, Vector3.one, Time.deltaTime * 10f);
		if (transformWings.localScale.x > 0.98f)
		{
			transformWings.localScale = Vector3.one;
			StateSet(State.Active);
		}
		lightWings.intensity = transformWings.localScale.x * 3f;
		FlapWings();
	}

	private void StateOutro()
	{
		if (stateStart)
		{
			stateStart = false;
		}
		transformWings.localScale = Vector3.Lerp(transformWings.localScale, Vector3.zero, Time.deltaTime * 10f);
		if (transformWings.localScale.x < 0.02f)
		{
			transformWings.localScale = Vector3.zero;
			StateSet(State.Inactive);
		}
		lightWings.intensity = transformWings.localScale.x * 3f;
		FlapWings();
	}

	private void StateActive()
	{
		if (stateStart)
		{
			stateStart = false;
			lightWings.intensity = 2f;
		}
		if (!playerAvatar.upgradeTumbleWingsVisualsActive)
		{
			StateSet(State.Outro);
		}
		else
		{
			FlapWings();
		}
	}

	private void StateInactive()
	{
		if (stateStart)
		{
			transformWings.gameObject.SetActive(value: false);
			stateStart = false;
		}
	}

	private void FlapWings()
	{
		float num = -54f;
		float num2 = 40f;
		float num3 = Mathf.Sin(Time.time * num2) * num;
		transformWingLeft.localRotation = Quaternion.Euler(0f, -34f - num3, 0f);
		transformWingRight.localRotation = Quaternion.Euler(0f, 34f + num3, 0f);
	}

	private void StateSet(State newState)
	{
		if (currentState != newState)
		{
			currentState = newState;
			stateStart = true;
		}
	}
}
