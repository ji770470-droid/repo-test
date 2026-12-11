using TMPro;
using UnityEngine;

public class WorldSpaceUIValue : WorldSpaceUIChild
{
	public static WorldSpaceUIValue instance;

	private float showTimer;

	private Vector3 scale;

	private int value;

	private TextMeshProUGUI text;

	private Vector3 newWorldPosition;

	private Vector3 offset;

	private PhysGrabObject currentPhysGrabObject;

	private StaticGrabObject currentStaticGrabObject;

	public AnimationCurve curveIntro;

	public AnimationCurve curveOutro;

	private float curveLerp;

	[Space]
	public Color colorValue;

	public Color colorCost;

	[Space]
	public float textSizeValue;

	public float textSizeCost;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		positionOffset = new Vector3(0f, -0.05f, 0f);
		instance = this;
		scale = base.transform.localScale;
		text = GetComponent<TextMeshProUGUI>();
	}

	protected override void Update()
	{
		base.Update();
		worldPosition = Vector3.Lerp(worldPosition, newWorldPosition, 50f * Time.deltaTime);
		if ((bool)currentPhysGrabObject)
		{
			newWorldPosition = currentPhysGrabObject.centerPoint + offset;
		}
		if ((bool)currentStaticGrabObject && (bool)currentStaticGrabObject.uiPosition)
		{
			newWorldPosition = currentStaticGrabObject.uiPosition.position + offset;
		}
		if (showTimer > 0f)
		{
			showTimer -= Time.deltaTime;
			curveLerp += 10f * Time.deltaTime;
			curveLerp = Mathf.Clamp01(curveLerp);
			base.transform.localScale = scale * curveIntro.Evaluate(curveLerp);
			return;
		}
		curveLerp -= 10f * Time.deltaTime;
		curveLerp = Mathf.Clamp01(curveLerp);
		base.transform.localScale = scale * curveOutro.Evaluate(curveLerp);
		if (curveLerp <= 0f)
		{
			currentPhysGrabObject = null;
			currentStaticGrabObject = null;
		}
	}

	public void Show(PhysGrabObject _grabObject, int _value, bool _cost, Vector3 _offset)
	{
		if ((bool)currentPhysGrabObject && !(currentPhysGrabObject == _grabObject))
		{
			return;
		}
		value = _value;
		if (_cost)
		{
			text.text = "-$" + SemiFunc.DollarGetString(value) + "K";
			text.fontSize = textSizeCost;
		}
		else
		{
			text.text = "$" + SemiFunc.DollarGetString(value);
			text.fontSize = textSizeValue;
		}
		showTimer = 0.1f;
		if (!currentPhysGrabObject)
		{
			offset = _offset;
			currentPhysGrabObject = _grabObject;
			currentStaticGrabObject = null;
			newWorldPosition = currentPhysGrabObject.centerPoint + offset - Vector3.up * 0.1f;
			worldPosition = newWorldPosition;
			if (_cost)
			{
				text.color = colorCost;
			}
			else
			{
				text.color = colorValue;
			}
		}
	}

	public void Show(StaticGrabObject _staticGrabObject, int _value, bool _cost, Vector3 _offset)
	{
		if (_staticGrabObject == null || _staticGrabObject.uiPosition == null || currentPhysGrabObject != null || ((bool)currentStaticGrabObject && !(currentStaticGrabObject == _staticGrabObject)))
		{
			return;
		}
		value = _value;
		if (_cost)
		{
			text.text = "-$" + SemiFunc.DollarGetString(value) + "K";
			text.fontSize = textSizeCost;
		}
		else
		{
			text.text = "$" + SemiFunc.DollarGetString(value);
			text.fontSize = textSizeValue;
		}
		showTimer = 0.1f;
		if (!currentStaticGrabObject)
		{
			offset = _offset;
			currentStaticGrabObject = _staticGrabObject;
			newWorldPosition = currentStaticGrabObject.uiPosition.position + offset - Vector3.up * 0.1f;
			worldPosition = newWorldPosition;
			if (_cost)
			{
				text.color = colorCost;
			}
			else
			{
				text.color = colorValue;
			}
		}
	}
}
