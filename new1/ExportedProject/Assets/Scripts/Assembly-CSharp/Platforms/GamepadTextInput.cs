using System;
using UnityEngine;

namespace Platforms
{
	public class GamepadTextInput
	{
		private readonly Action<string> submitted;

		private bool opened;

		public TextInputMode Mode
		{
			get
			{
				if (!opened || !PlatformManager.instance)
				{
					return TextInputMode.Closed;
				}
				return PlatformManager.instance.GetTextInputMode();
			}
		}

		public bool IsOpen => Mode != TextInputMode.Closed;

		public GamepadTextInput(Action<string> _submitted)
		{
			submitted = _submitted;
		}

		public bool Show(RectTransform _field, string _description, int _maxLength, string _text, bool _password = false)
		{
			if (IsOpen)
			{
				return true;
			}
			if (!PlatformManager.instance)
			{
				return false;
			}
			opened = PlatformManager.instance.ShowTextInput(new TextInputRequest
			{
				description = _description,
				text = _text,
				maxLength = _maxLength,
				password = _password,
				screenRect = ScreenRect(_field)
			}, Submitted);
			Update();
			return opened;
		}

		public void Update()
		{
			TextInputMode mode = Mode;
			if (mode == TextInputMode.Closed)
			{
				opened = false;
			}
			else
			{
				InputManager.instance.GamepadTextInputBlock(0.2f, mode == TextInputMode.Inline);
			}
		}

		public void Close()
		{
			if (opened && (bool)PlatformManager.instance)
			{
				PlatformManager.instance.CloseTextInput();
			}
			opened = false;
		}

		private void Submitted(string _text)
		{
			if (opened)
			{
				opened = false;
				submitted?.Invoke(_text);
			}
		}

		public static Rect ScreenRect(RectTransform _field)
		{
			if (!_field)
			{
				return new Rect(0f, 0f, Screen.width, (float)Screen.height * 0.5f);
			}
			Vector3[] array = new Vector3[4];
			_field.GetWorldCorners(array);
			Canvas canvas = _field.GetComponentInParent<Canvas>()?.rootCanvas;
			Camera camera = (CameraOverlay.instance ? CameraOverlay.instance.overlayCamera : null);
			Vector2 vector3;
			Vector2 vector4;
			if ((!canvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) && (bool)camera && (bool)RenderTextureMain.instance)
			{
				Vector3[] array2 = new Vector3[4];
				RenderTextureMain.instance.overlayRawImage.rectTransform.GetWorldCorners(array2);
				Vector2 vector = array2[0];
				Vector2 vector2 = array2[2];
				vector3 = vector + Vector2.Scale(vector2 - vector, camera.WorldToViewportPoint(array[0]));
				vector4 = vector + Vector2.Scale(vector2 - vector, camera.WorldToViewportPoint(array[2]));
			}
			else
			{
				vector3 = RectTransformUtility.WorldToScreenPoint(null, array[0]);
				vector4 = RectTransformUtility.WorldToScreenPoint(null, array[2]);
			}
			return Rect.MinMaxRect(0f, Mathf.Clamp(vector3.y, 0f, Screen.height), Screen.width, Mathf.Clamp(vector4.y, 0f, Screen.height));
		}
	}
}
