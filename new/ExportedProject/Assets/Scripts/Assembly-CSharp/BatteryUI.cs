using UnityEngine;

public class BatteryUI : SemiUI
{
	public static BatteryUI instance;

	private int batteryCurrentBars;

	private int batteryCurrenyBarsMax;

	private int batteryCurrentBarsPrev;

	private float redBlinkTimer;

	private float batteryShowTimer;

	public BatteryVisualLogic batteryVisualLogic;

	private float overrideColorTimer;

	private Color overrideColorTarget;

	private Color overrideColorDefault;

	private float overrideColorLerp;

	private bool overrideColorActive;

	private float denyShakeTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		instance = this;
		batteryCurrentBars = 6;
		base.transform.localScale = Vector3.zero;
	}

	private void BatteryLogic()
	{
		if (!LevelGenerator.Instance.Generated || !SemiFunc.PerSecond(15f, this) || !batteryVisualLogic)
		{
			return;
		}
		if (batteryCurrentBars > batteryCurrenyBarsMax)
		{
			batteryCurrentBars = batteryCurrenyBarsMax;
		}
		if (batteryCurrentBars < 0)
		{
			batteryCurrentBars = 0;
		}
		if (batteryCurrentBarsPrev != batteryCurrentBars)
		{
			batteryVisualLogic.BatteryBarsUpdate(batteryCurrentBars);
			batteryCurrentBarsPrev = batteryCurrentBars;
		}
		if (batteryCurrentBars <= batteryCurrenyBarsMax / 2 && SemiFunc.RunIsLobby())
		{
			float num = 1.8f;
			redBlinkTimer += Time.deltaTime * num;
			if (redBlinkTimer > 0.5f)
			{
				batteryVisualLogic.HideCurrentBar(_hide: true, Color.red);
			}
			else
			{
				batteryVisualLogic.BatteryColorMainReset();
			}
			if (redBlinkTimer > 1f)
			{
				redBlinkTimer = 0f;
				batteryVisualLogic.HideCurrentBar(_hide: false, Color.red);
			}
		}
	}

	protected override void Update()
	{
		if ((bool)batteryVisualLogic && !SemiFunc.RunIsShop() && !SemiFunc.RunIsArena())
		{
			bool flag = batteryVisualLogic.currentBars < 1;
			if (SemiFunc.RunIsLobby())
			{
				if (flag)
				{
					batteryVisualLogic.OverrideBatteryOutWarning(0.2f);
				}
				else if (batteryVisualLogic.currentBars <= batteryVisualLogic.batteryBars / 2)
				{
					batteryVisualLogic.OverrideChargeNeeded(0.2f);
				}
			}
			else if (flag)
			{
				batteryVisualLogic.OverrideChargeNeeded(0.2f);
			}
		}
		if (Inventory.instance.InventorySpotsOccupied() > 0)
		{
			SemiUIScoot(new Vector2(0f, 5f));
		}
		else
		{
			SemiUIScoot(new Vector2(0f, -10f));
		}
		OverrideColorTick();
		DenyShakeTick();
		base.Update();
		if (SemiFunc.RunIsShop() || (bool)ArenaRace.instance)
		{
			Hide();
		}
		else if (batteryShowTimer > 0f)
		{
			if (!PhysGrabber.instance.grabbed)
			{
				batteryShowTimer = 0f;
			}
			batteryShowTimer -= Time.deltaTime;
		}
		else
		{
			Hide();
		}
	}

	public void OverrideColor(Color _color, float _time)
	{
		overrideColorTarget = _color;
		overrideColorTimer = _time;
		if (!overrideColorActive && (bool)batteryVisualLogic)
		{
			overrideColorDefault = batteryVisualLogic.batteryBorderMain.color;
		}
		overrideColorActive = true;
	}

	private void OverrideColorTick()
	{
		if (overrideColorTimer > 0f)
		{
			overrideColorTimer -= Time.deltaTime;
			overrideColorLerp = Mathf.MoveTowards(overrideColorLerp, 1f, Time.deltaTime / 0.2f);
		}
		else
		{
			overrideColorLerp = Mathf.MoveTowards(overrideColorLerp, 0f, Time.deltaTime / 0.2f);
		}
		if ((bool)batteryVisualLogic && !(denyShakeTimer > 0f))
		{
			if (overrideColorLerp > 0f)
			{
				batteryVisualLogic.BatteryColorMainSet(Color.Lerp(overrideColorDefault, overrideColorTarget, overrideColorLerp));
			}
			else if (overrideColorActive)
			{
				overrideColorActive = false;
				batteryVisualLogic.BatteryColorMainReset();
			}
		}
	}

	public void DenyShake()
	{
		if ((bool)batteryVisualLogic)
		{
			batteryVisualLogic.BatteryDenyShake();
			denyShakeTimer = 0.3f;
		}
	}

	private void DenyShakeTick()
	{
		if (denyShakeTimer <= 0f)
		{
			return;
		}
		denyShakeTimer -= Time.deltaTime;
		if ((bool)batteryVisualLogic)
		{
			if (denyShakeTimer > 0f)
			{
				batteryVisualLogic.BatteryColorMainSet(Color.red);
			}
			else if (overrideColorLerp <= 0f)
			{
				batteryVisualLogic.BatteryColorMainReset();
			}
		}
	}

	public void BatteryFetch()
	{
		if (!batteryVisualLogic || !PhysGrabber.instance.grabbed || !SemiFunc.PerSecond(5f, this))
		{
			return;
		}
		PhysGrabObject grabbedPhysGrabObject = PhysGrabber.instance.grabbedPhysGrabObject;
		if (!grabbedPhysGrabObject)
		{
			return;
		}
		ItemBattery component = grabbedPhysGrabObject.GetComponent<ItemBattery>();
		if ((bool)component && (!component.onlyShowWhenItemToggleIsOn || grabbedPhysGrabObject.GetComponent<ItemToggle>().toggleState))
		{
			int batteryLifeInt = component.batteryLifeInt;
			if (batteryLifeInt != -1)
			{
				batteryCurrentBars = batteryLifeInt;
				batteryCurrenyBarsMax = component.batteryBars;
			}
			batteryShowTimer = 1f;
		}
	}
}
