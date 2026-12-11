using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemOrb : MonoBehaviour
{
	public enum State
	{
		Off = 0,
		Appearing = 1,
		Active = 2,
		NoBattery = 3,
		Disappearing = 4
	}

	public enum OrbType
	{
		Constant = 0,
		Pulse = 1
	}

	public State currentState;

	private bool stateStart;

	private float stateTimer;

	[HideInInspector]
	public SemiFunc.emojiIcon emojiIcon;

	public Texture orbIcon;

	public float orbRadius = 1f;

	private float orbRadiusOriginal = 1f;

	private float orbRadiusMultiplier = 1f;

	private ItemToggle itemToggle;

	[HideInInspector]
	public float batteryDrainRate = 0.1f;

	[HideInInspector]
	public bool itemActive;

	private Transform sphereEffectTransform;

	private float sphereEffectScaleLerp;

	private PhysGrabObject physGrabObject;

	internal List<PhysGrabObject> objectAffected = new List<PhysGrabObject>();

	internal bool localPlayerAffected;

	private float sphereCheckTimer;

	private List<Transform> spherePieces = new List<Transform>();

	private Transform sphereCore;

	[HideInInspector]
	public ColorPresets colorPresets;

	public BatteryDrainPresets batteryDrainPreset;

	[HideInInspector]
	public Color orbColor;

	private Color orbColorLight;

	[HideInInspector]
	public Color batteryColor;

	private ItemBattery itemBattery;

	private ItemEquippable itemEquippable;

	private ItemAttributes itemAttributes;

	public Sound soundOrbBoot;

	public Sound soundOrbShutdown;

	public Sound soundOrbLoop;

	public OrbType orbType;

	public bool targetValuables = true;

	public bool targetPlayers = true;

	public bool targetEnemies = true;

	public bool targetNonValuables = true;

	private ITargetingCondition customTargetingCondition;

	private void Start()
	{
		customTargetingCondition = GetComponent<ITargetingCondition>();
		itemBattery = GetComponent<ItemBattery>();
		itemEquippable = GetComponent<ItemEquippable>();
		itemAttributes = GetComponent<ItemAttributes>();
		emojiIcon = itemAttributes.emojiIcon;
		colorPresets = itemAttributes.colorPreset;
		orbColor = colorPresets.GetColorMain();
		orbColorLight = colorPresets.GetColorLight();
		batteryColor = orbColorLight;
		itemBattery.batteryColor = batteryColor;
		batteryDrainRate = batteryDrainPreset.batteryDrainRate;
		itemBattery.batteryDrainRate = batteryDrainRate;
		itemEquippable.itemEmoji = emojiIcon.ToString();
		SetupVisuals(colorPresets);
		sphereEffectTransform = base.transform.Find("sphere effect");
		Material material = base.transform.Find("sphere effect/AreaEffect/effect").GetComponent<Renderer>().material;
		Material material2 = base.transform.Find("sphere effect/AreaEffect/outline_inside").GetComponent<Renderer>().material;
		Material material3 = base.transform.Find("sphere effect/AreaEffect/outline").GetComponent<Renderer>().material;
		Color value = new Color(orbColorLight.r, orbColorLight.g, orbColorLight.b, 0.5f);
		Color value2 = new Color(orbColor.r, orbColor.g, orbColor.b, 0.1f);
		if ((bool)material)
		{
			material.SetColor("_Color", value2);
		}
		if ((bool)material2)
		{
			material2.SetColor("_EdgeColor", value);
		}
		if ((bool)material3)
		{
			material3.SetColor("_EdgeColor", value);
		}
		itemToggle = GetComponent<ItemToggle>();
		physGrabObject = GetComponent<PhysGrabObject>();
		sphereEffectTransform.transform.localScale = new Vector3(0f, 0f, 0f);
		sphereEffectTransform.gameObject.SetActive(value: false);
		orbRadiusOriginal = orbRadius;
		physGrabObject.clientNonKinematic = true;
	}

	public void SetupVisuals(ColorPresets _colors, Func<Renderer, Material> _materialGet = null)
	{
		if (_materialGet == null)
		{
			_materialGet = (Renderer _renderer) => _renderer.material;
		}
		orbColor = _colors.GetColorMain();
		orbColorLight = _colors.GetColorLight();
		spherePieces.Clear();
		ItemLight component = GetComponent<ItemLight>();
		if ((bool)component)
		{
			component.itemLight.color = orbColor;
		}
		Transform transform = base.transform.Find("Item Orb Mesh/Top/Piece1/Orb Icon");
		if ((bool)transform)
		{
			_materialGet(transform.GetComponent<Renderer>()).SetTexture("_EmissionMap", orbIcon);
			_materialGet(transform.GetComponent<Renderer>()).SetColor("_EmissionColor", orbColor);
		}
		Transform transform2 = null;
		foreach (Transform item in base.transform)
		{
			if (item.name == "Item Orb Mesh")
			{
				transform2 = item;
			}
		}
		if (transform2 == null)
		{
			Debug.LogWarning("Item Orb Mesh not found in" + base.gameObject.name);
		}
		foreach (Transform item2 in transform2)
		{
			foreach (Transform item3 in item2)
			{
				if (item3.name.Contains("Piece"))
				{
					spherePieces.Add(item3);
					_materialGet(item3.GetComponent<Renderer>()).SetColor("_EmissionColor", orbColor);
				}
			}
			if (item2.name.Contains("Core"))
			{
				sphereCore = item2;
				_materialGet(item2.GetComponent<Renderer>()).SetColor("_EmissionColor", orbColorLight);
			}
		}
	}

	private void StateSet(State _newState)
	{
		if (currentState != _newState)
		{
			stateStart = true;
			currentState = _newState;
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Off:
			StateOff();
			break;
		case State.Appearing:
			StateAppearing();
			break;
		case State.Active:
			StateActive();
			break;
		case State.NoBattery:
			StateNoBattery();
			break;
		case State.Disappearing:
			StateDisappearing();
			break;
		}
	}

	private void StateOff()
	{
		if (stateStart)
		{
			stateStart = false;
			sphereEffectScaleLerp = 0f;
			sphereEffectTransform.localScale = Vector3.zero;
			sphereEffectTransform.gameObject.SetActive(value: false);
			objectAffected.Clear();
			localPlayerAffected = false;
		}
		if (itemToggle.toggleState && itemBattery.batteryLife > 0f)
		{
			StateSet(State.Appearing);
		}
	}

	private void StateAppearing()
	{
		if (stateStart)
		{
			stateStart = false;
			itemActive = true;
			itemBattery.batteryActive = true;
			sphereEffectTransform.gameObject.SetActive(value: true);
			soundOrbBoot.Play(base.transform.position);
		}
		OrbAnimateAppear();
		SphereAnimatePieces();
		if (sphereEffectScaleLerp >= 1f)
		{
			StateSet(State.Active);
		}
	}

	private void StateActive()
	{
		if (stateStart)
		{
			stateStart = false;
			sphereEffectScaleLerp = 1f;
			float num = orbRadius;
			sphereEffectTransform.localScale = new Vector3(num, num, num);
		}
		if (orbType == OrbType.Constant)
		{
			OrbConstantLogic();
		}
		if (orbType == OrbType.Pulse)
		{
			OrbPulseLogic();
		}
		SphereAnimatePieces();
		if (!itemToggle.toggleState)
		{
			StateSet(State.Disappearing);
		}
		else if (SemiFunc.IsMasterClientOrSingleplayer() && itemBattery.batteryLife <= 0f)
		{
			StateSet(State.NoBattery);
		}
	}

	private void StateNoBattery()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			objectAffected.Clear();
			localPlayerAffected = false;
		}
		if (!itemBattery.batteryActive)
		{
			itemBattery.BatteryToggle(toggle: true);
		}
		SphereAnimatePieces();
		stateTimer += Time.deltaTime;
		if (stateTimer >= 1.5f)
		{
			itemToggle.ToggleItem(toggle: false);
			StateSet(State.Disappearing);
		}
	}

	private void StateDisappearing()
	{
		if (stateStart)
		{
			stateStart = false;
			itemActive = false;
			itemBattery.batteryActive = false;
			soundOrbShutdown.Play(base.transform.position);
			objectAffected.Clear();
			localPlayerAffected = false;
			SphereAnimatePiecesBack();
		}
		OrbAnimateDisappear();
		if (sphereEffectScaleLerp <= 0f)
		{
			StateSet(State.Off);
		}
	}

	public void RejectFromCube()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			itemToggle.ToggleItem(toggle: false);
			StateSet(State.Disappearing);
			StateDisappearing();
		}
	}

	private bool CubeRejectCheck()
	{
		if (currentState != State.Active || !itemToggle.toggleState || itemBattery.batteryLife <= 0f)
		{
			return false;
		}
		if (!ValuableCubeOfKnowledge.ItemRejectInRange(physGrabObject, orbRadius))
		{
			return false;
		}
		objectAffected.Clear();
		localPlayerAffected = false;
		itemActive = false;
		return true;
	}

	private void Update()
	{
		if (!SemiFunc.RunIsLevel() && !SemiFunc.RunIsLobby() && !SemiFunc.RunIsShop() && !SemiFunc.RunIsArena() && !SemiFunc.RunIsTutorial())
		{
			return;
		}
		orbRadius = orbRadiusOriginal * orbRadiusMultiplier;
		if (!CubeRejectCheck())
		{
			StateMachine();
			soundOrbLoop.PlayLoop(itemActive, 0.5f, 0.5f);
			if (sphereEffectTransform.gameObject.activeSelf)
			{
				sphereEffectTransform.rotation = Quaternion.identity;
			}
		}
	}

	private void SphereAnimatePieces()
	{
		int num = 0;
		foreach (Transform spherePiece in spherePieces)
		{
			float num2 = Mathf.Sin(Time.time * 50f + (float)num) * 0.1f;
			spherePiece.localScale = new Vector3(1f + num2, 1f + num2, 1f + num2);
			num++;
		}
		float num3 = Mathf.Sin(Time.time * 30f) * 0.2f;
		sphereCore.localScale = new Vector3(1f + num3, 1f + num3, 1f + num3);
	}

	private void SphereAnimatePiecesBack()
	{
		foreach (Transform spherePiece in spherePieces)
		{
			spherePiece.localScale = Vector3.one;
		}
		sphereCore.localScale = Vector3.one;
	}

	private void OrbConstantLogic()
	{
		if (itemBattery.batteryLife <= 0f)
		{
			objectAffected.Clear();
			localPlayerAffected = false;
		}
		else
		{
			if (!itemActive)
			{
				return;
			}
			sphereCheckTimer += Time.deltaTime;
			if (!(sphereCheckTimer > 0.1f))
			{
				return;
			}
			objectAffected.Clear();
			sphereCheckTimer = 0f;
			if (itemBattery.batteryLife <= 0f)
			{
				return;
			}
			if (targetEnemies || targetNonValuables || targetValuables)
			{
				objectAffected = SemiFunc.PhysGrabObjectGetAllWithinRange(orbRadius, base.transform.position);
				if (!targetEnemies || !targetNonValuables || !targetValuables)
				{
					List<PhysGrabObject> list = new List<PhysGrabObject>();
					foreach (PhysGrabObject item in objectAffected)
					{
						bool flag = customTargetingCondition != null && customTargetingCondition.CustomTargetingCondition(item.gameObject);
						if (customTargetingCondition == null)
						{
							flag = true;
						}
						if ((targetEnemies && item.isEnemy) & flag)
						{
							list.Add(item);
						}
						if ((targetNonValuables && item.isNonValuable) & flag)
						{
							list.Add(item);
						}
						if ((targetValuables && item.isValuable) & flag)
						{
							list.Add(item);
						}
					}
					objectAffected.Clear();
					objectAffected = list;
				}
			}
			if (targetPlayers)
			{
				localPlayerAffected = SemiFunc.LocalPlayerOverlapCheck(orbRadius, base.transform.position);
			}
		}
	}

	private void OrbPulseLogic()
	{
	}

	private void OrbAnimateAppear()
	{
		float num = Mathf.Lerp(0f, orbRadius, sphereEffectScaleLerp);
		sphereEffectTransform.localScale = new Vector3(num, num, num);
		if (sphereEffectScaleLerp < 1f)
		{
			sphereEffectScaleLerp += 10f * Time.deltaTime;
		}
		else
		{
			sphereEffectScaleLerp = 1f;
		}
	}

	private void OrbAnimateDisappear()
	{
		if (sphereEffectTransform.gameObject.activeSelf)
		{
			float num = Mathf.Lerp(0f, orbRadius, sphereEffectScaleLerp);
			sphereEffectTransform.localScale = new Vector3(num, num, num);
			if (sphereEffectScaleLerp > 0f)
			{
				sphereEffectScaleLerp -= 10f * Time.deltaTime;
				return;
			}
			sphereEffectScaleLerp = 0f;
			sphereEffectTransform.gameObject.SetActive(value: false);
		}
	}
}
