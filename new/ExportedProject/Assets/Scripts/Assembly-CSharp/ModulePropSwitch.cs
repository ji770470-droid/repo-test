using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ModulePropSwitch : MonoBehaviour
{
	public enum Connection
	{
		Top = 0,
		Right = 1,
		Bot = 2,
		Left = 3,
		TopLeft = 4,
		TopRight = 5,
		RightTop = 6,
		RightBot = 7,
		BotRight = 8,
		BotLeft = 9,
		LeftBot = 10,
		LeftTop = 11,
		Start = 12
	}

	internal Module Module;

	public GameObject ConnectedParent;

	public GameObject NotConnectedParent;

	private bool Connected;

	[Space(20f)]
	public Connection ConnectionSide;

	[HideInInspector]
	public string DebugState = "...";

	[HideInInspector]
	public bool DebugSwitch;

	public void Setup()
	{
		if (Module.type != Module.Type.Mega)
		{
			int num = 0;
			while ((float)num < Module.transform.localRotation.eulerAngles.y)
			{
				num += 90;
				ConnectionSide++;
				if (ConnectionSide > Connection.Left)
				{
					ConnectionSide = Connection.Top;
				}
			}
		}
		else
		{
			int num2 = 0;
			while ((float)num2 < Module.transform.localRotation.eulerAngles.y)
			{
				num2 += 90;
				for (int num3 = 2; num3 > 0; num3--)
				{
					ConnectionSide++;
					if (ConnectionSide > Connection.LeftTop)
					{
						ConnectionSide = Connection.TopLeft;
					}
				}
			}
		}
		if ((ConnectionSide == Connection.Top && Module.ConnectingTop) || (ConnectionSide == Connection.Right && Module.ConnectingRight) || (ConnectionSide == Connection.Bot && Module.ConnectingBottom) || (ConnectionSide == Connection.Left && Module.ConnectingLeft) || (ConnectionSide == Connection.TopLeft && Module.ConnectingTopLeft) || (ConnectionSide == Connection.TopRight && Module.ConnectingTopRight) || (ConnectionSide == Connection.RightTop && Module.ConnectingRightTop) || (ConnectionSide == Connection.RightBot && Module.ConnectingRightBot) || (ConnectionSide == Connection.BotRight && Module.ConnectingBottomRight) || (ConnectionSide == Connection.BotLeft && Module.ConnectingBottomLeft) || (ConnectionSide == Connection.LeftBot && Module.ConnectingLeftBot) || (ConnectionSide == Connection.LeftTop && Module.ConnectingLeftTop))
		{
			Connected = true;
		}
		if (Connected)
		{
			NotConnectedParent.SetActive(value: false);
			ConnectedParent.SetActive(value: true);
		}
		else
		{
			NotConnectedParent.SetActive(value: true);
			ConnectedParent.SetActive(value: false);
		}
	}

	public void Toggle()
	{
		SetConnected(DebugSwitch);
	}

	public void SetConnected(bool _connected)
	{
		if (_connected)
		{
			DebugSwitch = false;
			DebugState = "Connected";
			NotConnectedParent.SetActive(value: false);
			ConnectedParent.SetActive(value: true);
		}
		else
		{
			DebugSwitch = true;
			DebugState = "Not Connected";
			NotConnectedParent.SetActive(value: true);
			ConnectedParent.SetActive(value: false);
		}
	}

	private void OnDrawGizmos()
	{
		Gizmos.DrawIcon(base.transform.position, "ModulePropSwitch.png", allowScaling: true);
	}

	private IEnumerable<Connection> GetConnectionTypes()
	{
		return from Connection x in Enum.GetValues(typeof(Connection))
			orderby x.ToString()
			select x;
	}
}
