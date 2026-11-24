using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The world-space feedback of the battle screen: sounds, floating numbers, particle bursts, rings, the library's
    /// flipbook effects, screen shake and hit-stop. The director calls one method per moment of the fight (a unit's
    /// own attack looks come from its <see cref="UnitEffects"/>; the status, death, heal and rank-up looks are the
    /// <see cref="EffectNames"/> entries); the unit's own body animations (flash,
    /// knockback, squash, glow, collapse) stay in <see cref="UnitView"/>. Hit-stop is only requested here
    /// (<see cref="OnHitStop"/>): the playback decides how to pause its clock.
    /// </summary>
    public sealed class BattleEffects : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField, Tooltip("Plays the sounds.")]
        private SoundPlayer sounds;

        [SerializeField, Tooltip("Shakes the camera.")]
        private ScreenShake shake;

        [SerializeField, Tooltip("Shows the damage and heal numbers.")]
        private FloatingNumbers numbers;

        [SerializeField, Tooltip("Emits the particle bursts.")]
        private ParticleBursts bursts;

        [SerializeField, Tooltip("Draws the growing ring of area abilities.")]
        private CastRings rings;

        [SerializeField, Tooltip("Plays the flipbook effects of the effect library: slashes, projectiles, impacts and status loops.")]
        private EffectPlayer player;

        [Header("Crit and death")]
        [SerializeField, Min(0f), Tooltip("Real seconds the fight freezes on a crit and on a death. The same at every speed.")]
        private float hitStopSeconds = 0.04f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake on a crit, in world units.")]
        private float critShakeStrength = 0.05f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake on a death, in world units.")]
        private float deathShakeStrength = 0.09f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake on a backstab, in world units.")]
        private float backstabShakeStrength = 0.03f;

        [Header("Colours")]
        [SerializeField, Tooltip("Spark colour of an ordinary hit.")]
        private Color hitColor = new Color(1f, 1f, 1f, 1f);

        [SerializeField, Tooltip("Spark colour of a crit.")]
        private Color critColor = new Color(1f, 0.85f, 0.1f, 1f);

        [SerializeField, Tooltip("Spark colour of a backstab, a hit that dealt double damage.")]
        private Color backstabColor = new Color(1f, 0.3f, 0.55f, 1f);

        [SerializeField, Tooltip("Sparkle colour of a heal.")]
        private Color healColor = new Color(0.4f, 1f, 0.5f, 1f);

        [SerializeField, Tooltip("Burst colour when a unit is stunned.")]
        private Color stunColor = new Color(1f, 0.95f, 0.4f, 1f);

        [SerializeField, Tooltip("Burst colour when a unit is rooted.")]
        private Color rootColor = new Color(1f, 0.6f, 0.2f, 1f);

        [Header("Rank-up")]
        [SerializeField, Tooltip("Sparkle colour of a unit that ranks up from the fight.")]
        private Color rankUpColor = new Color(1f, 0.9f, 0.4f, 1f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds the rank badge of a unit that ranked up takes to pop.")]
        private float rankUpPopSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How big the rank badge gets at the peak of its pop (1.8 is 80 percent bigger).")]
        private float rankUpPopOvershoot = 1.8f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a unit ranks up, in world units.")]
        private float rankUpShakeStrength = 0.04f;

        private readonly Dictionary<(UnitView, StatusKind), int> statusLoops = new Dictionary<(UnitView, StatusKind), int>();

        /// <summary>Raised with the real seconds the playback clock should stand still.</summary>
        public event Action<float> OnHitStop;

        /// <summary>Moves the library effects to playback time <paramref name="clock"/>.</summary>
        public void Advance(float clock)
        {
            player.Advance(clock);
        }

        /// <summary>Plays a library effect once for an action by the unit at <paramref name="source"/> (of team colour <paramref name="teamColor"/>) on <paramref name="place"/>. False when the name is empty or unknown.</summary>
        public bool PlayEffect(string effectName, Vector3 place, Vector3 source, float startTime, Color teamColor, float sizeScale = 1f)
        {
            return player.PlayAt(effectName, place, source, startTime, teamColor, sizeScale);
        }

        /// <summary>Flies a library effect from one point to another. False when the name is empty or unknown.</summary>
        public bool FlyEffect(string effectName, Vector3 from, Vector3 to, float startTime, float seconds)
        {
            return player.Fly(effectName, from, to, startTime, seconds);
        }

        public void Attack()
        {
            sounds.Play(SoundCue.Swing);
        }

        public void Hit(UnitView victim, BattleEvent hit)
        {
            Vector3 position = victim.Position;
            numbers.ShowDamage(victim, hit.Amount, hit.IsCrit, hit.IsBackstab);
            bursts.Emit(hit.IsCrit || hit.IsBackstab ? BurstKind.Crit : BurstKind.Hit, position, hit.IsBackstab ? backstabColor : hit.IsCrit ? critColor : hitColor);
            sounds.Play(hit.IsBackstab ? SoundCue.BackstabHit : hit.IsCrit ? SoundCue.CritHit : SoundCue.Hit);

            if (hit.IsBackstab)
            {
                shake.Shake(backstabShakeStrength);
            }

            if (hit.IsCrit)
            {
                shake.Shake(critShakeStrength);
                OnHitStop?.Invoke(hitStopSeconds);
            }
        }

        public void Cast()
        {
            sounds.Play(SoundCue.Cast);
        }

        /// <summary>The ring of an area ability, centred on <paramref name="center"/> and reaching <paramref name="radiusInCells"/> cells past its middle cell.</summary>
        public void CastArea(Vector3 center, int radiusInCells, Color color)
        {
            rings.Spawn(center, new Vector2((radiusInCells + 0.5f) * BoardLayout.CELL_WIDTH, (radiusInCells + 0.5f) * BoardLayout.CELL_HEIGHT), color);
        }

        public void Heal(UnitView target, int amount)
        {
            numbers.ShowHeal(target, amount);
            bursts.Emit(BurstKind.Heal, target.Position, healColor);
            player.PlayNow(EffectNames.HEAL, target.Position);
            sounds.Play(SoundCue.Heal);
        }

        /// <summary>A unit ranked up from the fight: sparkles, a sound and a small shake, and a standing unit's badge shows the new rank and pops.</summary>
        public void RankUp(UnitView unit, int rank)
        {
            if (unit.IsOnField)
            {
                unit.ShowRank(rank);
                unit.PopRank(rankUpPopSeconds, rankUpPopOvershoot);
            }

            bursts.Emit(BurstKind.Heal, unit.Position, rankUpColor);
            player.PlayNow(EffectNames.RANK_UP, unit.Position);
            sounds.Play(SoundCue.RankUp);
            shake.Shake(rankUpShakeStrength);
        }

        public void StatusApplied(UnitView target, StatusKind kind)
        {
            bursts.Emit(BurstKind.StatusApplied, target.Position, kind == StatusKind.Stun ? stunColor : rootColor);
            sounds.Play(SoundCue.StatusApplied);

            if (!statusLoops.ContainsKey((target, kind)))
            {
                int handle = player.Follow(kind == StatusKind.Stun ? EffectNames.STUN : EffectNames.ROOT, target);
                if (handle != EffectPlayer.NO_HANDLE)
                {
                    statusLoops[(target, kind)] = handle;
                }
            }
        }

        /// <summary>A status wore off: its looping effect stops.</summary>
        public void StatusEnded(UnitView target, StatusKind kind)
        {
            if (statusLoops.TryGetValue((target, kind), out int handle))
            {
                player.Stop(handle);
                statusLoops.Remove((target, kind));
            }
        }

        public void Death(UnitView unit)
        {
            StatusEnded(unit, StatusKind.Stun);
            StatusEnded(unit, StatusKind.Root);
            player.PlayNow(EffectNames.DEATH, unit.Position);
            bursts.Emit(BurstKind.Death, unit.Position, unit.TeamColor);
            sounds.Play(SoundCue.Death);
            shake.Shake(deathShakeStrength);
            OnHitStop?.Invoke(hitStopSeconds);
        }

        /// <summary>Drops everything still on screen or sounding, for a replay.</summary>
        public void Clear()
        {
            sounds.Clear();
            shake.Clear();
            numbers.Clear();
            bursts.Clear();
            rings.Clear();
            player.Clear();
            statusLoops.Clear();
        }
    }
}
