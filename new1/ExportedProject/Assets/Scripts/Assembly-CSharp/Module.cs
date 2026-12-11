using System;
using Photon.Pun;
using UnityEngine;

public class Module : MonoBehaviour
{
	public enum Type
	{
		Normal = 0,
		Passage = 1,
		DeadEnd = 2,
		Extraction = 3,
		Special = 4,
		Mega = 5,
		StartRoom = 6
	}

	public enum Status
	{
		WIP = 0,
		Finalized = 1
	}

	public Status status;

	public SemiFunc.User moduleOwner;

	[Space]
	public Type type;

	[Space(20f)]
	private PhotonView photonView;

	private Color colorPositive = Color.green;

	private Color colorNegative = new Color(1f, 0.74f, 0.61f);

	public bool wallsInside;

	[Space]
	public bool wallsMap;

	public bool levelPointsEntrance;

	[Space]
	public bool levelPointsWaypoints;

	[Space]
	public bool levelPointsRoomVolume;

	[Space]
	public bool levelPointsNavmesh;

	[Space]
	public bool levelPointsConnected;

	public bool lightsMax;

	[Space]
	public bool lightsPrefab;

	public bool roomVolumeDoors;

	[Space]
	public bool roomVolumeHeight;

	[Space]
	public bool roomVolumeSpace;

	public bool navmeshConnected;

	[Space]
	public bool navmeshPitfalls;

	public bool valuablesAllTypes;

	[Space]
	public bool valuablesMaxed;

	[Space]
	public bool valuablesSwitch;

	[Space]
	public bool valuablesSwitchNavmesh;

	[Space]
	public bool valuablesTest;

	public bool ModulePropSwitchSetup;

	[Space]
	public bool ModulePropSwitchNavmesh;

	internal bool ConnectingTop;

	internal bool ConnectingTopRight;

	internal bool ConnectingTopLeft;

	internal bool ConnectingRight;

	internal bool ConnectingRightTop;

	internal bool ConnectingRightBot;

	internal bool ConnectingBottom;

	internal bool ConnectingBottomRight;

	internal bool ConnectingBottomLeft;

	internal bool ConnectingLeft;

	internal bool ConnectingLeftTop;

	internal bool ConnectingLeftBot;

	[Space]
	internal bool SetupDone;

	internal bool First;

	[Space]
	internal int GridX;

	internal int GridY;

	public bool Explored;

