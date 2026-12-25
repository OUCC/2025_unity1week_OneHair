using UnityEngine;

/// <summary>既存の音源参照を共通音量設定へ登録する。</summary>
public class VolumeController : MonoBehaviour
{
	[SerializeField] private AudioSource kickSource;
	[SerializeField] private AudioSource grapleSource;
	[SerializeField] private AudioSource cheackpointSource;
	[SerializeField] private AudioSource goalSource;
	[SerializeField] private AudioSource bgmSource;

	private void Start()
	{
		GameAudioSettings.Register(kickSource, GameAudioChannel.Effects);
		GameAudioSettings.Register(grapleSource, GameAudioChannel.Effects);
		GameAudioSettings.Register(cheackpointSource, GameAudioChannel.Effects);
		GameAudioSettings.Register(goalSource, GameAudioChannel.Effects);
		GameAudioSettings.Register(bgmSource, GameAudioChannel.Music);
	}
}
