using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Random = UnityEngine.Random;

namespace Autobattler
{
    /// <summary>The kinds of sound the battle and prep screens play.</summary>
    public enum SoundCue
    {
        Swing,
        Hit,
        CritHit,
        Cast,
        Heal,
        StatusApplied,
        Death,

        // The prep screen's sounds. New cues go at the end: the numbers are saved in the scene.
        Coin,
        CoinSell,
        Train,
        RankUp,
        LevelUp,
        Shuffle,
        Thud,
        Ice,
        XpGain,
        Error,

        // The run screens' sounds (Phase 4b).
        HeartSpent,
        HeartGained,
        StopArrive,
        RunVictory,
        RunDefeat,

        // The pause menu and options' sounds.
        MenuOpen,
        MenuClose,
        MenuClick,

        // Hearts and the Fallen screen.
        BringBack,
        LetGo,

        // A backstabber's double-damage hit. 27 and 28 were the retired heal and wound sounds: the cues after them keep their saved numbers.
        BackstabHit = 29,

        // Protection: shields, Guard, Death Ward, Thorns and Rage.
        ShieldOn,
        ShieldOff,
        ShieldHit,
        GuardBlock,
        DeathWard,
        ThornsHit,
        RageStart,

        // Shapes and debuffs: lane and row hits, Deadeye, freeze, hex and poison.
        LightningBolt,
        Volley,
        Execute,
        RimBurst,
        HexCast,
        PoisonApplied,
        PoisonPulse,

        // Raider and treant: the charge's whoosh and a treant growing. The landing reuses Thud and a Cutpurse's gold reuses Coin.
        ChargeDash,
        TreantGrow,

        // A pulse of sudden death: a low tick.
        SuddenDeathTick,

        // Dice that pay: a Hold tag's click, a pair's chime and a triple's jingle.
        LockClick,
        PairChime,
        TripleJingle,

        // Gear: a clink when a piece goes on a unit, a softer one when it comes off, and the blacksmith's anvil.
        GearEquip,
        GearUnequip,
        Anvil,

        // Traits: a short chime when a trait reaches a new breakpoint on the prep screen.
        TraitChime,

        // Capstones: a bright rising chime when a unit's capstone acts.
        CapstoneFired,

        // The Recruit dice rolling into the tray, once per throw.
        DiceRoll
    }

    /// <summary>
    /// Plays the battle's sounds: each cue has a clip and a volume, every start gets a little random pitch, and a
    /// burst of the same sound is thinned out so it never stacks into noise.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        [SerializeField, Tooltip("One entry per cue: the clip and how loud it plays.")]
        private SoundEntry[] sounds;

        [SerializeField, Tooltip("The mixer group every voice plays through (the SFX group, under Master). The options' volume sliders set this group and Master.")]
        private AudioMixerGroup output;

        [SerializeField, Range(0f, 0.2f), Tooltip("Each start's pitch is randomly 1 plus or minus this much (0.05 is plus or minus 5 percent).")]
        private float pitchVariation = 0.05f;

        [SerializeField, Min(1), Tooltip("How many sounds can play at once. Past this, the oldest is cut off.")]
        private int voiceCount = 16;

        [SerializeField, Min(1), Tooltip("At most this many starts of the same sound within the window below.")]
        private int maxSameSoundStarts = 3;

        [SerializeField, Min(0.001f), Tooltip("Real seconds in which at most 'Max Same Sound Starts' starts of one sound are allowed.")]
        private float sameSoundWindowSeconds = 0.05f;

        private readonly Dictionary<SoundCue, SoundEntry> entries = new Dictionary<SoundCue, SoundEntry>();
        private AudioSource[] voices;
        private SoundThrottle throttle;
        private int nextVoice;

        /// <summary>The audio mixer of the output group, or null when none is set.</summary>
        public AudioMixer Mixer => output != null ? output.audioMixer : null;

        private void Awake()
        {
            foreach (SoundEntry entry in sounds)
            {
                entries[entry.Cue] = entry;
            }

            voices = new AudioSource[voiceCount];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
                voices[i].outputAudioMixerGroup = output;
            }

            throttle = new SoundThrottle(maxSameSoundStarts, sameSoundWindowSeconds);
        }

        /// <param name="volumeScale">Multiplies the cue's own volume, for a quieter use of a sound.</param>
        public void Play(SoundCue cue, float volumeScale = 1f)
        {
            if (!entries.TryGetValue(cue, out SoundEntry entry) || entry.Clip == null || !throttle.TryStart((int)cue, Time.unscaledTime))
            {
                return;
            }

            AudioSource voice = PickVoice();
            voice.clip = entry.Clip;
            voice.volume = entry.Volume * volumeScale;
            voice.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            voice.Play();
        }

        public void Clear()
        {
            foreach (AudioSource voice in voices)
            {
                voice.Stop();
            }

            throttle.Clear();
        }

        /// <summary>A voice that is free, or the next one in turn (cutting it off) when all are busy.</summary>
        private AudioSource PickVoice()
        {
            foreach (AudioSource voice in voices)
            {
                if (!voice.isPlaying)
                {
                    return voice;
                }
            }

            nextVoice = (nextVoice + 1) % voices.Length;
            return voices[nextVoice];
        }

        [Serializable]
        private struct SoundEntry
        {
            [SerializeField, Tooltip("Which moment of the fight this sound is for.")]
            private SoundCue cue;

            [SerializeField, Tooltip("The sound to play.")]
            private AudioClip clip;

            [SerializeField, Range(0f, 1f), Tooltip("How loud it plays.")]
            private float volume;

            public SoundCue Cue => cue;
            public AudioClip Clip => clip;
            public float Volume => volume;
        }
    }
}
