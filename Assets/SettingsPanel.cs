using UnityEngine;
using UnityEngine.UI;

using TMPro;

// Turns sound, vibration and animations on and off.
public class SettingsPanel : MonoBehaviour
{
	public Button openButton;

	// Covers the whole screen, so that nothing behind it can be pressed.
	public GameObject panel;
	public Button soundButton;
	public Button vibrationButton;
	public Button animationsButton;
	public Button closeButton;

	public bool IsOpen => panel.activeSelf;

	void Start()
	{
		openButton.onClick.AddListener(() => panel.SetActive(true));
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
