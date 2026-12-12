using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Plays a finished fight's event list on the playback clock. It only reads the result and drives the views, so
    /// it can never change who wins. Events act when the clock reaches their tick; a ranged hit lands after its
    /// projectile has flown, and a death waits for the last hit on that unit. Each character is handed its attack and
    /// cast animations up front (<see cref="ActionWindow"/>): they start a lead ahead of their events, so the clip's
    /// release or blow comes on the event itself, and it turns to face its target as each one opens. Alongside each view action it asks
    /// <see cref="BattleEffects"/> for the matching sound, numbers, particles and library effects (the units' own
    /// looks, <see cref="UnitEffects"/>), and it raises <see cref="OnFightEnded"/> when the clock reaches the
    /// FightEnded event.
    /// </summary>
    public sealed class PlaybackDirector
    {
        private readonly BattleResult result;
        private readonly IReadOnlyList<UnitView> views;
        private readonly IReadOnlyList<UnitEffects> looks;
        private readonly ProjectileLauncher projectiles;
        private readonly BattleEffects effects;
        private readonly float projectileSeconds;
        private readonly List<ScheduledAction> scheduled = new List<ScheduledAction>();
        private readonly int[] castTicks;
        private readonly float[] castLandTimes;
        private readonly int[] rimeBurstTicks;
        private readonly CapstoneCatalogAsset capstones;
        private readonly CapstoneTellThrottle calloutThrottle;
        private readonly Dictionary<int, BattleEvent> tellsWaitingForHit = new Dictionary<int, BattleEvent>();
        private readonly Dictionary<int, Cell> trapsWaitingForArrival = new Dictionary<int, Cell>();
        private int nextEvent;
        private int suddenDeathTick = -1;

        /// <param name="capstones">Names the capstones that act in the fight; null shows their tells without a name.</param>
        public PlaybackDirector(BattleResult result, IReadOnlyList<UnitView> views, IReadOnlyList<UnitEffects> looks, ProjectileLauncher projectiles, BattleEffects effects, float projectileSeconds, float actionLeadSeconds,
            CapstoneCatalogAsset capstones)
        {
            this.result = result;
            this.capstones = capstones;
            calloutThrottle = new CapstoneTellThrottle(effects.CapstoneCalloutSeconds);
            this.views = views;
            this.looks = looks;
            this.projectiles = projectiles;
            this.effects = effects;
            this.projectileSeconds = projectileSeconds;
            for (int i = 0; i < views.Count; i++)
            {
                List<ActionWindow> windows = ActionWindow.ListFor(result.Events, i, actionLeadSeconds, views[i].HasCastAnimation);
                views[i].SetActionWindows(windows);
                ScheduleTurns(views[i], windows);
            }

            castTicks = new int[views.Count];
            Array.Fill(castTicks, -1);
            castLandTimes = new float[views.Count];
            rimeBurstTicks = new int[views.Count];
            Array.Fill(rimeBurstTicks, -1);
        }

        /// <summary>Raised once, when playback reaches the end of the fight.</summary>
        public event Action OnFightEnded;

        /// <summary>Runs every event and delayed hit due by playback time <paramref name="now"/>, in time order.</summary>
        public void Advance(float now)
        {
            while (true)
            {
                float eventTime = nextEvent < result.Events.Count ? BattleTime.TickToSeconds(result.Events[nextEvent].Tick) : float.PositiveInfinity;
                float actionTime = scheduled.Count > 0 ? scheduled[0].Time : float.PositiveInfinity;

                if (actionTime <= eventTime && actionTime <= now)
                {
                    ScheduledAction action = scheduled[0];
                    scheduled.RemoveAt(0);
                    action.Run();
                }
                else if (eventTime <= now)
                {
                    Handle(result.Events[nextEvent], eventTime);
                    nextEvent++;
                }
                else
                {
                    return;
                }
            }
        }

        private void Handle(BattleEvent battleEvent, float time)
        {
            switch (battleEvent.Type)
            {
                case BattleEventType.Moved:
                    HandleMoved(battleEvent, time);
                    break;
                case BattleEventType.Attacked:
                    HandleAttacked(battleEvent, time);
                    break;
                case BattleEventType.Damaged:
                    HandleDamaged(battleEvent, time);
                    break;
                case BattleEventType.Cast:
                    HandleCast(battleEvent, time);
                    break;
                case BattleEventType.Healed:
                    HandleHealed(battleEvent);
                    break;
                case BattleEventType.StatusApplied:
                    HandleStatusApplied(battleEvent);
                    break;
                case BattleEventType.StatusEnded:
                    views[battleEvent.UnitId].SetStatus(battleEvent.Status, false);
                    views[battleEvent.UnitId].ApplyToDisplay(battleEvent);
                    effects.StatusEnded(views[battleEvent.UnitId], battleEvent.Status);
                    break;
                case BattleEventType.ShieldApplied:
                    HandleShieldApplied(battleEvent);
                    break;
                case BattleEventType.ShieldEnded:
                    views[battleEvent.UnitId].ApplyToDisplay(battleEvent);
                    effects.ShieldEnded(views[battleEvent.UnitId]);
                    break;
                case BattleEventType.ManaChanged:
                    views[battleEvent.UnitId].ApplyToDisplay(battleEvent);
                    break;
                case BattleEventType.SuddenDeath:
                    HandleSuddenDeath(battleEvent);
                    break;
                case BattleEventType.Guarded:
                    HandleGuarded(battleEvent, time);
                    break;
                case BattleEventType.Saved:
                    HandleSaved(battleEvent, time);
                    break;
                case BattleEventType.RageStarted:
                    views[battleEvent.UnitId].SetRage(true);
                    effects.RageStarted(views[battleEvent.UnitId]);
                    break;
                case BattleEventType.RageEnded:
                    views[battleEvent.UnitId].SetRage(false);
                    effects.RageEnded(views[battleEvent.UnitId]);
                    break;
                case BattleEventType.PoisonApplied:
                    views[battleEvent.UnitId].SetPoison(true);
                    effects.PoisonApplied(views[battleEvent.UnitId]);
                    break;
                case BattleEventType.PoisonEnded:
                    views[battleEvent.UnitId].SetPoison(false);
                    break;
                case BattleEventType.Summoned:
                    HandleSummoned(battleEvent, time);
                    break;
                case BattleEventType.ChargeStarted:
                    effects.ChargeStarted(views[battleEvent.UnitId]);
                    break;
                case BattleEventType.ChargeEnded:
                    HandleChargeEnded(battleEvent, time);
                    break;
                case BattleEventType.Pickpocketed:
                    HandlePickpocketed(battleEvent);
                    break;
                case BattleEventType.Died:
                    HandleDied(battleEvent, time);
                    break;
                case BattleEventType.Regrew:
                    HandleRegrew(battleEvent, time);
                    break;
                case BattleEventType.CapstoneFired:
                    HandleCapstoneFired(battleEvent, time);
                    break;
                case BattleEventType.Dominated:
                    HandleDominated(battleEvent);
                    break;
                case BattleEventType.DominateEnded:
                    views[battleEvent.UnitId].ShowOwnSide();
                    effects.DominateEnded(views[battleEvent.UnitId]);
                    break;
                case BattleEventType.TrapSet:
                    effects.TrapSet(battleEvent.To, views[battleEvent.UnitId].TeamColor);
                    break;
                case BattleEventType.TrapSprung:
                    trapsWaitingForArrival[battleEvent.UnitId] = battleEvent.To;
                    break;
                case BattleEventType.BurnApplied:
                    HandleBurnApplied(battleEvent, time);
                    break;
                case BattleEventType.BurnEnded:
                    HandleBurnEnded(battleEvent, time);
                    break;
                case BattleEventType.CellFireLit:
                    HandleCellFireLit(battleEvent, time);
                    break;
                case BattleEventType.CellFireEnded:
                    Schedule(time, () => effects.CellFires.End(battleEvent.To, battleEvent.UnitId));
                    break;
                case BattleEventType.Cleansed:
                    effects.Cleansed(views[battleEvent.UnitId]);
                    break;
                case BattleEventType.FightEnded:
                    OnFightEnded?.Invoke();
                    break;
            }
        }

        /// <summary>
        /// A unit starts Burning: it is tinted and a flame follows it once the hit that lit the fire under it has landed (a burn from a
        /// refresh, a gear piece or an Emberborn has no hit waiting, so it shows at once).
        /// </summary>
        private void HandleBurnApplied(BattleEvent battleEvent, float time)
        {
            UnitView burned = views[battleEvent.UnitId];
            float showTime = Mathf.Max(time, burned.HitLandsAt);
            Schedule(showTime, () =>
            {
                burned.SetBurning(true);
                effects.BurnApplied(burned);
            });
        }

        private void HandleBurnEnded(BattleEvent battleEvent, float time)
        {
            UnitView burned = views[battleEvent.UnitId];
            Schedule(time, () =>
            {
                burned.SetBurning(false);
                effects.BurnEnded(burned);
            });
        }

        /// <summary>A cell is set alight: its fire shows in the lighter's team colour as the move's picture lands (a Fireball's shown impact), not before.</summary>
        private void HandleCellFireLit(BattleEvent battleEvent, float time)
        {
            Color teamColor = views[battleEvent.UnitId].TeamColor;
            bool litByThisCast = castTicks[battleEvent.UnitId] == battleEvent.Tick;
            float showTime = litByThisCast ? Mathf.Max(time, castLandTimes[battleEvent.UnitId]) : time;
            Schedule(showTime, () => effects.CellFires.Light(battleEvent.To, teamColor, battleEvent.UnitId));
        }

        /// <summary>A unit turns to face each target as its attack or cast wind-up starts, so it never swings or shoots away from it.</summary>
        private void ScheduleTurns(UnitView view, IReadOnlyList<ActionWindow> windows)
        {
            foreach (ActionWindow window in windows)
            {
                if (window.TargetId == BattleEvent.NO_UNIT)
                {
                    continue;
                }

                UnitView target = views[window.TargetId];
                Schedule(window.Start, () => view.FaceToward(target.Position));
            }
        }

        /// <summary>
        /// A unit turns toward where it steps, charges, leaps or blinks; a pushed or swapped unit keeps its facing. A trap
        /// it sprang on its new cell snaps shut as it gets there.
        /// </summary>
        private void HandleMoved(BattleEvent battleEvent, float time)
        {
            UnitView view = views[battleEvent.UnitId];
            Vector3 destination = BoardLayout.CellToWorld(battleEvent.To);
            if (!battleEvent.IsForced)
            {
                view.FaceToward(destination);
            }

            ShowMove(battleEvent, view, destination, time);
            if (trapsWaitingForArrival.TryGetValue(battleEvent.UnitId, out Cell trapCell) && trapCell == battleEvent.To)
            {
                trapsWaitingForArrival.Remove(battleEvent.UnitId);
                float arrival = Mathf.Max(time, view.MoveEndsAt);
                Schedule(arrival, () => effects.TrapSprung(trapCell));
            }
        }

        private void ShowMove(BattleEvent battleEvent, UnitView view, Vector3 destination, float time)
        {
            if (battleEvent.IsTeleport)
            {
                ShowBlink(battleEvent, view, destination, time);
                return;
            }

            int cellsCovered = Math.Max(Math.Abs(battleEvent.To.Column - battleEvent.From.Column), Math.Abs(battleEvent.To.Row - battleEvent.From.Row));
            if (cellsCovered > 1)
            {
                view.LeapTo(destination, time);
                float landTime = view.AirborneUntil;
                string landing = looks[battleEvent.UnitId].AbilityImpact;
                Color team = view.TeamColor;
                Schedule(landTime, () => effects.PlayEffect(landing, destination, destination, landTime, team));
            }
            else if (battleEvent.Amount > 0)
            {
                float stepSeconds = BattleTime.TickToSeconds(battleEvent.Amount);
                view.SlideTo(destination, time, stepSeconds);
                view.Dash(time, stepSeconds);
                effects.ChargeStep(view, BoardLayout.CellToWorld(battleEvent.From), time);
            }
            else
            {
                int moveInterval = result.Units[battleEvent.UnitId].Definition.MoveInterval;
                view.SlideTo(destination, time, BattleTime.TickToSeconds(moveInterval));
            }
        }

        /// <summary>A Blink: a puff where the unit shrinks out of sight, and another where it grows back in.</summary>
        private void ShowBlink(BattleEvent battleEvent, UnitView view, Vector3 destination, float time)
        {
            Vector3 origin = BoardLayout.CellToWorld(battleEvent.From);
            effects.BlinkPuff(view, origin, time);
            view.BlinkTo(origin, destination, time);
            float arrival = view.MoveEndsAt;
            Schedule(arrival, () => effects.BlinkPuff(view, destination, arrival));
        }

        /// <summary>A unit fights for a Dominate Warlock's side: it takes that side's look, and the first time a burst and a hex aura; a refresh changes nothing.</summary>
        private void HandleDominated(BattleEvent battleEvent)
        {
            UnitView unit = views[battleEvent.UnitId];
            bool starts = !unit.IsDominated;
            unit.ShowSideOf(views[battleEvent.OtherUnitId]);
            if (starts)
            {
                effects.DominateStarted(unit);
            }
        }

        /// <summary>
        /// A treant appears: it grows on its cell (the summoner's own impact look plays there) and, being a unit of the fight, can be
        /// hit from now on. A fallen Druid's thornbush grows the same way, without the summoner's impact: no move made it.
        /// </summary>
        private void HandleSummoned(BattleEvent battleEvent, float time)
        {
            UnitView treant = views[battleEvent.UnitId];
            UnitView summoner = views[battleEvent.OtherUnitId];
            Vector3 place = BoardLayout.CellToWorld(battleEvent.To);
            treant.Grow(place, time);
            effects.TreantGrown(place);
            if (!battleEvent.IsThornbush)
            {
                effects.PlayEffect(looks[battleEvent.OtherUnitId].AbilityImpact, place, summoner.Position, time, summoner.TeamColor);
            }
        }

        /// <summary>A charge ends once the Raider's last step has finished sliding: it squashes on landing, with dust, a thud and a shake.</summary>
        private void HandleChargeEnded(BattleEvent battleEvent, float time)
        {
            UnitView raider = views[battleEvent.UnitId];
            float landTime = Mathf.Max(time, raider.MoveEndsAt);
            Schedule(landTime, () =>
            {
                raider.WindUp(landTime);
                effects.ChargeEnded(raider);
            });
        }

        /// <summary>A Cutpurse killed a unit: the coin flash shows once the killing blow has landed on the victim.</summary>
        private void HandlePickpocketed(BattleEvent battleEvent)
        {
            UnitView thief = views[battleEvent.UnitId];
            UnitView victim = views[battleEvent.OtherUnitId];
            bool paysPlayer = result.Units[battleEvent.UnitId].Team == Team.TeamA;
            float showTime = Mathf.Max(BattleTime.TickToSeconds(battleEvent.Tick), victim.HitLandsAt);
            Schedule(showTime, () => effects.Pickpocketed(thief, victim.Position, battleEvent.Amount, paysPlayer));
        }

        private void HandleAttacked(BattleEvent battleEvent, float time)
        {
            UnitView attacker = views[battleEvent.UnitId];
            UnitView target = views[battleEvent.OtherUnitId];
            UnitEffects look = looks[battleEvent.UnitId];
            attacker.ApplyToDisplay(battleEvent);
            attacker.WindUp(time);
            effects.Attack();

            if (IsRanged(battleEvent.UnitId))
            {
                Deliver(look.AttackEffect, attacker, target, time);
            }
            else
            {
                attacker.Lunge(target.Position, time);
                effects.PlayEffect(look.AttackEffect, target.Position, attacker.Position, time, attacker.TeamColor);
            }
        }

        private void HandleCast(BattleEvent battleEvent, float time)
        {
            UnitView caster = views[battleEvent.UnitId];
            caster.ApplyToDisplay(battleEvent);
            caster.PulseCast(time);
            effects.Cast();
            castTicks[battleEvent.UnitId] = battleEvent.Tick;
            castLandTimes[battleEvent.UnitId] = time;

            UnitEffects look = looks[battleEvent.UnitId];
            effects.PlayEffect(look.AbilityCast, caster.Position, caster.Position, time, caster.TeamColor);

            AbilityDefinition ability = result.Units[battleEvent.UnitId].Definition.Ability;
            if (ability == null || ability.HasLeap || ability.Targeting == AbilityTargeting.Self)
            {
                return;
            }

            // A character with a Skill clip already turned as its cast wind-up started; one without turns on the cast itself.
            if (!caster.HasCastAnimation && battleEvent.OtherUnitId != BattleEvent.NO_UNIT)
            {
                caster.FaceToward(views[battleEvent.OtherUnitId].Position);
            }

            AbilityArea? spread = SpreadArea(ability);
            if (spread != null)
            {
                effects.CastSpread(spread.Value);
                return;
            }

            UnitView target = views[battleEvent.OtherUnitId];
            bool isStrike = ability.Targeting == AbilityTargeting.CurrentTarget;
            bool firesAtTarget = isStrike && IsRanged(battleEvent.UnitId);
            if (firesAtTarget)
            {
                Deliver(look.AbilityProjectile, caster, target, time);
            }
            else if (isStrike)
            {
                effects.PlayEffect(look.AbilityProjectile, target.Position, caster.Position, time, caster.TeamColor);
            }

            int areaRadius = isStrike ? LargestAreaRadius(ability) : 0;
            float areaScale = areaRadius > 0 ? (areaRadius * 2 + 1) / 3f : 1f;
            float landTime = time + (firesAtTarget ? projectileSeconds : 0f);
            castLandTimes[battleEvent.UnitId] = landTime;
            Schedule(landTime, () =>
            {
                bool shown = effects.PlayEffect(look.AbilityImpact, target.Position, caster.Position, landTime, caster.TeamColor, areaScale);
                if (areaRadius > 0 && !shown)
                {
                    effects.CastArea(target.Position, areaRadius, caster.TeamColor);
                }
            });
        }

        /// <summary>
        /// Sends a ranged unit's shot to its target: its library projectile, or when it names none, a bow unit's own arrow
        /// from its hand or else the plain dot. The name
        /// <see cref="EffectNames.NO_PROJECTILE"/> sends nothing.
        /// </summary>
        private void Deliver(string projectileName, UnitView from, UnitView to, float time)
        {
            if (projectileName == EffectNames.NO_PROJECTILE)
            {
                return;
            }

            if (!effects.FlyEffect(projectileName, from.Position, to.Position, time, projectileSeconds))
            {
                projectiles.Launch(from.ShotOrigin, to.Position, from.TeamColor, time, projectileSeconds, from.ShotSprite, from.ShotScale);
            }
        }

        /// <summary>The lane or row an ability's damage reaches, or null when it hits a radius around its target: each of those victims plays the delivery and the impact itself.</summary>
        private static AbilityArea? SpreadArea(AbilityDefinition ability)
        {
            foreach (AbilityEffect effect in ability.Effects)
            {
                if (effect.Kind == AbilityEffectKind.Damage && effect.Area != AbilityArea.Radius)
                {
                    return effect.Area;
                }
            }

            return null;
        }

        private static int LargestAreaRadius(AbilityDefinition ability)
        {
            int radius = 0;
            foreach (AbilityEffect effect in ability.Effects)
            {
                if (effect.Kind == AbilityEffectKind.Damage || effect.Kind == AbilityEffectKind.Poison)
                {
                    radius = Math.Max(radius, effect.Radius);
                }
            }

            return radius;
        }

        private void HandleDamaged(BattleEvent battleEvent, float time)
        {
            UnitView victim = views[battleEvent.UnitId];
            UnitView attacker = views[battleEvent.OtherUnitId];
            UnitEffects look = looks[battleEvent.OtherUnitId];
            bool isCastHit = !battleEvent.IsThorns && !battleEvent.IsPulse && castTicks[battleEvent.OtherUnitId] == battleEvent.Tick;
            AbilityDefinition castAbility = isCastHit ? result.Units[battleEvent.OtherUnitId].Definition.Ability : null;
            bool isSpreadHit = castAbility != null && SpreadArea(castAbility) != null;
            string impact = battleEvent.IsThorns ? EffectNames.THORNS
                : battleEvent.IsPulse ? null
                : isSpreadHit ? look.AbilityImpact
                : isCastHit ? null : look.AttackImpact;
            bool travels = !battleEvent.IsPulse && IsRanged(battleEvent.OtherUnitId);
            float landTime = time + (travels ? projectileSeconds : 0f);
            landTime = Mathf.Max(landTime, views[battleEvent.OtherUnitId].AirborneUntil);

            if (isSpreadHit)
            {
                Deliver(look.AbilityProjectile, attacker, victim, time);
            }

            bool hasTell = tellsWaitingForHit.TryGetValue(battleEvent.UnitId, out BattleEvent tell) && tell.Tick == battleEvent.Tick;
            tellsWaitingForHit.Remove(battleEvent.UnitId);

            victim.NoteIncomingHit(landTime);
            Schedule(landTime, () =>
            {
                if (hasTell)
                {
                    ShowCapstoneTell(tell, landTime);
                }

                victim.ApplyToDisplay(battleEvent);
                if (!battleEvent.IsPulse)
                {
                    bool isMajor = isCastHit || battleEvent.IsCrit || battleEvent.IsExecute;
                    victim.Hit(attacker.Position, landTime, battleEvent.IsBackstab, isMajor);
                }

                effects.Hit(victim, battleEvent);
                effects.PlayEffect(impact, victim.Position, attacker.Position, landTime, attacker.TeamColor);
                if (battleEvent.Absorbed > 0 && victim.DisplayState.Shield == 0)
                {
                    effects.ShieldEnded(victim);
                }
            });
        }

        private void HandleShieldApplied(BattleEvent battleEvent)
        {
            UnitView target = views[battleEvent.UnitId];
            target.ApplyToDisplay(battleEvent);
            effects.ShieldApplied(target, battleEvent.Amount);
        }

        /// <summary>A Guard took its share of a hit: it leans back toward the ally it covers once the hit has landed on it.</summary>
        private void HandleGuarded(BattleEvent battleEvent, float time)
        {
            UnitView guard = views[battleEvent.UnitId];
            UnitView ally = views[battleEvent.OtherUnitId];
            float showTime = Mathf.Max(time, guard.HitLandsAt);
            Schedule(showTime, () =>
            {
                guard.Lunge(ally.Position, showTime);
                effects.Guard(guard);
            });
        }

        /// <summary>A Death Ward kept a unit up: it shows its new HP, flares and plays the saved feedback once the hit that would have felled it has landed.</summary>
        private void HandleSaved(BattleEvent battleEvent, float time)
        {
            UnitView unit = views[battleEvent.UnitId];
            float showTime = Mathf.Max(time, unit.HitLandsAt);
            Schedule(showTime, () =>
            {
                unit.ApplyToDisplay(battleEvent);
                unit.PulseCast(showTime);
                effects.Saved(unit, battleEvent.Amount);
            });
        }

        /// <summary>
        /// A unit's capstone acted: its tell shows on this tick, except Last Stand's and Assassin's Edge's, which wait for the
        /// hit they explain (the Damaged right after this event, on the Paladin or on the Rogue's victim) and show as it lands.
        /// </summary>
        private void HandleCapstoneFired(BattleEvent battleEvent, float time)
        {
            if (CapstoneTells.WaitsForHit(battleEvent.Capstone))
            {
                int hitUnit = battleEvent.Capstone == ClassCapstone.LastStand ? battleEvent.UnitId : battleEvent.OtherUnitId;
                tellsWaitingForHit[hitUnit] = battleEvent;
                return;
            }

            ShowCapstoneTell(battleEvent, time);
        }

        /// <summary>A big capstone's whole tell every time; a frequent one's glint every time, with its name and sound only once per unit and capstone per throttle window.</summary>
        private void ShowCapstoneTell(BattleEvent battleEvent, float time)
        {
            ClassCapstone capstone = battleEvent.Capstone;
            bool isBig = !CapstoneTells.IsFrequent(capstone);
            bool callsOut = isBig || calloutThrottle.ShouldCallOut(battleEvent.UnitId, capstone, time);
            string name = callsOut ? CapstoneName(capstone) : null;
            effects.CapstoneFired(views[battleEvent.UnitId], name, isBig, CapstoneTells.StopsTime(capstone));
        }

        private string CapstoneName(ClassCapstone capstone)
        {
            string key = capstones != null ? capstones.NameKeyOf(capstone) : null;
            return key != null ? GameText.Get(key) : string.Empty;
        }

        /// <summary>One unit's share of a sudden-death pulse; the first event of each pulse also starts the pulse's screen-wide look.</summary>
        private void HandleSuddenDeath(BattleEvent battleEvent)
        {
            if (battleEvent.Tick != suddenDeathTick)
            {
                effects.SuddenDeathPulse(suddenDeathTick < 0);
                suddenDeathTick = battleEvent.Tick;
            }

            UnitView view = views[battleEvent.UnitId];
            view.ApplyToDisplay(battleEvent);
            effects.SuddenDeathHit(view, battleEvent.Amount);
        }

        private void HandleHealed(BattleEvent battleEvent)
        {
            UnitView target = views[battleEvent.UnitId];
            target.ApplyToDisplay(battleEvent);
            effects.Heal(target, battleEvent.Amount);
        }

        private void HandleStatusApplied(BattleEvent battleEvent)
        {
            UnitView target = views[battleEvent.UnitId];
            target.SetStatus(battleEvent.Status, true);
            target.ApplyToDisplay(battleEvent);
            effects.StatusApplied(target, battleEvent.Status);

            bool isFirstFreezeOfBurst = battleEvent.Status == StatusKind.Freeze && rimeBurstTicks[battleEvent.OtherUnitId] != battleEvent.Tick;
            if (isFirstFreezeOfBurst)
            {
                rimeBurstTicks[battleEvent.OtherUnitId] = battleEvent.Tick;
                effects.RimeBurst(views[battleEvent.OtherUnitId]);
            }
        }

        private void HandleDied(BattleEvent battleEvent, float time)
        {
            UnitView view = views[battleEvent.UnitId];
            float dieTime = Mathf.Max(time, view.HitLandsAt);
            Schedule(dieTime, () =>
            {
                view.Die(dieTime);
                effects.Death(view);
            });
        }

        /// <summary>A fallen Regrowth Druid grows back where its thornbush stood: the thornbush goes and the Druid grows in its place.</summary>
        private void HandleRegrew(BattleEvent battleEvent, float time)
        {
            UnitView druid = views[battleEvent.UnitId];
            UnitView thornbush = views[battleEvent.OtherUnitId];
            thornbush.Die(time);
            effects.StopLoops(thornbush);
            effects.StopLoops(druid);
            druid.ApplyToDisplay(battleEvent);
            druid.Regrow(BoardLayout.CellToWorld(battleEvent.To), time);
        }

        private bool IsRanged(int unitId)
        {
            return result.Units[unitId].Definition.AttackRange > 1;
        }

        /// <summary>Queues an action. Actions at the same time run in the order they were queued.</summary>
        private void Schedule(float time, Action run)
        {
            int index = scheduled.Count;
            while (index > 0 && scheduled[index - 1].Time > time)
            {
                index--;
            }

            scheduled.Insert(index, new ScheduledAction(time, run));
        }

        private readonly struct ScheduledAction
        {
            private readonly Action run;

            public ScheduledAction(float time, Action run)
            {
                Time = time;
                this.run = run;
            }

            public float Time { get; }

            public void Run()
            {
                run();
            }
        }
    }
}
