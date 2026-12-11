using UnityEngine;

public class AudioListenerFollow : MonoBehaviour
{
	public static AudioListenerFollow instance;

	public Transform TargetPositionTransform;

	public Transform TargetRotationTransform;

	internal LowPassTrigger lowPassTrigger;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		ReloadScene.ListenerHandoffIncoming(GetComponent<AudioListener>(), this);
	}

	private void Start()
	{
		TargetCameraTrySet();
	}

	private void TargetCameraTrySet()
	{
		if (!TargetPositionTransform || !TargetRotationTransform)
		{
			Camera main = Camera.main;
			if ((bool)main && main.gameObject.scene.handle == base.gameObject.scene.handle)
			{
				HandoffPoseSet(main);
			}
		}
	}

	internal void HandoffPoseSet(Camera _camera)
	{
		TargetPositionTransform = _camera.transform;
		TargetRotationTransform = _camera.transform;
		base.transform.SetPositionAndRotation(_camera.transform.position + _camera.transform.forward * _camera.nearClipPlane, _camera.transform.rotation);
	}

	private void Update()
	{
		if (!TargetPositionTransform || !TargetRotationTransform)
		{
			if (SemiFunc.PerSecond(10f, this))
			{
				TargetCameraTrySet();
			}
			if (!TargetPositionTransform || !TargetRotationTransform)
			{
				return;
			}
		}
		if ((bool)SpectateCamera.instance && SpectateCamera.instance.CheckState(SpectateCamera.State.Death))
		{
			base.transform.position = TargetPositionTransform.position;
		}
		else
		{
			float num = (((bool)AssetManager.instance && (bool)AssetManager.instance.mainCamera) ? AssetManager.instance.mainCamera.nearClipPlane : 0f);
			base.transform.position = TargetPositionTransform.position + TargetPositionTransform.forward * num;
		}
		if (!TargetRotationTransform)
		{
			return;
		}
		base.transform.rotation = TargetRotationTransform.rotation;
		if (!SemiFunc.PerSecond(15f, this))
		{
			return;
		}
		lowPassTrigger = null;
		Collider[] array = Physics.OverlapSphere(base.transform.position, 0.1f, LayerMask.GetMask("LowPassTrigger"), QueryTriggerInteraction.Collide);
		if (array.Length != 0)
		{
			lowPassTrigger = array[0].GetComponent<LowPassTrigger>();
			if (!lowPassTrigger)
			{
				lowPassTrigger = array[0].GetComponentInParent<LowPassTrigger>();
			}
		}
	}
}
