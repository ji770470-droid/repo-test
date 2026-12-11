using UnityEngine;
using UnityEngine.Rendering;

public class ObjectShadowDetail : MonoBehaviour
{
	private Renderer[] renderers;

	private ShadowCastingMode[] originalShadowCastingModes;

	private bool registered;

	private void Awake()
	{
		renderers = GetComponents<Renderer>();
		originalShadowCastingModes = new ShadowCastingMode[renderers.Length];
		for (int i = 0; i < renderers.Length; i++)
		{
			originalShadowCastingModes[i] = renderers[i].shadowCastingMode;
		}
	}

	private void Start()
	{
		if ((bool)LightManager.instance)
		{
			LightManager.instance.ObjectShadowDetailAdd(this);
			registered = true;
		}
	}

	private void OnDestroy()
	{
		if (registered && (bool)LightManager.instance)
		{
			LightManager.instance.ObjectShadowDetailRemove(this);
		}
	}

	public void SetShadowsOff(bool _shadowsOff)
	{
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer renderer = renderers[i];
			if ((bool)renderer && !(renderer is ParticleSystemRenderer))
			{
				renderer.shadowCastingMode = ((!_shadowsOff) ? originalShadowCastingModes[i] : ShadowCastingMode.Off);
			}
		}
	}
}
