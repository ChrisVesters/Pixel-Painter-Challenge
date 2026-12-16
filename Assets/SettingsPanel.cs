using UnityEngine;
using UnityEngine.UI;

using TMPro;

// Turns sound, vibration and animations on and off, and where consent for ads
// was asked, lets the player change it.
public class SettingsPanel : MonoBehaviour
{
	// The distance between the buttons in the box.
	private const float BUTTON_SPACING = 48;

	public Button openButton;

	// Covers the whole screen, so that nothing behind it can be pressed.
	public GameObject panel;
	public Button soundButton;
	public Button vibrationButton;
	public Button animationsButton;
	public Button closeButton;

	public bool IsOpen => panel.activeSelf;

	private Button privacyButton;

	void Start()
	{
		openButton.onClick.AddListener(Open);
		closeButton.onClick.AddListener(Close);

		soundButton.onClick.AddListener(() =>
		{
			GameSettings.Sound = !GameSettings.Sound;
			ShowAndPreview();
		});
		vibrationButton.onClick.AddListener(() =>
		{
			GameSettings.Vibration = !GameSettings.Vibration;
			ShowAndPreview();
		});
		animationsButton.onClick.AddListener(() =>
		{
			GameSettings.Animations = !GameSettings.Animations;
			Show();
		});

		panel.SetActive(false);
		Show();
	}

	private void Open()
	{
		// Whether it is needed is only known once the consent check has answered.
		if (privacyButton == null && Ads.HasPrivacyOptions)
		{
			AddPrivacyButton();
		}
		panel.SetActive(true);
	}

	// A copy of the last setting, below it. The box grows to make room.
	private void AddPrivacyButton()
	{
		var box = (RectTransform)closeButton.transform.parent;
		foreach (RectTransform child in box)
		{
			child.anchoredPosition += Vector2.up * BUTTON_SPACING / 2;
		}

		privacyButton = Instantiate(animationsButton, box);
		privacyButton.transform.SetSiblingIndex(animationsButton.transform.GetSiblingIndex() + 1);
		((RectTransform)privacyButton.transform).anchoredPosition -= Vector2.up * BUTTON_SPACING;
		privacyButton.GetComponentInChildren<TextMeshProUGUI>().text = "Privacy";
		privacyButton.onClick.AddListener(Ads.ShowPrivacyOptions);

		((RectTransform)closeButton.transform).anchoredPosition -= Vector2.up * BUTTON_SPACING;
		box.sizeDelta += Vector2.up * BUTTON_SPACING;
	}

	public void Close()
	{
		panel.SetActive(false);
	}

	private void Show()
	{
		SetLabel(soundButton, "Sound", GameSettings.Sound);
		SetLabel(vibrationButton, "Vibration", GameSettings.Vibration);
		SetLabel(animationsButton, "Animations", GameSettings.Animations);
	}

	// Lets the player hear or feel what was turned on.
	private void ShowAndPreview()
	{
		Show();
		Feedback.Play(FeedbackEvent.Paint);
	}

	private static void SetLabel(Button button, string setting, bool on)
	{
		button.GetComponentInChildren<TextMeshProUGUI>().text = $"{setting}: {(on ? "on" : "off")}";
	}
}
