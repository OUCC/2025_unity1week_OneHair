using UnityEngine;

/// <summary>自動判定を上書きしたいAudioSourceに追加する。</summary>
[RequireComponent(typeof(AudioSource))]
public sealed class GameAudioSource : MonoBehaviour
{
	public GameAudioChannel channel;
	private void Awake() => GameAudioSettings.Register(GetComponent<AudioSource>(), channel);
}
