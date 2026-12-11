using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class MonkeyBox : Trap
{
	public Sound monkeySound;

	public List<AudioClip> monkeySoundsClips;

	private bool previousGrabState;

	private float voiceCoolDown = 1.5f;

	private float soundTime;

	protected override void Start()
	{
		base.Start();
		soundTime = Time.time;
	}

	protected override void Update()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && physGrabObject.grabbed != previousGrabState)
		{
			previousGrabState = physGrabObject.grabbed;
			if (physGrabObject.grabbed && Time.time - soundTime > voiceCoolDown)
			{
				PlayLine(Random.Range(0, monkeySoundsClips.Count));
				soundTime = Time.time;
			}
		}
	}

	private void PlayLine(int index)
	{
		EnemyDirector.instance.SetInvestigate(base.transform.position, 15f);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("PlayLineRPC", RpcTarget.All, index);
		}
		else
		{
			PlayLineRPC(index);
		}
	}

	public void PlayLineOnBreak()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && Random.Range(0f, 1f) < 0.5f && Time.time - soundTime > voiceCoolDown)
		{
			PlayLine(Random.Range(0, monkeySoundsClips.Count));
			soundTime = Time.time;
		}
	}

	[PunRPC]
	private void PlayLineRPC(int index, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			AudioClip audioClip = monkeySoundsClips[index];
			AudioClip[] sounds = new AudioClip[1] { audioClip };
			monkeySound.Sounds = sounds;
			monkeySound.Play(base.transform, physGrabObject.centerPoint);
		}
	}
}
