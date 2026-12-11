using System;
using System.Collections.Generic;
using UnityEngine;

public class AnimatronicSceneActor : MonoBehaviour
{
	[Serializable]
	public class ShakeJoint
	{
		internal Transform transform;

		internal Vector3 position;

		internal ShakeAnimation shakeX;

		internal ShakeAnimation shakeY;

		internal ShakeAnimation shakeZ;
	}

	private AnimatronicScene scene;

	public GameObject particles;

	private AudioSource talkSource;

	[Space]
	public SpringQuaternionSystem talkSpring;

	private float talkClipTimer;

	private float talkClipLoudness;

	private int talkClipSampleDataLength = 1024;

	private float[] talkClipSampleData;

	private List<ShakeJoint> shakeJoints = new List<ShakeJoint>();

	[Space]
	public Sound soundMoveShort;

	public Sound soundMoveLong;

	public Sound soundParticles;

	public Transform soundTransform;

	private void Awake()
	{
		scene = GetComponentInParent<AnimatronicScene>();
		talkSource = GetComponentInChildren<AudioSource>();
		talkClipSampleData = new float[talkClipSampleDataLength];
		talkSpring.Initialize();
		MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>(includeInactive: false);
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			shakeJoints.Add(new ShakeJoint
			{
				transform = meshRenderer.transform,
				position = meshRenderer.transform.localPosition,
				shakeX = new ShakeAnimation
				{
					updateFrequency = 0.01f
				},
				shakeY = new ShakeAnimation
				{
					updateFrequency = 0.01f
				},
				shakeZ = new ShakeAnimation
				{
					updateFrequency = 0.01f
				}
			});
		}
	}

	public void LogicUpdate()
	{
		TalkLogic();
		ShakeJointLogic();
	}

	private void TalkLogic()
	{
		if (talkClipTimer <= 0f)
		{
			talkClipTimer = 0.01f;
			talkClipLoudness = 0f;
			if ((bool)talkSource.clip && talkSource.isPlaying)
			{
				talkSource.clip.GetData(talkClipSampleData, talkSource.timeSamples);
				float[] array = talkClipSampleData;
				foreach (float f in array)
				{
					talkClipLoudness += Mathf.Abs(f);
				}
				talkClipLoudness /= talkClipSampleDataLength;
			}
		}
		else
		{
			talkClipTimer -= Time.deltaTime;
		}
		talkSpring.target.localRotation = Quaternion.Euler(talkClipLoudness * -30f, 0f, 0f);
		talkSpring.UpdateLocalSpace();
	}

	private void ShakeJointLogic()
	{
		foreach (ShakeJoint shakeJoint in shakeJoints)
		{
			shakeJoint.shakeX.UpdateShake();
			shakeJoint.shakeY.UpdateShake();
			shakeJoint.shakeZ.UpdateShake();
			shakeJoint.transform.localPosition = new Vector3(shakeJoint.position.x + shakeJoint.shakeX.Get(), shakeJoint.position.y + shakeJoint.shakeY.Get(), shakeJoint.position.z + shakeJoint.shakeZ.Get());
		}
	}

	public bool IsAnimating()
	{
		bool result = false;
		foreach (ShakeJoint shakeJoint in shakeJoints)
		{
			if (shakeJoint.shakeX.IsActive() || shakeJoint.shakeY.IsActive() || shakeJoint.shakeZ.IsActive())
			{
				result = true;
				break;
			}
		}
		return result;
	}

	public void ShakeImpulse(float _amountMult, float _decreaseMult, float _cameraMult)
	{
		if (_cameraMult > 0f)
		{
			SemiFunc.CameraShakeDistance(base.transform.position, 0.5f * _cameraMult, 0.5f, 5f, 10f);
			SemiFunc.CameraShakeImpactDistance(base.transform.position, 0.5f * _cameraMult, 0.25f, 5f, 10f);
		}
		foreach (ShakeJoint shakeJoint in shakeJoints)
		{
			shakeJoint.shakeX.Set(0.0125f * _amountMult, 0.0005f * _decreaseMult);
			shakeJoint.shakeY.Set(0.0125f * _amountMult, 0.0005f * _decreaseMult);
			shakeJoint.shakeZ.Set(0.0125f * _amountMult, 0.0005f * _decreaseMult);
		}
	}

	public void ParticleImpulse()
	{
		Transform transform = null;
		int num = 0;
		foreach (ShakeJoint shakeJoint in shakeJoints)
		{
			transform = shakeJoint.transform;
			UnityEngine.Object.Destroy(UnityEngine.Object.Instantiate(particles, shakeJoint.transform.position, shakeJoint.transform.rotation, shakeJoint.transform), 5f);
			num++;
			if (num >= 3)
			{
				break;
			}
		}
		EnemyDirector.instance.SetInvestigate(transform.position, 15f);
		soundParticles.Play(soundTransform.position).transform.parent = soundTransform;
	}

	public void SoundMoveShortImpulse()
	{
		soundMoveShort.Play(soundTransform.position).transform.parent = soundTransform;
	}

	public void SoundMoveLongImpulse()
	{
		soundMoveLong.Play(soundTransform.position).transform.parent = soundTransform;
	}
}
