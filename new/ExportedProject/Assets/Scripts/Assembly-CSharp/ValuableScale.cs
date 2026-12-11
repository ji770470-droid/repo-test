using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using TMPro;
using UnityEngine;

public class ValuableScale : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Active = 1,
		Error = 2,
		Winner = 3,
		Loser = 4
	}

	internal State currentState;

	private float stateTimer;

	private bool stateImpulse;

	public Sound errorSound;

	public Sound winnerSound;

	public Sound loserSound;

	public Sound numberScrollLoop;

	public TextMeshPro displayText;

	public TextMeshPro displayTextUnit;

	public GameObject displayBackground;

	public float flickerInterval = 0.1f;

	public int maxFlickerCount = 6;

	public int decimalPlaces = 3;

	public AnimationCurve weightCurve;

	private Material displayBackgroundMaterial;

	private int currentValue;

	private string[] units = new string[5] { "kg", "???", "Øøm", ":(", ":)" };

	private Color originalColor;

	private Color originalBackgroundColor;

	private int finalWeightValue;

	private int finalWeightUnit;

	private bool playLoop;

	private float flickerTimer;

	private bool postFlickerUpdate;

	private int totalFlickerCount;

	private int flickerCount;

	private PhotonView photonView;

	private PhysGrabObject physGrabObject;

	private float checkTimer;

	public Collider triggerCollider;

	private List<PlayerAvatar> players = new List<PlayerAvatar>();

	private Dictionary<PhysGrabObject, float> physGrabObjectsLastMass = new Dictionary<PhysGrabObject, float>();

	private void Awake()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		originalColor = displayText.color;
		photonView = GetComponentInParent<PhotonView>();
		displayBackgroundMaterial = displayBackground.GetComponent<MeshRenderer>().material;
		originalBackgroundColor = displayBackgroundMaterial.color;
	}

	private void Update()
	{
		numberScrollLoop.PlayLoop(playLoop, 50f, 50f);
		stateTimer -= Time.deltaTime;
		StateMachine();
	}

	public void OnBreak()
	{
		UpdateState(State.Error);
	}

	[PunRPC]
	private void UpdateStateRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			currentState = _state;
			stateImpulse = true;
			StateMachine();
		}
	}

	[PunRPC]
	private void UpdateWeightRPC(float _weightValue, int _weightUnit, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			string text = SemiFunc.WeightGetString(_weightValue, decimalPlaces);
			UpdateText(null, null, text, _weightUnit);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Active:
			StateActive();
			break;
		case State.Error:
			StateError();
			break;
		case State.Winner:
			StateWinner();
			break;
		case State.Loser:
			StateLoser();
			break;
		}
	}

	public void UpdateState(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != currentState)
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

	private void Impulse()
	{
		playLoop = true;
		totalFlickerCount = UnityEngine.Random.Range(3, maxFlickerCount);
		flickerCount = 0;
		flickerTimer = 0f;
		UpdateText(originalColor, originalBackgroundColor, "");
	}

	private void StateIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			Impulse();
			stateTimer = 1f;
		}
		Flicker();
		if (postFlickerUpdate)
		{
			UpdateText(originalColor, originalBackgroundColor, "00000000000");
			postFlickerUpdate = false;
		}
		if (!(stateTimer > 0f))
		{
			PerformCoreLogic();
		}
	}

	private void StateActive()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			Impulse();
			stateTimer = 1f;
		}
		Flicker();
		if (postFlickerUpdate)
		{
			UpdateText(originalColor, originalBackgroundColor);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				CalculateWeight();
			}
			postFlickerUpdate = false;
		}
		if (!(stateTimer > 0f))
		{
			PerformCoreLogic();
		}
	}

	private void StateWinner()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			Impulse();
			stateTimer = 2f;
		}
		Flicker();
		if (postFlickerUpdate)
		{
			UpdateText(Color.green, Color.black, "WINNER");
			postFlickerUpdate = false;
			winnerSound.Play(base.transform.position);
		}
		if (!(stateTimer > 0f))
		{
			PerformCoreLogic();
		}
	}

	private void StateError()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			Impulse();
			stateTimer = 3f;
		}
		Flicker();
		if (postFlickerUpdate)
		{
			UpdateText(Color.yellow, Color.black, "ERROR");
			postFlickerUpdate = false;
			errorSound.Play(base.transform.position);
		}
		PerformCoreLogic();
	}

	private void StateLoser()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			Impulse();
			stateTimer = 2f;
		}
		Flicker();
		if (postFlickerUpdate)
		{
			UpdateText(Color.red, Color.black, "LOSER");
			postFlickerUpdate = false;
			loserSound.Play(base.transform.position);
		}
		if (!(stateTimer > 0f))
		{
			PerformCoreLogic();
		}
	}

	private void UpdateText(Color? _color = null, Color? _backgroundColor = null, string _displayText = null, int? _unitText = null)
	{
		if (_color.HasValue)
		{
			displayText.color = _color.Value;
		}
		if (_backgroundColor.HasValue)
		{
			displayBackgroundMaterial.color = _backgroundColor.Value;
		}
		if (_displayText != null)
		{
			displayText.text = _displayText;
		}
		if (_unitText.HasValue)
		{
			displayTextUnit.text = units[_unitText.Value];
		}
		else
		{
			displayTextUnit.text = "";
		}
	}

	private void Flicker()
	{
		if (flickerCount < totalFlickerCount)
		{
			flickerTimer += Time.deltaTime;
			if ((float)flickerCount * flickerInterval <= flickerTimer)
			{
				flickerCount++;
				int num = Mathf.RoundToInt(Mathf.Pow(UnityEngine.Random.value, 5f) * 1E+09f);
				displayText.text = num.ToString("N0").Replace(",", " ");
			}
		}
		else if (playLoop)
		{
			postFlickerUpdate = true;
			playLoop = false;
		}
	}

	private void PerformCoreLogic()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.PerSecond(5f, this))
		{
			if (!IsUpright())
			{
				UpdateState(State.Error);
			}
			else
			{
				WeighItems();
			}
		}
	}

	private bool IsUpright()
	{
		return base.transform.up.y >= 0.75f;
	}

	private void WeighItems()
	{
		Vector3 position = triggerCollider.transform.position;
		Vector3 size = (triggerCollider as BoxCollider).size;
		size.x *= Mathf.Abs(triggerCollider.transform.lossyScale.x);
		size.y *= Mathf.Abs(triggerCollider.transform.lossyScale.y);
		size.z *= Mathf.Abs(triggerCollider.transform.lossyScale.z);
		Collider[] array = Physics.OverlapBox(position, size / 2f, triggerCollider.transform.rotation, SemiFunc.LayerMaskGetPlayersAndPhysObjects(), QueryTriggerInteraction.Collide);
		bool flag = false;
		List<PlayerAvatar> list = new List<PlayerAvatar>();
		List<PhysGrabObject> list2 = new List<PhysGrabObject>();
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			PlayerAvatar playerAvatar = collider.GetComponentInParent<PlayerAvatar>();
			PlayerController componentInParent = collider.GetComponentInParent<PlayerController>();
			if ((bool)componentInParent)
			{
				playerAvatar = componentInParent.playerAvatarScript;
			}
			PlayerTumble componentInParent2 = collider.GetComponentInParent<PlayerTumble>();
			if ((bool)componentInParent2 && (bool)componentInParent2.playerAvatar)
			{
				playerAvatar = componentInParent2.playerAvatar;
			}
			if (!playerAvatar)
			{
				PlayerAvatarVisuals componentInParent3 = collider.GetComponentInParent<PlayerAvatarVisuals>();
				if ((bool)componentInParent3 && (bool)componentInParent3.playerAvatar)
				{
					playerAvatar = componentInParent3.playerAvatar;
				}
			}
			if ((bool)playerAvatar)
			{
				list.Add(playerAvatar);
				if (!players.Contains(playerAvatar))
				{
					players.Add(playerAvatar);
					flag = true;
				}
				continue;
			}
			PhysGrabObject componentInParent4 = collider.GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent4)
			{
				if (componentInParent4 == this.physGrabObject)
				{
					return;
				}
				list2.Add(componentInParent4);
				if (!physGrabObjectsLastMass.ContainsKey(componentInParent4))
				{
					physGrabObjectsLastMass.Add(componentInParent4, componentInParent4.rb.mass);
					flag = true;
				}
			}
		}
		for (int num = players.Count - 1; num >= 0; num--)
		{
			if (!list.Contains(players[num]))
			{
				players.RemoveAt(num);
				flag = true;
			}
		}
		foreach (PhysGrabObject item in physGrabObjectsLastMass.Keys.ToList())
		{
			if (!list2.Contains(item))
			{
				physGrabObjectsLastMass.Remove(item);
				flag = true;
			}
		}
		if (players.Count == 1 && physGrabObjectsLastMass.Count == 0)
		{
			PlayerAvatar playerAvatar2 = players[0];
			if (SessionManager.instance.crownedPlayerSteamID == playerAvatar2.steamID)
			{
				UpdateState(State.Winner);
			}
			else
			{
				UpdateState(State.Loser);
			}
		}
		else
		{
			if (stateTimer > 0f)
			{
				return;
			}
			if (players.Count >= 2)
			{
				UpdateState(State.Error);
				return;
			}
			if (physGrabObjectsLastMass.Count == 0)
			{
				UpdateState(State.Idle);
				return;
			}
			if (!flag)
			{
				for (int j = 0; j < list2.Count; j++)
				{
					PhysGrabObject physGrabObject = list2[j];
					float mass = physGrabObject.rb.mass;
					if (mass != physGrabObjectsLastMass[physGrabObject])
					{
						physGrabObjectsLastMass[physGrabObject] = mass;
						flag = true;
					}
				}
			}
			if ((currentState == State.Active) & flag)
			{
				stateImpulse = true;
				CalculateWeight();
			}
			else
			{
				UpdateState(State.Active);
			}
		}
	}

	private void CalculateWeight()
	{
		if (UnityEngine.Random.Range(0, 20) == 0)
		{
			SetRandomWeight();
			return;
		}
		float num = 0f;
		foreach (var (physGrabObject2, time) in physGrabObjectsLastMass)
		{
			num += weightCurve.Evaluate(time);
			float num3 = (float)new System.Random(physGrabObject2.GetInstanceID()).NextDouble() * 0.2f - 0.1f;
			num += num * num3;
		}
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("UpdateWeightRPC", RpcTarget.All, num, 0);
		}
		else
		{
			UpdateWeightRPC(num, 0);
		}
	}

	private void SetRandomWeight()
	{
		float num = Mathf.RoundToInt(Mathf.Pow(UnityEngine.Random.value, 5f) * 199999f);
		if (num < 1f)
		{
			num++;
		}
		int num2 = UnityEngine.Random.Range(1, units.Length);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("UpdateWeightRPC", RpcTarget.All, num, num2);
		}
		else
		{
			UpdateWeightRPC(num, num2);
		}
	}
}
