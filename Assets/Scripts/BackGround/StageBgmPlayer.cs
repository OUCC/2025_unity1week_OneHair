using UnityEngine;

/// <summary>DSP scheduling keeps loop starts on the audio clock. Two decks crossfade stage changes.</summary>
public sealed class StageBgmPlayer : MonoBehaviour
{
	private const double LoopOverlap = 0.12;
	private const float StageFadeSeconds = 1.2f;
	private const double ScheduleLead = 0.5;

	private sealed class Voice
	{
		public AudioSource source;
		public double start;
		public double end;
		public bool overlapIn;
		public bool scheduled;
	}

	private sealed class Deck
	{
		public readonly Voice[] voices = { new Voice(), new Voice() };
		public AudioClip clip;
		public double period;
		public double nextStart;
		public int nextVoice;
		public float weight;
		public float from;
		public float target;
	}

	private readonly Deck[] decks = { new Deck(), new Deck() };
	private float baseVolume;
	private StageAudioLibrary library;
	private float fadeStart;
	private bool fading;

	public void Initialize(float volume)
	{
		baseVolume = volume;
		library = Resources.Load<StageAudioLibrary>("StageAudioLibrary");
		for (int d = 0; d < decks.Length; d++)
		{
			for (int v = 0; v < 2; v++)
			{
				var child = new GameObject("BGM Deck " + d + " Voice " + v);
				child.transform.SetParent(transform, false);
				var source = child.AddComponent<AudioSource>();
				source.playOnAwake = false;
				source.spatialBlend = 0f;
				source.loop = false;
				decks[d].voices[v].source = source;
				GameAudioSettings.Register(source, GameAudioChannel.Music, baseVolume);
				GameAudioSettings.SetSourceGain(source, 0f);
			}
		}
	}

	public void SetBaseVolume(float volume)
	{
		baseVolume = volume;
		foreach (var deck in decks)
			foreach (var voice in deck.voices)
				GameAudioSettings.Register(voice.source, GameAudioChannel.Music, deck.clip != null && library != null ? library.VolumeFor(deck.clip) : baseVolume);
	}

	public void SwitchTo(AudioClip clip, float loopPeriod, bool immediate = false)
	{
		UpdateWeights();
		int target = -1;
		if (clip != null)
		{
			for (int i = 0; i < decks.Length; i++)
				if (decks[i].clip == clip) { target = i; break; }
			if (target < 0)
			{
				target = decks[0].weight <= decks[1].weight ? 0 : 1;
				StopDeck(decks[target]);
				StartDeck(decks[target], clip, loopPeriod);
			}
		}
		bool sameTarget = true;
		for (int i = 0; i < decks.Length; i++)
			if (decks[i].target != (i == target ? 1f : 0f)) sameTarget = false;
		if (sameTarget && !immediate) return;
		for (int i = 0; i < decks.Length; i++)
		{
			decks[i].from = decks[i].weight;
			decks[i].target = i == target ? 1f : 0f;
			if (immediate) decks[i].weight = decks[i].target;
		}
		fadeStart = Time.unscaledTime;
		fading = !immediate;
		if (immediate)
			foreach (var deck in decks) if (deck.weight == 0f) StopDeck(deck);
	}

	private void StartDeck(Deck deck, AudioClip clip, float loopPeriod)
	{
		deck.clip = clip;
		foreach (var voice in deck.voices)
			GameAudioSettings.Register(voice.source, GameAudioChannel.Music, library != null ? library.VolumeFor(clip) : baseVolume);
		// A zero period preserves the complete clip for the default music.
		double length = (double)clip.samples / clip.frequency;
		deck.period = loopPeriod > 0.2f && loopPeriod < length - LoopOverlap
			? loopPeriod : length;
		deck.nextStart = AudioSettings.dspTime + 0.06;
		deck.nextVoice = 0;
		ScheduleNext(deck);
	}

	private void ScheduleNext(Deck deck)
	{
		var voice = deck.voices[deck.nextVoice];
		// Full-length fallback loops use exact back-to-back scheduling.
		double overlap = deck.period < (double)deck.clip.samples / deck.clip.frequency - LoopOverlap * 0.5
			? LoopOverlap : 0;
		bool first = !deck.voices[0].scheduled && !deck.voices[1].scheduled;
		voice.source.Stop();
		voice.source.clip = deck.clip;
		GameAudioSettings.SetSourceGain(voice.source, 0f);
		voice.start = deck.nextStart;
		voice.end = voice.start + deck.period + overlap;
		voice.overlapIn = !first && overlap > 0;
		voice.scheduled = true;
		voice.source.PlayScheduled(voice.start);
		voice.source.SetScheduledEndTime(voice.end);
		deck.nextStart += deck.period;
		deck.nextVoice = 1 - deck.nextVoice;
	}

	private void Update()
	{
		UpdateWeights();
		double now = AudioSettings.dspTime;
		foreach (var deck in decks)
		{
			if (deck.clip == null) continue;
			if (deck.weight <= 0f && deck.target <= 0f) { StopDeck(deck); continue; }
			if (deck.nextStart <= now + ScheduleLead)
			{
				// Recover if the editor or application suspended the audio clock.
				if (deck.nextStart < now + 0.02)
					deck.nextStart = now + 0.06;
				ScheduleNext(deck);
			}
			foreach (var voice in deck.voices)
			{
				if (!voice.scheduled) continue;
				float gain = 1f;
				if (now < voice.start || now >= voice.end) gain = 0f;
				else
				{
					if (voice.overlapIn)
						gain *= Mathf.Clamp01((float)((now - voice.start) / LoopOverlap));
					if (deck.period < (double)deck.clip.samples / deck.clip.frequency - LoopOverlap * 0.5)
						gain *= Mathf.Clamp01((float)((voice.end - now) / LoopOverlap));
				}
				GameAudioSettings.SetSourceGain(voice.source, gain * deck.weight);
			}
		}
	}

	private void UpdateWeights()
	{
		if (!fading) return;
		float t = Mathf.Clamp01((Time.unscaledTime - fadeStart) / StageFadeSeconds);
		float smooth = t * t * (3f - 2f * t);
		foreach (var deck in decks) deck.weight = Mathf.Lerp(deck.from, deck.target, smooth);
		if (t >= 1f) fading = false;
	}

	private static void StopDeck(Deck deck)
	{
		foreach (var voice in deck.voices)
		{
			if (voice.source != null)
			{
				voice.source.Stop();
				voice.source.clip = null;
				GameAudioSettings.SetSourceGain(voice.source, 0f);
			}
			voice.scheduled = false;
		}
		deck.clip = null;
		deck.weight = 0f;
		deck.target = 0f;
	}
}
