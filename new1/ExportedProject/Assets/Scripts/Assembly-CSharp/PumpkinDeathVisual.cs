using UnityEngine;

public class PumpkinDeathVisual : MonoBehaviour
{
	private enum State
	{
		Ready = 0,
		Spent = 1
	}

	public MeshRenderer pumpkinRenderer;

	public PumpkinDeathBurst deathEffect;

	private EnemyHealth enemyHealth;

	private MeshFilter meshFilter;

	private State currentState;

	private void Awake()
	{
		if (!pumpkinRenderer)
		{
			pumpkinRenderer = GetComponent<MeshRenderer>();
		}
		meshFilter = pumpkinRenderer.GetComponent<MeshFilter>();
		EnemyParent componentInParent = GetComponentInParent<EnemyParent>(includeInactive: true);
		if ((bool)componentInParent)
		{
			enemyHealth = componentInParent.GetComponentInChildren<EnemyHealth>(includeInactive: true);
			if ((bool)enemyHealth)
			{
				enemyHealth.onDeathVisuals += Death;
			}
		}
	}

	private void OnEnable()
	{
		if (!enemyHealth || !enemyHealth.dead)
		{
			currentState = State.Ready;
			if ((bool)pumpkinRenderer)
			{
				pumpkinRenderer.enabled = true;
			}
		}
	}

	private void OnDestroy()
	{
		if ((bool)enemyHealth)
		{
			enemyHealth.onDeathVisuals -= Death;
		}
	}

	private void Death()
	{
		if (currentState == State.Ready && base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && (bool)pumpkinRenderer && pumpkinRenderer.enabled && (bool)deathEffect)
		{
			currentState = State.Spent;
			Vector3 position = (((bool)meshFilter && (bool)meshFilter.sharedMesh) ? meshFilter.transform.TransformPoint(meshFilter.sharedMesh.bounds.center) : pumpkinRenderer.bounds.center);
			float diameter = Mathf.Max(pumpkinRenderer.bounds.size.x, pumpkinRenderer.bounds.size.z);
			pumpkinRenderer.enabled = false;
			Object.Instantiate(deathEffect, position, Quaternion.identity).Play(diameter, base.transform.forward);
		}
	}
}
