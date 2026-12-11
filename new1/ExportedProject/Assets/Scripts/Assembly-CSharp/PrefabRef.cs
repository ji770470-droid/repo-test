using System;
using System.IO;
using UnityEngine;

[Serializable]
public class PrefabRef<T> where T : UnityEngine.Object
{
	[SerializeField]
	private string prefabName;

	[SerializeField]
	private string resourcePath;

	[SerializeField]
	private AssetBundle bundle;

	[SerializeField]
	private bool cachedFinalized = true;

	public string PrefabName => prefabName;

	public string ResourcePath
	{
		get
		{
			if (!bundle)
			{
				return resourcePath;
			}
			return "AssetBundles/" + bundle.name + "/" + resourcePath;
		}
	}

	public AssetBundle Bundle => bundle;

	public bool IsFinalized => cachedFinalized;

	public T Prefab
	{
		get
		{
			if (string.IsNullOrEmpty(resourcePath))
			{
				return null;
			}
			string key = ((!bundle) ? resourcePath : ResourcePath);
			if (RunManager.instance.singleplayerPool.TryGetValue(key, out var value))
			{
				return value as T;
			}
			if (RunManager.instance.multiplayerPool.ResourceCache.TryGetValue(key, out var value2))
			{
				return value2 as T;
			}
			T val = ((!bundle) ? Resources.Load<T>(resourcePath) : bundle.LoadAsset<T>(resourcePath));
			if (val == null)
			{
				if ((bool)bundle)
				{
					Debug.LogError("PrefabRef failed to load \"" + resourcePath + "\" as " + typeof(T).Name + " from \"" + bundle.name + "\" asset bundle.");
				}
				else
				{
					Debug.LogError("PrefabRef failed to load \"" + resourcePath + "\" as " + typeof(T).Name + ". Make sure it's in a \"Resources\" folder.");
				}
				return null;
			}
			RunManager.instance.singleplayerPool.Add(key, val);
			return val;
		}
	}

	public bool IsValid()
	{
		return !string.IsNullOrEmpty(resourcePath);
	}

	public void SetPrefab(T _prefab, string _resourcePath = null)
	{
		if (_prefab != null)
		{
			prefabName = _prefab.name;
			resourcePath = _resourcePath;
		}
		else
		{
			prefabName = null;
			resourcePath = null;
		}
	}

	public void SetPrefab(AssetBundle _bundle, string _resourcePath = null)
	{
		bundle = _bundle;
		if (bundle != null)
		{
			prefabName = Path.GetFileNameWithoutExtension(_resourcePath);
			resourcePath = _resourcePath;
		}
		else
		{
			prefabName = null;
			resourcePath = null;
		}
	}
}
[Serializable]
public class PrefabRef : PrefabRef<GameObject>
{
}
