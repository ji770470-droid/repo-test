using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ShopKeycardDoor : MonoBehaviour
{
	public enum State
	{
		Locked = 0,
		Unlocking = 1,
		Unlocked = 2
	}

	public static ShopKeycardDoor instance;

	public PhysGrabObject hingedPhysGrabObject;

	public GameObject levelColliderObject;

	public PhysGrabObjectComponentInsideBoxChecker boxChecker;

	public Sound unlockSound;

	public MeshRenderer shopKeycardPanelMeshRenderer;

	public Material unlockedMaterial;

	private PhotonView photonView;

	private Rigidbody hingedRigidbody;

	private Collider[] hingedColliders;

	private State currentState;

	private bool stateStart;

	private float stateTimer;

	private float stateTimerMax;

	private bool isFixedUpdate;

	private bool initialized;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Init()
	{
		instance = null;
	}

	private void Start()
	{
		instance = this;
		photonView = GetComponent<PhotonView>();
		boxChecker.onObjectsFound.AddListener(OnObjectsFound);
		StartCoroutine(LateStart());
	}

	private IEnumerator LateStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		hingedRigidbody = hingedPhysGrabObject.GetComponent<Rigidbody>();
		hingedColliders = hingedPhysGrabObject.GetComponentsInChildren<Collider>();
		Collider[] array = hingedColliders;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].enabled = false;
		}
		initialized = true;
	}

	private void Update()
	{
		if (initialized)
		{
			stateTimer += Time.deltaTime;
			StateMachine();
		}
	}

	private void FixedUpdate()
	{
		if (initialized)
		{
			isFixedUpdate = true;
			StateMachine();
			isFixedUpdate = false;
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Locked:
			StateLocked();
			break;
		case State.Unlocking:
			StateUnlocking();
			break;
		case State.Unlocked:
			StateUnlocked();
			break;
		}
	}

	public void StateSet(State _newState)
	{
		if (currentState != _newState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, (int)_newState);
			}
			else
			{
				StateSetRPC((int)_newState);
			}
		}
	}

	[PunRPC]
	private void StateSetRPC(int _newState, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (currentState != (State)_newState)
			{
				currentState = (State)_newState;
				stateStart = true;
			}
		}
	}

	private void StateLocked()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			stateTimer = 0f;
			Collider[] array = hingedColliders;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].enabled = false;
			}
		}
		if (!isFixedUpdate)
		{
			hingedPhysGrabObject.OverrideKinematic(0.5f);
		}
	}

	private void OnObjectsFound(List<PhysGrabObject> _foundObjects)
	{
		if (currentState == State.Locked)
		{
			StateSet(State.Unlocking);
		}
	}

	private void StateUnlocking()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			stateTimer = 0f;
			stateTimerMax = 0.3f;
			unlockSound.Play(base.transform.position);
			if ((bool)shopKeycardPanelMeshRenderer)
			{
				shopKeycardPanelMeshRenderer.material = unlockedMaterial;
			}
		}
		if (!isFixedUpdate)
		{
			hingedPhysGrabObject.OverrideKinematic(0.5f);
			if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
			{
				StateSet(State.Unlocked);
			}
		}
	}

	private void StateUnlocked()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			Object.Destroy(levelColliderObject);
			Collider[] array = hingedColliders;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].enabled = true;
			}
			hingedRigidbody.isKinematic = false;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				hingedRigidbody.AddForce(hingedPhysGrabObject.transform.forward * -1f, ForceMode.Impulse);
			}
		}
	}
}
