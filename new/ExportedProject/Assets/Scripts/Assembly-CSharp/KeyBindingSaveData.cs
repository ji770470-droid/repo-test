using System;
using System.Collections.Generic;

[Serializable]
public class KeyBindingSaveData
{
	public int version;

	public int vehicleBindingsVersion;

	public int expressionWheelBindingsVersion;

	public int pushPullBindingsVersion;

	public Dictionary<InputKey, List<string>> bindingOverrides;

	public Dictionary<InputKey, List<string>> gamepadOverrides;

	public Dictionary<InputKey, List<string>> keyboardMouseOverrides;

	public Dictionary<InputKey, bool> inputToggleStates;

	public Dictionary<InputKey, bool> inputToggleStatesKeyboardMouse;

	public Dictionary<InputKey, bool> inputToggleStatesGamepad;

	public Dictionary<InputPercentSetting, int> inputPercentSettings;
}
