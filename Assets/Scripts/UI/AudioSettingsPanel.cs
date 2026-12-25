using UnityEngine.UI;

public static class AudioSettingsPanel
{
	public static void Setup(Slider bgm, Slider sfx, Dropdown screenMode, Button close)
	{
		Bind(bgm, GameAudioSettings.Bgm);
		Bind(sfx, GameAudioSettings.Sfx);
	}

	private static void Bind(Slider slider, string key)
	{
		if (slider == null) return;
		slider.SetValueWithoutNotify(GameAudioSettings.Get(key));
		slider.onValueChanged.AddListener(value => GameAudioSettings.Set(key, value));
	}
}
