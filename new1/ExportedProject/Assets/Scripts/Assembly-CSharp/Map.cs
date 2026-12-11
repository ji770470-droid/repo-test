using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

public class Map : MonoBehaviour
{
	private enum GenerationState
	{
		Waiting = 0,
		Building = 1,
		Settling = 2,
		Ready = 3,
		Cancelled = 4
	}

	private enum DisplayState
	{
		Gameplay = 0,
		Shop = 1,
		Offline = 2
	}

	[Serializable]
	public class RoomVolumeOutlineCustom
	{
		public Mesh mesh;

		public Mesh meshOutline;
	}

	public static Map Instance;

	private GenerationState generationState;

	private readonly Queue<Component> generationQueue = new Queue<Component>();

	private readonly HashSet<Component> generationPending = new HashSet<Component>();

	private static readonly ProfilerMarker generationProfilerMarker = new ProfilerMarker("Map.GenerateChunk");

	public bool Active;

	public bool ActivePrevious = true;

	public GameObject ActiveParent;

	public int PlayerLayer;

	[Space]
	public GameObject LayerPrefab;

	public GameObject ModulePrefab;

	public Transform OverLayerParent;

	[Space]
	public List<MapLayer> Layers = new List<MapLayer>();

	public List<MapModule> MapModules = new List<MapModule>();

	[Space]
	public GameObject EnemyObject;

	public GameObject CustomObject;

	public GameObject ValuableObject;

	[Space]
	public GameObject FloorObject1x1;

	public GameObject FloorObject1x1Diagonal;

	public GameObject FloorObject1x1Curve;

	public GameObject FloorObject1x1CurveInverted;

	[Space]
	public GameObject FloorObject1x05;

	public GameObject FloorObject1x05Diagonal;

	public GameObject FloorObject1x05Curve;

	public GameObject FloorObject1x05CurveInverted;

	[Space]
	public GameObject FloorObject1x025;

	public GameObject FloorObject1x025Diagonal;

	[Space]
	public GameObject RoomVolume;

	public GameObject RoomVolumeOutline;

	[Space]
	public GameObject FloorTruck;

	public GameObject WallTruck;

	[Space]
	public GameObject FloorUsed;

	public GameObject WallUsed;

	[Space]
	public GameObject FloorInactive;

	public GameObject WallInactive;

	[Space]
	public GameObject Wall1x1Object;

	public GameObject Wall1x1DiagonalObject;

	public GameObject Wall1x1CurveObject;

	public GameObject WallCustomObject;

	[Space]
	public GameObject Wall1x05Object;

	public GameObject Wall1x05DiagonalObject;

	public GameObject Wall1x05CurveObject;

	[Space]
	public GameObject Wall1x025Object;

	public GameObject Wall1x025DiagonalObject;

	[Space]
	public GameObject Door1x1Object;

	public GameObject Door1x05Object;

	public GameObject Door1x1DiagonalObject;

	public GameObject Door1x05DiagonalObject;

	public GameObject Door1x2Object;

	public GameObject Door1x1WizardObject;

	public GameObject Door1x1ArcticObject;

	public GameObject Door1x1MuseumObject;

	public GameObject Door1x1DesertObject;

	[Space]
	public GameObject DoorBlockedObject;

	public GameObject DoorBlockedWizardObject;

	public GameObject DoorBlockedArcticObject;

	public GameObject DoorDiagonalObject;

	[Space]
	public GameObject StairsObject;

	public GameObject StairsShortObject;

	public GameObject FloorStairsObject;

	[Space]
	public float Scale = 0.1f;

	private float LayerHeight = 4f;

	[Space]
	public Transform playerTransformSource;

	public Transform playerTransformTarget;

	[Space]
	public Transform PlayerGraphicTransform;

	public Transform DisabledTransform;

	internal bool debugActive;

	private DisplayState currentDisplayState;

	private bool displayStateStart = true;

	[Space]
	public List<RoomVolumeOutlineCustom> RoomVolumeOutlineCustoms;

