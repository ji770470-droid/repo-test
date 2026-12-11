using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Networking;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

[ExecuteAlways]
public class SemiIconMaker : MonoBehaviour
{
	internal sealed class IconReadback
	{
		internal byte[] pixels;

		internal bool done;

		internal bool failed;

		internal int width;

		internal int height;

		internal Sprite CreateSprite(string _filePath, Action<byte[]> _writeCache = null)
		{
			if (failed || pixels == null)
			{
				return null;
			}
			Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true);
			Sprite sprite = null;
			try
			{
				texture2D.SetPixelData(pixels, 0);
				texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: false);
				byte[] _pixels = pixels;
				pixels = null;
				uint _width = (uint)width;
				uint _height = (uint)height;
				GraphicsFormat _format = texture2D.graphicsFormat;
				if (_writeCache != null || !string.IsNullOrEmpty(_filePath))
				{
					Task.Run(() =>
					{
						try
						{
							byte[] array = ImageConversion.EncodeArrayToPNG(_pixels, _format, _width, _height);
							if (_writeCache != null)
							{
								_writeCache(array);
								return;
							}
							Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
							string text = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
							try
							{
								File.WriteAllBytes(text, array);
								if (File.Exists(_filePath))
								{
									File.Replace(text, _filePath, null);
								}
								else
								{
									File.Move(text, _filePath);
								}
							}
							finally
							{
								if (File.Exists(text))
								{
									File.Delete(text);
								}
							}
						}
						catch (Exception ex2)
						{
							Debug.LogWarning("couldn't save the item icon cache... " + ex2.Message);
						}
					});
				}
				texture2D.Compress(highQuality: false);
				texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
				sprite = Sprite.Create(texture2D, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f));
				return sprite;
			}
			catch (Exception ex)
			{
				Debug.LogWarning("couldn't read the icon.. " + ex.Message);
				return null;
			}
			finally
			{
				if (!sprite)
				{
					UnityEngine.Object.Destroy(texture2D);
				}
			}
		}
	}

	[FormerlySerializedAs("camera")]
	public Camera iconCamera;

	public RenderTexture renderTexture;

	private RenderTexture renderTextureInstance;

	public bool iconCameraPlacementDone;

	public Color ambientLight = Color.white;

	private void OnEnable()
	{
		if ((bool)renderTexture)
		{
			renderTextureInstance = new RenderTexture(renderTexture.descriptor);
			renderTextureInstance.name = renderTexture.name + "_Instance";
			renderTextureInstance.Create();
			iconCamera.targetTexture = renderTextureInstance;
		}
	}

	private void OnDisable()
	{
		if ((bool)renderTextureInstance)
		{
			if ((bool)iconCamera)
			{
				iconCamera.targetTexture = null;
			}
			renderTextureInstance.Release();
			UnityEngine.Object.DestroyImmediate(renderTextureInstance);
		}
	}

	internal IconReadback CreateIconReadback()
	{
		if (!SystemInfo.supportsAsyncGPUReadback || !renderTexture || !iconCamera)
		{
			return null;
		}
		if (!SystemInfo.IsFormatSupported(renderTexture.graphicsFormat, GraphicsFormatUsage.ReadPixels))
		{
			return null;
		}
		Transform transform = IconParent();
		if (!transform)
		{
			return null;
		}
		RenderTexture _target = null;
		IconReadback _readback = new IconReadback
		{
			width = renderTexture.width,
			height = renderTexture.height
		};
		Vector3 position = transform.position;
		bool fog = RenderSettings.fog;
		Color color = RenderSettings.ambientLight;
		bool flag = false;
		try
		{
			_target = RenderTexture.GetTemporary(renderTexture.descriptor);
			if (!base.gameObject.activeSelf)
			{
				base.gameObject.SetActive(value: true);
			}
			RenderTexture targetTexture = iconCamera.targetTexture;
			try
			{
				transform.position = new Vector3(-1000f, -1000f, -1000f);
				RenderSettings.fog = false;
				RenderSettings.ambientLight = ambientLight;
				iconCamera.targetTexture = _target;
				iconCamera.Render();
			}
			finally
			{
				iconCamera.targetTexture = targetTexture;
				if ((bool)transform)
				{
					transform.position = position;
				}
				RenderSettings.fog = fog;
				RenderSettings.ambientLight = color;
			}
			AsyncGPUReadback.Request(_target, 0, TextureFormat.RGBA32, (AsyncGPUReadbackRequest _request) =>
			{
				try
				{
					_readback.failed = _request.hasError;
					if (!_readback.failed)
					{
						_readback.pixels = _request.GetData<byte>().ToArray();
					}
				}
				catch (Exception exception)
				{
					_readback.failed = true;
					Debug.LogException(exception);
				}
				finally
				{
					RenderTexture.ReleaseTemporary(_target);
					_readback.done = true;
				}
			});
			flag = true;
			return _readback;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("couldn't capture the icon in the background... " + ex.Message);
			return null;
		}
		finally
		{
			if (!flag && (bool)_target)
			{
				RenderTexture.ReleaseTemporary(_target);
			}
			base.gameObject.SetActive(value: false);
		}
	}

	private Transform IconParent()
	{
		return GetComponentInParent<ItemAttributes>()?.transform ?? GetComponentInParent<Cosmetic>()?.transform ?? GetComponentInParent<PlayerAvatarMenu>()?.transform ?? base.transform.parent;
	}

	internal async Task<Sprite> CreateIconAsync(string _filePath, Func<bool> _isCurrent, Action<byte[]> _writeCache = null)
	{
		if (!_isCurrent())
		{
			return null;
		}
		IconReadback _readback = CreateIconReadback();
		if (_readback != null)
		{
			double _deadline = Time.realtimeSinceStartupAsDouble + 5.0;
			while (!_readback.done && Time.realtimeSinceStartupAsDouble < _deadline)
			{
				await Task.Yield();
				if (!_isCurrent())
				{
					return null;
				}
			}
			if (_readback.done && !_readback.failed)
			{
				Sprite sprite = _readback.CreateSprite(_filePath, _writeCache);
				if ((bool)sprite)
				{
					return sprite;
				}
			}
		}
		if (!this || !_isCurrent())
		{
			return null;
		}
		return CreateIconFromRenderTexture(_filePath, _writeCache);
	}

	public static string BakedIconPath(string _category, string _key)
	{
		return "BakedIcons/" + _category + "/" + Hash128.Compute(_key).ToString() + ".png";
	}

	internal static async Task LoadBakedIcon(string _category, string _key, UnityEngine.Object _owner, Action<Sprite> _accept)
	{
		if (Application.isEditor || !_owner)
		{
			return;
		}
		string text = Application.streamingAssetsPath.TrimEnd('/') + "/" + BakedIconPath(_category, _key);
		if (!text.Contains("://"))
		{
			if (!File.Exists(text))
			{
				return;
			}
			text = new Uri(text).AbsoluteUri;
		}
		Texture2D _texture = null;
		Sprite _sprite = null;
		try
		{
			using UnityWebRequest _request = UnityWebRequestTexture.GetTexture(text, nonReadable: true);
			_request.timeout = 5;
			UnityWebRequestAsyncOperation _operation = _request.SendWebRequest();
			double _deadline = Time.realtimeSinceStartupAsDouble + 5.0;
			while (!_operation.isDone)
			{
				if (!_owner || Time.realtimeSinceStartupAsDouble >= _deadline)
				{
					_request.Abort();
					return;
				}
				await Task.Yield();
			}
			if (!_owner || _request.result != UnityWebRequest.Result.Success)
			{
				return;
			}
			_texture = DownloadHandlerTexture.GetContent(_request);
			if (!_texture)
			{
				return;
			}
			_texture.filterMode = ((!(_category == "Cosmetics")) ? FilterMode.Bilinear : FilterMode.Point);
			_sprite = Sprite.Create(_texture, new Rect(0f, 0f, _texture.width, _texture.height), new Vector2(0.5f, 0.5f));
			_accept(_sprite);
			_sprite = null;
			_texture = null;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("couldn't load the baked icon.... " + ex.Message);
		}
		finally
		{
			if ((bool)_sprite)
			{
				UnityEngine.Object.Destroy(_sprite);
			}
			if ((bool)_texture)
			{
				UnityEngine.Object.Destroy(_texture);
			}
		}
	}

	public Sprite CreateIconFromRenderTexture(string filePath, Action<byte[]> _writeCache = null)
	{
		Transform transform = IconParent();
		if (!renderTexture || !iconCamera || !transform)
		{
			return null;
		}
		Vector3 position = transform.position;
		bool fog = RenderSettings.fog;
		Color color = RenderSettings.ambientLight;
		RenderTexture active = RenderTexture.active;
		Texture2D texture2D = null;
		Sprite sprite = null;
		try
		{
			if (!base.gameObject.activeSelf)
			{
				base.gameObject.SetActive(value: true);
			}
			transform.position = new Vector3(-1000f, -1000f, -1000f);
			RenderSettings.fog = false;
			RenderSettings.ambientLight = ambientLight;
			iconCamera.Render();
			texture2D = new Texture2D(renderTextureInstance.width, renderTextureInstance.height);
			RenderTexture.active = renderTextureInstance;
			texture2D.ReadPixels(new Rect(0f, 0f, texture2D.width, texture2D.height), 0, 0);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: false);
			if (_writeCache != null || !string.IsNullOrEmpty(filePath))
			{
				byte[] _bytes = texture2D.EncodeToPNG();
				Task.Run(() =>
				{
					try
					{
						if (_writeCache != null)
						{
							_writeCache(_bytes);
						}
						else
						{
							Directory.CreateDirectory(Path.GetDirectoryName(filePath));
							File.WriteAllBytes(filePath, _bytes);
						}
					}
					catch (Exception ex)
					{
						Debug.LogWarning("couldn't save the icon cache... " + ex.Message);
					}
				});
			}
			texture2D.Compress(highQuality: false);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			sprite = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
			return sprite;
		}
		finally
		{
			RenderTexture.active = active;
			if ((bool)transform)
			{
				transform.position = position;
			}
			RenderSettings.fog = fog;
			RenderSettings.ambientLight = color;
			if (!sprite && (bool)texture2D)
			{
				UnityEngine.Object.Destroy(texture2D);
			}
			base.gameObject.SetActive(value: false);
		}
	}

	public void EditorIconGenerate()
	{
		if (SemiFunc.OnValidateCheck())
		{
			return;
		}
		if (!Application.isPlaying)
		{
			Debug.LogError("Icons can only be generated whilst play mode is active!");
			return;
		}
		Cosmetic componentInParent = GetComponentInParent<Cosmetic>();
		ItemAttributes componentInParent2 = GetComponentInParent<ItemAttributes>();
		PlayerAvatarMenu componentInParent3 = GetComponentInParent<PlayerAvatarMenu>();
		string text = "";
		string text2 = "";
		if ((bool)componentInParent)
		{
			text = componentInParent.gameObject.name.Replace("(Clone)", "");
			text2 = "Cosmetics";
		}
		else if ((bool)componentInParent2)
		{
			text = componentInParent2.gameObject.name.Replace("(Clone)", "");
			text2 = "Items";
		}
		else if ((bool)componentInParent3)
		{
			text = "-1";
			text2 = "CosmeticsPresetsEditor";
		}
		else
		{
			text = base.transform.parent.name.Replace("(Clone)", "");
			text2 = "Other";
		}
		if (string.IsNullOrEmpty(text2))
		{
			return;
		}
		string text3 = (Application.isEditor ? Path.Combine("Cache", "Editor") : "Cache");
		string text4 = Path.Combine(Application.persistentDataPath, text3, "Icons", text2, text.ToLowerInvariant() + ".png");
		GameObject gameObject = UnityEngine.Object.Instantiate(componentInParent?.gameObject ?? componentInParent2?.gameObject ?? componentInParent3?.gameObject ?? base.transform.parent.gameObject, Vector3.zero, Quaternion.identity);
		if ((bool)componentInParent)
		{
			Cosmetic component = gameObject.GetComponent<Cosmetic>();
			if ((bool)component)
			{
				component.iconCreation = true;
				component.cosmeticTypeAsset = MetaManager.instance.cosmeticTypeAssets[(int)component.type];
				if ((bool)component.cosmeticAsset && (bool)component.cosmeticAsset.defaultColor)
				{
					int albedoColor = Shader.PropertyToID("_AlbedoColor");
					int emissionColor = Shader.PropertyToID("_EmissionColor");
					int fresnelColor = Shader.PropertyToID("_FresnelColor");
					int num = MetaManager.instance.colors.IndexOf(component.cosmeticAsset.defaultColor);
					if (num != -1)
					{
						PlayerMaterial[] componentsInChildren = component.GetComponentsInChildren<PlayerMaterial>(includeInactive: true);
						foreach (PlayerMaterial obj in componentsInChildren)
						{
							obj.Setup();
							obj.ColorSet(albedoColor, emissionColor, fresnelColor, num);
						}
					}
				}
			}
		}
		SemiIconMaker componentInChildren = gameObject.GetComponentInChildren<SemiIconMaker>(includeInactive: true);
		if ((bool)componentInChildren)
		{
			Sprite sprite = componentInChildren.CreateIconFromRenderTexture(text4);
			if ((bool)sprite)
			{
				UnityEngine.Object.Destroy(sprite.texture);
				UnityEngine.Object.Destroy(sprite);
			}
			if (!string.IsNullOrEmpty(text4))
			{
				Debug.Log("Generated new icon for " + text + " and saved to " + text4);
			}
			else
			{
				Debug.Log("Generated new icon for " + text);
			}
		}
		UnityEngine.Object.Destroy(gameObject);
	}

	public void EditorIconFolder()
	{
		if (!SemiFunc.OnValidateCheck())
		{
			GetComponentInParent<Cosmetic>();
			ItemAttributes componentInParent = GetComponentInParent<ItemAttributes>();
			PlayerAvatarMenu componentInParent2 = GetComponentInParent<PlayerAvatarMenu>();
			string text = Path.Combine(Application.persistentDataPath, "Cache", "Editor", "Icons");
			if ((bool)componentInParent)
			{
				text = Path.Combine(text, "Items");
			}
			else if ((bool)componentInParent2)
			{
				text = Path.Combine(text, "CosmeticsPresets");
			}
			SemiFunc.OpenFile(text);
		}
	}
}
