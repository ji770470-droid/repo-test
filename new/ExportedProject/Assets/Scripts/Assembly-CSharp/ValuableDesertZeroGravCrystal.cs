using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ValuableDesertZeroGravCrystal : MonoBehaviour
{
	private class AffectedPlayer
	{
		public PlayerAvatar playerAvatar;

		public SemiAffect affect;
	}

	private PhysGrabObject physGrabObject;

	private PhotonView photonView;

	public PrefabRef zeroGravityAffectPrefab;

	public Sound soundCrystalActiveLoop;

	public List<MeshRenderer> emissionMeshRenderers = new List<MeshRenderer>();

	public float lingerTime = 2f;

	[ColorUsage(true, true)]
	public Color beamEffectColor = new Color(0.8f, 3.2f, 4.2f);

	public float beamEffectStrength = 0.5f;

	[ColorUsage(true, true)]
	public Color emissionPulsateColor = new Color(0f, 0.1f, 0.5f);

	public float emissionPulsateSpeed = 0.4f;

	public float emissionBlendTime = 1f;

	private List<AffectedPlayer> affectedPlayers = new List<AffectedPlayer>();

	private SemiAffect crystalAffect;

	private float crystalActiveTimer;

	private float emissionActiveLerp;

	private Color[] emissionOriginalColors;

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		photonView = GetComponent<PhotonView>();
		EmissionOriginalColorsFetch();
	}

	private void Update()
	{
		CrystalActiveLogic();
		GrabberBeamsLogic();
		PlayLoopSoundLogic();
		EmissionPulsateLogic();
		CrystalActiveTick();
		AffectedPlayersCleanup();
		AffectRenewLogic();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			AffectSpawnLogic();
		}
	}

	private void CrystalActiveLogic()
	{
		if (physGrabObject.playerGrabbing.Count > 0 || AffectIsActive(crystalAffect))
		{
			CrystalActiveOverride();
		}
	}

	private void CrystalActiveOverride()
	{
		crystalActiveTimer = 0.1f;
	}

	private void CrystalActiveTick()
	{
		if (crystalActiveTimer > 0f)
		{
			crystalActiveTimer -= Time.deltaTime;
		}
	}

	private void PlayLoopSoundLogic()
	{
		bool playing = crystalActiveTimer > 0f;
		soundCrystalActiveLoop.PlayLoop(playing, 1f, 3f);
	}

	private void EmissionOriginalColorsFetch()
	{
		emissionOriginalColors = new Color[emissionMeshRenderers.Count];
		for (int i = 0; i < emissionMeshRenderers.Count; i++)
		{
			emissionOriginalColors[i] = emissionMeshRenderers[i].material.GetColor("_EmissionColor");
		}
	}

	private void EmissionPulsateLogic()
	{
		float target = 0f;
		if (crystalActiveTimer > 0f)
		{
			target = 1f;
		}
		emissionActiveLerp = Mathf.MoveTowards(emissionActiveLerp, target, Time.deltaTime / emissionBlendTime);
		float value = Mathf.PerlinNoise(Time.time * emissionPulsateSpeed, 0.5f);
		float t = emissionActiveLerp * Mathf.InverseLerp(0.2f, 0.8f, value);
		for (int i = 0; i < emissionMeshRenderers.Count; i++)
		{
			Color value2 = Color.Lerp(emissionOriginalColors[i], emissionPulsateColor, t);
			emissionMeshRenderers[i].material.SetColor("_EmissionColor", value2);
		}
	}

	private void GrabberBeamsLogic()
	{
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if ((bool)item)
			{
				item.physGrabBeamComponent.OverrideBeamEffect(beamEffectColor, beamEffectStrength);
			}
		}
	}

	private void AffectedPlayersCleanup()
	{
		for (int num = affectedPlayers.Count - 1; num >= 0; num--)
		{
			if (!affectedPlayers[num].affect || !affectedPlayers[num].playerAvatar)
			{
				affectedPlayers.RemoveAt(num);
			}
		}
	}

	private void AffectRenewLogic()
	{
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if ((bool)item && (bool)item.playerAvatar)
			{
				SemiAffect affect = AffectGet(item.playerAvatar);
				if (AffectIsActive(affect))
				{
					AffectTimerSetFull(affect);
				}
			}
		}
		if (physGrabObject.playerGrabbing.Count > 0 && AffectIsActive(crystalAffect))
		{
			AffectTimerSetFull(crystalAffect);
		}
	}

	private void AffectSpawnLogic()
	{
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if ((bool)item && (bool)item.playerAvatar && !AffectIsActive(AffectGet(item.playerAvatar)))
			{
				PlayerAffectStart(item.playerAvatar);
			}
		}
		if (physGrabObject.playerGrabbing.Count > 0 && !AffectIsActive(crystalAffect))
		{
			CrystalAffectStart();
		}
	}

	private void AffectTimerSetFull(SemiAffect _affect)
	{
		_affect.timer = _affect.timerTotal;
	}

	private bool AffectIsActive(SemiAffect _affect)
	{
		if ((bool)_affect)
		{
			return _affect.timer > 0f;
		}
		return false;
	}

	private SemiAffect AffectGet(PlayerAvatar _playerAvatar)
	{
		foreach (AffectedPlayer affectedPlayer in affectedPlayers)
		{
			if (affectedPlayer.playerAvatar == _playerAvatar)
			{
				return affectedPlayer.affect;
			}
		}
		return null;
	}

	private void AffectRegister(PlayerAvatar _playerAvatar, SemiAffect _affect)
	{
		foreach (AffectedPlayer affectedPlayer2 in affectedPlayers)
		{
			if (affectedPlayer2.playerAvatar == _playerAvatar)
			{
				affectedPlayer2.affect = _affect;
				return;
			}
		}
		AffectedPlayer affectedPlayer = new AffectedPlayer();
		affectedPlayer.playerAvatar = _playerAvatar;
		affectedPlayer.affect = _affect;
		affectedPlayers.Add(affectedPlayer);
	}

	private void PlayerAffectStart(PlayerAvatar _playerAvatar)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("PlayerZeroGravityAffectRPC", RpcTarget.All, _playerAvatar.photonView.ViewID, AffectSpawnTime());
		}
		else
		{
			PlayerAffectSpawn(_playerAvatar, AffectSpawnTime());
		}
	}

	private void CrystalAffectStart()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("CrystalZeroGravityAffectRPC", RpcTarget.All, AffectSpawnTime());
		}
		else
		{
			CrystalAffectSpawn(AffectSpawnTime());
		}
	}

	private float AffectSpawnTime()
	{
		return lingerTime * 0.5f;
	}

	private void PlayerAffectSpawn(PlayerAvatar _playerAvatar, float _affectTime)
	{
		SemiAffect component = Object.Instantiate(zeroGravityAffectPrefab.Prefab, _playerAvatar.transform.position, Quaternion.identity).GetComponent<SemiAffect>();
		if (SemiFunc.IsMultiplayer())
		{
			component.Setup(_playerAvatar.photonView.ViewID, _affectTime);
		}
		else
		{
			component.SetupSingleplayer(_playerAvatar.transform, _playerAvatar.tumble.physGrabObject, _affectTime, _playerAvatar);
		}
		AffectRegister(_playerAvatar, component);
	}

	private void CrystalAffectSpawn(float _affectTime)
	{
		GameObject obj = Object.Instantiate(zeroGravityAffectPrefab.Prefab, physGrabObject.transform.position, Quaternion.identity);
		SemiAffect component = obj.GetComponent<SemiAffect>();
		obj.GetComponent<SemiAffectZeroGravity>().keepGrabbersAttached = true;
		if (SemiFunc.IsMultiplayer())
		{
			component.Setup(photonView.ViewID, _affectTime);
		}
		else
		{
			component.SetupSingleplayer(physGrabObject.transform, physGrabObject, _affectTime);
		}
		crystalAffect = component;
	}

	[PunRPC]
	private void PlayerZeroGravityAffectRPC(int _playerViewID, float _affectTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerViewID);
			if ((bool)playerAvatar)
			{
				PlayerAffectSpawn(playerAvatar, _affectTime);
			}
		}
	}

	[PunRPC]
	private void CrystalZeroGravityAffectRPC(float _affectTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			CrystalAffectSpawn(_affectTime);
		}
	}
}
