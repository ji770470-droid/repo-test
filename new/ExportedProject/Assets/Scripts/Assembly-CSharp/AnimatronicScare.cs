using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class AnimatronicScare : MonoBehaviour
{
	public bool active = true;

	public bool debug;

	private bool animating;

	private float cooldown;

	private PhotonView photonView;

	private AnimatronicScareTrigger trigger;

	[Space]
	public Sound sound;

	[Space]
	public GameObject particles;

	[Space]
	public Transform headTransform;

	private Light headLight;

	private Material headMaterial;

	public AnimationCurve headMaterialCurve;

	private float headMaterialLerp;

	private static readonly int headMaterialEmission = Shader.PropertyToID("_EmissionColor");

	[Space]
	public List<Transform> partRotationTransforms = new List<Transform>();

	private List<Vector3> partRotations = new List<Vector3>();

	private List<ShakeAnimation> partRotationAnimationsX = new List<ShakeAnimation>();

	private List<ShakeAnimation> partRotationAnimationsY = new List<ShakeAnimation>();

	private List<ShakeAnimation> partRotationAnimationsZ = new List<ShakeAnimation>();

	private List<Transform> partTransforms = new List<Transform>();

	private List<Vector3> partPositions = new List<Vector3>();

	private List<ShakeAnimation> partAnimationsX = new List<ShakeAnimation>();

	private List<ShakeAnimation> partAnimationsY = new List<ShakeAnimation>();

	private List<ShakeAnimation> partAnimationsZ = new List<ShakeAnimation>();

	private void Awake()
	{
		if (!Application.isEditor)
		{
			debug = false;
		}
		if (Application.isEditor && SemiFunc.Ruben())
		{
			active = false;
			base.enabled = false;
		}
		photonView = GetComponent<PhotonView>();
		if ((bool)headTransform)
		{
			headMaterial = headTransform.GetComponent<MeshRenderer>().material;
		}
		headLight = GetComponentInChildren<Light>(includeInactive: true);
		trigger = GetComponentInChildren<AnimatronicScareTrigger>(includeInactive: true);
		MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>(includeInactive: false);
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			partTransforms.Add(meshRenderer.transform);
			partPositions.Add(meshRenderer.transform.localPosition);
			partAnimationsX.Add(new ShakeAnimation
			{
				updateFrequency = 0.01f
			});
			partAnimationsY.Add(new ShakeAnimation
			{
				updateFrequency = 0.01f
			});
			partAnimationsZ.Add(new ShakeAnimation
			{
				updateFrequency = 0.01f
			});
		}
		List<Transform> list = new List<Transform>();
		foreach (Transform partRotationTransform in partRotationTransforms)
		{
			if (!partRotationTransform)
			{
				list.Add(partRotationTransform);
				continue;
			}
			partRotations.Add(partRotationTransform.localEulerAngles);
			partRotationAnimationsX.Add(new ShakeAnimation
			{
				updateFrequency = 0.01f
			});
			partRotationAnimationsY.Add(new ShakeAnimation
			{
				updateFrequency = 0.01f
			});
			partRotationAnimationsZ.Add(new ShakeAnimation
			{
				updateFrequency = 0.01f
			});
		}
		foreach (Transform item in list)
		{
			partRotationTransforms.Remove(item);
		}
	}

	private void Update()
	{
		if (SemiFunc.DebugKeyDown(SemiFunc.User.Axel, KeyCode.K))
		{
			TriggerSet();
		}
		if (cooldown > 0f)
		{
			cooldown -= Time.deltaTime;
		}
		Animate();
	}

	public void TriggerSet()
	{
		if (!debug)
		{
			if (LevelMusic.instance.timeSinceInterrupted < 30f || Random.Range(0, 100) > 1 || cooldown > 0f)
			{
				return;
			}
			cooldown = 300f;
		}
		EnemyDirector.instance.SetInvestigate(base.transform.position, 20f);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("TriggerSetRPC", RpcTarget.All);
		}
		else
		{
			TriggerSetRPC();
		}
	}

	[PunRPC]
	private void TriggerSetRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		animating = true;
		if ((bool)headTransform)
		{
			headMaterialLerp = 0f;
		}
		if ((bool)headLight)
		{
			headLight.enabled = true;
		}
		if ((bool)headTransform)
		{
			sound.Play(headTransform.position);
		}
		if ((bool)PlayerController.instance && (bool)trigger && Vector3.Distance(PlayerController.instance.transform.position, trigger.transform.position) < 5f)
		{
			AudioScare.instance.PlaySoft();
		}
		SemiFunc.CameraShakeDistance(base.transform.position, 2f, 1f, 5f, 10f);
		SemiFunc.CameraShakeImpactDistance(base.transform.position, 1f, 0.5f, 5f, 10f);
		foreach (ShakeAnimation item in partAnimationsX)
		{
			item.Set(0.0125f, 0.00025f);
		}
		foreach (ShakeAnimation item2 in partAnimationsY)
		{
			item2.Set(0.0125f, 0.00025f);
		}
		foreach (ShakeAnimation item3 in partAnimationsZ)
		{
			item3.Set(0.0125f, 0.00025f);
		}
		foreach (ShakeAnimation item4 in partRotationAnimationsX)
		{
			item4.Set(5f, 0.5f);
		}
		foreach (ShakeAnimation item5 in partRotationAnimationsY)
		{
			item5.Set(5f, 0.5f);
		}
		foreach (ShakeAnimation item6 in partRotationAnimationsZ)
		{
			item6.Set(5f, 0.5f);
		}
		List<Transform> list = new List<Transform>(partRotationTransforms);
		list.Shuffle();
		int num = 0;
		foreach (Transform item7 in list)
		{
			Object.Destroy(Object.Instantiate(particles, item7.position, item7.rotation, item7), 5f);
			num++;
			if (num >= 3)
			{
				break;
			}
		}
	}

	private void Animate()
	{
		if (!animating)
		{
			return;
		}
		bool flag = false;
		int num = 0;
		foreach (Transform partTransform in partTransforms)
		{
			partAnimationsX[num].UpdateShake();
			partAnimationsY[num].UpdateShake();
			partAnimationsZ[num].UpdateShake();
			if (!flag && (partAnimationsX[num].IsActive() || partAnimationsY[num].IsActive() || partAnimationsZ[num].IsActive()))
			{
				flag = true;
			}
			partTransform.localPosition = new Vector3(partPositions[num].x + partAnimationsX[num].Get(), partPositions[num].y + partAnimationsY[num].Get(), partPositions[num].z + partAnimationsZ[num].Get());
			num++;
		}
		num = 0;
		foreach (Transform partRotationTransform in partRotationTransforms)
		{
			partRotationAnimationsX[num].UpdateShake();
			partRotationAnimationsY[num].UpdateShake();
			partRotationAnimationsZ[num].UpdateShake();
			if (!flag && (partRotationAnimationsX[num].IsActive() || partRotationAnimationsY[num].IsActive() || partRotationAnimationsZ[num].IsActive()))
			{
				flag = true;
			}
			partRotationTransform.localEulerAngles = new Vector3(partRotations[num].x + partRotationAnimationsX[num].Get(), partRotations[num].y + partRotationAnimationsY[num].Get(), partRotations[num].z + partRotationAnimationsZ[num].Get());
			num++;
		}
		if (headMaterialLerp < 1f)
		{
			flag = true;
			headMaterialLerp += Time.deltaTime * 0.5f;
			if ((bool)headTransform)
			{
				headMaterial.SetColor(headMaterialEmission, Color.Lerp(Color.black, Color.white, headMaterialCurve.Evaluate(headMaterialLerp)));
			}
			if ((bool)headLight)
			{
				headLight.intensity = Mathf.Lerp(0f, 2f, headMaterialCurve.Evaluate(headMaterialLerp));
				if (headMaterialLerp > 1f)
				{
					headLight.enabled = false;
				}
			}
		}
		if (!flag)
		{
			animating = false;
		}
	}
}
