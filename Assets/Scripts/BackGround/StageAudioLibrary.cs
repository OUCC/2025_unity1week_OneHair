using UnityEngine;

[CreateAssetMenu(menuName = "Game/Stage Audio Library")]
public sealed class StageAudioLibrary : ScriptableObject
{
	[System.Serializable]
	public sealed class StageAmbience
	{
		public string stageId;
		public AudioClip clip;
		[Range(0f, 1f)] public float volume = 0.5f;
	}

	[System.Serializable]
	public sealed class StageBgm
	{
		public string stageId;
		public AudioClip clip;
		[Range(0f, 1f)] public float volume = 0.04f;
		[Tooltip("Seconds from the start to the next loop start. Zero uses the full clip.")]
		[Min(0f)] public float loopPeriod;
	}

	public StageBgm[] stageBgms;

	public StageBgm FindBgm(string stageId)
	{
		if (stageBgms != null)
			foreach (var item in stageBgms)
				if (item != null && item.stageId == stageId) return item;
		return null;
	}

	public float VolumeFor(AudioClip clip)
	{
		if (clip != null && stageBgms != null)
			foreach (var item in stageBgms)
				if (item != null && item.clip == clip) return item.volume;
		return bgmVolume;
	}

	public AudioClip globalBgm;
	public AudioClip iceBreak;
	public AudioClip checkpoint;
	[Range(0f, 1f)] public float checkpointVolume = 0.5f;
	public AudioClip[] pullingVoices;
	[Range(0f, 1f)] public float pullingVoiceVolume = 0.65f;
	public StageAmbience[] stageAmbiences;
	[Range(0f, 1f)] public float bgmVolume = 0.5f;
	[Range(0f, 1f)] public float iceBreakVolume = 0.7f;

	public StageAmbience FindAmbience(string stageId)
	{
		if (stageAmbiences != null)
			foreach (var item in stageAmbiences)
				if (item != null && item.stageId == stageId) return item;
		return null;
	}
}
