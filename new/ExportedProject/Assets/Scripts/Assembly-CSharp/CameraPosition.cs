using UnityEngine;

public class CameraPosition : MonoBehaviour
{
	public static CameraPosition instance;

	public Transform playerTransform;

	public Vector3 playerOffset;

	public CameraTarget camController;

	public float positionSmooth = 2f;

	private float overrideSpeed;

	private float overrideSpeedTimer;

	private float tumbleSetTimer;

	internal bool overridePositionActive;

	private float overridePositionTimer;

	private Vector3 overridePositionTarget;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private Vector3 PlayerPositionGet()
	{
		PlayerAvatar playerAvatar = PlayerAvatar.instance;
		if (!ArenaRace.instance || !playerAvatar || !playerAvatar.isTumbling || !playerAvatar.tumble || !ItemVehicle.GetVehicleForPlayer(playerAvatar))
		{
			return playerTransform.localPosition;
		}
		Vector3 vector = playerAvatar.tumble.transform.position + Vector3.down * 0.3f;
		if (!playerTransform.parent)
		{
			return vector;
		}
		return playerTransform.parent.InverseTransformPoint(vector);
	}

	private void Update()
	{
		Vector3 vector = PlayerPositionGet() + playerOffset;
		float num = positionSmooth;
		if (tumbleSetTimer > 0f)
		{
			num *= 0.5f;
			tumbleSetTimer -= Time.deltaTime;
		}
		if (overrideSpeedTimer > 0f)
		{
			overrideSpeedTimer -= Time.deltaTime;
			num = overrideSpeed;
		}
		if (overridePositionTimer > 0f)
		{
			overridePositionTimer -= Time.deltaTime;
			base.transform.position = overridePositionTarget;
			return;
		}
		if (overridePositionActive)
		{
			PositionOverrideToggled(vector, _state: false);
		}
		if (SemiFunc.MenuLevel() && (bool)CameraNoPlayerTarget.instance)
		{
			vector = CameraNoPlayerTarget.instance.transform.position;
		}
		base.transform.localPosition = Vector3.Slerp(base.transform.localPosition, vector, num * Time.deltaTime);
		base.transform.localRotation = Quaternion.Slerp(base.transform.localRotation, Quaternion.identity, num * Time.deltaTime);
		if (SemiFunc.MenuLevel())
		{
			base.transform.localPosition = vector;
		}
	}

	public void TumbleSet()
	{
		tumbleSetTimer = 0.5f;
	}

	private void CameraPositionTransitionStart(Vector3 _position)
	{
		if ((bool)PlayerAvatar.instance && (bool)PlayerAvatar.instance.localCamera)
		{
			PlayerAvatar.instance.localCamera.CameraPositionTransitionStart(_position);
		}
	}

	public void OverridePosition(Vector3 _position, float _time = 0.1f)
	{
		if (_time <= 0f)
		{
			overridePositionTimer = _time;
			PositionOverrideToggled(playerTransform.localPosition + playerOffset, _state: false);
			return;
		}
		bool num = Vector3.Distance(_position, base.transform.position) > 5f;
		bool flag = overridePositionActive;
		if (!overridePositionActive)
		{
			PositionOverrideToggled(_position, _state: true);
		}
		if (num)
		{
			if (flag)
			{
				CameraPositionTransitionStart(_position);
			}
			PlayerController.instance.playerAvatarScript.localCamera.Teleported();
			AudioManager.instance.RestartAudioLoopDistances();
			LevelGenerator.Instance.RestartParticleDistances();
		}
		overridePositionTarget = _position;
		overridePositionTimer = _time;
		overridePositionActive = true;
	}

	public void PositionOverrideToggled(Vector3 _position, bool _state)
	{
		if (_state)
		{
			if (Vector3.Distance(_position, base.transform.position) > 5f)
			{
				CameraPositionTransitionStart(_position);
			}
			SemiFunc.LightManagerSetCullTargetTransform(base.transform);
			if ((bool)PlayerAvatar.instance)
			{
				PlayerAvatar.instance.physGrabber?.SetThirdPerson(_state: true);
				PlayerAvatar.instance.flashlightController?.SetThirdPerson(_state: true);
			}
			base.transform.position = _position;
			return;
		}
		if ((bool)PlayerAvatar.instance)
		{
			SemiFunc.LightManagerSetCullTargetTransform(PlayerAvatar.instance.transform);
		}
		bool num = Vector3.Distance(_position, base.transform.position) > 5f;
		if (num)
		{
			CameraPositionTransitionStart(_position);
		}
		base.transform.position = _position;
		if (num)
		{
			PlayerController.instance.playerAvatarScript.localCamera.Teleported();
			AudioManager.instance.RestartAudioLoopDistances();
			LevelGenerator.Instance.RestartParticleDistances();
		}
		overridePositionActive = false;
		if ((bool)PlayerAvatar.instance)
		{
			PlayerAvatar.instance.physGrabber?.SetThirdPerson(_state: false);
			PlayerAvatar.instance.flashlightController?.SetThirdPerson(_state: false);
		}
	}

	public void OverrideSpeed(float _speed, float _time = 0.1f)
	{
		overrideSpeed = _speed;
		overrideSpeedTimer = _time;
	}
}
