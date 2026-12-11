using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MultiplayerPool : IPunPrefabPool
{
	public readonly Dictionary<string, GameObject> ResourceCache = new Dictionary<string, GameObject>();

	private readonly Dictionary<string, Stack<GameObject>> spareInstances = new Dictionary<string, Stack<GameObject>>();

	private readonly List<KeyValuePair<string, AsyncInstantiateOperation<GameObject>>> spareOperations = new List<KeyValuePair<string, AsyncInstantiateOperation<GameObject>>>();

	private readonly HashSet<string> sparePrefabs = new HashSet<string>();

	private GameObject spareHolder;

	public GameObject Instantiate(string prefabId, Vector3 position, Quaternion rotation)
	{
		if ((bool)LevelGenerator.Instance && LevelGenerator.Instance.GenerationStopped)
		{
			return null;
		}
		try
		{
			GameObject gameObject = SpareTake(prefabId, position, rotation);
			if ((bool)gameObject)
			{
				return gameObject;
			}
		}
		catch (Exception exception)
		{
			if (!LevelGenerator.Instance)
			{
				throw;
			}
			LevelGenerator.Instance.GenerationFailed(exception);
			return null;
		}
		return InstantiateNew(prefabId, position, rotation);
	}

	public void SparesReserve(IEnumerable<string> _prefabIds)
	{
		foreach (string _prefabId in _prefabIds)
		{
			if (!string.IsNullOrEmpty(_prefabId))
			{
				sparePrefabs.Add(_prefabId);
			}
		}
	}

	public void SpareAddAsync(string prefabId, Transform sceneAnchor)
	{
		if (!ResourceCache.TryGetValue(prefabId, out var value) || !value)
		{
			throw new InvalidOperationException("missing prefab for module copy... " + prefabId);
		}
		sparePrefabs.Add(prefabId);
		if (!spareHolder)
		{
			spareHolder = new GameObject("spare modules");
			spareHolder.SetActive(value: false);
			if ((bool)sceneAnchor)
			{
				SceneManager.MoveGameObjectToScene(spareHolder, sceneAnchor.gameObject.scene);
			}
		}
		AsyncInstantiateOperation<GameObject> value2 = UnityEngine.Object.InstantiateAsync(value, spareHolder.transform);
		spareOperations.Add(new KeyValuePair<string, AsyncInstantiateOperation<GameObject>>(prefabId, value2));
	}

	public bool SparesPending()
	{
		SparesCollect();
		return spareOperations.Count > 0;
	}

	private void SparesCollect()
	{
		for (int num = spareOperations.Count - 1; num >= 0; num--)
		{
			AsyncInstantiateOperation<GameObject> value = spareOperations[num].Value;
			if (value.isDone)
			{
				string key = spareOperations[num].Key;
				spareOperations.RemoveAt(num);
				if (value.Result == null || value.Result.Length != 1 || !value.Result[0])
				{
					throw new InvalidOperationException("module copy did not finish correctly... " + key);
				}
				if (!spareInstances.TryGetValue(key, out var value2))
				{
					value2 = new Stack<GameObject>();
					spareInstances.Add(key, value2);
				}
				value2.Push(value.Result[0]);
			}
		}
	}

	public GameObject SpareTake(string prefabId, Vector3 position, Quaternion rotation)
	{
		SparesCollect();
		if (spareInstances.TryGetValue(prefabId, out var value))
		{
			while (value.Count > 0)
			{
				GameObject gameObject = value.Pop();
				if ((bool)gameObject)
				{
					gameObject.SetActive(value: false);
					gameObject.transform.SetParent(null, worldPositionStays: false);
					gameObject.transform.SetPositionAndRotation(position, rotation);
					return gameObject;
				}
			}
		}
		if (sparePrefabs.Contains(prefabId))
		{
			throw new InvalidOperationException("module copy is not ready... " + prefabId);
		}
		return null;
	}

	public void SpareClear()
	{
		foreach (KeyValuePair<string, AsyncInstantiateOperation<GameObject>> spareOperation in spareOperations)
		{
			if (!spareOperation.Value.isDone)
			{
				spareOperation.Value.Cancel();
			}
		}
		spareOperations.Clear();
		foreach (Stack<GameObject> value in spareInstances.Values)
		{
			foreach (GameObject item in value)
			{
				if ((bool)item)
				{
					UnityEngine.Object.Destroy(item);
				}
			}
		}
		spareInstances.Clear();
		sparePrefabs.Clear();
		if ((bool)spareHolder)
		{
			UnityEngine.Object.Destroy(spareHolder);
		}
		spareHolder = null;
	}

	private GameObject InstantiateNew(string prefabId, Vector3 position, Quaternion rotation)
	{
		GameObject value = null;
		if (!ResourceCache.TryGetValue(prefabId, out value))
		{
			if (prefabId.StartsWith("AssetBundles/") && prefabId.Split('/').Length >= 3)
			{
				string[] array = prefabId.Split('/');
				string bundleName = array[1];
				string text = string.Join("/", array, 2, array.Length - 2);
				AssetBundle assetBundle = AssetBundle.GetAllLoadedAssetBundles().FirstOrDefault((AssetBundle x) => x.name == bundleName);
				if (assetBundle == null)
				{
					Debug.LogError("MultiplayerPool failed to find asset bundle \"" + bundleName + "\".");
					InstantiateFailed(prefabId);
					return null;
				}
				value = assetBundle.LoadAsset<GameObject>(text);
				if (value == null)
				{
					Debug.LogError("MultiplayerPool failed to load \"" + text + "\" from asset bundle \"" + assetBundle.name + "\".");
					InstantiateFailed(prefabId);
					return null;
				}
				ResourceCache.Add(prefabId, value);
			}
			else
			{
				value = Resources.Load<GameObject>(prefabId);
				if (value == null)
				{
					Debug.LogError("MultiplayerPool failed to load \"" + prefabId + "\". Make sure it's in a \"Resources\" folder.");
					InstantiateFailed(prefabId);
					return null;
				}
				ResourceCache.Add(prefabId, value);
			}
		}
		if (!value)
		{
			InstantiateFailed(prefabId);
			return null;
		}
		bool activeSelf = value.activeSelf;
		if (activeSelf)
		{
			value.SetActive(value: false);
		}
		GameObject result = UnityEngine.Object.Instantiate(value, position, rotation);
		if (activeSelf)
		{
			value.SetActive(value: true);
		}
		return result;
	}

	private void InstantiateFailed(string prefabId)
	{
		if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient() && (bool)LevelGenerator.Instance && !LevelGenerator.Instance.Generated)
		{
			LevelGenerator.Instance.GenerationFailed(new InvalidOperationException("missing prefab " + prefabId + " on this client... put it in a Resources folder or load its asset bundle... this player gets sent back to the menu"));
		}
	}

	public void Destroy(GameObject gameObject)
	{
		UnityEngine.Object.Destroy(gameObject);
	}
}
