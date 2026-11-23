using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Plays a finished fight's event list on the playback clock. It only reads the result and drives the views, so
    /// it can never change who wins. Events act when the clock reaches their tick; a ranged hit lands after its
    /// projectile has flown, and a death waits for the last hit on that unit. Alongside each view action it asks
    /// <see cref="BattleEffects"/> for the matching sound, numbers and particles, and it raises
    /// <see cref="OnFightEnded"/> when the clock reaches the FightEnded event.
    /// </summary>
    public sealed class PlaybackDirector
    {
        private readonly BattleResult result;
        private readonly IReadOnlyList<UnitView> views;
        private readonly ProjectileLauncher projectiles;
        private readonly BattleEffects effects;
        private readonly float projectileSeconds;
        private readonly List<ScheduledAction> scheduled = new List<ScheduledAction>();
        private int nextEvent;

        public PlaybackDirector(BattleResult result, IReadOnlyList<UnitView> views, ProjectileLauncher projectiles, BattleEffects effects, float projectileSeconds)
        {
            this.result = result;
            this.views = views;
            this.projectiles = projectiles;
            this.effects = effects;
            this.projectileSeconds = projectileSeconds;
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
                    break;
                case BattleEventType.Died:
                    HandleDied(battleEvent, time);
                    break;
                case BattleEventType.FightEnded:
                    OnFightEnded?.Invoke();
                    break;
            }
        }

        private void HandleMoved(BattleEvent battleEvent, float time)
        {
            UnitView view = views[battleEvent.UnitId];
            Vector3 destination = BoardLayout.CellToWorld(battleEvent.To);
            int cellsCovered = Math.Max(Math.Abs(battleEvent.To.Column - battleEvent.From.Column), Math.Abs(battleEvent.To.Row - battleEvent.From.Row));
            if (cellsCovered > 1)
            {
                view.LeapTo(destination, time);
            }
            else
            {
                int moveInterval = result.Units[battleEvent.UnitId].Definition.MoveInterval;
                view.SlideTo(destination, time, BattleTime.TickToSeconds(moveInterval));
            }
        }

        private void HandleAttacked(BattleEvent battleEvent, float time)
        {
            UnitView attacker = views[battleEvent.UnitId];
            UnitView target = views[battleEvent.OtherUnitId];
            attacker.ApplyToDisplay(battleEvent);
            attacker.WindUp(time);
            effects.Attack();

            if (IsRanged(battleEvent.UnitId))
            {
                projectiles.Launch(attacker.Position, target.Position, attacker.TeamColor, time, projectileSeconds);
            }
            else
            {
                attacker.Lunge(target.Position, time);
            }
        }

        private void HandleCast(BattleEvent battleEvent, float time)
        {
            UnitView caster = views[battleEvent.UnitId];
            caster.ApplyToDisplay(battleEvent);
            caster.PulseCast(time);
            effects.Cast();

            AbilityDefinition ability = result.Units[battleEvent.UnitId].Definition.Ability;
            UnitView target = views[battleEvent.OtherUnitId];
            bool firesAtTarget = ability != null && ability.Targeting == AbilityTargeting.CurrentTarget && IsRanged(battleEvent.UnitId);
            if (firesAtTarget)
            {
                projectiles.Launch(caster.Position, target.Position, caster.TeamColor, time, projectileSeconds);
            }

            int areaRadius = ability != null && ability.Targeting == AbilityTargeting.CurrentTarget ? LargestAreaRadius(ability) : 0;
            if (areaRadius > 0)
            {
                float landTime = time + (firesAtTarget ? projectileSeconds : 0f);
                Schedule(landTime, () => effects.CastArea(target.Position, areaRadius, caster.TeamColor));
            }
        }

        private static int LargestAreaRadius(AbilityDefinition ability)
        {
            int radius = 0;
            foreach (AbilityEffect effect in ability.Effects)
            {
                if (effect.Kind == AbilityEffectKind.Damage)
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
            float landTime = time + (IsRanged(battleEvent.OtherUnitId) ? projectileSeconds : 0f);
            landTime = Mathf.Max(landTime, views[battleEvent.OtherUnitId].AirborneUntil);

            victim.NoteIncomingHit(landTime);
            Schedule(landTime, () =>
            {
                victim.ApplyToDisplay(battleEvent);
                victim.Hit(attacker.Position, landTime, battleEvent.IsBackstab);
                effects.Hit(victim, battleEvent);
            });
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
            effects.StatusApplied(target, battleEvent.Status);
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
