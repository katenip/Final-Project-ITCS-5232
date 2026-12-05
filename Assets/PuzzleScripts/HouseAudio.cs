using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

internal sealed class HouseAudio : IDisposable
{
    internal enum Cue
    {
        WoodStep, TileStep, Click, Block, Pickup, Latch, Door, Switch, Ice, Tape,
        Keypad, Reject, Confirm, Tear
    }

    private const int SampleRate = 22050;
    private const float Tau = 2f * Mathf.PI;
    private readonly Dictionary<Cue, AudioClip> clips = new Dictionary<Cue, AudioClip>();
    private readonly AudioSource effects;
    private readonly AudioSource recordPlayer;
    private readonly AudioClip record;
    private readonly Camera hallway;
    internal static HouseAudio Current { get; private set; }

    internal HouseAudio(GameObject owner, Camera hallwayCamera, Vector3 parlorPosition)
    {
        Current = this;
        hallway = hallwayCamera;
        effects = owner.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        effects.ignoreListenerPause = true;

        var speaker = new GameObject("Parlor record player");
        speaker.transform.SetParent(owner.transform, false);
        speaker.transform.position = parlorPosition;
        recordPlayer = speaker.AddComponent<AudioSource>();
        recordPlayer.playOnAwake = false;
        recordPlayer.spatialBlend = 1f;
        recordPlayer.minDistance = 1.2f;
        recordPlayer.maxDistance = 7f;
        recordPlayer.rolloffMode = AudioRolloffMode.Linear;
        recordPlayer.dopplerLevel = 0f;
        recordPlayer.volume = .14f;
        recordPlayer.loop = true;
        record = MakeRecord();
        recordPlayer.clip = record;
        recordPlayer.Play();
    }

    internal static void Play(Cue cue)
    {
        if (Current == null)
            return;

        Current.PlayEffect(cue);
    }

    internal static void Step()
    {
        if (Current != null && Time.timeScale > 0f)
            Play(Current.hallway.isActiveAndEnabled ? Cue.TileStep : Cue.WoodStep);
    }

    internal void MixRecord(bool insideParlor, bool exploringHouse, bool parlorOpen)
    {
        recordPlayer.spatialBlend = insideParlor ? 0f : 1f;
        recordPlayer.volume = insideParlor ? .19f : exploringHouse ? (parlorOpen ? .15f : .085f) : 0f;
    }

    private void PlayEffect(Cue cue)
    {
        if (!clips.TryGetValue(cue, out AudioClip clip))
        {
            clip = MakeEffect(cue);
            clips.Add(cue, clip);
        }
        bool step = cue == Cue.WoodStep || cue == Cue.TileStep;
        effects.pitch = step ? Random.Range(.90f, 1.12f) : Random.Range(.97f, 1.03f);
        effects.PlayOneShot(clip, step ? .24f : .36f);
    }

    private static AudioClip MakeEffect(Cue cue)
    {
        float[] durations = { .115f, .09f, .045f, .085f, .20f, .13f, .46f,
            .13f, .34f, .27f, .075f, .14f, .25f, .37f };
        float seconds = durations[(int)cue];
        var data = new float[Mathf.RoundToInt(seconds * SampleRate)];
        var rng = new System.Random(641 + (int)cue);
        float softened = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float p = t / seconds;
            float noise = (float)rng.NextDouble() * 2f - 1f;
            softened = Mathf.Lerp(softened, noise, .22f);
            float tone;
            switch (cue)
            {
                case Cue.WoodStep: tone = .58f * Wave(88f - p * 28f, t) + .60f * softened; break;
                case Cue.TileStep: tone = .43f * Wave(154f - p * 40f, t) + .43f * noise; break;
                case Cue.Click: tone = .35f * Wave(580f, t) + .22f * noise; break;
                case Cue.Block: tone = .44f * Wave(208f, t) + .30f * Wave(390f, t) + .27f * softened; break;
                case Cue.Pickup: tone = .34f * Wave(p < .39f ? 676f : 907f, t) + .15f * Wave(1130f, t); break;
                case Cue.Latch: tone = .41f * Wave(422f - 170f * p, t) + .44f * noise; break;
                case Cue.Door: tone = .40f * Wave(73f + 24f * Mathf.Sin(p * 8f), t) +
                    .18f * Wave(215f - 43f * p, t) + .60f * softened; break;
                case Cue.Switch: tone = .60f * noise * Mathf.Max(0f, 1f - p * 3f) + .48f * Wave(115f, t); break;
                case Cue.Ice: tone = .58f * noise * (.16f + .84f * Mathf.Pow(Mathf.Cos(p * 16f), 4)) +
                    .30f * Wave(717f - 178f * p, t); break;
                case Cue.Tape: tone = .38f * softened + .25f * Wave(144f + p * 288f, t) + .32f * Wave(72f, t); break;
                case Cue.Keypad: tone = .42f * Wave(668f, t) + .16f * Wave(941f, t); break;
                case Cue.Reject: tone = .39f * Wave(169f, t) + .22f * Wave(182f, t); break;
                case Cue.Confirm: tone = .33f * Wave(p < .48f ? 416f : 617f, t) + .17f * Wave(808f, t); break;
                default: tone = .65f * noise * (.45f + .55f * Mathf.Sin(p * 35f)) +
                    .16f * Wave(194f - 87f * p, t); break;
            }

            float attack = Mathf.Clamp01(t * 480f);
            float release = Mathf.Pow(1f - p, cue == Cue.Door ? 1.35f : 2.25f);
            data[i] = tone * attack * release;
        }

        var clip = AudioClip.Create(cue.ToString(), data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip MakeRecord()
    {
        const float beat = .56f;
        int[] notes = { 57, 60, 64, 62, 57, 60, 55, 52, 57, 60, 65, 64, 62, 60, 55, 52 };
        int[] bass = { 45, 43, 41, 40 };
        int length = Mathf.RoundToInt(beat * notes.Length * SampleRate);
        var data = new float[length];
        var rng = new System.Random(419);
        for (int i = 0; i < length; i++)
        {
            float time = i / (float)SampleRate;
            int tick = Mathf.Min((int)(time / beat), notes.Length - 1);
            float local = time - tick * beat;
            float drift = 1f + .003f * Mathf.Sin(time * 5.5f);
            float lead = Frequency(notes[tick]) * drift;
            float low = Frequency(bass[tick / 4]);
            float envelope = Mathf.Clamp01(local * 90f) * Mathf.Clamp01((beat - local) * 30f);
            float pluck = Mathf.Exp(-local * 5.5f) * envelope;
            float recordHiss = ((float)rng.NextDouble() - .5f) * .029f;
            float edgeFade = Mathf.Min(1f, Mathf.Min(i, length - 1 - i) / 220f);
            data[i] = (.21f * Wave(lead, local) * pluck + .055f * Wave(lead * 2f, local) * pluck +
                .12f * Wave(low, local) * envelope * Mathf.Exp(-local * 3f) + recordHiss) * edgeFade;
        }

        var clip = AudioClip.Create("Distant parlor record", length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float Frequency(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);
    private static float Wave(float hz, float t) => Mathf.Sin(Tau * hz * t);

    public void Dispose()
    {
        if (Current == this)
            Current = null;
        foreach (AudioClip clip in clips.Values)
            UnityEngine.Object.Destroy(clip);
        UnityEngine.Object.Destroy(record);
    }
}
