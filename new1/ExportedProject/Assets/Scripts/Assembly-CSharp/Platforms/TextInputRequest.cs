using UnityEngine;

namespace Platforms
{
	public struct TextInputRequest
	{
		public string description;

		public string text;

		public int maxLength;

		public bool password;

		public Rect screenRect;
	}
}