	internal bool GenerationReady
	{
		get
		{
			if (generationState == GenerationState.Ready)
			{
				return generationPending.Count == 0;
			}
			return false;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		playerTransformSource = PlayerController.instance.transform;
		ActiveSet(active: false);
	}

	private void Update()
	{
		GenerationTick();
		DisplayStateLogic();
		if (Active != ActivePrevious)
		{
			if (!Active)
			{
				foreach (MapLayer layer in Layers)
				{
					layer.transform.position = layer.positionStart;
				}
			}
			ActivePrevious = Active;
		}
		if (!Active)
		{
			return;
		}
		foreach (MapLayer layer2 in Layers)
		{
			if (layer2.layer == PlayerLayer)
			{
				layer2.transform.localPosition = new Vector3(layer2.transform.localPosition.x, 0f, layer2.transform.localPosition.z);
			}
			else if (layer2.layer == PlayerLayer - 1)
			{
				layer2.transform.localPosition = new Vector3(layer2.transform.localPosition.x, GetLayerPosition(2).y, layer2.transform.localPosition.z);
			}
			else if (layer2.layer == PlayerLayer + 1)
			{
				layer2.transform.localPosition = new Vector3(layer2.transform.localPosition.x, GetLayerPosition(3).y, layer2.transform.localPosition.z);
			}
			else
			{
				layer2.transform.localPosition = new Vector3(layer2.transform.localPosition.x, -5f, layer2.transform.localPosition.z);
			}
		}
	}

	private void DisplayStateLogic()
	{
		DisplayState state = DisplayState.Gameplay;
		if (SemiFunc.RunIsShop())
		{
			state = DisplayState.Shop;
		}
		else if (SemiFunc.RunIsArena() || SemiFunc.RunIsLobby())
		{
			state = DisplayState.Offline;
		}
		DisplayStateSet(state);
		if (displayStateStart)
		{
			switch (currentDisplayState)
			{
			case DisplayState.Gameplay:
				PlayerGraphicTransform.gameObject.SetActive(value: true);
				DisabledTransform.gameObject.SetActive(value: false);
				break;
			case DisplayState.Shop:
			case DisplayState.Offline:
				PlayerGraphicTransform.gameObject.SetActive(value: false);
				DisabledTransform.gameObject.SetActive(value: true);
				break;
			}
			displayStateStart = false;
		}
	}

	private void DisplayStateSet(DisplayState _state)
	{
		if (currentDisplayState != _state)
		{
			currentDisplayState = _state;
			displayStateStart = true;
		}
	}

	public void ActiveSet(bool active)
	{
		Active = active;
		if (ActiveParent != null)
		{
			ActiveParent.SetActive(active);
		}
	}

	public void EnemyPositionSet(Transform transformTarget, Transform transformSource)
	{
	}

	public void AddEnemy(Enemy enemy)
	{
	}

	public void CustomPositionSet(Transform transformTarget, Transform transformSource)
	{
		transformTarget.position = transformSource.transform.position * Scale + OverLayerParent.position;
		transformTarget.localPosition = new Vector3(transformTarget.localPosition.x, 0f, transformTarget.localPosition.z);
		transformTarget.localRotation = Quaternion.Euler(0f, transformSource.rotation.eulerAngles.y, 0f);
	}

	public void AddCustom(MapCustom mapCustom, Sprite sprite, Color color)
	{
		if (!SemiFunc.RunIsShop() && !SemiFunc.RunIsArena() && !SemiFunc.RunIsLobby())
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(CustomObject, OverLayerParent.transform);
			gameObject.gameObject.name = mapCustom.gameObject.name;
			CustomPositionSet(gameObject.transform, mapCustom.transform);
			MapCustomEntity component = gameObject.GetComponent<MapCustomEntity>();
			component.Parent = mapCustom.transform;
			component.mapCustom = mapCustom;
			component.spriteRenderer.sprite = sprite;
			component.spriteRenderer.color = color;
			component.StartCoroutine(component.Logic());
			mapCustom.mapCustomEntity = component;
		}
	}

	internal void GenerationAdd(Component _source)
	{
		if (generationState != GenerationState.Cancelled && generationPending.Add(_source))
		{
			generationQueue.Enqueue(_source);
			if (generationState == GenerationState.Ready || generationState == GenerationState.Settling)
			{
				generationState = GenerationState.Building;
			}
		}
	}

	internal void GenerationRemove(Component _source)
	{
		generationPending.Remove(_source);
	}

	internal void GenerationStart()
	{
		if (generationState == GenerationState.Waiting)
		{
			generationState = GenerationState.Building;
		}
	}

	internal void GenerationCancel()
	{
		generationState = GenerationState.Cancelled;
		generationQueue.Clear();
		generationPending.Clear();
	}

