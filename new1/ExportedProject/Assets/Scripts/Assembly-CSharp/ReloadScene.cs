using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ReloadScene : MonoBehaviour, IPunObservable
{
	private sealed class ListenerHandoff
	{
		private enum State
		{
			Holding = 0,
			Released = 1
		}

		private readonly Scene source;

		private readonly string target;

		private readonly AudioListener outgoing;

		private AudioListener incoming;

		private AudioListenerFollow incomingFollow;

		private State state;

		public GameObject OutgoingObject
		{
			get
			{
				if (!outgoing)
				{
					return null;
				}
				return outgoing.gameObject;
			}
		}

		private ListenerHandoff(Scene _source, string _target, AudioListener _outgoing)
		{
			source = _source;
			target = _target;
			outgoing = _outgoing;
		}

		public static ListenerHandoff Begin(Scene _source, string _target)
		{
			if (activeListenerHandoff != null)
			{
				activeListenerHandoff.Release();
			}
			AudioListener audioListener = ListenerFind(_source);
			if (!audioListener)
			{
				Debug.LogWarning("scene handoff has no outgoing listener.. continuing the load");
				return null;
			}
			ListenerHandoff listenerHandoff = new ListenerHandoff(_source, _target, audioListener);
			AudioListenerFollow component = audioListener.GetComponent<AudioListenerFollow>();
			if ((bool)component)
			{
				component.enabled = false;
			}
			audioListener.transform.SetParent(null, worldPositionStays: true);
			Camera[] componentsInChildren = audioListener.GetComponentsInChildren<Camera>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			activeListenerHandoff = listenerHandoff;
			return listenerHandoff;
		}

		public void Incoming(AudioListener _listener, AudioListenerFollow _follow)
		{
			if (state != State.Holding || !_listener || _listener == outgoing)
			{
				return;
			}
			Scene scene = _listener.gameObject.scene;
			if (!(scene.handle == source.handle) && !(scene.name != target))
			{
				if ((bool)incoming && incoming != _listener)
				{
					_listener.enabled = false;
					Debug.LogWarning("scene handoff found another incoming listener... keeping the first one");
				}
				else
				{
					incoming = _listener;
					incomingFollow = _follow;
					incoming.enabled = false;
				}
			}
		}

		public void Complete(Scene _scene)
		{
			if (state != State.Holding)
			{
				return;
			}
			try
			{
				if (!_scene.IsValid())
				{
					return;
				}
				if (!incoming || incoming.gameObject.scene.handle != _scene.handle)
				{
					incoming = ListenerFind(_scene);
					incomingFollow = (incoming ? incoming.GetComponent<AudioListenerFollow>() : null);
				}
				if (!incoming)
				{
					Debug.LogWarning("scene handoff has no incoming listener... continuing the load");
				}
				else if ((bool)incomingFollow)
				{
					Camera main = Camera.main;
					if ((bool)main && main.gameObject.scene.handle == _scene.handle)
					{
						incomingFollow.HandoffPoseSet(main);
					}
					else
					{
						Debug.LogWarning("scene handoff camera is not ready.. waiting for the incoming camera");
					}
				}
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				Release();
			}
		}

		public void Release()
		{
			if (state == State.Released)
			{
				return;
			}
			state = State.Released;
			if (activeListenerHandoff == this)
			{
				activeListenerHandoff = null;
			}
			if ((bool)incoming)
			{
				if ((bool)outgoing)
				{
					outgoing.enabled = false;
				}
				incoming.enabled = true;
			}
		}

		public void SceneUnloaded(Scene _scene)
		{
			if (_scene.handle == source.handle || ((bool)incoming && _scene.handle == incoming.gameObject.scene.handle))
			{
				Release();
			}
		}
	}

	private sealed class FirstLegHandoff
	{
		private readonly RunManager owner;

		private readonly Scene source;

		private int token;

		private PhotonNetwork.SceneLoadScope scope;

		private ListenerHandoff listenerHandoff;

		public FirstLegHandoff(RunManager _owner, Scene _source)
		{
			owner = _owner;
			source = _source;
		}

		public void Configure()
		{
			PhotonNetwork.SceneLoadScopeCancelPending();
			scope = PhotonNetwork.SceneLoadScopeCreate(source, "Reload", Valid, Prepare, Retire, Loaded, SemiFunc.IsMultiplayer(), _deferCompletion: true, _allowUnstartedFallback: true);
		}

		private bool Valid()
		{
			if (!owner)
			{
				return false;
			}
			if (token == 0)
			{
				return owner.SceneHandoffFirstLegAvailable;
			}
			return owner.SceneHandoffValid(token);
		}

		private void Prepare()
		{
			token = owner.SceneHandoffFirstLegBegin(source.handle);
			if (!owner.SceneHandoffValid(token))
			{
				throw new InvalidOperationException("first scene handoff got cancelled");
			}
			owner.SceneHandoffNativePendingSet(token, _pending: true);
		}

		private void Retire()
		{
			if (!source.isLoaded)
			{
				return;
			}
			listenerHandoff = ListenerHandoff.Begin(source, "Reload");
			if ((bool)LevelGenerator.Instance && LevelGenerator.Instance.gameObject.scene.handle == source.handle)
			{
				LevelGenerator.Instance.GenerateCancel();
			}
			PhotonView photonView = PhotonNetwork.GetPhotonView(1);
			if ((bool)photonView && photonView.gameObject.scene.handle == source.handle)
			{
				photonView.ViewID = 0;
				photonView.enabled = false;
			}
			GameObject[] rootGameObjects = source.GetRootGameObjects();
			foreach (GameObject gameObject in rootGameObjects)
			{
				if ((bool)gameObject && gameObject != listenerHandoff?.OutgoingObject)
				{
					gameObject.SetActive(value: false);
				}
			}
		}

		private void Loaded(Scene _scene, bool _cancelled)
		{
			bool flag = true;
			try
			{
				listenerHandoff?.Complete(_scene);
				if (_cancelled || !Valid())
				{
					scope.Cancel();
					if ((bool)owner)
					{
						owner.SceneHandoffCancel();
					}
					return;
				}
				(SceneManager.UnloadSceneAsync(source, UnloadSceneOptions.UnloadAllEmbeddedSceneObjects) ?? throw new InvalidOperationException("old main scene unload never started")).completed += (AsyncOperation _operation) =>
				{
					try
					{
						if (!Valid())
						{
							Finish(_scene);
						}
						else
						{
							(Resources.UnloadUnusedAssets() ?? throw new InvalidOperationException("unused asset unload never started")).completed += (AsyncOperation _cleanupOperation) =>
							{
								Finish(_scene);
							};
						}
					}
					catch (Exception exception2)
					{
						try
						{
							scope.Cancel();
							Debug.LogException(exception2);
							if ((bool)owner)
							{
								owner.SceneHandoffCancel();
							}
						}
						finally
						{
							Finish(_scene);
						}
					}
				};
				flag = false;
			}
			catch (Exception exception)
			{
				scope.Cancel();
				Debug.LogException(exception);
				if ((bool)owner)
				{
					owner.SceneHandoffCancel();
				}
			}
			finally
			{
				if (flag)
				{
					if ((bool)owner)
					{
						owner.SceneHandoffNativePendingSet(token, _pending: false);
					}
					scope.Release();
				}
			}
		}

		private void Finish(Scene _scene)
		{
			try
			{
				if ((bool)owner)
				{
					owner.SceneHandoffNativePendingSet(token, _pending: false);
					if (owner.SceneHandoffValid(token))
					{
						owner.SceneHandoffAdvance(token, _scene.handle);
					}
				}
			}
			catch (Exception exception)
			{
				scope.Cancel();
				Debug.LogException(exception);
				if ((bool)owner)
				{
					owner.SceneHandoffCancel();
				}
			}
			finally
			{
				if ((bool)owner)
				{
					owner.SceneHandoffNativePendingSet(token, _pending: false);
				}
				scope.Release();
			}
			ReloadScene reloadScene = ReloadSceneFind(_scene);
			if ((bool)reloadScene)
			{
				reloadScene.HandoffSetup();
			}
		}
	}

	private PhotonView photonview;

	public int PlayersReady;

	private List<Player> PlayersReadyList = new List<Player>();

	private bool Restarting;

	private float minTime = 0.1f;

	private RunManager handoffOwner;

	private int handoffToken;

	private Scene sourceScene;

	private PhotonNetwork.SceneLoadScope sceneLoadScope;

	private ListenerHandoff listenerHandoff;

	private static ListenerHandoff activeListenerHandoff;

	[PunRPC]
	private void PlayerReady(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!PlayersReadyList.Contains(_info.Sender))
		{
			PlayersReadyList.Add(_info.Sender);
			PlayersReady++;
		}
	}

	private void Awake()
	{
		photonview = GetComponent<PhotonView>();
		sourceScene = base.gameObject.scene;
		if (activeListenerHandoff != null)
		{
			ListenerHandoffIncoming(ListenerFind(sourceScene), null);
		}
	}

	private void Start()
	{
		if (SemiFunc.IsMultiplayer() || ((bool)RunManager.instance && RunManager.instance.SceneHandoffActive))
		{
			handoffOwner = RunManager.instance;
		}
		if (SemiFunc.IsMultiplayer())
		{
			photonview.RPC("PlayerReady", RpcTarget.MasterClient);
		}
		HandoffSetup();
	}

	private bool HandoffSetup()
	{
		if (!handoffOwner)
		{
			return true;
		}
		if (handoffOwner.SceneHandoffFirstLegPending)
		{
			return false;
		}
		if (sceneLoadScope != null)
		{
			return HandoffValid();
		}
		handoffToken = handoffOwner.SceneHandoffBegin(sourceScene.handle);
		if (!HandoffValid())
		{
			return false;
		}
		try
		{
			sceneLoadScope = PhotonNetwork.SceneLoadScopeCreate(sourceScene, "Main", HandoffValid, HandoffPrepare, HandoffRetire, HandoffLoaded, SemiFunc.IsMultiplayer());
		}
		catch (Exception exception)
		{
			Debug.LogError("the scene handoff couldn't start in the reload scene... the exception below shows why... sending this player to the menu");
			Debug.LogException(exception);
			handoffOwner.SceneHandoffCancel();
			return false;
		}
		return true;
	}

	private bool HandoffValid()
	{
		if ((bool)handoffOwner)
		{
			return handoffOwner.SceneHandoffValid(handoffToken);
		}
		return false;
	}

	private void HandoffPrepare()
	{
		if (!HandoffValid())
		{
			throw new InvalidOperationException("scene handoff got cancelled");
		}
		handoffOwner.SceneHandoffNativePendingSet(handoffToken, _pending: true);
		Restarting = true;
	}

	private void HandoffRetire()
	{
		listenerHandoff = ListenerHandoff.Begin(sourceScene, "Main");
		photonview.ViewID = 0;
		photonview.enabled = false;
		if (!sourceScene.isLoaded)
		{
			return;
		}
		GameObject[] rootGameObjects = sourceScene.GetRootGameObjects();
		foreach (GameObject gameObject in rootGameObjects)
		{
			if ((bool)gameObject && gameObject != listenerHandoff?.OutgoingObject)
			{
				gameObject.SetActive(value: false);
			}
		}
	}

	private void HandoffLoaded(Scene _scene, bool _cancelled)
	{
		RunManager _owner = handoffOwner;
		int _token = handoffToken;
		if (!_owner)
		{
			listenerHandoff?.Release();
			return;
		}
		bool flag = true;
		try
		{
			listenerHandoff?.Complete(_scene);
			if (_cancelled || !_owner.SceneHandoffValid(_token))
			{
				sceneLoadScope.Cancel();
				_owner.SceneHandoffCancel();
				return;
			}
			(SceneManager.UnloadSceneAsync(sourceScene, UnloadSceneOptions.UnloadAllEmbeddedSceneObjects) ?? throw new InvalidOperationException("reload scene unload never started")).completed += (AsyncOperation _operation) =>
			{
				if ((bool)_owner)
				{
					_owner.SceneHandoffNativePendingSet(_token, _pending: false);
					if (_owner.SceneHandoffValid(_token))
					{
						_owner.SceneHandoffComplete(_token);
					}
				}
			};
			flag = false;
		}
		catch (Exception exception)
		{
			sceneLoadScope.Cancel();
			Debug.LogException(exception);
			_owner.SceneHandoffCancel();
		}
		finally
		{
			if (flag && (bool)_owner)
			{
				_owner.SceneHandoffNativePendingSet(_token, _pending: false);
			}
		}
	}

	private void OnDestroy()
	{
		listenerHandoff?.Release();
		if (sceneLoadScope == null)
		{
			if ((bool)handoffOwner && handoffOwner.SceneHandoffValid(handoffToken))
			{
				Debug.LogWarning("the reload scene got replaced by a plain scene load... closing the handoff so the next level change still works");
				handoffOwner.SceneHandoffComplete(handoffToken);
			}
		}
		else
		{
			if (sceneLoadScope.IsComplete)
			{
				return;
			}
			sceneLoadScope.Cancel();
			if (!handoffOwner)
			{
				return;
			}
			try
			{
				handoffOwner.SceneHandoffCancel();
			}
			finally
			{
				if (!sceneLoadScope.IsLoading)
				{
					handoffOwner.SceneHandoffNativePendingSet(handoffToken, _pending: false);
				}
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ListenerHandoffReset()
	{
		activeListenerHandoff?.Release();
		activeListenerHandoff = null;
		SceneManager.sceneUnloaded -= ListenerHandoffSceneUnloaded;
		SceneManager.sceneUnloaded += ListenerHandoffSceneUnloaded;
	}

	private static void ListenerHandoffSceneUnloaded(Scene _scene)
	{
		activeListenerHandoff?.SceneUnloaded(_scene);
	}

	internal static void ListenerHandoffIncoming(AudioListener _listener, AudioListenerFollow _follow)
	{
		activeListenerHandoff?.Incoming(_listener, _follow);
	}

	private static AudioListener ListenerFind(Scene _scene)
	{
		if (!_scene.IsValid() || !_scene.isLoaded)
		{
			return null;
		}
		AudioListener audioListener = null;
		GameObject[] rootGameObjects = _scene.GetRootGameObjects();
		for (int i = 0; i < rootGameObjects.Length; i++)
		{
			AudioListener[] componentsInChildren = rootGameObjects[i].GetComponentsInChildren<AudioListener>(includeInactive: true);
			foreach (AudioListener audioListener2 in componentsInChildren)
			{
				if (audioListener2.isActiveAndEnabled)
				{
					if ((bool)audioListener)
					{
						audioListener2.enabled = false;
						Debug.LogWarning("scene handoff found another listener... keeping the first one");
					}
					else
					{
						audioListener = audioListener2;
					}
				}
			}
		}
		return audioListener;
	}

	public static void FirstLegConfigure(Scene _sourceScene)
	{
		RunManager instance = RunManager.instance;
		if ((bool)instance && instance.SceneHandoffFirstLegAvailable && !(_sourceScene.name != "Main") && (!SemiFunc.IsMultiplayer() || (PhotonNetwork.CurrentRoom != null && PhotonNetwork.MasterClient != null)))
		{
			new FirstLegHandoff(instance, _sourceScene).Configure();
		}
	}

	private static ReloadScene ReloadSceneFind(Scene _scene)
	{
		if (!_scene.IsValid() || !_scene.isLoaded)
		{
			return null;
		}
		GameObject[] rootGameObjects = _scene.GetRootGameObjects();
		for (int i = 0; i < rootGameObjects.Length; i++)
		{
			ReloadScene componentInChildren = rootGameObjects[i].GetComponentInChildren<ReloadScene>(includeInactive: true);
			if ((bool)componentInChildren)
			{
				return componentInChildren;
			}
		}
		return null;
	}

	private bool AllPlayersReady()
	{
		Room currentRoom = PhotonNetwork.CurrentRoom;
		if (currentRoom == null || currentRoom.PlayerCount == 0)
		{
			return false;
		}
		foreach (Player value in currentRoom.Players.Values)
		{
			if (!PlayersReadyList.Contains(value))
			{
				return false;
			}
		}
		return true;
	}

	private void Update()
	{
		if (!HandoffSetup())
		{
			return;
		}
		if (minTime > 0f)
		{
			minTime -= Time.deltaTime;
		}
		else
		{
			if (Restarting)
			{
				return;
			}
			if (!SemiFunc.IsMultiplayer())
			{
				if (sceneLoadScope == null || !PhotonNetwork.LoadLevelScopedLocal("Main"))
				{
					SceneManager.LoadSceneAsync("Main");
				}
				Restarting = true;
			}
			else if (PhotonNetwork.IsMasterClient && AllPlayersReady() && (PhotonNetwork.LevelLoadingProgress == 0f || PhotonNetwork.LevelLoadingProgress == 1f))
			{
				PhotonNetwork.AutomaticallySyncScene = true;
				PhotonNetwork.LoadLevel("Main");
				Restarting = true;
			}
		}
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			if (stream.IsWriting)
			{
				stream.SendNext(PlayersReady);
			}
			else
			{
				PlayersReady = (int)stream.ReceiveNext();
			}
		}
	}
}
