using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ItemValuableBox : MonoBehaviour
{
	private class AbsorbingValuable
	{
		public GameObject meshCopy;

		public Vector3 startPosition;

		public Vector3 startScale;

		public Vector3 angularVelocity;

		public float effectiveDuration;

		public float timer;

		public float valueToAdd;
	}

	private class StoredValuableMesh
	{
		public Mesh mesh;

		public Material[] materials;

		public Vector3 scale;
	}

	public enum State
	{
		Idle = 0,
		Open = 1,
		Absorbing = 2,
		Close = 3,
		Full = 4,
		OpenToExtractReady = 5,
		ExtractReady = 6,
		Extracting = 7
	}

	public enum MessageType
	{
		Error = 0,
		Neutral = 1,
		Success = 2
	}

	public enum Message
	{
		TooBig = 0,
		TooFull = 1,
		Extract = 2
	}

	public State currentState;

	public PhysGrabObjectComponentInsideBoxChecker boxChecker;

	public Transform hatch1Transform;

	public Transform hatch2Transform;

	public Transform insidePoint;

	public TextScreen textScreen;

	public Transform textScreenAnimatorTransform;

	public GameObject valuableExtractingPrefab;

	public ParticleSystem breakParticles;

	public float valueLimit = 5000f;

	public ValuableVolume.Type typeLimit = ValuableVolume.Type.Small;

	public AnimationCurve animationCurveOpen;

	public AnimationCurve animationCurveClose;

	public float animationDuration = 0.25f;

	public float minimumOpenDuration = 1f;

	public float extractionDuration = 3f;

	public float extractUpwardSpeed = 2f;

	public float extractRotationSpeed = 90f;

	public float extractMaxDistance = 10f;

	public LocalizedAsset localizedMessageTooBig;

	public LocalizedAsset localizedMessageTooFull;

	public LocalizedAsset localizedMessageExtract;

	public Sound soundOpen;

	public Sound soundClose;

	public Sound soundAbsorb;

	public Sound soundMessageError;

	public Sound soundMessageSuccess;

	public Sound soundMessageNeutral;

	public Vector3 textScreenStartPosition;

	public Vector3 textScreenStartRotation;

	public Vector3 textScreenMidPosition = new Vector3(0f, 0.324f, -0.2635f);

	public Vector3 textScreenMidRotation = new Vector3(90f, 180f, 0f);

	public Vector3 textScreenEndPosition = new Vector3(0f, 0.1f, -0.2636f);

	public Vector3 textScreenEndRotation = new Vector3(90f, 180f, 0f);

	private PhotonView photonView;

	private RoomVolumeCheck roomVolumeCheck;

	private const float absorbAnimationDuration = 0.12f;

	private bool stateStart;

	private float stateTimer;

	private float currentValue;

	private List<PhysGrabObject> validObjectsInBox = new List<PhysGrabObject>();

	private List<AbsorbingValuable> activeAbsorptions = new List<AbsorbingValuable>();

	private Dictionary<PhysGrabObject, float> ungrabbedTimers = new Dictionary<PhysGrabObject, float>();

	private float showValueDelayTimer;

	private Vector3 textScreenOriginalPosition;

	private Quaternion textScreenOriginalRotation;

	private List<StoredValuableMesh> storedMeshes = new List<StoredValuableMesh>();

	private int extractionMeshIndex;

	private float extractionSpawnTimer;

	private float extractionSpawnInterval;

	private bool inExtractionPoint;

	private float extractionCheckTimer;

	private HashSet<PhysGrabObject> tooBigOffenders = new HashSet<PhysGrabObject>();

	private HashSet<PhysGrabObject> tooFullOffenders = new HashSet<PhysGrabObject>();

	private Message? activeStickyMessage;

	private float extractionValue;

	private static HashSet<PhysGrabObject> claimedValuables = new HashSet<PhysGrabObject>();

	public float CurrentValue => currentValue;

	public float ExtractionValue => extractionValue;

	public bool InExtractionPoint => inExtractionPoint;

	private void SetStartPosition()
	{
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenStartPosition = textScreenAnimatorTransform.localPosition;
			textScreenStartRotation = textScreenAnimatorTransform.localEulerAngles;
		}
	}

	private void ResetToStartPosition()
	{
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenAnimatorTransform.localPosition = textScreenStartPosition;
			textScreenAnimatorTransform.localEulerAngles = textScreenStartRotation;
		}
	}

	private void SetMidPosition()
	{
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenMidPosition = textScreenAnimatorTransform.localPosition;
			textScreenMidRotation = textScreenAnimatorTransform.localEulerAngles;
		}
	}

	private void ApplyMidPosition()
	{
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenAnimatorTransform.localPosition = textScreenMidPosition;
			textScreenAnimatorTransform.localEulerAngles = textScreenMidRotation;
		}
	}

	private void SetEndPosition()
	{
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenEndPosition = textScreenAnimatorTransform.localPosition;
			textScreenEndRotation = textScreenAnimatorTransform.localEulerAngles;
		}
	}

	private void ApplyEndPosition()
	{
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenAnimatorTransform.localPosition = textScreenEndPosition;
			textScreenAnimatorTransform.localEulerAngles = textScreenEndRotation;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		claimedValuables = new HashSet<PhysGrabObject>();
	}

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		roomVolumeCheck = GetComponent<RoomVolumeCheck>();
		boxChecker.onObjectsFound.AddListener(OnObjectsFound);
		boxChecker.onNoObjectsFound.AddListener(OnNoObjectsFound);
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenOriginalPosition = textScreenAnimatorTransform.localPosition;
			textScreenOriginalRotation = textScreenAnimatorTransform.localRotation;
		}
		if ((bool)textScreen)
		{
			textScreen.SetValue((int)currentValue);
		}
	}

	private void Update()
	{
		StateMachine();
		UpdateAbsorptions();
		ShowValueDelayLogic();
		ExtractionPointCheck();
	}

	private void OnDisable()
	{
		CleanUpAbsorptions();
		tooBigOffenders.Clear();
		tooFullOffenders.Clear();
		activeStickyMessage = null;
	}

	private void OnDestroy()
	{
		CleanUpAbsorptions();
		DestroyEffect();
	}

	private void OnObjectsFound(List<PhysGrabObject> foundObjects)
	{
		validObjectsInBox.Clear();
		HashSet<PhysGrabObject> hashSet = new HashSet<PhysGrabObject>();
		HashSet<PhysGrabObject> hashSet2 = new HashSet<PhysGrabObject>();
		foreach (PhysGrabObject foundObject in foundObjects)
		{
			ValuableObject component = foundObject.GetComponent<ValuableObject>();
			if (!component)
			{
				continue;
			}
			if (component.volumeType > typeLimit)
			{
				hashSet.Add(foundObject);
				continue;
			}
			if (currentValue + component.dollarValueCurrent > valueLimit)
			{
				hashSet2.Add(foundObject);
			}
			validObjectsInBox.Add(foundObject);
		}
		tooBigOffenders = hashSet;
		tooFullOffenders = hashSet2;
		UpdateStickyMessage();
		if (validObjectsInBox.Count > 0)
		{
			UpdateTextScreen();
		}
	}

	private void OnNoObjectsFound()
	{
		validObjectsInBox.Clear();
		tooBigOffenders.Clear();
		tooFullOffenders.Clear();
		UpdateStickyMessage();
	}

	private void UpdateStickyMessage()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		Message? message = null;
		if (tooBigOffenders.Count > 0)
		{
			message = Message.TooBig;
		}
		else if (tooFullOffenders.Count > 0)
		{
			message = Message.TooFull;
		}
		if (message != activeStickyMessage)
		{
			activeStickyMessage = message;
			if (message.HasValue)
			{
				ScreenMessage(message.Value, MessageType.Error);
			}
			else
			{
				ScreenMessageClear();
			}
		}
	}

	private void StateSet(State newState)
	{
		if (currentState != newState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, (int)newState);
			}
			else
			{
				StateSetRPC((int)newState);
			}
		}
	}

	[PunRPC]
	private void StateSetRPC(int newState, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			if (currentState != (State)newState)
			{
				stateStart = true;
				currentState = (State)newState;
			}
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Open:
			StateOpen();
			break;
		case State.Absorbing:
			StateAbsorbing();
			break;
		case State.Close:
			StateClose();
			break;
		case State.Full:
			StateFull();
			break;
		case State.OpenToExtractReady:
			StateOpenToExtractReady();
			break;
		case State.ExtractReady:
			StateExtractReady();
			break;
		case State.Extracting:
			StateExtracting();
			break;
		}
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			ResetHatches();
			CleanUpDestroyedClaims();
			ungrabbedTimers.Clear();
			if (showValueDelayTimer <= 0f && (bool)textScreen)
			{
				textScreen.SetValue((int)currentValue);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (currentValue >= valueLimit)
			{
				StateSet(State.Full);
			}
			else if (validObjectsInBox.Count > 0)
			{
				StateSet(State.Open);
			}
		}
	}

	private void StateOpen()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			soundOpen.Play(base.transform.position);
			UpdateTextScreen();
		}
		float num = Mathf.Clamp01(stateTimer / animationDuration);
		AnimateHatchesOpen(num);
		stateTimer += Time.deltaTime;
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		bool num2 = num >= 1f;
		bool flag = stateTimer >= minimumOpenDuration;
		if (!num2)
		{
			return;
		}
		for (int num3 = validObjectsInBox.Count - 1; num3 >= 0; num3--)
		{
			PhysGrabObject physGrabObject = validObjectsInBox[num3];
			if (physGrabObject.grabbed)
			{
				ungrabbedTimers.Remove(physGrabObject);
			}
			else if (claimedValuables.Contains(physGrabObject))
			{
				ungrabbedTimers.Remove(physGrabObject);
				validObjectsInBox.RemoveAt(num3);
			}
			else
			{
				if (!ungrabbedTimers.ContainsKey(physGrabObject))
				{
					ungrabbedTimers[physGrabObject] = 0f;
				}
				ungrabbedTimers[physGrabObject] += Time.deltaTime;
				if (ungrabbedTimers[physGrabObject] >= 0.02f)
				{
					ValuableObject component = physGrabObject.GetComponent<ValuableObject>();
					if (!component || !(currentValue + component.dollarValueCurrent > valueLimit))
					{
						ungrabbedTimers.Remove(physGrabObject);
						validObjectsInBox.RemoveAt(num3);
						claimedValuables.Add(physGrabObject);
						StartAbsorb(physGrabObject);
						StateSet(State.Absorbing);
						return;
					}
					tooFullOffenders.Add(physGrabObject);
					UpdateStickyMessage();
					ungrabbedTimers.Remove(physGrabObject);
					validObjectsInBox.RemoveAt(num3);
				}
			}
		}
		if ((validObjectsInBox.Count == 0) & flag)
		{
			StateSet(State.Close);
		}
	}

	private void StateAbsorbing()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			soundAbsorb.Play(base.transform.position);
		}
		stateTimer += Time.deltaTime;
		if (SemiFunc.IsMasterClientOrSingleplayer() && activeAbsorptions.Count == 0)
		{
			if (currentValue >= valueLimit)
			{
				StateSet(State.Full);
			}
			else
			{
				StateSet(State.Close);
			}
		}
	}

	private void UpdateAbsorptions()
	{
		if (activeAbsorptions.Count == 0)
		{
			return;
		}
		for (int num = activeAbsorptions.Count - 1; num >= 0; num--)
		{
			AbsorbingValuable absorbingValuable = activeAbsorptions[num];
			if (absorbingValuable == null || !absorbingValuable.meshCopy)
			{
				if (absorbingValuable != null && (bool)absorbingValuable.meshCopy)
				{
					UnityEngine.Object.Destroy(absorbingValuable.meshCopy);
				}
				activeAbsorptions.RemoveAt(num);
			}
			else
			{
				try
				{
					float num2 = Mathf.Clamp01(absorbingValuable.timer / (absorbingValuable.effectiveDuration * 2.2f));
					float t = num2 * num2 * num2;
					absorbingValuable.meshCopy.transform.position = Vector3.Lerp(absorbingValuable.startPosition, insidePoint.position, t);
					absorbingValuable.meshCopy.transform.localScale = Vector3.Lerp(absorbingValuable.startScale, Vector3.zero, t);
					absorbingValuable.meshCopy.transform.rotation *= Quaternion.Euler(absorbingValuable.angularVelocity * 57.29578f * Time.deltaTime);
					absorbingValuable.timer += Time.deltaTime;
					if (num2 >= 1f)
					{
						UnityEngine.Object.Destroy(absorbingValuable.meshCopy);
						if (SemiFunc.IsMasterClientOrSingleplayer())
						{
							float num3 = currentValue + absorbingValuable.valueToAdd;
							num3 = Mathf.Min(num3, valueLimit);
							UpdateValue(num3);
						}
						activeAbsorptions.RemoveAt(num);
					}
				}
				catch (Exception ex)
				{
					Debug.LogWarning("ItemValuableBox UpdateAbsorptions exception, force cleaning entry: " + ex.Message);
					if ((bool)absorbingValuable.meshCopy)
					{
						UnityEngine.Object.Destroy(absorbingValuable.meshCopy);
					}
					activeAbsorptions.RemoveAt(num);
				}
			}
		}
	}

	private void CleanUpAbsorptions()
	{
		for (int num = activeAbsorptions.Count - 1; num >= 0; num--)
		{
			AbsorbingValuable absorbingValuable = activeAbsorptions[num];
			if (absorbingValuable != null && (bool)absorbingValuable.meshCopy)
			{
				UnityEngine.Object.Destroy(absorbingValuable.meshCopy);
			}
		}
		activeAbsorptions.Clear();
	}

	private void StateClose()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			soundClose.Play(base.transform.position);
		}
		float num = Mathf.Clamp01(stateTimer / animationDuration);
		AnimateHatchesClose(num);
		stateTimer += Time.deltaTime;
		if (SemiFunc.IsMasterClientOrSingleplayer() && num >= 1f)
		{
			StateSet(State.Idle);
		}
	}

	private void StateFull()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			ResetHatches();
		}
	}

	private void StateOpenToExtractReady()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			soundOpen.Play(base.transform.position);
		}
		float num = Mathf.Clamp01(stateTimer / animationDuration);
		AnimateHatchesOpen(num);
		stateTimer += Time.deltaTime;
		if (SemiFunc.IsMasterClientOrSingleplayer() && num >= 1f)
		{
			StateSet(State.ExtractReady);
		}
	}

	private void StateExtractReady()
	{
		if (stateStart)
		{
			stateStart = false;
			if ((bool)textScreen)
			{
				textScreen.UpdateText(localizedMessageExtract?.GetLocalizedString() ?? "Extract", Color.green, Color.green);
			}
		}
	}

	private void StateExtracting()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = 0f;
			extractionMeshIndex = 0;
			extractionSpawnTimer = 0f;
			extractionSpawnInterval = ((storedMeshes.Count > 0) ? (extractionDuration / (float)storedMeshes.Count) : extractionDuration);
			if ((bool)textScreen)
			{
				textScreen.UpdateText(localizedMessageExtract?.GetLocalizedString() ?? "Extract", Color.green, Color.green);
			}
		}
		extractionSpawnTimer += Time.deltaTime;
		while (extractionMeshIndex < storedMeshes.Count && extractionSpawnTimer >= extractionSpawnInterval)
		{
			extractionSpawnTimer -= extractionSpawnInterval;
			SpawnExtractingValuable(storedMeshes[extractionMeshIndex]);
			extractionMeshIndex++;
		}
		stateTimer += Time.deltaTime;
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= extractionDuration)
		{
			storedMeshes.Clear();
			UpdateValue(0f);
			StateSet(State.Close);
		}
	}

	private void SpawnExtractingValuable(StoredValuableMesh storedMesh)
	{
		if ((bool)valuableExtractingPrefab)
		{
			ValuableExtracting component = UnityEngine.Object.Instantiate(valuableExtractingPrefab, insidePoint.position, Quaternion.identity).GetComponent<ValuableExtracting>();
			if ((bool)component)
			{
				component.Initialize(storedMesh.mesh, storedMesh.materials, storedMesh.scale, extractUpwardSpeed, extractRotationSpeed, extractMaxDistance);
			}
		}
	}

	private void AnimateHatchesOpen(float t)
	{
		float num = animationCurveOpen.Evaluate(t);
		float num2 = -40f;
		float num3 = 40f;
		float num4 = 0.5f;
		hatch1Transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, num2, num));
		hatch2Transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, num3, num));
		Vector3 localScale = hatch1Transform.localScale;
		Vector3 localScale2 = hatch2Transform.localScale;
		localScale.x = Mathf.Lerp(1f, num4, num);
		localScale2.x = Mathf.Lerp(1f, num4, num);
		hatch1Transform.localScale = localScale;
		hatch2Transform.localScale = localScale2;
		if ((bool)textScreenAnimatorTransform)
		{
			if (num < 0.5f)
			{
				float t2 = num * 2f;
				textScreenAnimatorTransform.localPosition = Vector3.Lerp(textScreenOriginalPosition, textScreenMidPosition, t2);
				textScreenAnimatorTransform.localRotation = Quaternion.Slerp(textScreenOriginalRotation, Quaternion.Euler(textScreenMidRotation), t2);
			}
			else
			{
				float t3 = (num - 0.5f) * 2f;
				textScreenAnimatorTransform.localPosition = Vector3.Lerp(textScreenMidPosition, textScreenEndPosition, t3);
				textScreenAnimatorTransform.localRotation = Quaternion.Slerp(Quaternion.Euler(textScreenMidRotation), Quaternion.Euler(textScreenEndRotation), t3);
			}
		}
	}

	private void AnimateHatchesClose(float t)
	{
		float num = animationCurveClose.Evaluate(t);
		float num2 = -40f;
		float num3 = 40f;
		float num4 = 0.5f;
		hatch1Transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(num2, 0f, num));
		hatch2Transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(num3, 0f, num));
		Vector3 localScale = hatch1Transform.localScale;
		Vector3 localScale2 = hatch2Transform.localScale;
		localScale.x = Mathf.Lerp(num4, 1f, num);
		localScale2.x = Mathf.Lerp(num4, 1f, num);
		hatch1Transform.localScale = localScale;
		hatch2Transform.localScale = localScale2;
		if ((bool)textScreenAnimatorTransform)
		{
			if (num < 0.5f)
			{
				float t2 = num * 2f;
				textScreenAnimatorTransform.localPosition = Vector3.Lerp(textScreenEndPosition, textScreenMidPosition, t2);
				textScreenAnimatorTransform.localRotation = Quaternion.Slerp(Quaternion.Euler(textScreenEndRotation), Quaternion.Euler(textScreenMidRotation), t2);
			}
			else
			{
				float t3 = (num - 0.5f) * 2f;
				textScreenAnimatorTransform.localPosition = Vector3.Lerp(textScreenMidPosition, textScreenOriginalPosition, t3);
				textScreenAnimatorTransform.localRotation = Quaternion.Slerp(Quaternion.Euler(textScreenMidRotation), textScreenOriginalRotation, t3);
			}
		}
	}

	private void ResetHatches()
	{
		hatch1Transform.localEulerAngles = Vector3.zero;
		hatch2Transform.localEulerAngles = Vector3.zero;
		hatch1Transform.localScale = Vector3.one;
		hatch2Transform.localScale = Vector3.one;
		if ((bool)textScreenAnimatorTransform)
		{
			textScreenAnimatorTransform.localPosition = textScreenOriginalPosition;
			textScreenAnimatorTransform.localRotation = textScreenOriginalRotation;
		}
	}

	private void StartAbsorb(PhysGrabObject target)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("StartAbsorbRPC", RpcTarget.All, target.photonView.ViewID);
		}
		else
		{
			StartAbsorbLocal(target);
		}
	}

	private void StartAbsorbLocal(PhysGrabObject target)
	{
		AbsorbingValuable absorbingValuable = new AbsorbingValuable();
		absorbingValuable.meshCopy = CreateMeshCopy(target);
		absorbingValuable.startPosition = absorbingValuable.meshCopy.transform.position;
		absorbingValuable.startScale = absorbingValuable.meshCopy.transform.localScale;
		absorbingValuable.angularVelocity = target.rbAngularVelocity;
		absorbingValuable.timer = 0f;
		ValuableObject component = target.GetComponent<ValuableObject>();
		absorbingValuable.valueToAdd = (component ? component.dollarValueCurrent : 0f);
		Vector3 rbVelocity = target.rbVelocity;
		Vector3 vector = insidePoint.position - absorbingValuable.startPosition;
		float magnitude = vector.magnitude;
		Vector3 normalized = vector.normalized;
		float num = Vector3.Dot(rbVelocity, normalized);
		if (num > 0.1f)
		{
			float num2 = magnitude / num;
			absorbingValuable.effectiveDuration = Mathf.Min(0.12f, num2);
		}
		else
		{
			absorbingValuable.effectiveDuration = 0.12f;
		}
		if (float.IsNaN(absorbingValuable.effectiveDuration) || float.IsInfinity(absorbingValuable.effectiveDuration))
		{
			absorbingValuable.effectiveDuration = 0.1f;
		}
		absorbingValuable.effectiveDuration = Mathf.Clamp(absorbingValuable.effectiveDuration, 0.03f, 5f);
		StoreMeshData(target);
		activeAbsorptions.Add(absorbingValuable);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			target.DestroyPhysGrabObject();
		}
	}

	private void StoreMeshData(PhysGrabObject target)
	{
		MeshRenderer[] componentsInChildren = target.GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			MeshFilter component = meshRenderer.GetComponent<MeshFilter>();
			if ((bool)component)
			{
				StoredValuableMesh storedValuableMesh = new StoredValuableMesh();
				storedValuableMesh.mesh = component.sharedMesh;
				storedValuableMesh.materials = meshRenderer.sharedMaterials;
				storedValuableMesh.scale = meshRenderer.transform.lossyScale;
				storedMeshes.Add(storedValuableMesh);
			}
		}
	}

	[PunRPC]
	private void StartAbsorbRPC(int targetViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(targetViewID);
		if ((bool)photonView)
		{
			PhysGrabObject component = photonView.GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				StartAbsorbLocal(component);
			}
		}
	}

	private GameObject CreateMeshCopy(PhysGrabObject target)
	{
		GameObject gameObject = new GameObject("AbsorbingMesh");
		gameObject.transform.position = target.transform.position;
		gameObject.transform.rotation = target.transform.rotation;
		gameObject.transform.localScale = Vector3.one;
		MeshRenderer[] componentsInChildren = target.GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			MeshFilter component = meshRenderer.GetComponent<MeshFilter>();
			if ((bool)component)
			{
				GameObject obj = new GameObject("MeshCopy");
				obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
				obj.transform.position = meshRenderer.transform.position;
				obj.transform.rotation = meshRenderer.transform.rotation;
				obj.transform.localScale = meshRenderer.transform.lossyScale;
				obj.AddComponent<MeshFilter>().sharedMesh = component.sharedMesh;
				obj.AddComponent<MeshRenderer>().sharedMaterials = meshRenderer.sharedMaterials;
			}
		}
		return gameObject;
	}

	private void UpdateValue(float newValue)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateValueRPC", RpcTarget.All, newValue);
			}
			else
			{
				UpdateValueRPC(newValue);
			}
		}
	}

	[PunRPC]
	private void UpdateValueRPC(float value, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			currentValue = value;
			UpdateTextScreen();
			showValueDelayTimer = 1.3f;
		}
	}

	private void UpdateTextScreen()
	{
		float f = currentValue / valueLimit * 100f;
		string newText = Mathf.RoundToInt(f) + "%";
		Color color = SemiFunc.ColorDifficultyGet(0f, 100f, f);
		if ((bool)textScreen)
		{
			textScreen.UpdateText(newText, color, color);
		}
	}

	public void ScreenMessage(Message message, MessageType messageType)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ScreenMessageRPC", RpcTarget.All, (int)message, (int)messageType);
		}
		else
		{
			ScreenMessageLocal(message, messageType);
		}
	}

	[PunRPC]
	private void ScreenMessageRPC(int message, int messageType)
	{
		ScreenMessageLocal((Message)message, (MessageType)messageType);
	}

	private void ScreenMessageLocal(Message message, MessageType messageType)
	{
		Color color = messageType switch
		{
			MessageType.Error => Color.red, 
			MessageType.Success => Color.green, 
			_ => Color.yellow, 
		};
		string newText = message switch
		{
			Message.TooBig => localizedMessageTooBig?.GetLocalizedString() ?? "Too big", 
			Message.TooFull => localizedMessageTooFull?.GetLocalizedString() ?? "Too full", 
			Message.Extract => localizedMessageExtract?.GetLocalizedString() ?? "Extract", 
			_ => "", 
		};
		switch (messageType)
		{
		case MessageType.Error:
			if (soundMessageError != null)
			{
				soundMessageError.Play(base.transform.position);
			}
			break;
		case MessageType.Success:
			if (soundMessageSuccess != null)
			{
				soundMessageSuccess.Play(base.transform.position);
			}
			break;
		case MessageType.Neutral:
			if (soundMessageNeutral != null)
			{
				soundMessageNeutral.Play(base.transform.position);
			}
			break;
		}
		if (message == Message.Extract && currentState != State.OpenToExtractReady && currentState != State.ExtractReady && currentState != State.Extracting)
		{
			StateSet(State.OpenToExtractReady);
		}
		if ((bool)textScreen)
		{
			textScreen.UpdateText(newText, color, color);
		}
	}

	private void ScreenMessageClear()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ScreenMessageClearRPC", RpcTarget.All);
		}
		else
		{
			ScreenMessageClearLocal();
		}
	}

	[PunRPC]
	private void ScreenMessageClearRPC()
	{
		ScreenMessageClearLocal();
	}

	private void ScreenMessageClearLocal()
	{
		if ((bool)textScreen)
		{
			textScreen.SetValue((int)currentValue);
		}
	}

	private void ShowValueDelayLogic()
	{
		if (!(showValueDelayTimer > 0f))
		{
			return;
		}
		showValueDelayTimer -= Time.deltaTime;
		if (showValueDelayTimer <= 0f)
		{
			showValueDelayTimer = 0f;
			if ((bool)textScreen)
			{
				textScreen.SetValue((int)currentValue);
			}
		}
	}

	private void DestroyEffect()
	{
		if (currentValue > 0f && (bool)WorldSpaceUIParent.instance)
		{
			WorldSpaceUIParent.instance.ValueLostCreate(base.transform.position, (int)currentValue);
		}
		if ((bool)breakParticles)
		{
			breakParticles.Play(withChildren: true);
		}
	}

	public void ExplodeValuableBox()
	{
		DestroyEffect();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			UpdateValue(0f);
		}
		else
		{
			currentValue = 0f;
			if ((bool)textScreen)
			{
				textScreen.SetValue(0);
			}
		}
		base.gameObject.SetActive(value: false);
	}

	public void TriggerExtractReady()
	{
		StateSet(State.OpenToExtractReady);
	}

	public void TriggerExtracting()
	{
		extractionValue = currentValue;
		StateSet(State.Extracting);
	}

	public void CancelExtraction()
	{
		if (currentState == State.OpenToExtractReady || currentState == State.ExtractReady || currentState == State.Extracting)
		{
			StateSet(State.Close);
		}
	}

	private void ExtractionPointCheck()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !roomVolumeCheck)
		{
			return;
		}
		if (extractionCheckTimer > 0f)
		{
			extractionCheckTimer -= Time.deltaTime;
			return;
		}
		extractionCheckTimer = 0.5f;
		bool flag = inExtractionPoint;
		inExtractionPoint = roomVolumeCheck.inExtractionPoint;
		if (inExtractionPoint && !flag)
		{
			AddToExtractionHaul();
		}
		else if (!inExtractionPoint & flag)
		{
			RemoveFromExtractionHaul();
		}
	}

	private void AddToExtractionHaul()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !RoundDirector.instance.valuableBoxHaulList.Contains(this))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("AddToExtractionHaulRPC", RpcTarget.All);
			}
			else
			{
				AddToExtractionHaulLocal();
			}
			ScreenMessage(Message.Extract, MessageType.Success);
		}
	}

	[PunRPC]
	private void AddToExtractionHaulRPC(PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			AddToExtractionHaulLocal();
		}
	}

	private void AddToExtractionHaulLocal()
	{
		if (!RoundDirector.instance.valuableBoxHaulList.Contains(this))
		{
			RoundDirector.instance.valuableBoxHaulList.Add(this);
		}
	}

	private void RemoveFromExtractionHaul()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (RoundDirector.instance.valuableBoxHaulList.Contains(this))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("RemoveFromExtractionHaulRPC", RpcTarget.All);
			}
			else
			{
				RemoveFromExtractionHaulLocal();
			}
		}
		if (currentState == State.OpenToExtractReady || currentState == State.ExtractReady)
		{
			StateSet(State.Close);
		}
	}

	[PunRPC]
	private void RemoveFromExtractionHaulRPC(PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			RemoveFromExtractionHaulLocal();
		}
	}

	private void RemoveFromExtractionHaulLocal()
	{
		if (RoundDirector.instance.valuableBoxHaulList.Contains(this))
		{
			RoundDirector.instance.valuableBoxHaulList.Remove(this);
		}
	}

	public void OnExtracted()
	{
		RemoveFromExtractionHaul();
		inExtractionPoint = false;
	}

	private void CleanUpDestroyedClaims()
	{
		List<PhysGrabObject> list = new List<PhysGrabObject>();
		foreach (PhysGrabObject claimedValuable in claimedValuables)
		{
			if (claimedValuable == null)
			{
				list.Add(claimedValuable);
			}
		}
		foreach (PhysGrabObject item in list)
		{
			claimedValuables.Remove(item);
		}
	}
}
