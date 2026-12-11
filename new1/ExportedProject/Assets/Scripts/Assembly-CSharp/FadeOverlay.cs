using UnityEngine;
using UnityEngine.UI;

public class FadeOverlay : MonoBehaviour
{
	public static FadeOverlay Instance;

	public Image Image;

	[Space]
	public AnimationCurve IntroCurve;

	public float IntroSpeed;

	private float IntroLerp;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
	}

	private void Update()
	{
		if (GameDirector.instance.currentState == GameDirector.gameState.Load || GameDirector.instance.currentState == GameDirector.gameState.Start || GameDirector.instance.currentState == GameDirector.gameState.Outro || GameDirector.instance.currentState == GameDirector.gameState.Result || GameDirector.instance.currentState == GameDirector.gameState.End || GameDirector.instance.currentState == GameDirector.gameState.EndWait)
		{
			if (Image.color != Color.black)
			{
				Image.color = Color.black;
			}
			return;
		}
		IntroLerp += Time.deltaTime * IntroSpeed;
		float num = IntroCurve.Evaluate(IntroLerp);
		Color black = Color.black;
		black.a = num;
		if (Image.color != black)
		{
			Image.color = black;
		}
	}
}
