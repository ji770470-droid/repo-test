using UnityEngine;

public class CosmeticPlayerCrown : MonoBehaviour
{
	public enum DebugMode
	{
		None = 0,
		Main = 1,
		Blocked = 2,
		Unblocked = 3
	}

	internal Cosmetic cosmetic;

	internal SemiFunc.CosmeticType cosmeticType;

	public DebugMode debugMode;

	public Mesh crownMesh;

	public int priority;

	public bool disableSpring;

	public Transform targetMain;

	[Space]
	public CosmeticBlocked cosmeticBlocked;

	public Transform targetUnblocked;

	public Transform targetBlocked;

	private void Awake()
	{
		cosmetic = GetComponentInParent<Cosmetic>();
		cosmeticType = cosmetic.type;
		debugMode = DebugMode.None;
	}

	private void OnDrawGizmos()
	{
		if (!base.enabled || debugMode == DebugMode.None || crownMesh == null)
		{
			return;
		}
		Vector3 position;
		Quaternion rotation;
		if (debugMode == DebugMode.Main && (bool)targetMain)
		{
			position = targetMain.position;
			rotation = targetMain.rotation;
		}
		else if (debugMode == DebugMode.Blocked && (bool)targetBlocked)
		{
			position = targetBlocked.position;
			rotation = targetBlocked.rotation;
		}
		else
		{
			if (debugMode != DebugMode.Unblocked || !targetUnblocked)
			{
				return;
			}
			position = targetUnblocked.position;
			rotation = targetUnblocked.rotation;
		}
		Color color = (Gizmos.color = new Color(1f, 0.72f, 0f));
		Gizmos.DrawWireMesh(crownMesh, position, rotation, Vector3.one * 0.3f);
		Gizmos.color = new Color(color.r, color.g, color.b, color.a * 0.7f);
		Gizmos.DrawMesh(crownMesh, position, rotation, Vector3.one * 0.3f);
	}
}
