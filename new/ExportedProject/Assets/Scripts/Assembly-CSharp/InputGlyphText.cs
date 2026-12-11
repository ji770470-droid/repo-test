using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(TMP_Text))]
public class InputGlyphText : MonoBehaviour
{
	[Tooltip("Text label to write into. Defaults to the TMP_Text on this GameObject.")]
	public TMP_Text label;

	[TextArea]
	[Tooltip("Template with prompt tags, e.g. \"Press [interact] to grab\". Supported tags are defined in InputManager's tag dictionary ([move], [jump], [interact], ...).")]
	public string template;

	[Tooltip("Optional rich-text wrapping placed around each substituted tag.")]
	public string tagPrefix = "";

	public string tagSuffix = "";

	public bool compact;

	private void Reset()
	{
		label = GetComponent<TMP_Text>();
		if (label != null)
		{
			template = label.text;
		}
	}

	private void Awake()
	{
		if (label == null)
		{
			label = GetComponent<TMP_Text>();
		}
		if (string.IsNullOrEmpty(template) && label != null)
		{
			template = label.text;
		}
	}

	private void OnEnable()
	{
		InputGlyphs.OnGlyphsChanged += Refresh;
		InputSystem.onActionChange += OnActionChange;
		Refresh();
	}

	private void OnDisable()
	{
		InputGlyphs.OnGlyphsChanged -= Refresh;
		InputSystem.onActionChange -= OnActionChange;
	}

	private void OnDestroy()
	{
		InputGlyphs.OnGlyphsChanged -= Refresh;
		InputSystem.onActionChange -= OnActionChange;
	}

	private void Start()
	{
		Refresh();
	}

	private void OnActionChange(object action, InputActionChange change)
	{
		if (change == InputActionChange.BoundControlsChanged)
		{
			Refresh();
		}
	}

	public void SetTemplate(string newTemplate)
	{
		template = newTemplate;
		Refresh();
	}

	public void Refresh()
	{
		if (!(label == null))
		{
			label.text = InputGlyphs.ReplaceTags(template, tagPrefix, tagSuffix, compact);
		}
	}
}
