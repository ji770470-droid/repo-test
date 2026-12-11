using System.Collections.Generic;
using UnityEngine;

public class CosmeticTokenUI : SemiUI
{
	public static CosmeticTokenUI instance;

	[Space]
	public GameObject tokenPrefab;

	internal List<CosmeticTokenUIElement> tokenObjects = new List<CosmeticTokenUIElement>();

	private int maxTokens = 65;

	private float sheenTimer;

	private Quaternion cameraRotationPrevious;

	private Vector3 cameraForwardPrevious;

	private float overlapAmount;

	public Sound soundAdd;

	public Sound soundRemove;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		instance = this;
		Setup();
	}

	protected override void Update()
	{
		base.Update();
		Hide();
		if (GameDirector.instance.currentState == GameDirector.gameState.Main && (BigMessageUI.instance.showTimer > 0f || SpectateHeadUI.instance.showTimer > 0f))
		{
			SemiUIScoot(new Vector2(0f, 40f));
		}
		SheenLogic();
		OverlapLogic();
		TokensActiveLogic();
	}

	public void Setup()
	{
		bool flag = false;
		int num = 0;
		foreach (int cosmeticToken in MetaManager.instance.cosmeticTokens)
		{
			if (num >= tokenObjects.Count)
			{
				CosmeticTokenUIElement cosmeticTokenUIElement = null;
				if (tokenObjects.Count > 0)
				{
					cosmeticTokenUIElement = tokenObjects[tokenObjects.Count - 1];
				}
				CosmeticTokenUIElement cosmeticTokenUIElement2 = null;
				if (tokenObjects.Count < maxTokens)
				{
					cosmeticTokenUIElement2 = Object.Instantiate(tokenPrefab, base.transform).GetComponent<CosmeticTokenUIElement>();
					cosmeticTokenUIElement2.index = num;
					cosmeticTokenUIElement2.rarity = (SemiFunc.Rarity)cosmeticToken;
					cosmeticTokenUIElement2.Setup(cosmeticTokenUIElement);
					cosmeticTokenUIElement2.JumpSet(20f);
					cosmeticTokenUIElement2.SheenSet(0.1f);
				}
				tokenObjects.Add(cosmeticTokenUIElement2);
				if ((bool)cosmeticTokenUIElement)
				{
					cosmeticTokenUIElement.JumpSet(10f);
				}
				flag = true;
			}
			num++;
		}
		if (flag)
		{
			if (GameDirector.instance.currentState >= GameDirector.gameState.Main)
			{
				soundAdd.Play(base.transform.position);
			}
			foreach (CosmeticTokenUIElement tokenObject in tokenObjects)
			{
				if ((bool)tokenObject)
				{
					tokenObject.shakeAnimationX.Set(1f, 1f);
					tokenObject.shakeAnimationY.Set(1f, 1f);
					tokenObject.shakeAnimationRotation.Set(5f, 1f);
				}
			}
		}
		int num2 = tokenObjects.Count - 1;
		while (num2 >= 0 && num2 >= MetaManager.instance.cosmeticTokens.Count)
		{
			if ((bool)tokenObjects[num2])
			{
				Object.Destroy(tokenObjects[num2].gameObject);
			}
			tokenObjects.RemoveAt(num2);
			RemovedToken();
			num2--;
		}
	}

	private void SheenLogic()
	{
		if (new Vector2(base.transform.localPosition.x, base.transform.localPosition.y) == hidePosition)
		{
			return;
		}
		if (sheenTimer <= 0f)
		{
			sheenTimer = 10f;
			int num = tokenObjects.Count;
			{
				foreach (CosmeticTokenUIElement tokenObject in tokenObjects)
				{
					if ((bool)tokenObject)
					{
						tokenObject.SheenSet(0.1f + (float)num * 0.05f);
						num--;
					}
				}
				return;
			}
		}
		sheenTimer -= Time.deltaTime;
	}

	private void OverlapLogic()
	{
		float num = (0f - CameraTilt.Instance.tiltZresult) * 0.5f;
		if (new Vector2(base.transform.localPosition.x, base.transform.localPosition.y) == hidePosition)
		{
			num = 0f;
		}
		float num2 = Mathf.Min(0.1f, 2f / (float)Mathf.Min(tokenObjects.Count, maxTokens));
		float num3 = num2;
		foreach (CosmeticTokenUIElement tokenObject in tokenObjects)
		{
			if ((bool)tokenObject)
			{
				float x = num * num3;
				tokenObject.positionTransformTargetNext.localPosition = new Vector2(x, 0f);
				num3 += num2 + tokenObject.positionMultRandom;
			}
		}
	}

	private void TokensActiveLogic()
	{
		bool flag = showTimer > 0f || hidePositionCurrent != hidePosition;
		foreach (CosmeticTokenUIElement tokenObject in tokenObjects)
		{
			if ((bool)tokenObject && tokenObject.gameObject.activeSelf != flag)
			{
				tokenObject.gameObject.SetActive(flag);
			}
		}
	}

	public void RemovedToken()
	{
		soundRemove.Play(base.transform.position);
		if (tokenObjects.Count - 1 >= 0 && (bool)tokenObjects[tokenObjects.Count - 1])
		{
			tokenObjects[tokenObjects.Count - 1].JumpSet(20f);
			tokenObjects[tokenObjects.Count - 1].positionSpring.springVelocity = Random.Range(-20f, 20f);
		}
		if (tokenObjects.Count - 2 >= 0 && (bool)tokenObjects[tokenObjects.Count - 2])
		{
			tokenObjects[tokenObjects.Count - 2].JumpSet(10f);
			tokenObjects[tokenObjects.Count - 2].positionSpring.springVelocity = Random.Range(-20f, 20f);
		}
		if (tokenObjects.Count - 3 >= 0 && (bool)tokenObjects[tokenObjects.Count - 3])
		{
			tokenObjects[tokenObjects.Count - 3].JumpSet(5f);
			tokenObjects[tokenObjects.Count - 3].positionSpring.springVelocity = Random.Range(-20f, 20f);
		}
		foreach (CosmeticTokenUIElement tokenObject in tokenObjects)
		{
			if ((bool)tokenObject)
			{
				tokenObject.shakeAnimationX.Set(1f, 1f);
				tokenObject.shakeAnimationY.Set(1f, 1f);
				tokenObject.shakeAnimationRotation.Set(5f, 1f);
			}
		}
	}

	public void ReparentResultScreen()
	{
		if ((bool)ResultScreenUI.instance)
		{
			base.transform.SetParent(ResultScreenUI.instance.transform);
		}
	}
}