	private void GenerationTick()
	{
		if (generationState == GenerationState.Settling)
		{
			generationState = GenerationState.Ready;
		}
		else
		{
			if (generationState != GenerationState.Building)
			{
				return;
			}
			if (generationQueue.Count != 0)
			{
				using (generationProfilerMarker.Auto())
				{
					double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
					while (generationQueue.Count > 0)
					{
						Component component = generationQueue.Dequeue();
						if (generationPending.Remove(component) && (bool)component)
						{
							try
							{
								if (component is DirtFinderMapFloor floor)
								{
									AddFloor(floor);
								}
								else if (component is DirtFinderMapWall wall)
								{
									AddWall(wall);
								}
							}
							catch (Exception exception)
							{
								Debug.LogException(exception, component);
							}
						}
						if (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble >= 0.002)
						{
							return;
						}
					}
					generationState = GenerationState.Settling;
					return;
				}
			}
			generationState = GenerationState.Ready;
		}
	}

	public void AddFloor(DirtFinderMapFloor floor)
	{
		if (SemiFunc.RunIsShop() || SemiFunc.RunIsArena() || SemiFunc.RunIsLobby())
		{
			return;
		}
		object original = floor.Type switch
		{
			DirtFinderMapFloor.FloorType.Floor_1x1_Diagonal => FloorObject1x1Diagonal, 
			DirtFinderMapFloor.FloorType.Floor_1x05 => FloorObject1x05, 
			DirtFinderMapFloor.FloorType.Floor_1x05_Diagonal => FloorObject1x05Diagonal, 
			DirtFinderMapFloor.FloorType.Floor_1x05_Curve => FloorObject1x05Curve, 
			DirtFinderMapFloor.FloorType.Floor_1x05_Curve_Inverted => FloorObject1x05CurveInverted, 
			DirtFinderMapFloor.FloorType.Floor_1x025 => FloorObject1x025, 
			DirtFinderMapFloor.FloorType.Floor_1x025_Diagonal => FloorObject1x025Diagonal, 
			DirtFinderMapFloor.FloorType.Truck_Floor => FloorTruck, 
			DirtFinderMapFloor.FloorType.Truck_Wall => WallTruck, 
			DirtFinderMapFloor.FloorType.Used_Floor => FloorUsed, 
			DirtFinderMapFloor.FloorType.Used_Wall => WallUsed, 
			DirtFinderMapFloor.FloorType.Inactive_Floor => FloorInactive, 
			DirtFinderMapFloor.FloorType.Inactive_Wall => WallInactive, 
			DirtFinderMapFloor.FloorType.Floor_1x1_Curve => FloorObject1x1Curve, 
			DirtFinderMapFloor.FloorType.Floor_1x1_Curve_Inverted => FloorObject1x1CurveInverted, 
			DirtFinderMapFloor.FloorType.Floor_Stairs => FloorStairsObject, 
			_ => FloorObject1x1, 
		};
		MapLayer layerParent = GetLayerParent(floor.transform.position.y);
		GameObject gameObject = UnityEngine.Object.Instantiate((GameObject)original, layerParent.transform);
		try
		{
			gameObject.gameObject.name = floor.gameObject.name;
			gameObject.transform.localScale = floor.transform.lossyScale;
			gameObject.transform.position = floor.transform.position * Scale + layerParent.transform.position + GetLayerPosition(layerParent.layer);
			gameObject.transform.rotation = floor.transform.rotation;
			MapObjectSetup(floor.gameObject, gameObject);
		}
		catch
		{
			UnityEngine.Object.Destroy(gameObject);
			throw;
		}
	}

