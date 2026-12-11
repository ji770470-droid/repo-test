using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WizardAquaHabitat : MonoBehaviour
{
	public class EffectObject
	{
		internal PhysGrabObject physGrabObject;

		internal PlayerTumble playerTumble;

		internal EnemyRigidbody enemyRigidbody;

		internal bool effectInstanceSetup = true;

		internal GameObject effectInstance;

		internal Vector3 effectPosition;

		internal float releaseTimer = 999f;

		internal float destroyTimer = 999f;
	}

	public GameObject effectPrefab;

	public Transform effectParent;

	[Space]
	public Transform boxCastOrigin;

	internal List<EffectObject> effectObjects = new List<EffectObject>();

	private Collider triggerCollider;

	[Space]
	public Sound soundStart;

	public Sound soundLoop;

	private void Awake()
	{
		triggerCollider = GetComponent<Collider>();
	}

	private void Update()
	{
		EffectObjectUpdate();
		if (SemiFunc.PerSecond(1f, this) && (bool)PlayerNearby())
		{
			triggerCollider.enabled = false;
			triggerCollider.enabled = true;
		}
		bool playing = false;
		foreach (EffectObject effectObject in effectObjects)
		{
			if (effectObject.destroyTimer == 999f)
			{
				playing = true;
				break;
			}
		}
		soundLoop.PlayLoop(playing, 5f, 1f);
	}

	private void FixedUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (EffectObject effectObject in effectObjects)
		{
			if ((bool)effectObject.physGrabObject && effectObject.destroyTimer == 999f)
			{
				float num = effectObject.physGrabObject.rb.mass;
				Vector3 vector = Vector3.Lerp(-boxCastOrigin.forward, Vector3.down, 0.25f);
				effectObject.physGrabObject.rb.AddForce(vector * num * 10f, ForceMode.Force);
				if (num <= 1f)
				{
					num = 0.5f;
				}
				Vector3 normalized = Vector3.Cross(effectObject.physGrabObject.transform.position - boxCastOrigin.position, vector).normalized;
				effectObject.physGrabObject.rb.AddTorque(normalized * num * 5f, ForceMode.Force);
			}
		}
	}

	private void OnTriggerEnter(Collider _other)
	{
		TriggerLogic(_add: true, _other);
	}

	private void OnTriggerExit(Collider _other)
	{
		TriggerLogic(_add: false, _other);
	}

	private void TriggerLogic(bool _add, Collider _other)
	{
		if (_other.gameObject.layer == LayerMask.NameToLayer("CollisionCheck") || _other.isTrigger || PlayerNearby() == null)
		{
			return;
		}
		PlayerController componentInParent = _other.GetComponentInParent<PlayerController>();
		PlayerAvatar playerAvatar;
		if ((bool)componentInParent)
		{
			playerAvatar = componentInParent.playerAvatarScript;
		}
		else
		{
			playerAvatar = _other.GetComponentInParent<PlayerAvatar>();
			if (!playerAvatar)
			{
				PlayerTumble componentInParent2 = _other.GetComponentInParent<PlayerTumble>();
				if ((bool)componentInParent2)
				{
					playerAvatar = componentInParent2.playerAvatar;
				}
			}
		}
		if ((bool)playerAvatar)
		{
			if (_add)
			{
				if (EffectObjectAdd(playerAvatar.tumble.physGrabObject, playerAvatar.tumble))
				{
					playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				}
			}
			else
			{
				EffectObjectRemove(playerAvatar.tumble.physGrabObject);
			}
			return;
		}
		EnemyRigidbody componentInParent3 = _other.GetComponentInParent<EnemyRigidbody>();
		if ((bool)componentInParent3)
		{
			if (_add)
			{
				EffectObjectAdd(componentInParent3.physGrabObject, null, componentInParent3);
			}
			else
			{
				EffectObjectRemove(componentInParent3.physGrabObject);
			}
			return;
		}
		PhysGrabObject componentInParent4 = _other.GetComponentInParent<PhysGrabObject>();
		if (!componentInParent4)
		{
			return;
		}
		if (_add)
		{
			if (!EffectObjectAdd(componentInParent4))
			{
				return;
			}
			{
				foreach (PhysGrabber item in componentInParent4.playerGrabbing.ToList())
				{
					if (item.isLocal)
					{
						item.ReleaseObject(componentInParent4.photonView.ViewID, 0.25f);
					}
				}
				return;
			}
		}
		EffectObjectRemove(componentInParent4);
	}

	private PlayerAvatar PlayerNearby()
	{
		PlayerAvatar result = null;
		float num = float.MaxValue;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (item.isDisabled)
			{
				PlayerDeathHead playerDeathHead = item.playerDeathHead;
				if ((bool)playerDeathHead && playerDeathHead.spectated)
				{
					float num2 = Vector3.Distance(playerDeathHead.transform.position, base.transform.position);
					if (num2 < num)
					{
						result = item;
						num = num2;
					}
				}
			}
			else
			{
				float num3 = Vector3.Distance(item.transform.position, base.transform.position);
				if (num3 < num)
				{
					result = item;
					num = num3;
				}
			}
		}
		if (num <= 20f)
		{
			return result;
		}
		return null;
	}

	private void EffectObjectUpdate()
	{
		foreach (EffectObject effectObject in effectObjects)
		{
			if (effectObject.destroyTimer == 999f && !effectObject.effectInstanceSetup)
			{
				effectObject.effectInstance.transform.localPosition = Vector3.Lerp(effectObject.effectInstance.transform.localPosition, effectObject.effectPosition, 25f * Time.deltaTime);
			}
		}
		if (!SemiFunc.PerSecond(5f, this))
		{
			return;
		}
		PlayerAvatar playerAvatar = PlayerNearby();
		List<EffectObject> list = new List<EffectObject>();
		foreach (EffectObject effectObject2 in effectObjects)
		{
			if (!effectObject2.physGrabObject || effectObject2.destroyTimer <= 0f)
			{
				list.Add(effectObject2);
				continue;
			}
			if (effectObject2.destroyTimer != 999f)
			{
				effectObject2.destroyTimer -= 0.2f;
				continue;
			}
			if (!playerAvatar)
			{
				EffectObjectRemove(effectObject2.physGrabObject);
				continue;
			}
			RaycastHit[] array = Physics.SphereCastAll(boxCastOrigin.position, 0.5f, Vector3.down, 2f, SemiFunc.LayerMaskGetPhysGrabObject());
			bool flag = false;
			RaycastHit[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				RaycastHit raycastHit = array2[i];
				PhysGrabObject componentInParent = raycastHit.collider.GetComponentInParent<PhysGrabObject>();
				if (componentInParent == effectObject2.physGrabObject)
				{
					if (effectObject2.effectInstanceSetup)
					{
						GameObject gameObject = Object.Instantiate(effectPrefab, componentInParent.transform.position, Quaternion.identity);
						gameObject.transform.SetParent(effectParent);
						effectObject2.effectInstance = gameObject;
						WizardAquaHabitatEffect component = gameObject.GetComponent<WizardAquaHabitatEffect>();
						component.parent = this;
						component.physGrabObject = componentInParent;
					}
					Vector3 position = effectObject2.effectInstance.transform.position;
					effectObject2.effectInstance.transform.position = raycastHit.point;
					effectObject2.effectInstance.transform.localPosition = new Vector3(Mathf.Clamp(effectObject2.effectInstance.transform.localPosition.x, -0.23f, 0.23f), Mathf.Clamp(effectObject2.effectInstance.transform.localPosition.y, -1.4f, 0f), 0f);
					effectObject2.effectPosition = effectObject2.effectInstance.transform.localPosition;
					effectObject2.effectInstance.transform.position = position;
					if (effectObject2.effectInstanceSetup)
					{
						effectObject2.effectInstance.transform.localPosition = effectObject2.effectPosition;
						effectObject2.effectInstanceSetup = false;
						soundStart.Play(effectObject2.effectInstance.transform.position);
					}
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				EffectObjectRemove(effectObject2.physGrabObject);
				continue;
			}
			if (effectObject2.physGrabObject.playerGrabbing.Count > 0)
			{
				if (effectObject2.releaseTimer == 999f)
				{
					effectObject2.releaseTimer = 0.5f;
				}
				else
				{
					effectObject2.releaseTimer -= 0.2f;
					if (effectObject2.releaseTimer <= 0f)
					{
						effectObject2.releaseTimer = 999f;
						foreach (PhysGrabber item in effectObject2.physGrabObject.playerGrabbing.ToList())
						{
							if (item.isLocal)
							{
								item.ReleaseObject(effectObject2.physGrabObject.photonView.ViewID, 0.25f);
							}
						}
					}
				}
			}
			if ((bool)effectObject2.playerTumble && !effectObject2.playerTumble.isTumbling)
			{
				EffectObjectRemove(effectObject2.physGrabObject);
			}
			if ((bool)effectObject2.enemyRigidbody && effectObject2.enemyRigidbody.enemy.Type <= EnemyType.Light)
			{
				effectObject2.enemyRigidbody.enemy.StateStunned.Set(2f);
			}
		}
		foreach (EffectObject item2 in list)
		{
			EffectObjectRemoved(item2);
		}
	}

	private bool EffectObjectAdd(PhysGrabObject _physGrabObject, PlayerTumble _playerTumble = null, EnemyRigidbody _enemyRigidbody = null)
	{
		foreach (EffectObject effectObject2 in effectObjects)
		{
			if (effectObject2.physGrabObject == _physGrabObject)
			{
				return false;
			}
		}
		EffectObject effectObject = new EffectObject();
		effectObject.physGrabObject = _physGrabObject;
		effectObjects.Add(effectObject);
		if ((bool)_playerTumble)
		{
			effectObject.playerTumble = _playerTumble;
		}
		if ((bool)_enemyRigidbody)
		{
			effectObject.enemyRigidbody = _enemyRigidbody;
		}
		return true;
	}

	private void EffectObjectRemove(PhysGrabObject _physGrabObject)
	{
		EffectObject effectObject = effectObjects.Find((EffectObject x) => x.physGrabObject == _physGrabObject);
		if (effectObject == null || effectObject.destroyTimer != 999f)
		{
			return;
		}
		effectObject.destroyTimer = 0.2f;
		if (!effectObject.effectInstanceSetup)
		{
			ParticleSystem[] componentsInChildren = effectObject.effectInstance.GetComponentsInChildren<ParticleSystem>();
			foreach (ParticleSystem obj in componentsInChildren)
			{
				obj.Stop();
				obj.transform.SetParent(null);
				ParticleSystem.MainModule main = obj.main;
				main.stopAction = ParticleSystemStopAction.Destroy;
			}
			Object.Destroy(effectObject.effectInstance);
		}
	}

	private void EffectObjectRemoved(EffectObject _effectObject)
	{
		effectObjects.Remove(_effectObject);
	}
}
