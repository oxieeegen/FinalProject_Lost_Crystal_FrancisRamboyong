using Godot;
using System;

public partial class CrystalAudio : Node
{
	public bool Muted
	{
		get => AudioServer.IsBusMute(0);
		set => AudioServer.SetBusMute(0, value);
	}

	private AudioStreamWav[] sounds;
	private readonly AudioStreamPlayer[] music = new AudioStreamPlayer[2];
	private readonly AudioStreamWav[] tracks = new AudioStreamWav[5];
	private static readonly string[] TrackFiles =
	{
		"forest-entrance", "deep-forest", "crystal-shrine", "hollow-caves", "ruined-kingdom"
	};
	private int activeTrack = -1;
	private int activePlayer;
	private Tween fade;

	public override void _Ready()
	{
		sounds = new[]
		{
			Tone(260, 112, 0.10f, 0.25f), Tone(508, 864, 0.19f, 0.10f),
			Tone(154, 63, 0.21f, 0.33f), Tone(410, 861, 0.15f, 0.19f),
			Tone(568, 1120, 0.30f, 0.12f), Tone(823, 470, 0.17f, 0.25f), Tone(1220, 648, 0.13f, 0.56f)
		};
		for (int i = 0; i < music.Length; i++)
		{
			music[i] = new AudioStreamPlayer { VolumeDb = -52 };
			AddChild(music[i]);
		}
	}

	public void PlayMusic(int chapter)
	{
		if (chapter == activeTrack || DisplayServer.GetName() == "headless") return;
		if (tracks[chapter] == null)
		{
			var imported = GD.Load<AudioStreamWav>($"res://assets/music/{TrackFiles[chapter]}.wav");
			var track = (AudioStreamWav)imported.Duplicate();
			int sampleBytes = track.Format == AudioStreamWav.FormatEnum.Format16Bits ? 2 : 1;
			track.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
			track.LoopBegin = 0;
			track.LoopEnd = track.Data.Length / (sampleBytes * (track.Stereo ? 2 : 1));
			tracks[chapter] = track;
		}

		fade?.Kill();
		AudioStreamPlayer outgoing = music[activePlayer];
		activePlayer = 1 - activePlayer;
		AudioStreamPlayer incoming = music[activePlayer];
		incoming.Stop();
		incoming.VolumeDb = -52;
		incoming.Stream = tracks[chapter];
		incoming.Play();
		fade = CreateTween().SetParallel();
		fade.TweenProperty(incoming, "volume_db", -13.0f, 1.35);
		if (outgoing.Playing)
		{
			fade.TweenProperty(outgoing, "volume_db", -52.0f, 1.25);
			fade.Chain().TweenCallback(Callable.From(outgoing.Stop));
		}
		activeTrack = chapter;
	}

	public void Play(int sound)
	{
		if (Muted || DisplayServer.GetName() == "headless") return;
		var voice = new AudioStreamPlayer { Stream = sounds[sound], VolumeDb = -13, ProcessMode = ProcessModeEnum.Always };
		AddChild(voice);
		voice.Finished += voice.QueueFree;
		voice.Play();
	}

	private static AudioStreamWav Tone(float start, float end, float duration, float overtone)
	{
		const int rate = 22050;
		int count = (int)(duration * rate);
		byte[] data = new byte[count * 2];
		double phase = 0;
		for (int i = 0; i < count; i++)
		{
			float t = i / (float)count;
			phase += Math.Tau * Mathf.Lerp(start, end, t) / rate;
			double envelope = Math.Min(1, t * 35) * (1 - t) * (1 - t);
			short sample = (short)(18000 * envelope * (Math.Sin(phase) + overtone * Math.Sin(phase * 2.01)));
			data[i * 2] = (byte)sample;
			data[i * 2 + 1] = (byte)(sample >> 8);
		}
		return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Data = data };
	}
}