	public void AddWall(DirtFinderMapWall wall)
	{
		if (SemiFunc.RunIsShop() || SemiFunc.RunIsArena() || SemiFunc.RunIsLobby())
		{
			return;
		}
		MapLayer layerParent = GetLayerParent(wall.transform.position.y);
		GameObject gameObject = UnityEngine.Object.Instantiate(wall.Type switch
		{
			DirtFinderMapWall.WallType.Wall_Custom => WallCustomObject, 
			DirtFinderMapWall.WallType.Door_1x1 => Door1x1Object, 
			DirtFinderMapWall.WallType.Door_1x2 => Door1x2Object, 
			DirtFinderMapWall.WallType.Door_Blocked => DoorBlockedObject, 
			DirtFinderMapWall.WallType.Door_Blocked_Wizard => DoorBlockedWizardObject, 
			DirtFinderMapWall.WallType.Door_Blocked_Arctic => DoorBlockedArcticObject, 
			DirtFinderMapWall.WallType.Stairs => StairsObject, 
			DirtFinderMapWall.WallType.Stairs_Short => StairsShortObject, 
			DirtFinderMapWall.WallType.Door_1x05 => Door1x05Object, 
			DirtFinderMapWall.WallType.Door_1x1_Diagonal => Door1x1DiagonalObject, 
			DirtFinderMapWall.WallType.Door_1x05_Diagonal => Door1x05DiagonalObject, 
			DirtFinderMapWall.WallType.Wall_1x05 => Wall1x05Object, 
			DirtFinderMapWall.WallType.Wall_1x025 => Wall1x025Object, 
			DirtFinderMapWall.WallType.Wall_1x05_Diagonal => Wall1x05DiagonalObject, 
			DirtFinderMapWall.WallType.Wall_1x025_Diagonal => Wall1x025DiagonalObject, 
			DirtFinderMapWall.WallType.Wall_1x1_Diagonal => Wall1x1DiagonalObject, 
			DirtFinderMapWall.WallType.Door_1x1_Wizard => Door1x1WizardObject, 
			DirtFinderMapWall.WallType.Door_1x1_Arctic => Door1x1ArcticObject, 
			DirtFinderMapWall.WallType.Wall_1x1_Curve => Wall1x1CurveObject, 
			DirtFinderMapWall.WallType.Wall_1x05_Curve => Wall1x05CurveObject, 
			DirtFinderMapWall.WallType.Door_1x1_Museum => Door1x1MuseumObject, 
			DirtFinderMapWall.WallType.Door_1x1_Desert => Door1x1DesertObject, 
			_ => Wall1x1Object, 
		}, layerParent.transform);
		try
		{
			gameObject.gameObject.name = wall.gameObject.name;
			gameObject.transform.position = wall.transform.position * Scale + layerParent.transform.position + GetLayerPosition(layerParent.layer);
			gameObject.transform.rotation = wall.transform.rotation;
			gameObject.transform.localScale = wall.transform.lossyScale;
			MapObjectSetup(wall.gameObject, gameObject);
		}
		catch
		{
			UnityEngine.Object.Destroy(gameObject);
			throw;
		}
	}

