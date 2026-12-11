using UnityEngine;

[DefaultExecutionOrder(-100)]
public class EnemyHeadHalloween : MonoBehaviour
{
	[Header("Visual")]
	public Material faceMaterial;

	public MeshRenderer[] faceRenderers;

	public Material eyeMaterial;

	public Renderer[] eyeRenderers;

	public GameObject bolts;

	[Space]
	[Header("Voice")]
	public EnemyHeadController controller;

	public EnemyHeadAnimationSystem animationSystem;

	public AudioSource idleVoice;

	public float voicePitch = 0.6f;

	private void Awake()
	{
		bool flag = (bool)GameManager.instance && SemiFunc.GameEventIsHalloween();
		if ((bool)bolts)
		{
			bolts.SetActive(flag);
		}
		if (!flag)
		{
			return;
		}
		if ((bool)faceMaterial && faceRenderers != null)
		{
			MeshRenderer[] array = faceRenderers;
			foreach (MeshRenderer meshRenderer in array)
			{
				if ((bool)meshRenderer)
				{
					meshRenderer.sharedMaterial = faceMaterial;
				}
			}
		}
		if ((bool)eyeMaterial && eyeRenderers != null)
		{
			Renderer[] array2 = eyeRenderers;
			foreach (Renderer renderer in array2)
			{
				if ((bool)renderer)
				{
					renderer.sharedMaterial = eyeMaterial;
				}
			}
		}
		if ((bool)idleVoice)
		{
			idleVoice.pitch = voicePitch;
		}
		if ((bool)controller)
		{
			VoiceSetup(controller.DeathSound);
		}
		if ((bool)animationSystem)
		{
			VoiceSetup(animationSystem.ChaseBegin);
			VoiceSetup(animationSystem.ChaseBeginGlobal);
			VoiceSetup(animationSystem.ChaseBeginToChase);
			VoiceSetup(animationSystem.ChaseToIdle);
			VoiceSetup(animationSystem.ChaseLoop);
			VoiceSetup(animationSystem.ChaseLoop2);
			VoiceSetup(animationSystem.BiteStart);
			VoiceSetup(animationSystem.Spawn);
			VoiceSetup(animationSystem.Despawn);
			VoiceSetup(animationSystem.Hurt);
		}
	}

	private void VoiceSetup(Sound sound)
	{
		if (sound != null)
		{
			sound.Pitch = voicePitch;
		}
	}
}
