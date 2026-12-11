using UnityEngine;

public class EnemyGnomeAnim : MonoBehaviour
{
	public Enemy enemy;

	public EnemyGnome enemyGnome;

	internal Animator animator;

	internal Materials.MaterialTrigger material = new Materials.MaterialTrigger();

	private bool attackImpulse;

	private bool stunImpulse;

	private bool jumpImpulse;

	private bool landImpulse;

	internal bool idleBreakerImpulse;

	private bool noticeImpulse;

	[Space]
	public Sound soundFootstep;

	[Space]
	public Sound soundMoveShort;

	public Sound soundMoveLong;

	[Space]
	public Sound soundPickaxeTell;

	public EnemyGnomeVoice halloweenPickaxeTell = new EnemyGnomeVoice();

	public Sound soundPickaxeHit;

	[Space]
	public Sound soundIdleBreaker;

	public EnemyGnomeVoice halloweenIdleBreaker = new EnemyGnomeVoice();

	public Sound soundNotice;

	public EnemyGnomeVoice halloweenNotice = new EnemyGnomeVoice();

	[Space]
	public Sound soundSpawn;

	public EnemyGnomeVoice halloweenSpawn = new EnemyGnomeVoice();

	public Sound soundDespawn;

	public EnemyGnomeVoice halloweenDespawn = new EnemyGnomeVoice();

	[Space]
	public Sound soundJump;

	public EnemyGnomeVoice halloweenJump = new EnemyGnomeVoice();

	public Sound soundLand;

	[Space]
	public Sound soundStun;

	public EnemyGnomeVoice halloweenStun = new EnemyGnomeVoice();

	public Sound soundStunOutro;

	public EnemyGnomeVoice halloweenStunOutro = new EnemyGnomeVoice();

	private void Awake()
	{
		animator = GetComponent<Animator>();
		animator.keepAnimatorStateOnDisable = true;
	}

	private void Update()
	{
		if (enemy.Rigidbody.frozen)
		{
			animator.speed = 0f;
		}
		else
		{
			animator.speed = 1f;
			if (enemyGnome.currentState == EnemyGnome.State.Stun)
			{
				animator.speed = Mathf.Clamp(enemyGnome.enemy.Rigidbody.physGrabObject.rbVelocity.magnitude, 1f, 3f);
			}
		}
		if (enemyGnome.currentState == EnemyGnome.State.Attack)
		{
			if (attackImpulse)
			{
				animator.SetTrigger("Attack");
				attackImpulse = false;
			}
		}
		else
		{
			attackImpulse = true;
		}
		bool flag = false;
		if (enemyGnome.currentState == EnemyGnome.State.Stun)
		{
			flag = true;
			landImpulse = false;
			if (stunImpulse)
			{
				halloweenStun.Play(soundStun, enemy.CenterTransform);
				animator.SetTrigger("Stun");
				stunImpulse = false;
			}
			animator.SetBool("Stunned", value: true);
		}
		else
		{
			animator.SetBool("Stunned", value: false);
			stunImpulse = true;
		}
		if (!flag && enemy.Jump.jumping)
		{
			if (jumpImpulse)
			{
				animator.SetTrigger("Jump");
				animator.SetBool("Falling", value: false);
				jumpImpulse = false;
				landImpulse = true;
			}
			else if (enemyGnome.enemy.Rigidbody.physGrabObject.rbVelocity.y < 0f)
			{
				animator.SetBool("Falling", value: true);
			}
		}
		else
		{
			if (landImpulse)
			{
				animator.SetTrigger("Land");
				landImpulse = false;
			}
			animator.SetBool("Falling", value: false);
			jumpImpulse = true;
		}
		if (idleBreakerImpulse)
		{
			animator.SetTrigger("IdleBreaker");
			idleBreakerImpulse = false;
		}
		if (enemyGnome.currentState == EnemyGnome.State.Notice)
		{
			if (noticeImpulse)
			{
				animator.SetTrigger("Notice");
				noticeImpulse = false;
			}
		}
		else
		{
			noticeImpulse = true;
		}
		if (enemyGnome.enemy.Rigidbody.physGrabObject.rbVelocity.magnitude > 0.2f || enemyGnome.enemy.Rigidbody.physGrabObject.rbAngularVelocity.magnitude > 0.5f)
		{
			animator.SetBool("Moving", value: true);
		}
		else
		{
			animator.SetBool("Moving", value: false);
		}
		if (enemyGnome.currentState == EnemyGnome.State.Despawn)
		{
			animator.SetBool("Despawning", value: true);
		}
		else
		{
			animator.SetBool("Despawning", value: false);
		}
	}

	public void OnSpawn()
	{
		animator.SetBool("Despawning", value: false);
		animator.SetBool("Stunned", value: false);
		animator.Play("Spawn", 0, 0f);
	}

	public void AttackDone()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			enemyGnome.UpdateState(EnemyGnome.State.AttackDone);
		}
	}

	public void Footstep()
	{
		soundFootstep.Play(enemy.CenterTransform.position);
		Materials.Instance.Impulse(enemy.Rigidbody.physGrabObject.centerPoint, Vector3.down, Materials.SoundType.Light, footstep: true, footstepParticles: true, material, Materials.HostType.Enemy);
	}

	public void DespawnSet()
	{
		enemy.EnemyParent.Despawn();
	}

	public void MoveShort()
	{
		soundMoveShort.Play(enemy.CenterTransform.position);
	}

	public void MoveLong()
	{
		soundMoveLong.Play(enemy.CenterTransform.position);
	}

	public void PickaxeTell()
	{
		halloweenPickaxeTell.Play(soundPickaxeTell, enemy.CenterTransform);
	}

	public void PickaxeHit()
	{
		GameDirector.instance.CameraShake.ShakeDistance(2f, 2f, 5f, enemy.CenterTransform.position, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(2f, 2f, 5f, enemy.CenterTransform.position, 0.05f);
		soundPickaxeHit.Play(enemy.CenterTransform.position);
	}

	public void IdleBreaker()
	{
		halloweenIdleBreaker.Play(soundIdleBreaker, enemy.CenterTransform);
	}

	public void Notice()
	{
		halloweenNotice.Play(soundNotice, enemy.CenterTransform);
	}

	public void Jump()
	{
		halloweenJump.Play(soundJump, enemy.CenterTransform);
	}

	public void Land()
	{
		soundLand.Play(enemy.CenterTransform.position);
	}

	public void Spawn()
	{
		halloweenSpawn.Play(soundSpawn, enemy.CenterTransform);
	}

	public void Despawn()
	{
		halloweenDespawn.Play(soundDespawn, enemy.CenterTransform);
	}

	public void StunOutro()
	{
		halloweenStunOutro.Play(soundStunOutro, enemy.CenterTransform);
	}
}
