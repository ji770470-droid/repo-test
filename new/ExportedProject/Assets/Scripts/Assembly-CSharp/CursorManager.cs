using UnityEngine;
using UnityEngine.InputSystem;

public class CursorManager : MonoBehaviour
{
	public static CursorManager instance;

	private float unlockTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		Cursor.visible = false;
		if (!instance)
		{
			instance = this;
			Object.DontDestroyOnLoad(base.gameObject);
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void Update()
	{
		if (unlockTimer > 0f)
		{
			if ((bool)MenuCursor.instance && SemiFunc.InputMode() == InputModes.MouseAndKeyboard)
			{
				MenuCursor.instance.Show();
			}
			unlockTimer -= Time.deltaTime;
		}
		else if (unlockTimer != -1234f)
		{
			Cursor.lockState = CursorLockMode.Locked;
			unlockTimer = -1234f;
		}
	}

	public void PositionSet(Vector2 position)
	{
		Mouse current = Mouse.current;
		if (Application.isFocused && current != null && current.enabled && Cursor.lockState == CursorLockMode.None)
		{
			current.WarpCursorPosition(position);
		}
	}

	public void Unlock(float _time)
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = false;
		unlockTimer = _time;
	}
}
