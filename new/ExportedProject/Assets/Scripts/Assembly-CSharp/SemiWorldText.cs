using Photon.Pun;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PhotonView))]
public class SemiWorldText : MonoBehaviourPunCallbacks
{
	public enum RowGrowth
	{
		Upwards = 1,
		Middle = 0,
		Downwards = 2
	}

	private enum State
	{
		Hidden = 0,
		Showing = 1
	}

	[Range(1f, 5f)]
	public float widthMultiplier = 3f;

	public RowGrowth rowGrowth;

	private State currentState;

	private float displayTimer;

	private string currentText;

	private WorldSpaceUITTS textVisual;

	private SemiWorldTextSequence sequenceOwner;

	private void Update()
	{
		if (currentState == State.Showing)
		{
			StateShowing();
		}
	}

	public override void OnDisable()
	{
		base.OnDisable();
		sequenceOwner = null;
		currentState = State.Hidden;
		displayTimer = 0f;
		currentText = null;
		VisualClear();
	}

	private void StateShowing()
	{
		if (displayTimer <= 0f)
		{
			currentState = State.Hidden;
			currentText = null;
		}
		else
		{
			VisualCreate();
			displayTimer = Mathf.Max(0f, displayTimer - Time.deltaTime);
		}
	}

	public void ShowText(string _text, float _duration)
	{
		if (base.isActiveAndEnabled && MessageValid(_text, _duration))
		{
			TextShowLocal(_text, _duration);
		}
	}

	internal void ShowSequenceText(SemiWorldTextSequence _sequence, string _text, float _duration)
	{
		if (base.isActiveAndEnabled && MessageValid(_text, _duration))
		{
			TextShowLocal(_text, _duration);
			sequenceOwner = _sequence;
		}
	}

	internal void HideSequenceText(SemiWorldTextSequence _sequence)
	{
		if (!(sequenceOwner != _sequence))
		{
			sequenceOwner = null;
			currentState = State.Hidden;
			displayTimer = 0f;
			currentText = null;
			VisualClear();
		}
	}

	private void TextShowLocal(string _text, float _duration)
	{
		VisualClear();
		sequenceOwner = null;
		currentText = _text;
		displayTimer = _duration;
		currentState = State.Showing;
		if (displayTimer > 0f)
		{
			VisualCreate();
		}
	}

	internal bool ShowTextFromCommand(string _text, float _duration)
	{
		if (!base.isActiveAndEnabled || !MessageValid(_text, _duration))
		{
			return false;
		}
		ShowText(_text, _duration);
		return true;
	}

	internal bool TextActive()
	{
		if (base.isActiveAndEnabled && currentState == State.Showing)
		{
			return displayTimer > 0f;
		}
		return false;
	}

	private static bool MessageValid(string _text, float _duration)
	{
		if (!string.IsNullOrEmpty(_text) && _duration > 0f && !float.IsNaN(_duration))
		{
			return !float.IsInfinity(_duration);
		}
		return false;
	}

	private void VisualCreate()
	{
		if (!textVisual && (bool)WorldSpaceUIParent.instance)
		{
			textVisual = WorldSpaceUIParent.instance.WorldText(this, currentText, displayTimer);
		}
	}

	private void VisualClear()
	{
		if ((bool)textVisual)
		{
			textVisual.gameObject.SetActive(value: false);
			Object.Destroy(textVisual.gameObject);
			textVisual = null;
		}
	}

	private void OnDrawGizmos()
	{
		Gizmos.matrix = base.transform.localToWorldMatrix;
		float num = 0.2f;
		Vector3 vector = Vector3.zero;
		switch (rowGrowth)
		{
		case RowGrowth.Upwards:
			vector = Vector3.up * num * 0.5f;
			break;
		case RowGrowth.Middle:
			vector = Vector3.zero;
			break;
		case RowGrowth.Downwards:
			vector = Vector3.down * num * 0.5f;
			break;
		}
		Gizmos.color = new Color(0.99f, 0.99f, 1f, 0.75f);
		Gizmos.DrawWireCube(Vector3.zero + vector, new Vector3(1f, num, num));
		Gizmos.color = new Color(0.14f, 1f, 0.23f, 0.4f);
		Gizmos.DrawCube(Vector3.zero + vector, new Vector3(1f, num, num));
	}
}
