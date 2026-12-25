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

	public AudioClip globalBgm;
	public AudioClip iceBreak;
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
