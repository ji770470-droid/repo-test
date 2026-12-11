using Photon.Pun;
using UnityEngine;

public class PlayerLocalCamera : MonoBehaviour, IPunObservable
{
	private PhotonView photonView;

	private Vector3 clientPosition;

	private Quaternion clientRotation;

	private bool teleported;

	public PlayerAvatar playerAvatar;

	private bool clientPositionOverride;

	private readonly SemiNetPackedStream networkFallbackCameraStream = new SemiNetPackedStream(40);

	private Vector3 networkFallbackCameraViewPosition;

	private bool networkFallbackCameraActive;

	private bool networkFallbackCameraReady;

	private bool networkFallbackCameraStateValid;

	private bool networkFallbackCameraHeartbeat;

	private float networkFallbackCameraHeartbeatTime;

	private ushort networkVoicePing;

	private byte networkFallbackCameraTeleportSequence;

	private bool clientFallbackCameraActive;

	private bool clientFallbackCameraReady;

	private byte clientFallbackCameraTeleportSequence;

	private bool clientFallbackCameraTeleportSequenceInitialized;

	private int cameraPositionTransitionRevision;

	private Vector3 cameraPositionTransitionTarget;

	private float cameraPositionTransitionReadyExpireTime;

	private bool cameraPositionTransitionReadyPending;

	private Vector3 previousPosition;

	internal float positionVelocity;

	internal byte CameraCullingTeleportSequence
	{
		get
		{
			if (!photonView || !photonView.IsMine)
			{
				return clientFallbackCameraTeleportSequence;
			}
			return networkFallbackCameraTeleportSequence;
		}
	}

