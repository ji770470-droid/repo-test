using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class SemiAffectExploding : MonoBehaviour
{
	public enum State
	{
		None = 0,
		Armed = 1,
		Wait = 2,
		Explode = 3,
		Done = 4
	}

	public float explosionSize = 1f;

	public int explosionDamage = 50;

	public int explosionEnemyDamage = 50;

	public float explosionForce = 1f;

	private static readonly List<SemiAffectExploding> instances = new List<SemiAffectExploding>();

	private State currentState;

	private bool stateStart;

	private SemiAffect semiAffect;

	private ParticleScriptExplosion particleScriptExplosion;

	private PhysGrabObjectImpactDetector impactDetector;

	private Enemy enemy;

	private Vector3 explosionPosition;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instances.Clear();
	}

	private void Awake()
	{
		semiAffect = GetComponent<SemiAffect>();
		particleScriptExplosion = GetComponent<ParticleScriptExplosion>();
		instances.Add(this);
	}

	private void Start()
	{
		if (currentState == State.Explode)
		{
			return;
		}
		if (!semiAffect || !semiAffect.targetPhysGrabObject)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		impactDetector = semiAffect.targetPhysGrabObject.impactDetector;
		if ((bool)impactDetector)
		{
			impactDetector.onAllBreaks.AddListener(BreakImpulse);
			impactDetector.onDestroy.AddListener(BreakImpulse);
		}
		EnemyRigidbody component = semiAffect.targetPhysGrabObject.GetComponent<EnemyRigidbody>();
		if ((bool)component)
		{
			enemy = component.enemy;
		}
		if (!enemy)
		{
			enemy = semiAffect.targetPhysGrabObject.GetComponentInParent<Enemy>();
		}
		if ((bool)enemy && enemy.HasHealth)
		{
			enemy.Health.onDeathStart.AddListener(BreakImpulse);
		}
		explosionPosition = semiAffect.targetPhysGrabObject.centerPoint;
		StateSet(State.Armed);
		if (SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClientOrSingleplayer() && semiAffect.networkID > 0 && (bool)PunManager.instance)
		{
			PunManager.instance.SemiAffectExplodingRegister(semiAffect.networkID, semiAffect.networkTargetViewID, semiAffect.timerTotal, semiAffect.networkEndTime, semiAffect.networkResourcePath);
		}
	}

	private void Update()
	{
		StateMachine();
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Armed:
			StateArmed();
			break;
		case State.Explode:
			StateExplode();
			break;
		}
	}

	private void StateArmed()
	{
		if (stateStart)
		{
			stateStart = false;
		}
		if ((bool)semiAffect.targetPhysGrabObject)
		{
			explosionPosition = semiAffect.targetPhysGrabObject.centerPoint;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && (TargetDead() || semiAffect.TimerNormalized() <= 0f || semiAffect.targetPhysGrabObject.impactHappenedTimer > 0f))
		{
			ExplosionRequest();
		}
	}

	private void StateExplode()
	{
		if (!stateStart)
		{
			return;
		}
		stateStart = false;
		if ((bool)particleScriptExplosion && (bool)particleScriptExplosion.explosionPreset)
		{
			if ((bool)semiAffect.targetPhysGrabObject)
			{
				particleScriptExplosion.playerCausingHurtOverride = semiAffect.targetPhysGrabObject.lastPlayerGrabbing;
			}
			particleScriptExplosion.Spawn(explosionPosition, explosionSize, explosionDamage, explosionEnemyDamage, explosionForce);
		}
		TargetResolve();
		StateSet(State.Done);
		Object.Destroy(base.gameObject);
	}

	private void StateSet(State _state)
	{
		if (currentState != _state)
		{
			currentState = _state;
			stateStart = true;
		}
	}

	private void ExplosionRequest()
	{
		if (currentState == State.Armed && SemiFunc.IsMasterClientOrSingleplayer())
		{
			StateSet(State.Wait);
			if (SemiFunc.IsMultiplayer() && semiAffect.networkID > 0 && (bool)PunManager.instance)
			{
				PunManager.instance.SemiAffectExplodingTrigger(semiAffect.networkID, explosionPosition);
			}
			else
			{
				ExplosionTrigger(explosionPosition);
			}
		}
	}

	private void ExplosionTrigger(Vector3 _position)
	{
		if (currentState != State.Explode && currentState != State.Done)
		{
			explosionPosition = _position;
			StateSet(State.Explode);
		}
	}

	public static void NetworkTrigger(int _affectID, Vector3 _position, string _resourcePath)
	{
		bool flag = false;
		for (int num = instances.Count - 1; num >= 0; num--)
		{
			SemiAffectExploding semiAffectExploding = instances[num];
			if (!semiAffectExploding)
			{
				instances.RemoveAt(num);
			}
			else if ((bool)semiAffectExploding.semiAffect && semiAffectExploding.semiAffect.networkID == _affectID)
			{
				semiAffectExploding.ExplosionTrigger(_position);
				flag = true;
			}
		}
		if (flag || _affectID <= 0)
		{
			return;
		}
		GameObject gameObject = PrefabGet(_resourcePath);
		if ((bool)gameObject)
		{
			GameObject gameObject2 = Object.Instantiate(gameObject, _position, Quaternion.identity);
			SemiAffect component = gameObject2.GetComponent<SemiAffect>();
			SemiAffectExploding component2 = gameObject2.GetComponent<SemiAffectExploding>();
			if (!component || !component2)
			{
				Object.Destroy(gameObject2);
				return;
			}
			component.networkID = _affectID;
			component.networkResourcePath = _resourcePath;
			component2.ExplosionTrigger(_position);
		}
	}

	public static void NetworkSnapshotApply(int[] _ids, int[] _targetViewIDs, float[] _times, double[] _endTimes, string[] _resourcePaths)
	{
		if (_ids == null || _targetViewIDs == null || _times == null || _endTimes == null || _resourcePaths == null)
		{
			return;
		}
		int num = Mathf.Min(_ids.Length, Mathf.Min(_targetViewIDs.Length, Mathf.Min(_times.Length, Mathf.Min(_endTimes.Length, _resourcePaths.Length))));
		HashSet<int> hashSet = new HashSet<int>();
		for (int i = 0; i < num; i++)
		{
			int num2 = _ids[i];
			if (num2 <= 0)
			{
				continue;
			}
			hashSet.Add(num2);
			SemiAffectExploding semiAffectExploding = InstanceGet(num2);
			if ((bool)semiAffectExploding)
			{
				semiAffectExploding.semiAffect.NetworkTimingSet(_times[i], _endTimes[i]);
				continue;
			}
			PhotonView photonView = PhotonView.Find(_targetViewIDs[i]);
			if (!photonView)
			{
				continue;
			}
			GameObject gameObject = PrefabGet(_resourcePaths[i]);
			if ((bool)gameObject)
			{
				GameObject gameObject2 = Object.Instantiate(gameObject, photonView.transform.position, Quaternion.identity);
				SemiAffect component = gameObject2.GetComponent<SemiAffect>();
				if ((bool)component)
				{
					component.Setup(_targetViewIDs[i], _times[i], num2, _endTimes[i], _resourcePaths[i]);
				}
				else
				{
					Object.Destroy(gameObject2);
				}
			}
		}
		for (int num3 = instances.Count - 1; num3 >= 0; num3--)
		{
			SemiAffectExploding semiAffectExploding2 = instances[num3];
			if (!semiAffectExploding2)
			{
				instances.RemoveAt(num3);
			}
			else if ((bool)semiAffectExploding2.semiAffect && semiAffectExploding2.semiAffect.networkID > 0 && !hashSet.Contains(semiAffectExploding2.semiAffect.networkID) && semiAffectExploding2.currentState == State.Armed)
			{
				Object.Destroy(semiAffectExploding2.gameObject);
			}
		}
	}

	private static SemiAffectExploding InstanceGet(int _affectID)
	{
		foreach (SemiAffectExploding instance in instances)
		{
			if ((bool)instance && (bool)instance.semiAffect && instance.semiAffect.networkID == _affectID)
			{
				return instance;
			}
		}
		return null;
	}

	private static GameObject PrefabGet(string _resourcePath)
	{
		if (string.IsNullOrEmpty(_resourcePath))
		{
			_resourcePath = "Effects/SemiAffectExploding";
		}
		if ((bool)RunManager.instance)
		{
			if (RunManager.instance.multiplayerPool.ResourceCache.TryGetValue(_resourcePath, out var value))
			{
				return value;
			}
			if (RunManager.instance.singleplayerPool.TryGetValue(_resourcePath, out var value2))
			{
				return value2 as GameObject;
			}
		}
		return Resources.Load<GameObject>(_resourcePath);
	}

	private void BreakImpulse()
	{
		if (currentState == State.Armed && SemiFunc.IsMasterClientOrSingleplayer())
		{
			ExplosionRequest();
		}
	}

	private bool TargetDead()
	{
		if (!semiAffect.targetTransform || !semiAffect.targetTransform.gameObject.activeInHierarchy)
		{
			return true;
		}
		if (!semiAffect.targetPhysGrabObject || semiAffect.targetPhysGrabObject.dead)
		{
			return true;
		}
		if ((bool)semiAffect.playerAvatar && semiAffect.playerAvatar.deadSet)
		{
			return true;
		}
		if ((bool)enemy && enemy.HasHealth && enemy.Health.healthCurrent <= 0)
		{
			return true;
		}
		return false;
	}

	private void TargetResolve()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if ((bool)semiAffect.playerAvatar)
		{
			if (!semiAffect.playerAvatar.deadSet)
			{
				semiAffect.playerAvatar.PlayerDeath(-1);
			}
			return;
		}
		if ((bool)enemy)
		{
			if (enemy.HasHealth)
			{
				enemy.Health.Hurt(999999, Vector3.up);
			}
			else if ((bool)enemy.EnemyParent)
			{
				enemy.EnemyParent.Despawn();
			}
			return;
		}
		PhysGrabObject targetPhysGrabObject = semiAffect.targetPhysGrabObject;
		if ((bool)targetPhysGrabObject)
		{
			ItemAttributes component = targetPhysGrabObject.GetComponent<ItemAttributes>();
			if ((bool)component && (bool)ShopManager.instance && ShopManager.instance.shoppingList.Contains(component))
			{
				ShopManager.instance.ShoppingListItemRemove(component);
			}
			if ((bool)targetPhysGrabObject.impactDetector)
			{
				targetPhysGrabObject.impactDetector.DestroyObject(effects: false, (bool)component && component.shopItem);
			}
			else
			{
				targetPhysGrabObject.DestroyPhysGrabObject();
			}
		}
	}

	private void OnDestroy()
	{
		instances.Remove(this);
		if ((bool)semiAffect && semiAffect.networkID > 0 && (bool)PunManager.instance)
		{
			PunManager.instance.SemiAffectExplodingUnregister(semiAffect.networkID);
		}
		if ((bool)impactDetector)
		{
			impactDetector.onAllBreaks.RemoveListener(BreakImpulse);
			impactDetector.onDestroy.RemoveListener(BreakImpulse);
		}
		if ((bool)enemy && enemy.HasHealth)
		{
			enemy.Health.onDeathStart.RemoveListener(BreakImpulse);
		}
	}
}
