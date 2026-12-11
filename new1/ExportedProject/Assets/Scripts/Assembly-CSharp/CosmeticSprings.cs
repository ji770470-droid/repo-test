using System;
using System.Collections.Generic;
using UnityEngine;

public class CosmeticSprings : MonoBehaviour
{
	[Serializable]
	public class CosmeticSpring
	{
		public enum JumpDirection
		{
			Up = 0,
			Down = 1,
			Left = 2,
			Right = 3,
			Forward = 4,
			Backward = 5
		}

		public string name;

		public SpringQuaternionSystem springSystem;

		[Space]
		public JumpDirection jumpDirection = JumpDirection.Right;

		public float jumpMultiplier = 1f;

		public CosmeticLookDown lookDownSystem;

		private bool disabled;

		public bool Setup(Cosmetic _cosmetic)
		{
			if (Debug.isDebugBuild && (springSystem.target == null || springSystem.transform == null))
			{
				Debug.LogError("<b><color=yellow>" + _cosmetic?.name.Replace("(Clone)", "") + "</color></b> has springs with missing transforms!", _cosmetic?.gameObject);
				disabled = true;
				return false;
			}
			return true;
		}

		public void JumpImpulse(float _force)
		{
			_force *= jumpMultiplier;
			if (!disabled)
			{
				switch (jumpDirection)
				{
				case JumpDirection.Up:
					springSystem.spring.springVelocity += springSystem.target.up * _force;
					break;
				case JumpDirection.Down:
					springSystem.spring.springVelocity += -springSystem.target.up * _force;
					break;
				case JumpDirection.Right:
					springSystem.spring.springVelocity += springSystem.target.right * _force;
					break;
				case JumpDirection.Left:
					springSystem.spring.springVelocity += -springSystem.target.right * _force;
					break;
				case JumpDirection.Forward:
					springSystem.spring.springVelocity += springSystem.target.forward * _force;
					break;
				case JumpDirection.Backward:
					springSystem.spring.springVelocity += -springSystem.target.forward * _force;
					break;
				}
			}
		}
	}

	internal PlayerCosmetics playerCosmetics;

	internal Cosmetic cosmetic;

	public List<CosmeticSpring> springs;

	private void Awake()
	{
		Cosmetic cosmetic = this.cosmetic ?? GetComponentInParent<Cosmetic>();
		foreach (CosmeticSpring spring in springs)
		{
			if (!spring.Setup(cosmetic))
			{
				base.enabled = false;
			}
		}
		if (Debug.isDebugBuild && GetComponents<CosmeticSprings>().Length > 1)
		{
			Debug.LogError("<b><color=yellow>" + cosmetic?.name.Replace("(Clone)", "") + "</color></b> has multiple <b>Cosmetic Spring Components</b> on the same game object!", base.gameObject);
		}
	}

	private void Update()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.springSystem.UpdateWorldSpace();
			if ((bool)spring.lookDownSystem && spring.springSystem.spring.clampX)
			{
				spring.springSystem.spring.minAngleX = -90f;
				spring.springSystem.spring.maxAngleX = Mathf.Lerp(0f, 90f, spring.lookDownSystem.lookDownAmount);
			}
		}
	}

	public void JumpImpulse()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(10f);
		}
	}

	public void LandImpulse()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(-10f);
		}
	}

	public void StandToCrouch()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(10f);
		}
	}

	public void CrouchToStand()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(-10f);
		}
	}

	public void CrouchToCrawl()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(5f);
		}
	}

	public void CrawlToCrouch()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(-5f);
		}
	}

	public void Impulse(float _force)
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(_force);
		}
	}

	public void TumbleStart()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(10f);
		}
	}

	public void TumbleStop()
	{
		foreach (CosmeticSpring spring in springs)
		{
			spring.JumpImpulse(-10f);
		}
	}
}
