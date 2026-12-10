using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Run.Tests
{
    /// <summary>Helpers that play a test run: walk to a kind of stop, clear stops out of the way, play a fixed script of actions, and compare whole runs through their save data.</summary>
    internal static class RunTestPlay
    {
        /// <summary>An event with two harmless choices, for tests that must not have events change hearts or gold.</summary>
        public static EventDefinition QuietEvent()
        {
            return RunTestContent.Event("quiet", RunTestContent.Choice("a"), RunTestContent.Choice("b"));
        }

        public static RunState NewRun(int seed = 1, params EventDefinition[] events)
        {
            return StartWithoutLeader(RunTestContent.Create(events), seed);
        }

        /// <summary>
        /// A new run past its leader pick with no leader, as runs were before leaders, for tests of anything else. Made
        /// through its save (a real run always picks a leader), so the run's own rules are untouched.
        /// </summary>
        public static RunState StartWithoutLeader(RunContent content, int seed)
        {
            RunSaveData data = RunState.Start(content, seed).Save();
            data.phase = RunPhase.ChooseStop;
            data.leaderOffers = new LeaderKind[0];
            return RunState.Load(content, data);
        }

        /// <summary>The boons that change the least for a test that doesn't look at them, quietest first.</summary>
        private static readonly BoonKind[] QUIET_BOONS = { BoonKind.Retrain, BoonKind.FieldForge, BoonKind.Mentor };

        /// <summary>At a boon pick: takes the quietest boon on offer (<see cref="QUIET_BOONS"/>), rerolling once when none is, else the first card.</summary>
        public static void ChooseQuietBoon(RunState run)
        {
            for (int tries = 0; tries < 2; tries++)
            {
                foreach (BoonKind quiet in QUIET_BOONS)
                {
                    for (int i = 0; i < run.BoonOffers.Count; i++)
                    {
                        if (run.BoonOffers[i] == quiet)
                        {
                            Assert.That(run.ChooseBoon(i), Is.EqualTo(RunResult.Ok));
                            return;
                        }
                    }
                }

                if (run.CanRerollBoons)
                {
                    Assert.That(run.RerollBoons(), Is.EqualTo(RunResult.Ok));
                }
            }

            Assert.That(run.ChooseBoon(0), Is.EqualTo(RunResult.Ok));
        }

        /// <summary>The whole run as the JSON the game layer would write; two runs in the same state give the same text.</summary>
        public static string Json(RunState run)
        {
            return JsonUtility.ToJson(run.Save());
        }

        public static RunState LoadFromJson(RunContent content, string json)
        {
            return RunState.Load(content, JsonUtility.FromJson<RunSaveData>(json));
        }

        /// <summary>Does the least that gets a run back to the map: a win at a fight, every unit the hearts allow brought back, nothing taken, the first choice open at an event, XP at a camp, the quietest boon at a boon pick.</summary>
        public static void ReturnToMap(RunState run)
        {
            LeaveStop(run);
            if (run.Phase == RunPhase.BoonPick)
            {
                ChooseQuietBoon(run);
            }

            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        /// <summary>Does the least that leaves the stop the player is on (see <see cref="ReturnToMap"/>), stopping at a boon pick when one opens.</summary>
        public static void LeaveStop(RunState run)
        {
            for (int guard = 0; guard < 10 && run.Phase != RunPhase.ChooseStop && run.Phase != RunPhase.BoonPick; guard++)
            {
                switch (run.Phase)
                {
                    case RunPhase.Prep:
                        Assert.That(run.ResolveFight(FightOutcome.Win), Is.EqualTo(RunResult.Ok));
                        break;
                    case RunPhase.Fallen:
                        for (int i = 0; i < run.Fallen.Count; i++)
                        {
                            Assert.That(run.CheckBringBack(i) == RunResult.Ok ? run.BringBack(i) : run.LetGo(i), Is.EqualTo(RunResult.Ok));
                        }

                        Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));
                        break;
                    case RunPhase.EliteReward:
                        Assert.That(run.SkipReward(), Is.EqualTo(RunResult.Ok));
                        break;
                    case RunPhase.Merchant:
                        Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.Ok));
                        break;
                    case RunPhase.Blacksmith:
                        Assert.That(run.LeaveBlacksmith(), Is.EqualTo(RunResult.Ok));
                        break;
                    case RunPhase.Event:
                        ChooseFirstOpenEventChoice(run);
                        break;
                    case RunPhase.Camp:
                        Assert.That(run.CampChoicesMade.Count == 0 ? run.CampRest() : run.LeaveCamp(), Is.EqualTo(RunResult.Ok));
                        break;
                    default:
                        Assert.Fail("The run is over.");
                        break;
                }
            }

            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop).Or.EqualTo(RunPhase.BoonPick));
        }

        /// <summary>Walks the shortest way to the nearest stop of this type and stands on it, clearing the stops on the way with <see cref="ReturnToMap"/>.</summary>
        public static MapStop GoTo(RunState run, StopType type)
        {
            return GoTo(run, stop => stop.Type == type, type.ToString());
        }

        public static MapStop GoTo(RunState run, Func<MapStop, bool> wanted, string description)
        {
            ReturnToMap(run);
            var cameFrom = new Dictionary<StopId, StopId?>();
            var queue = new Queue<StopId>();
            foreach (StopId choice in run.Choices)
            {
                cameFrom[choice] = null;
                queue.Enqueue(choice);
            }

            while (queue.Count > 0)
            {
                StopId id = queue.Dequeue();
                if (wanted(run.Map.Stop(id)))
                {
                    MoveAlong(run, PathTo(cameFrom, id));
                    return run.CurrentStop;
                }

                foreach (StopId link in run.Map.Stop(id).Links)
                {
                    if (!cameFrom.ContainsKey(link))
                    {
                        cameFrom[link] = id;
                        queue.Enqueue(link);
                    }
                }
            }

            Assert.Fail("The map has no reachable " + description + " stop.");
            return null;
        }

        /// <summary>Walks to the boss, winning every fight and taking nothing, and stops at the start of the boss's prep.</summary>
        public static void GoToBoss(RunState run)
        {
            GoTo(run, StopType.Boss);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
        }

        /// <summary>The same run with this many hearts (made through its save, so the run's own rules are untouched).</summary>
        public static RunState WithHearts(RunState run, RunContent content, int hearts)
        {
            RunSaveData data = run.Save();
            data.hearts = hearts;
            return RunState.Load(content, data);
        }

        /// <summary>Puts a new unit straight into a slot (a catalog id such as Paladin1) and returns it.</summary>
        public static OwnedUnit PlaceUnit(RunState run, Slot slot, int rank = 1, string unitId = "Paladin1")
        {
            var unit = new OwnedUnit(new CatalogEntry(unitId, 1, UnitClass.Paladin), rank);
            run.Prep.Roster.Place(slot, unit);
            return unit;
        }

        /// <summary>A board slot, by column and row.</summary>
        public static Slot BoardSlot(int column, int row = 0)
        {
            return Slot.Board(new Cell(column, row));
        }

        /// <summary>Every owned unit's total XP (from level 1), added up.</summary>
        public static int TotalXp(PrepState prep)
        {
            int total = 0;
            foreach ((Slot _, OwnedUnit unit) in prep.Roster.Occupied())
            {
                total += unit.TotalXp;
            }

            return total;
        }

        /// <summary>Fills the bench with 8 different units (no two alike, so nothing merges) taken from the catalog's units of the run's classes.</summary>
        public static List<CatalogEntry> FillBench(RunState run, RunContent content)
        {
            var filled = new List<CatalogEntry>();
            var rotation = new List<UnitClass>(run.Prep.Classes);
            foreach (CatalogEntry entry in content.Units.Entries)
            {
                if (filled.Count == RunRules.BENCH_SLOTS)
                {
                    break;
                }

                if (rotation.Contains(entry.Class))
                {
                    Assert.That(run.Prep.AcquireUnit(entry, 1, 0), Is.EqualTo(PrepResult.Ok));
                    filled.Add(entry);
                }
            }

            Assert.That(filled.Count, Is.EqualTo(RunRules.BENCH_SLOTS));
            return filled;
        }

        /// <summary>
        /// Plays up to this many actions of a fixed script: always the first stop to move to, buy the first affordable
        /// card and place bench units on the board in prep, win or lose fights in a repeating order (the salt picks
        /// where in it), take the first offer, buy every offer the gold allows, take the first open event choice,
        /// alternate the two camp choices (a Long Rest camp's second is the other one), and take a boon picked by the salt. It stops when the run ends.
        /// </summary>
        /// <summary>A camp's first choice: forge the first unit it can at odd camps (rest if none), rest at even ones; then leave.</summary>
        private static RunResult CampOnce(RunState run, int camp)
        {
            if (run.CampChoicesMade.Count > 0)
            {
                return run.LeaveCamp();
            }

            List<Slot> forgeable = run.ForgeChoices();
            return camp % 2 == 1 && forgeable.Count > 0 ? run.CampForge(forgeable[0]) : run.CampRest();
        }

        public static int PlayActions(RunState run, int actions, int salt = 0)
        {
            FightOutcome[] pattern = { FightOutcome.Win, FightOutcome.Win, FightOutcome.Loss, FightOutcome.Win, FightOutcome.Loss, FightOutcome.Win };
            int played = 0;
            int camps = 0;
            while (played < actions && run.Status == RunStatus.InProgress)
            {
                switch (run.Phase)
                {
                    case RunPhase.ChooseStop:
                        if (run.GildedPathLeft > 0)
                        {
                            PlaceFirstFace(run);
                            break;
                        }

                        Assert.That(run.MoveTo(run.Choices[(played + salt) % run.Choices.Count]), Is.EqualTo(RunResult.Ok));
                        break;
                    case RunPhase.Prep:
                        PrepScript(run);
                        run.ResolveFight(pattern[(played + salt) % pattern.Length]);
                        break;
                    case RunPhase.EliteReward:
                        if (run.TakeOffer(0) != RunResult.Ok)
                        {
                            run.SkipReward();
                        }

                        break;
                    case RunPhase.Merchant:
                        for (int offer = 0; offer < run.Offers.Count; offer++)
                        {
                            run.TakeOffer(offer);
                        }

                        run.LeaveMerchant();
                        break;
                    case RunPhase.Blacksmith:
                        run.Combine(GearLocation.InArmory(0), GearLocation.InArmory(1));
                        run.LeaveBlacksmith();
                        break;
                    case RunPhase.Event:
                        ChooseFirstOpenEventChoice(run);
                        break;
                    case RunPhase.Camp:
                        camps += run.CampChoicesMade.Count == 0 ? 1 : 0;
                        Assert.That(CampOnce(run, camps), Is.EqualTo(RunResult.Ok));
                        break;
                    case RunPhase.BoonPick:
                        Assert.That(run.ChooseBoon((played + salt) % run.BoonOffers.Count), Is.EqualTo(RunResult.Ok));
                        break;
                }

                played++;
            }

            return played;
        }

        /// <summary>Puts the face being placed on the first tray face that takes it.</summary>
        public static void PlaceFirstFace(RunState run)
        {
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                if (run.CheckPlaceFace(face) == RunResult.Ok)
                {
                    Assert.That(run.PlaceFace(face), Is.EqualTo(RunResult.Ok));
                    return;
                }
            }

            Assert.Fail("No tray face takes the face being placed.");
        }

        private static void PrepScript(RunState run)
        {
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                run.Prep.ClaimFace(die);
            }

            for (int slot = 0; slot < RunRules.BENCH_SLOTS; slot++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    Slot cell = Slot.Board(new Cell(column, 0));
                    if (run.Prep.Roster.Get(Slot.Bench(slot)) != null && run.Prep.Roster.Get(cell) == null)
                    {
                        run.Prep.MoveUnit(Slot.Bench(slot), cell);
                    }
                }
            }
        }

        private static void ChooseFirstOpenEventChoice(RunState run)
        {
            for (int choice = 0; choice < run.CurrentEvent.Choices.Count; choice++)
            {
                if (run.CheckEventChoice(choice) == RunResult.Ok)
                {
                    Assert.That(run.ChooseEvent(choice), Is.EqualTo(RunResult.Ok));
                    return;
                }
            }

            Assert.Fail("No event choice is open.");
        }

        private static void MoveAlong(RunState run, List<StopId> path)
        {
            for (int i = 0; i < path.Count; i++)
            {
                if (i > 0)
                {
                    ReturnToMap(run);
                }

                Assert.That(run.MoveTo(path[i]), Is.EqualTo(RunResult.Ok));
            }
        }

        private static List<StopId> PathTo(Dictionary<StopId, StopId?> cameFrom, StopId end)
        {
            var path = new List<StopId>();
            StopId? step = end;
            while (step.HasValue)
            {
                path.Insert(0, step.Value);
                step = cameFrom[step.Value];
            }

            return path;
        }
    }
}