	public MapModule AddRoomVolume(GameObject _parent, Vector3 _position, Quaternion _rotation, Vector3 _scale, Module _module, Mesh _mesh = null)
	{
		MapLayer component = OverLayerParent.GetComponent<MapLayer>();
		GameObject gameObject = UnityEngine.Object.Instantiate(RoomVolume, component.transform);
		gameObject.gameObject.name = "Room Volume";
		gameObject.transform.position = _position * Scale + component.transform.position + GetLayerPosition(component.layer);
		gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, 0.1f, gameObject.transform.localPosition.z);
		gameObject.transform.rotation = _rotation;
		gameObject.transform.localScale = _scale;
		gameObject.transform.localScale = new Vector3(gameObject.transform.localScale.x, 0.1f, gameObject.transform.localScale.z);
		if ((bool)_mesh)
		{
			gameObject.transform.localScale = new Vector3(gameObject.transform.localScale.x, 0.025f, gameObject.transform.localScale.z);
			gameObject.transform.position = new Vector3(gameObject.transform.position.x, gameObject.transform.position.y - 0.0125f, gameObject.transform.position.z);
			gameObject.GetComponentInChildren<MeshFilter>().mesh = _mesh;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(RoomVolumeOutline, component.transform);
		gameObject2.transform.position = gameObject.transform.position;
		gameObject2.transform.rotation = gameObject.transform.rotation;
		if (!_mesh)
		{
			gameObject2.transform.localScale = new Vector3(gameObject.transform.localScale.x + 0.25f, gameObject.transform.localScale.y, gameObject.transform.localScale.z + 0.25f);
		}
		else
		{
			gameObject2.transform.localScale = new Vector3(gameObject.transform.localScale.x, gameObject.transform.localScale.y, gameObject.transform.localScale.z);
		}
		if ((bool)_mesh)
		{
			MeshFilter componentInChildren = gameObject2.GetComponentInChildren<MeshFilter>();
			foreach (RoomVolumeOutlineCustom roomVolumeOutlineCustom in RoomVolumeOutlineCustoms)
			{
				if (roomVolumeOutlineCustom.mesh == _mesh)
				{
					componentInChildren.mesh = roomVolumeOutlineCustom.meshOutline;
					break;
				}
			}
		}
		foreach (MapModule mapModule in MapModules)
		{
			if (mapModule.module == _module)
			{
				gameObject.transform.SetParent(mapModule.transform);
				gameObject2.transform.SetParent(mapModule.transform);
				return mapModule;
			}
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(ModulePrefab, component.transform);
		MapModule component2 = gameObject3.GetComponent<MapModule>();
		component2.module = _module;
		gameObject3.gameObject.name = _module.gameObject.name;
		gameObject3.transform.position = _module.transform.position * Scale + component.transform.position + GetLayerPosition(component.layer);
		MapModules.Add(component2);
		gameObject.transform.SetParent(gameObject3.transform);
		gameObject2.transform.SetParent(gameObject3.transform);
		return component2;
	}

	public void AddValuable(ValuableObject _valuable)
	{
		if (!SemiFunc.RunIsShop() && !SemiFunc.RunIsArena() && !SemiFunc.RunIsLobby())
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(ValuableObject, OverLayerParent.transform);
			gameObject.gameObject.name = _valuable.gameObject.name;
			gameObject.transform.position = _valuable.transform.position * Scale + OverLayerParent.position;
			gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, 0f, gameObject.transform.localPosition.z);
			MapValuable component = gameObject.GetComponent<MapValuable>();
			component.target = _valuable;
			if (_valuable.volumeType <= ValuableVolume.Type.Medium)
			{
				component.spriteRenderer.sprite = component.spriteSmall;
			}
			else
			{
				component.spriteRenderer.sprite = component.spriteBig;
			}
		}
	}

	public GameObject AddDoor(DirtFinderMapDoor door, GameObject doorPrefab)
	{
		if (SemiFunc.RunIsShop() || SemiFunc.RunIsArena() || SemiFunc.RunIsLobby())
		{
			return null;
		}
		MapLayer layerParent = GetLayerParent(door.transform.position.y);
		GameObject gameObject = UnityEngine.Object.Instantiate(doorPrefab, layerParent.transform);
		gameObject.gameObject.name = door.gameObject.name;
		door.Target = gameObject.transform;
		DirtFinderMapDoorTarget component = gameObject.GetComponent<DirtFinderMapDoorTarget>();
		component.Target = door.transform;
		component.Layer = layerParent;
		DoorUpdate(component.HingeTransform, door.transform, layerParent);
		return gameObject;
	}

	public void DoorUpdate(Transform transformTarget, Transform transformSource, MapLayer _layer)
	{
		transformTarget.position = transformSource.transform.position * Scale + _layer.transform.position + GetLayerPosition(_layer.layer);
		transformTarget.rotation = transformSource.rotation;
	}

	public MapLayer GetLayerParent(float _positionY)
	{
		int num = Mathf.FloorToInt((_positionY + 0.1f) / LayerHeight);
		foreach (MapLayer layer in Layers)
		{
			if (layer.layer == num)
			{
				return layer;
			}
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(LayerPrefab, base.transform);
		MapLayer component = gameObject.GetComponent<MapLayer>();
		component.layer = num;
		Layers.Add(component);
		gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, LayerHeight * Scale * (float)num, gameObject.transform.localPosition.z);
		gameObject.name = "Layer " + num;
		Layers = Layers.OrderBy((MapLayer x) => x.layer).ToList();
		Layers.Reverse();
		OverLayerParent.SetSiblingIndex(0);
		int num2 = 1;
		foreach (MapLayer layer2 in Layers)
		{
			layer2.transform.SetSiblingIndex(num2);
			num2++;
		}
		return component;
	}

	public Vector3 GetLayerPosition(int _layerIndex)
	{
		return new Vector3(0f, (0f - LayerHeight * Scale) * (float)_layerIndex, 0f);
	}

	private void MapObjectSetup(GameObject _parent, GameObject _object)
	{
		MapObject component = _object.GetComponent<MapObject>();
		if (!component)
		{
			Debug.LogError("Map Object missing component!", _object);
			return;
		}
		component.parent = _parent.transform;
		DirtFinderMapFloor component2 = _parent.GetComponent<DirtFinderMapFloor>();
		if ((bool)component2)
		{
			component2.MapObject = component;
		}
	}
}