	internal bool CameraFallbackReady
	{
		get
		{
			if (!playerAvatar)
			{
				return false;
			}
			if (!SemiFunc.IsMultiplayer())
			{
				if (playerAvatar.deadSet)
				{
					if (playerAvatar.spectating && (bool)SpectateCamera.instance)
					{
						return SpectateCamera.instance.CameraCullingReady;
					}
					return false;
				}
				return true;
			}
			if (!photonView)
			{
				return false;
			}
			if (photonView.IsMine)
			{
				if (networkFallbackCameraActive && networkFallbackCameraReady)
				{
					return networkFallbackCameraStateValid;
				}
				return false;
			}
			float _age;
			if (clientFallbackCameraActive && clientFallbackCameraReady)
			{
				return SemiFunc.PlayerCameraStateAgeGet(playerAvatar, out _age);
			}
			return false;
		}
	}

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
	}

	private void Update()
	{
		if (SemiFunc.IsMultiplayer() && !photonView.IsMine)
		{
			if ((bool)playerAvatar)
			{
				clientPosition = playerAvatar.clientCameraPosition;
				clientRotation = playerAvatar.clientCameraRotation;
			}
			if (Vector3.Distance(base.transform.position, clientPosition) > 10f || teleported)
			{
				base.transform.position = clientPosition;
				base.transform.rotation = clientRotation;
			}
			base.transform.position = Vector3.Lerp(base.transform.position, clientPosition, 20f * Time.deltaTime);
			base.transform.rotation = Quaternion.Lerp(base.transform.rotation, clientRotation, 20f * Time.deltaTime);
			teleported = false;
		}
		else
		{
			base.transform.position = CameraNoise.Instance.transform.position;
			base.transform.rotation = CameraNoise.Instance.transform.rotation;
		}
		positionVelocity = Vector3.Distance(base.transform.position, previousPosition) / Time.deltaTime;
		previousPosition = base.transform.position;
	}

	private void LateUpdate()
	{
		if (!SemiFunc.IsMultiplayer() || ((bool)photonView && photonView.IsMine))
		{
			SemiFunc.PlayerCameraVisibilityRefresh();
			CameraPositionTransitionReadyTick();
		}
	}

	public Transform GetOverrideTransform()
	{
		if (GetOverrideActive())
		{
			return playerAvatar.PlayerVisionTarget.VisionTransform;
		}
		return base.transform;
	}

	public bool GetOverrideActive()
	{
		if (!clientPositionOverride)
		{
			if (playerAvatar.isLocal && (bool)CameraPosition.instance)
			{
				return CameraPosition.instance.overridePositionActive;
			}
			return false;
		}
		return true;
	}

	private bool CameraFallbackActiveGet()
	{
		if (!playerAvatar)
		{
			return false;
		}
		if (playerAvatar.isActiveAndEnabled && playerAvatar.gameObject.activeInHierarchy && !playerAvatar.deadSet && !playerAvatar.isDisabled)
		{
			return playerAvatar.spectating;
		}
		return true;
	}

	private bool CameraFallbackReadyGet(bool _fallbackActive)
	{
		if (!_fallbackActive || !playerAvatar)
		{
			return false;
		}
		if (playerAvatar.deadSet)
		{
			if (playerAvatar.spectating && (bool)SpectateCamera.instance)
			{
				return SpectateCamera.instance.CameraCullingReady;
			}
			return false;
		}
		return true;
	}

	private int CameraPositionTransitionSourceGet()
	{
		if (SemiFunc.IsMultiplayer())
		{
			if (!photonView)
			{
				return 0;
			}
			return -photonView.ViewID;
		}
		return GetInstanceID();
	}

	internal void CameraPositionTransitionStart(Vector3 _position)
	{
		if ((bool)playerAvatar && playerAvatar.isLocal && playerAvatar.isActiveAndEnabled && playerAvatar.gameObject.activeInHierarchy && !playerAvatar.deadSet && !playerAvatar.isDisabled && !playerAvatar.spectating && float.IsFinite(_position.x) && float.IsFinite(_position.y) && float.IsFinite(_position.z) && !(_position.sqrMagnitude > 1000000f) && (!SemiFunc.IsMultiplayer() || ((bool)photonView && photonView.IsMine)) && CameraPositionTransitionSourceGet() != 0)
		{
			cameraPositionTransitionRevision++;
			if (cameraPositionTransitionRevision == 0)
			{
				cameraPositionTransitionRevision = 1;
			}
			cameraPositionTransitionTarget = _position;
			cameraPositionTransitionReadyExpireTime = Time.unscaledTime + 3f;
			cameraPositionTransitionReadyPending = true;
			CameraPositionTransitionStartApply(_position, cameraPositionTransitionRevision);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("CameraPositionTransitionStartRPC", RpcTarget.Others, _position, cameraPositionTransitionRevision);
			}
		}
	}

	private void CameraPositionTransitionStartApply(Vector3 _position, int _transitionRevision)
	{
		int num = CameraPositionTransitionSourceGet();
		if ((bool)playerAvatar && num != 0 && _transitionRevision != 0)
		{
			SemiFunc.PlayerCameraAnyTransitionStart(playerAvatar, this, _position, 3f, num, _transitionRevision);
		}
	}

	[PunRPC]
	private void CameraPositionTransitionStartRPC(Vector3 _position, int _transitionRevision, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			CameraPositionTransitionStartApply(_position, _transitionRevision);
		}
	}

	private void CameraPositionTransitionReadyTick()
	{
		if (cameraPositionTransitionReadyPending)
		{
			Vector3 _position;
			float _visibilityDistance;
			if (Time.unscaledTime > cameraPositionTransitionReadyExpireTime)
			{
				cameraPositionTransitionReadyPending = false;
			}
			else if (SemiFunc.PlayerCameraLocalViewGet(out _position, out _visibilityDistance) && !((_position - cameraPositionTransitionTarget).sqrMagnitude > 25f))
			{
				cameraPositionTransitionReadyPending = false;
				CameraCullingTransitionReady(CameraPositionTransitionSourceGet(), cameraPositionTransitionRevision);
			}
		}
	}

	public void CameraCullingTransitionReady(int _transitionSource, int _transitionRevision)
	{
		if (!playerAvatar || _transitionSource == 0 || _transitionRevision == 0)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (!photonView || !photonView.IsMine)
			{
				return;
			}
		}
		else if (!playerAvatar.isLocal)
		{
			return;
		}
		SemiFunc.PlayerCameraVisibilityRefresh();
		if (SemiFunc.PlayerCameraLocalViewGet(out var _position, out var _visibilityDistance))
		{
			if (!SemiFunc.IsMultiplayer())
			{
				SemiFunc.PlayerCameraAnyTransitionReady(playerAvatar, _transitionSource, _transitionRevision, _position, _visibilityDistance);
				return;
			}
			photonView.RPC("CameraCullingTransitionReadyRPC", RpcTarget.All, _transitionSource, _transitionRevision, _position, _visibilityDistance);
		}
	}

	[PunRPC]
	private void CameraCullingTransitionReadyRPC(int _transitionSource, int _transitionRevision, Vector3 _position, float _visibilityDistance, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			SemiFunc.PlayerCameraAnyTransitionReady(playerAvatar, _transitionSource, _transitionRevision, _position, _visibilityDistance);
		}
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		byte[] buffer = (stream.IsWriting ? null : (stream.ReceiveNext() as byte[]));
		if (!SemiFunc.MasterAndOwnerOnlyRPC(info, photonView))
		{
			return;
		}
		if (stream.IsWriting)
		{
			if (!photonView.IsMine || photonView.Owner == null || photonView.Owner != PhotonNetwork.LocalPlayer)
			{
				networkFallbackCameraStream.Begin();
				networkFallbackCameraStream.WriteByte(0);
				networkFallbackCameraStream.WriteByte(0);
				networkFallbackCameraStream.WriteUInt16(0);
				networkFallbackCameraStream.Send(stream);
				return;
			}
			bool flag = CameraFallbackActiveGet();
			bool flag2 = networkFallbackCameraActive;
			bool flag3 = CameraFallbackReadyGet(flag);
			bool flag4 = networkFallbackCameraReady;
			Vector3 value = Vector3.zero;
			Quaternion value2 = Quaternion.identity;
			Vector3 _position = Vector3.zero;
			float _visibilityDistance = 0f;
			bool flag5 = false;
			bool flag6 = SemiFunc.PlayerCameraLocalViewGet(out _position, out _visibilityDistance);
			CameraAim instance = CameraAim.Instance;
			if ((bool)instance)
			{
				value = instance.transform.position;
				value2 = instance.transform.rotation;
			}
			bool flag7 = float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z) && value.sqrMagnitude <= 1000000f;
			bool flag8 = float.IsFinite(value2.x) && float.IsFinite(value2.y) && float.IsFinite(value2.z) && float.IsFinite(value2.w) && Quaternion.Dot(value2, value2) > 0.0001f;
			bool num = (bool)instance & flag7 & flag8;
			flag5 = flag6 && _visibilityDistance <= 6553.5f;
			if (!num)
			{
				value = Vector3.zero;
				value2 = Quaternion.identity;
			}
			if (!flag5)
			{
				_position = Vector3.zero;
				_visibilityDistance = 0f;
			}
			bool flag9 = flag5 && networkFallbackCameraStateValid && (_position - networkFallbackCameraViewPosition).sqrMagnitude > 25f;
			if ((flag != flag2 || flag3 != flag4 || flag5 != networkFallbackCameraStateValid) | flag9)
			{
				Teleported();
			}
			if (NetworkTeleportedConsume())
			{
				networkFallbackCameraTeleportSequence++;
				PlayerVoiceChat.VoiceTargetPlayersInvalidate();
			}
			networkFallbackCameraActive = flag;
			networkFallbackCameraReady = flag3;
			networkFallbackCameraStateValid = flag5;
			networkFallbackCameraViewPosition = _position;
			ushort num2 = PlayerVoiceChat.VoiceNetworkPingGet();
			if (Time.unscaledTime >= networkFallbackCameraHeartbeatTime)
			{
				networkFallbackCameraHeartbeatTime = Time.unscaledTime + 0.5f;
				networkFallbackCameraHeartbeat = !networkFallbackCameraHeartbeat;
				networkVoicePing = num2;
			}
			else if (num2 == 0 || networkVoicePing == 0 || num2 > networkVoicePing)
			{
				networkVoicePing = num2;
			}
			bool flag10 = flag5 && SemiNetPackedStream.PositionFullPrecisionRequired(_position);
			byte b2 = 0;
			if (flag10)
			{
				b2 |= 4;
			}
			if (flag)
			{
				b2 |= 1;
			}
			if (flag5)
			{
				b2 |= 2;
			}
			if (networkFallbackCameraHeartbeat)
			{
				b2 |= 8;
			}
			if (flag3)
			{
				b2 |= 0x10;
			}
			if ((bool)CameraPosition.instance && CameraPosition.instance.overridePositionActive)
			{
				b2 |= 0x20;
			}
			if (num)
			{
				b2 |= 0x40;
			}
			ushort num3 = (ushort)(flag5 ? ((ushort)Mathf.Clamp(Mathf.RoundToInt(_visibilityDistance * 10f), 1, 65535)) : 0);
			if ((bool)playerAvatar)
			{
				playerAvatar.clientCameraViewPosition = _position;
				playerAvatar.clientCameraVisibilityDistance = (float)(int)num3 * 0.1f;
				playerAvatar.clientCameraStateReceiveTime = Time.unscaledTime;
				playerAvatar.clientCameraStatePacketAge = 0f;
				playerAvatar.clientCameraStateValid = flag5;
			}
			networkFallbackCameraStream.Begin();
			networkFallbackCameraStream.WriteByte(b2);
			networkFallbackCameraStream.WriteByte(networkFallbackCameraTeleportSequence);
			networkFallbackCameraStream.WriteUInt16(networkVoicePing);
			if (num)
			{
				networkFallbackCameraStream.WritePosition(value, _fullPrecision: true);
				networkFallbackCameraStream.WriteRotation(value2);
			}
			if (flag5)
			{
				networkFallbackCameraStream.WritePosition(_position, flag10);
				networkFallbackCameraStream.WriteUInt16(num3);
			}
			networkFallbackCameraStream.Send(stream);
			return;
		}
		SemiNetPackedReader semiNetPackedReader = new SemiNetPackedReader(buffer);
		byte b3 = semiNetPackedReader.ReadByte();
		int num4 = 4 + (((b3 & 0x40) != 0) ? 16 : 0);
		if ((b3 & 2) != 0)
		{
			num4 += (((b3 & 4) != 0) ? 14 : 8);
		}
		if (!semiNetPackedReader.LengthMatches(num4))
		{
			return;
		}
		byte b4 = semiNetPackedReader.ReadByte();
		ushort clientVoicePing = semiNetPackedReader.ReadUInt16();
		bool flag11 = (b3 & 1) != 0;
		bool flag12 = flag11 && (b3 & 0x10) != 0;
		Vector3 clientCameraPosition = Vector3.zero;
		Quaternion clientCameraRotation = Quaternion.identity;
		Vector3 vector = Vector3.zero;
		float num5 = 0f;
		if ((b3 & 0x40) != 0)
		{
			clientCameraPosition = semiNetPackedReader.ReadPosition(_fullPrecision: true);
			clientCameraRotation = semiNetPackedReader.ReadRotation();
		}
		if ((b3 & 2) != 0)
		{
			vector = semiNetPackedReader.ReadPosition((b3 & 4) != 0);
			num5 = (float)(int)semiNetPackedReader.ReadUInt16() * 0.1f;
		}
		if (!semiNetPackedReader.CompleteGet())
		{
			return;
		}
		bool flag13 = float.IsFinite(clientCameraPosition.x) && float.IsFinite(clientCameraPosition.y) && float.IsFinite(clientCameraPosition.z) && clientCameraPosition.sqrMagnitude <= 1000000f;
		bool flag14 = float.IsFinite(clientCameraRotation.x) && float.IsFinite(clientCameraRotation.y) && float.IsFinite(clientCameraRotation.z) && float.IsFinite(clientCameraRotation.w) && Quaternion.Dot(clientCameraRotation, clientCameraRotation) > 0.0001f;
		bool flag15 = float.IsFinite(vector.x) && float.IsFinite(vector.y) && float.IsFinite(vector.z) && vector.sqrMagnitude <= 1000000f;
		bool flag16 = ((b3 & 0x40) != 0) & flag13 & flag14;
		bool flag17 = (((b3 & 2) != 0) & flag15) && float.IsFinite(num5) && num5 > 0f;
		bool flag18 = (bool)playerAvatar && playerAvatar.clientCameraStateValid;
		bool flag19 = SemiFunc.PlayerCameraStateAgeGet(playerAvatar, out var _);
		float num6 = (playerAvatar ? playerAvatar.clientCameraVisibilityDistance : 0f);
		bool num7 = clientFallbackCameraActive != flag11;
		bool flag20 = clientFallbackCameraReady != flag12;
		bool flag21 = clientFallbackCameraTeleportSequenceInitialized && clientFallbackCameraTeleportSequence != b4;
		bool flag22 = ((bool)playerAvatar & flag18 & flag19 & flag17) && (vector - playerAvatar.clientCameraViewPosition).sqrMagnitude > 25f;
		bool flag23 = (bool)playerAvatar && flag18 != flag17;
		bool flag24 = (flag18 & flag19 & flag17) && num5 > num6 + 0.1f;
		clientFallbackCameraActive = flag11;
		clientFallbackCameraReady = flag12;
		clientFallbackCameraTeleportSequence = b4;
		clientFallbackCameraTeleportSequenceInitialized = true;
		if ((bool)playerAvatar)
		{
			SemiFunc.PlayerCameraStateReceive(playerAvatar, info, vector);
			playerAvatar.clientVoicePing = clientVoicePing;
			playerAvatar.clientCameraStateValid = flag17;
			if (flag16)
			{
				playerAvatar.clientCameraPosition = clientCameraPosition;
				playerAvatar.clientCameraRotation = clientCameraRotation;
			}
			if (flag17)
			{
				playerAvatar.clientCameraViewPosition = vector;
				playerAvatar.clientCameraVisibilityDistance = num5;
			}
			else
			{
				playerAvatar.clientCameraVisibilityDistance = 0f;
			}
		}
		ClientPositionOverrideSet((b3 & 0x20) != 0);
		if (num7 | flag20 | flag21 | flag22)
		{
			Teleported();
			PlayerVoiceChat.VoiceTargetPlayersInvalidate();
		}
		else if (flag23 | flag24)
		{
			SemiFunc.PlayerCameraRemoteRevisionImpulse();
		}
	}

	public void ClientPositionOverrideSet(bool _active)
	{
		if (clientPositionOverride != _active)
		{
			Teleported();
		}
		clientPositionOverride = _active;
	}

	public void Teleported()
	{
		teleported = true;
		if (networkFallbackCameraActive)
		{
			networkFallbackCameraStateValid = false;
		}
		SemiFunc.PlayerCameraRevisionImpulse();
	}

	public bool NetworkTeleportedConsume()
	{
		bool result = teleported;
		teleported = false;
		return result;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0f, 0.79f, 0.5f);
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.DrawSphere(Vector3.zero, 0.1f);
		Gizmos.DrawCube(new Vector3(0f, 0f, 0.15f), new Vector3(0.1f, 0.1f, 0.3f));
	}
}
