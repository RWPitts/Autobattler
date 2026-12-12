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

        [SerializeField, Tooltip("Shows the Snares traps lying on the board.")]
        private TrapMarkers traps;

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

        [SerializeField, Tooltip("Burst colour when a unit is taunted.")]
        private Color tauntColor = new Color(1f, 0.2f, 0.15f, 1f);

        [Header("Protection")]
        [SerializeField, Tooltip("Burst colour when a unit is shielded, and when its shield takes a whole hit.")]
        private Color shieldColor = new Color(0.45f, 0.85f, 1f, 1f);

        [SerializeField, Tooltip("Burst colour when a Guard steps in for the ally behind it.")]
        private Color guardColor = new Color(1f, 0.85f, 0.45f, 1f);

        [SerializeField, Tooltip("Burst colour when a Death Ward saves a unit.")]
        private Color wardColor = new Color(1f, 0.95f, 0.7f, 1f);

        [SerializeField, Tooltip("Spark colour of Thorns hurting a melee attacker.")]
        private Color thornsColor = new Color(0.55f, 0.85f, 0.2f, 1f);

        [SerializeField, Tooltip("Burst colour when a unit's rage starts.")]
        private Color rageColor = new Color(1f, 0.25f, 0.2f, 1f);

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a Guard takes a hit for an ally, in world units.")]
        private float guardShakeStrength = 0.03f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a Death Ward saves a unit, in world units.")]
        private float wardShakeStrength = 0.07f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a unit starts to rage, in world units.")]
        private float rageShakeStrength = 0.04f;

        [Header("Shapes and debuffs")]
        [SerializeField, Tooltip("Burst colour when a unit is frozen.")]
        private Color freezeColor = new Color(0.6f, 0.9f, 1f, 1f);

        [SerializeField, Tooltip("Burst colour when a unit is hexed.")]
        private Color hexColor = new Color(0.7f, 0.3f, 1f, 1f);

        [SerializeField, Tooltip("Burst colour when a unit is poisoned, and of a poison pulse.")]
        private Color poisonColor = new Color(0.45f, 0.95f, 0.25f, 1f);

        [SerializeField, Tooltip("Spark colour of a Deadeye's double damage.")]
        private Color executeColor = new Color(1f, 0.5f, 0.1f, 1f);

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a Deadeye's double damage lands, in world units.")]
        private float executeShakeStrength = 0.06f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a Rime Burst goes off, in world units.")]
        private float rimeBurstShakeStrength = 0.05f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a lightning bolt or a volley is cast, in world units.")]
        private float spreadCastShakeStrength = 0.03f;

        [Header("Sudden death")]
        [SerializeField, Tooltip("The banner and the creeping edge tint of sudden death.")]
        private SuddenDeathView suddenDeath;

        [SerializeField, Tooltip("Burst colour of a sudden-death pulse on a unit.")]
        private Color suddenDeathColor = new Color(0.85f, 0.25f, 1f, 1f);

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake at each sudden-death pulse, in world units; the first pulse shakes twice as hard.")]
        private float suddenDeathShakeStrength = 0.025f;

        [Header("Raider, treant and Pickpocket")]
        [SerializeField, Tooltip("Burst colour of the dust a Raider kicks up when its charge starts and where it lands.")]
        private Color dustColor = new Color(0.85f, 0.75f, 0.6f, 1f);

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a Raider's charge ends, in world units.")]
        private float chargeEndShakeStrength = 0.06f;

        [SerializeField, Tooltip("Burst colour when a treant grows.")]
        private Color treantColor = new Color(0.4f, 0.85f, 0.3f, 1f);

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a treant grows, in world units.")]
        private float treantShakeStrength = 0.04f;

        [SerializeField, Tooltip("Burst colour of the coins where a Cutpurse lands a killing blow.")]
        private Color coinColor = new Color(1f, 0.82f, 0.2f, 1f);

        [Header("Rank-up")]
        [SerializeField, Tooltip("Sparkle colour of a unit that ranks up from the fight.")]
        private Color rankUpColor = new Color(1f, 0.9f, 0.4f, 1f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds the rank badge of a unit that ranked up takes to pop.")]
        private float rankUpPopSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How big the rank badge gets at the peak of its pop (1.8 is 80 percent bigger).")]
        private float rankUpPopOvershoot = 1.8f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a unit ranks up, in world units.")]
        private float rankUpShakeStrength = 0.04f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the rank badge takes to pop when the fight's level-up reaches a milestone of the unit's ladder.")]
        private float unlockPopSeconds = 0.55f;

        [SerializeField, Min(1f), Tooltip("How big the rank badge gets at the peak of a milestone's pop.")]
        private float unlockPopOvershoot = 2.6f;

        [SerializeField, Min(1), Tooltip("How many bursts of sparkles a milestone throws (a plain rank-up throws 1).")]
        private int unlockBursts = 3;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake of a milestone, in world units.")]
        private float unlockShakeStrength = 0.08f;

        [Header("Capstones")]
        [SerializeField, Tooltip("Colour of the burst of a big capstone and of the glint of a frequent one.")]
        private Color capstoneColor = new Color(1f, 0.8f, 0.2f, 1f);

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a big capstone acts, in world units.")]
        private float capstoneShakeStrength = 0.05f;

        [SerializeField, Min(0f), Tooltip("Playback seconds a unit with a frequent capstone (Eagle Eye, Bloodlust, Rampage, Curse Link, Assassin's Edge, Hallowed Ground) waits between two callouts and sounds. It still glints every time.")]
        private float capstoneCalloutSeconds = 4f;

        [SerializeField, Min(0f), Tooltip("Strength of the screen shake when a Snares trap snaps shut, in world units.")]
        private float trapShakeStrength = 0.03f;

        [Header("Fire, cleanse and speed")]
        [SerializeField, Tooltip("Burst colour when a unit starts Burning.")]
        private Color burnColor = new Color(1f, 0.55f, 0.1f, 1f);

        [SerializeField, Tooltip("Burst colour of the flash where a cleanse frees a unit of a stun, root, freeze or poison.")]
        private Color cleanseColor = new Color(0.75f, 0.9f, 1f, 1f);

        [SerializeField, Tooltip("Colour of the ember puff on a Burning unit's pulse.")]
        private Color burnPulseColor = new Color(1f, 0.55f, 0.15f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How loud a burn pulse's whoosh is, as a share of that sound's own volume: burns pulse again and again, so it stays quiet.")]
        private float burnPulseVolume = 0.3f;

        private readonly Dictionary<(UnitView, StatusKind), int> statusLoops = new Dictionary<(UnitView, StatusKind), int>();
        private readonly Dictionary<UnitView, int> burnLoops = new Dictionary<UnitView, int>();
        private CellFireLooks cellFires;
        private readonly Dictionary<UnitView, int> rageLoops = new Dictionary<UnitView, int>();
        private readonly Dictionary<UnitView, int> dominateLoops = new Dictionary<UnitView, int>();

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
            if (hit.IsPulse)
            {
                Pulse(victim, hit);
                return;
            }

            Vector3 position = victim.Position;
            int lostHp = hit.Amount - hit.Absorbed;
            bool shieldTookItAll = hit.Absorbed > 0 && lostHp == 0;
            if (lostHp > 0)
            {
                if (hit.IsThorns)
                {
                    numbers.ShowThorns(victim, lostHp);
                }
                else if (hit.IsExecute)
                {
                    numbers.ShowExecute(victim, lostHp);
                }
                else
                {
                    numbers.ShowDamage(victim, lostHp, hit.IsCrit, hit.IsBackstab);
                }
            }

            if (hit.Absorbed > 0)
            {
                numbers.ShowAbsorbed(victim, hit.Absorbed);
            }

            Color burstColor = shieldTookItAll ? shieldColor : hit.IsThorns ? thornsColor : hit.IsExecute ? executeColor : hit.IsBackstab ? backstabColor : hit.IsCrit ? critColor : hitColor;
            bursts.Emit(hit.IsCrit || hit.IsBackstab || hit.IsExecute ? BurstKind.Crit : BurstKind.Hit, position, burstColor);
            sounds.Play(HitSound(hit, shieldTookItAll));

            if (hit.IsExecute)
            {
                player.PlayNow(EffectNames.EXECUTE, position);
                shake.Shake(executeShakeStrength);
                OnHitStop?.Invoke(hitStopSeconds);
            }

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

        private static SoundCue HitSound(BattleEvent hit, bool shieldTookItAll)
        {
            if (hit.IsThorns)
            {
                return SoundCue.ThornsHit;
            }

            if (shieldTookItAll)
            {
                return SoundCue.ShieldHit;
            }

            if (hit.IsExecute)
            {
                return SoundCue.Execute;
            }

            return hit.IsBackstab ? SoundCue.BackstabHit : hit.IsCrit ? SoundCue.CritHit : SoundCue.Hit;
        }

        /// <summary>The kind of floating number a poison or burn pulse shows: each merges apart from the other.</summary>
        public static NumberKind PulseNumberKind(BattleEvent pulse)
        {
            return pulse.IsBurn ? NumberKind.Burn : NumberKind.Poison;
        }

        /// <summary>
        /// One pulse of a poison (a small green number, a green puff and a tick) or of a burn (a small orange number, an ember puff and a quiet
        /// whoosh). It is not a hit, so nothing flashes, shakes or stops time.
        /// </summary>
        private void Pulse(UnitView victim, BattleEvent pulse)
        {
            int lostHp = pulse.Amount - pulse.Absorbed;
            if (lostHp > 0)
            {
                numbers.ShowPulse(victim, PulseNumberKind(pulse), lostHp);
            }

            if (pulse.Absorbed > 0)
            {
                numbers.ShowAbsorbed(victim, pulse.Absorbed);
            }

            if (pulse.IsBurn)
            {
                bursts.Emit(BurstKind.StatusApplied, victim.Position, burnPulseColor);
                sounds.Play(SoundCue.Swing, burnPulseVolume);
                return;
            }

            bursts.Emit(BurstKind.StatusApplied, victim.Position, poisonColor);
            player.PlayNow(EffectNames.POISON_PULSE, victim.Position);
            sounds.Play(SoundCue.PoisonPulse);
        }

        /// <summary>A pulse of sudden death begins: the banner (the first time), the deepening edge tint, a low tick and a shake. Once per pulse, before its units' <see cref="SuddenDeathHit"/>.</summary>
        public void SuddenDeathPulse(bool isFirst)
        {
            suddenDeath.Pulse();
            sounds.Play(SoundCue.SuddenDeathTick);
            shake.Shake(isFirst ? suddenDeathShakeStrength * 2f : suddenDeathShakeStrength);
        }

        /// <summary>A sudden-death pulse took HP from a unit: a number in the sudden-death colour and a small burst. It is not a hit, so nothing flashes.</summary>
        public void SuddenDeathHit(UnitView unit, int amount)
        {
            numbers.ShowSuddenDeath(unit, amount);
            bursts.Emit(BurstKind.StatusApplied, unit.Position, suddenDeathColor);
        }

        public void Cast()
        {
            sounds.Play(SoundCue.Cast);
        }

        /// <summary>An ability that hits a whole lane or row is cast: its own sound and a small shake (each victim's hit plays the picture).</summary>
        public void CastSpread(AbilityArea area)
        {
            sounds.Play(area == AbilityArea.Lane ? SoundCue.LightningBolt : SoundCue.Volley);
            shake.Shake(spreadCastShakeStrength);
        }

        /// <summary>A Rime Burst goes off at the Frostcaller: frost bursts out, with a crack and a shake. The frozen units get their own looks from <see cref="StatusApplied"/>.</summary>
        public void RimeBurst(UnitView frostcaller)
        {
            player.PlayNow(EffectNames.RIME_BURST, frostcaller.Position);
            bursts.Emit(BurstKind.StatusApplied, frostcaller.Position, freezeColor);
            sounds.Play(SoundCue.RimBurst);
            shake.Shake(rimeBurstShakeStrength);
        }

        /// <summary>A unit is poisoned: a green burst and a bubbling sound (the green tint is the unit's own).</summary>
        public void PoisonApplied(UnitView target)
        {
            bursts.Emit(BurstKind.StatusApplied, target.Position, poisonColor);
            sounds.Play(SoundCue.PoisonApplied);
        }

        /// <summary>A shield was given to a unit: a number, sparkles, the shield-on effect and a sound.</summary>
        public void ShieldApplied(UnitView target, int amount)
        {
            numbers.ShowShield(target, amount);
            bursts.Emit(BurstKind.Heal, target.Position, shieldColor);
            player.PlayNow(EffectNames.SHIELD_ON, target.Position);
            sounds.Play(SoundCue.ShieldOn);
        }

        /// <summary>A shield faded, or was used up by a hit: the shield-off effect and a sound.</summary>
        public void ShieldEnded(UnitView target)
        {
            player.PlayNow(EffectNames.SHIELD_OFF, target.Position);
            sounds.Play(SoundCue.ShieldOff);
        }

        /// <summary>A Guard took half of a hit meant for the ally behind it: a flash of light on the Guard, a clang and a small shake.</summary>
        public void Guard(UnitView guard)
        {
            bursts.Emit(BurstKind.Hit, guard.Position, guardColor);
            player.PlayNow(EffectNames.GUARD, guard.Position);
            sounds.Play(SoundCue.GuardBlock);
            shake.Shake(guardShakeStrength);
        }

        /// <summary>A Death Ward kept a unit from falling: the heal number, a burst of light, a chime, a shake and a hit-stop.</summary>
        public void Saved(UnitView unit, int healed)
        {
            numbers.ShowHeal(unit, healed);
            bursts.Emit(BurstKind.Heal, unit.Position, wardColor);
            player.PlayNow(EffectNames.DEATH_WARD, unit.Position);
            sounds.Play(SoundCue.DeathWard);
            shake.Shake(wardShakeStrength);
            OnHitStop?.Invoke(hitStopSeconds);
        }

        /// <summary>Playback seconds a unit with a frequent capstone waits between two callouts.</summary>
        public float CapstoneCalloutSeconds => capstoneCalloutSeconds;

        /// <summary>
        /// A unit's capstone acted. A big one: a gold burst, the capstone effect and a small shake. A frequent one: a small
        /// gold glint. With a <paramref name="name"/>, the name is called out over the unit with the capstone sound (null
        /// when a frequent capstone was called out too recently); <paramref name="stopsTime"/> adds a hit-stop.
        /// </summary>
        public void CapstoneFired(UnitView unit, string name, bool isBig, bool stopsTime)
        {
            if (isBig)
            {
                bursts.Emit(BurstKind.Heal, unit.Position, capstoneColor);
                player.PlayNow(EffectNames.CAPSTONE, unit.Position);
                shake.Shake(capstoneShakeStrength);
            }
            else
            {
                bursts.Emit(BurstKind.StatusApplied, unit.Position, capstoneColor);
            }

            if (name != null)
            {
                numbers.ShowCallout(unit, name);
                sounds.Play(SoundCue.CapstoneFired);
            }

            if (stopsTime)
            {
                OnHitStop?.Invoke(hitStopSeconds);
            }
        }

        /// <summary>A unit's rage starts: a red burst, a growl, a small shake and a fire aura that follows it until the rage ends.</summary>
        public void RageStarted(UnitView unit)
        {
            bursts.Emit(BurstKind.StatusApplied, unit.Position, rageColor);
            sounds.Play(SoundCue.RageStart);
            shake.Shake(rageShakeStrength);
            if (!rageLoops.ContainsKey(unit))
            {
                int handle = player.Follow(EffectNames.RAGE, unit);
                if (handle != EffectPlayer.NO_HANDLE)
                {
                    rageLoops[unit] = handle;
                }
            }
        }

        public void RageEnded(UnitView unit)
        {
            if (rageLoops.TryGetValue(unit, out int handle))
            {
                player.Stop(handle);
                rageLoops.Remove(unit);
            }
        }

        /// <summary>A unit starts to fight for a Dominate Warlock's side: a purple burst, the hex sound and a hex aura that follows it until it is free again.</summary>
        public void DominateStarted(UnitView unit)
        {
            bursts.Emit(BurstKind.StatusApplied, unit.Position, hexColor);
            sounds.Play(SoundCue.HexCast);
            if (!dominateLoops.ContainsKey(unit))
            {
                int handle = player.Follow(EffectNames.HEX, unit);
                if (handle != EffectPlayer.NO_HANDLE)
                {
                    dominateLoops[unit] = handle;
                }
            }
        }

        public void DominateEnded(UnitView unit)
        {
            if (dominateLoops.TryGetValue(unit, out int handle))
            {
                player.Stop(handle);
                dominateLoops.Remove(unit);
            }
        }

        /// <summary>The fires burning on the board (the Fireball family's second effect).</summary>
        public CellFireLooks CellFires => cellFires ??= new CellFireLooks(player);

        /// <summary>A unit is Burning: a small flame follows it until the burn ends. The burst and the sound come only when it was not Burning already (an Emberborn's hits refresh the burn all the time).</summary>
        public void BurnApplied(UnitView unit)
        {
            if (burnLoops.ContainsKey(unit))
            {
                return;
            }

            burnLoops[unit] = player.Follow(EffectNames.BURNING, unit);
            bursts.Emit(BurstKind.StatusApplied, unit.Position, burnColor);
            sounds.Play(SoundCue.StatusApplied);
        }

        public void BurnEnded(UnitView unit)
        {
            if (burnLoops.Remove(unit, out int handle))
            {
                player.Stop(handle);
            }
        }

        /// <summary>A cleanse freed a unit of a stun, root, freeze or poison: a bright flash, sparkles and a chime. The status looks end on their own events.</summary>
        public void Cleansed(UnitView unit)
        {
            player.PlayNow(EffectNames.CLEANSE, unit.Position);
            bursts.Emit(BurstKind.Heal, unit.Position, cleanseColor);
            sounds.Play(SoundCue.TraitChime);
        }

        /// <summary>A Blink: a puff where the unit vanishes, and another where it appears.</summary>
        public void BlinkPuff(UnitView unit, Vector3 place, float startTime)
        {
            player.PlayAt(EffectNames.DASH_DUST, place, place, startTime, unit.TeamColor);
        }

        /// <summary>A Snares Ranger of team colour <paramref name="teamColor"/> set a trap on <paramref name="cell"/>: its marker lies there until it springs.</summary>
        public void TrapSet(Cell cell, Color teamColor)
        {
            traps.Set(cell, teamColor);
        }

        /// <summary>A trap on <paramref name="cell"/> snaps shut on the unit that reached it: the marker goes, with an impact, dust, a thud and a small shake.</summary>
        public void TrapSprung(Cell cell)
        {
            traps.Spring(cell);
            Vector3 place = BoardLayout.CellToWorld(cell);
            player.PlayNow(EffectNames.TRAP_SNAP, place);
            bursts.Emit(BurstKind.Hit, place, dustColor);
            sounds.Play(SoundCue.Thud);
            shake.Shake(trapShakeStrength);
        }

        /// <summary>A Raider starts its charge: a whoosh and a puff of dust where it leaves from.</summary>
        public void ChargeStarted(UnitView raider)
        {
            bursts.Emit(BurstKind.StatusApplied, raider.Position, dustColor);
            sounds.Play(SoundCue.ChargeDash);
        }

        /// <summary>One step of a charge: dust on the cell the Raider just left, so the dash leaves a trail.</summary>
        public void ChargeStep(UnitView raider, Vector3 leftCell, float startTime)
        {
            player.PlayAt(EffectNames.DASH_DUST, leftCell, leftCell, startTime, raider.TeamColor, 0.8f);
        }

        /// <summary>A charge ends: a cloud of dust, a thud and a shake where the Raider stopped.</summary>
        public void ChargeEnded(UnitView raider)
        {
            player.PlayNow(EffectNames.DASH_DUST, raider.Position);
            bursts.Emit(BurstKind.Hit, raider.Position, dustColor);
            sounds.Play(SoundCue.Thud);
            shake.Shake(chargeEndShakeStrength);
        }

        /// <summary>A treant grows on <paramref name="place"/>: green growth, a creak and a small shake.</summary>
        public void TreantGrown(Vector3 place)
        {
            player.PlayNow(EffectNames.TREANT_GROW, place);
            bursts.Emit(BurstKind.Heal, place, treantColor);
            sounds.Play(SoundCue.TreantGrow);
            shake.Shake(treantShakeStrength);
        }

        /// <summary>
        /// A Cutpurse lands a killing blow: a coin flash where the victim fell, and for the player's own Cutpurse a gold "+1" over it and
        /// a coin sound. An enemy Cutpurse gets the flash only: it steals nothing from the player.
        /// </summary>
        public void Pickpocketed(UnitView thief, Vector3 victimPosition, int gold, bool paysPlayer)
        {
            player.PlayNow(EffectNames.COIN_FLASH, victimPosition);
            bursts.Emit(BurstKind.Heal, victimPosition, coinColor);
            if (paysPlayer)
            {
                numbers.ShowGold(thief, gold);
                sounds.Play(SoundCue.Coin);
            }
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

        /// <summary>
        /// A unit ranked up from the fight: sparkles, a sound, a small shake and the stats it gained, and a standing unit's badge
        /// shows the new rank and pops. A rank-up that reaches a milestone is bigger, with a fanfare and the milestone's name.
        /// </summary>
        public void RankUp(UnitView unit, LevelUpSummary levelUp)
        {
            bool isMilestone = levelUp.Unlock.HasValue;
            if (unit.IsOnField)
            {
                unit.ShowRank(levelUp.Level);
                unit.PopRank(isMilestone ? unlockPopSeconds : rankUpPopSeconds, isMilestone ? unlockPopOvershoot : rankUpPopOvershoot);
            }

            for (int i = 0; i < (isMilestone ? unlockBursts : 1); i++)
            {
                bursts.Emit(BurstKind.Heal, unit.Position, rankUpColor);
            }

            numbers.ShowLevelUp(unit, levelUp.GainText(GameText.Get, "\n"), levelUp.UnlockText(GameText.Get));
            player.PlayNow(EffectNames.RANK_UP, unit.Position);
            sounds.Play(SoundCue.RankUp);
            if (isMilestone)
            {
                sounds.Play(SoundCue.LevelUp);
            }

            shake.Shake(isMilestone ? unlockShakeStrength : rankUpShakeStrength);
        }

        public void StatusApplied(UnitView target, StatusKind kind)
        {
            if (kind == StatusKind.CleaveSpeed)
            {
                FollowStatus(target, kind);
                return;
            }

            if (!HasLook(kind))
            {
                return;
            }

            bursts.Emit(BurstKind.StatusApplied, target.Position, StatusColor(kind));
            if (kind != StatusKind.Freeze)
            {
                sounds.Play(kind == StatusKind.Hex ? SoundCue.HexCast : SoundCue.StatusApplied);
            }

            FollowStatus(target, kind);
        }

        /// <summary>Starts the status's loop on the unit unless it already has one (a refresh changes nothing).</summary>
        private void FollowStatus(UnitView target, StatusKind kind)
        {
            if (!statusLoops.ContainsKey((target, kind)))
            {
                int handle = player.Follow(StatusLoopName(kind), target);
                if (handle != EffectPlayer.NO_HANDLE)
                {
                    statusLoops[(target, kind)] = handle;
                }
            }
        }

        /// <summary>
        /// Whether a status gets a burst, a sound and a loop. Wither, haste, the trait statuses (chill, charm, speed burst,
        /// stealth), mana block, Hold On and mana slow have no look yet; a curse only tints the unit (<see cref="UnitView.SetStatus"/>). Cleave speed's
        /// wind streak is quiet (no burst, no sound), so it is not listed here either; a mana slow only colours the mana bar (<see cref="UnitBars"/>).
        /// </summary>
        public static bool HasLook(StatusKind kind)
        {
            return kind != StatusKind.Wither && kind != StatusKind.Haste && kind != StatusKind.Chill && kind != StatusKind.Charm
                && kind != StatusKind.SpeedBurst && kind != StatusKind.Curse && kind != StatusKind.Stealth && kind != StatusKind.ManaBlock
                && kind != StatusKind.HoldOn && kind != StatusKind.ManaSlow && kind != StatusKind.CleaveSpeed;
        }

        private Color StatusColor(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Stun:
                    return stunColor;
                case StatusKind.Freeze:
                    return freezeColor;
                case StatusKind.Hex:
                    return hexColor;
                case StatusKind.Taunt:
                    return tauntColor;
                default:
                    return rootColor;
            }
        }

        private static string StatusLoopName(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Stun:
                    return EffectNames.STUN;
                case StatusKind.Freeze:
                    return EffectNames.FREEZE;
                case StatusKind.Hex:
                    return EffectNames.HEX;
                case StatusKind.Taunt:
                    return EffectNames.TAUNT;
                case StatusKind.CleaveSpeed:
                    return EffectNames.CLEAVE_WIND;
                default:
                    return EffectNames.ROOT;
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
            StopLoops(unit);
            player.PlayNow(EffectNames.DEATH, unit.Position);
            bursts.Emit(BurstKind.Death, unit.Position, unit.TeamColor);
            sounds.Play(SoundCue.Death);
            shake.Shake(deathShakeStrength);
            OnHitStop?.Invoke(hitStopSeconds);
        }

        /// <summary>Stops every loop that follows <paramref name="unit"/>: its statuses, burn, rage and Dominate.</summary>
        public void StopLoops(UnitView unit)
        {
            var statuses = new List<StatusKind>();
            foreach ((UnitView looped, StatusKind kind) in statusLoops.Keys)
            {
                if (looped == unit)
                {
                    statuses.Add(kind);
                }
            }

            foreach (StatusKind kind in statuses)
            {
                StatusEnded(unit, kind);
            }

            BurnEnded(unit);
            RageEnded(unit);
            DominateEnded(unit);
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
            rageLoops.Clear();
            dominateLoops.Clear();
            burnLoops.Clear();
            CellFires.Clear();
            traps.Clear();
            suddenDeath.Clear();
        }
    }
}