	internal bool StartRoom;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		photonView.ObservedComponents.Clear();
	}

	private void Start()
	{
		if ((bool)GetComponent<StartRoom>())
		{
			StartRoom = true;
		}
		else
		{
			base.transform.parent = LevelGenerator.Instance.LevelParent.transform;
		}
	}

	internal Color GetStatusColor()
	{
		return status switch
		{
			Status.WIP => new Color32(byte.MaxValue, 16, 0, byte.MaxValue), 
			Status.Finalized => new Color32(0, byte.MaxValue, 2, byte.MaxValue), 
			_ => Color.white, 
		};
	}

	private void OnDrawGizmos()
	{
		float num = LevelGenerator.TileSize;
		if (type == Type.Mega)
		{
			num *= 2f;
		}
		float num2 = LevelGenerator.ModuleWidth * num;
		_ = LevelGenerator.ModuleHeight;
		Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
		Gizmos.matrix = base.transform.localToWorldMatrix;
		if (type == Type.StartRoom)
		{
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, 0f), new Vector3(num2 / 2f, 0f, 0f), 2f);
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, 0f), new Vector3((0f - num2) / 2f, 0f, (0f - num2) / 2f), 2f);
			SemiFunc.DrawLine(new Vector3(num2 / 2f, 0f, 0f), new Vector3(num2 / 2f, 0f, (0f - num2) / 2f), 2f);
		}
		else
		{
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, (0f - num2) / 2f), new Vector3(num2 / 2f, 0f, (0f - num2) / 2f), 2f);
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, num2 / 2f), new Vector3(num2 / 2f, 0f, num2 / 2f), 2f);
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, num2 / 2f), new Vector3((0f - num2) / 2f, 0f, (0f - num2) / 2f), 2f);
			SemiFunc.DrawLine(new Vector3(num2 / 2f, 0f, num2 / 2f), new Vector3(num2 / 2f, 0f, (0f - num2) / 2f), 2f);
		}
		Gizmos.color = new Color(1f, 1f, 1f, 0.75f);
		if (type == Type.StartRoom)
		{
			SemiFunc.DrawLine(new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), 4f);
			return;
		}
		if (type == Type.Mega)
		{
			SemiFunc.DrawLine(new Vector3(num2 * 0.25f + 1f, 0f, num2 / 2f), new Vector3(num2 * 0.25f - 1f, 0f, num2 / 2f), 4f);
			SemiFunc.DrawLine(new Vector3((0f - num2) * 0.25f + 1f, 0f, num2 / 2f), new Vector3((0f - num2) * 0.25f - 1f, 0f, num2 / 2f), 4f);
			SemiFunc.DrawLine(new Vector3(num2 * 0.25f + 1f, 0f, (0f - num2) / 2f), new Vector3(num2 * 0.25f - 1f, 0f, (0f - num2) / 2f), 4f);
			SemiFunc.DrawLine(new Vector3((0f - num2) * 0.25f + 1f, 0f, (0f - num2) / 2f), new Vector3((0f - num2) * 0.25f - 1f, 0f, (0f - num2) / 2f), 4f);
			SemiFunc.DrawLine(new Vector3(num2 / 2f, 0f, num2 * 0.25f + 1f), new Vector3(num2 / 2f, 0f, num2 * 0.25f - 1f), 4f);
			SemiFunc.DrawLine(new Vector3(num2 / 2f, 0f, (0f - num2) * 0.25f + 1f), new Vector3(num2 / 2f, 0f, (0f - num2) * 0.25f - 1f), 4f);
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, num2 * 0.25f + 1f), new Vector3((0f - num2) / 2f, 0f, num2 * 0.25f - 1f), 4f);
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, (0f - num2) * 0.25f + 1f), new Vector3((0f - num2) / 2f, 0f, (0f - num2) * 0.25f - 1f), 4f);
			return;
		}
		if (type != Type.DeadEnd && type != Type.Extraction)
		{
			SemiFunc.DrawLine(new Vector3(1f, 0f, num2 / 2f), new Vector3(-1f, 0f, num2 / 2f), 4f);
		}
		SemiFunc.DrawLine(new Vector3(1f, 0f, (0f - num2) / 2f), new Vector3(-1f, 0f, (0f - num2) / 2f), 4f);
		if (type != Type.Passage && type != Type.DeadEnd && type != Type.Extraction)
		{
			SemiFunc.DrawLine(new Vector3(num2 / 2f, 0f, 1f), new Vector3(num2 / 2f, 0f, -1f), 4f);
		}
		if (type != Type.Passage && type != Type.DeadEnd && type != Type.Extraction)
		{
			SemiFunc.DrawLine(new Vector3((0f - num2) / 2f, 0f, 1f), new Vector3((0f - num2) / 2f, 0f, -1f), 4f);
		}
	}

	private void ResetChecklist()
	{
		wallsInside = false;
		wallsMap = false;
		levelPointsEntrance = false;
		levelPointsWaypoints = false;
		levelPointsRoomVolume = false;
		levelPointsNavmesh = false;
		levelPointsConnected = false;
		lightsMax = false;
		lightsPrefab = false;
		roomVolumeDoors = false;
		roomVolumeHeight = false;
		roomVolumeSpace = false;
		navmeshConnected = false;
		navmeshPitfalls = false;
		valuablesAllTypes = false;
		valuablesMaxed = false;
		valuablesSwitch = false;
		valuablesSwitchNavmesh = false;
		valuablesTest = false;
		ModulePropSwitchSetup = false;
		ModulePropSwitchNavmesh = false;
	}

	private void SetAllChecklist()
	{
		wallsInside = true;
		wallsMap = true;
		levelPointsEntrance = true;
		levelPointsWaypoints = true;
		levelPointsRoomVolume = true;
		levelPointsNavmesh = true;
		levelPointsConnected = true;
		lightsMax = true;
		lightsPrefab = true;
		roomVolumeDoors = true;
		roomVolumeHeight = true;
		roomVolumeSpace = true;
		navmeshConnected = true;
		navmeshPitfalls = true;
		valuablesAllTypes = true;
		valuablesMaxed = true;
		valuablesSwitch = true;
		valuablesSwitchNavmesh = true;
		valuablesTest = true;
		ModulePropSwitchSetup = true;
		ModulePropSwitchNavmesh = true;
	}

	public void ModuleConnectionSet(bool _top, bool _bottom, bool _right, bool _left, bool _first)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ModuleConnectionSetRPC", RpcTarget.All, _top, _bottom, _right, _left, _first);
		}
		else
		{
			ModuleConnectionSetRPC(_top, _bottom, _right, _left, _first);
		}
	}

	[PunRPC]
	private void ModuleConnectionSetRPC(bool _top, bool _bottom, bool _right, bool _left, bool _first, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ConnectingTop = _top;
			ConnectingBottom = _bottom;
			ConnectingRight = _right;
			ConnectingLeft = _left;
			First = _first;
			ConnectionSetup();
		}
	}

	public void ModuleConnectionSetMega(bool _topRight, bool _topLeft, bool _rightTop, bool _rightBot, bool _botRight, bool _botLeft, bool _leftTop, bool _leftBot, bool _first)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ModuleConnectionSetMegaRPC", RpcTarget.All, _topRight, _topLeft, _rightTop, _rightBot, _botRight, _botLeft, _leftTop, _leftBot, _first);
		}
		else
		{
			ModuleConnectionSetMegaRPC(_topRight, _topLeft, _rightTop, _rightBot, _botRight, _botLeft, _leftTop, _leftBot, _first);
		}
	}

	[PunRPC]
	private void ModuleConnectionSetMegaRPC(bool _topRight, bool _topLeft, bool _rightTop, bool _rightBot, bool _botRight, bool _botLeft, bool _leftTop, bool _leftBot, bool _first, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ConnectingTopRight = _topRight;
			ConnectingTopLeft = _topLeft;
			ConnectingRightTop = _rightTop;
			ConnectingRightBot = _rightBot;
			ConnectingBottomRight = _botRight;
			ConnectingBottomLeft = _botLeft;
			ConnectingLeftTop = _leftTop;
			ConnectingLeftBot = _leftBot;
			First = _first;
			ConnectionSetup();
		}
	}

	private void ConnectionSetup()
	{
		SetupDone = true;
		ModulePropSwitch[] componentsInChildren = GetComponentsInChildren<ModulePropSwitch>();
		foreach (ModulePropSwitch modulePropSwitch in componentsInChildren)
		{
			modulePropSwitch.Module = this;
			try
			{
				modulePropSwitch.Setup();
			}
			catch (Exception exception)
			{
				Debug.LogError("prop switch " + modulePropSwitch.name + " in module " + SemiFunc.ModuleNameGet(base.transform) + " broke during setup... the exception below shows where... the module still counts as loaded", modulePropSwitch);
				Debug.LogException(exception, modulePropSwitch);
			}
		}
		LevelGenerator.Instance.ModulesSpawned++;
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		CustomConnectionObject[] componentsInChildren2 = GetComponentsInChildren<CustomConnectionObject>();
		foreach (CustomConnectionObject customConnectionObject in componentsInChildren2)
		{
			if (customConnectionObject.gameObject.activeInHierarchy)
			{
				customConnectionObject.Setup();
			}
		}
	}
}
