using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>The ways the balance report stands a reference board on the player's half of the grid.</summary>
    public enum ReferenceFormation
    {
        /// <summary>Two thirds of the units in the front row and the rest behind them, nobody in the back row.</summary>
        FrontHeavy,

        /// <summary>One or two units in the front row and everyone else in the back row.</summary>
        BackHeavy,

        /// <summary>The units zigzag between the front and back rows across every lane, so no two of them touch.</summary>
        Spread,

        /// <summary>Every unit packed into a block two lanes wide against one edge of the board.</summary>
        EdgeStack
    }

    /// <summary>Where each formation puts its units. Units are listed front line first; the first ones take the front rows.</summary>
    internal static class ReferenceFormations
    {
        public static readonly ReferenceFormation[] ALL =
        {
            ReferenceFormation.FrontHeavy,
            ReferenceFormation.BackHeavy,
            ReferenceFormation.Spread,
            ReferenceFormation.EdgeStack,
        };

        private const int FRONT_ROW = SimulationRules.ROWS_PER_TEAM - 1;
        private const int MIDDLE_ROW = SimulationRules.ROWS_PER_TEAM - 2;
        private const int BACK_ROW = 0;
        private const int STACK_WIDTH = 2;

        public static string NameOf(ReferenceFormation formation)
        {
            switch (formation)
            {
                case ReferenceFormation.FrontHeavy:
                    return "front-heavy";
                case ReferenceFormation.BackHeavy:
                    return "back-heavy";
                case ReferenceFormation.Spread:
                    return "spread";
                default:
                    return "edge stack";
            }
        }

        /// <summary>The cell of each of <paramref name="count"/> units, in the order the units are listed. Mirrored flips the lanes.</summary>
        public static Cell[] Cells(ReferenceFormation formation, int count, bool mirrored)
        {
            Cell[] cells;
            switch (formation)
            {
                case ReferenceFormation.FrontHeavy:
                    cells = Rows(count, count - count / 3, FRONT_ROW, MIDDLE_ROW);
                    break;
                case ReferenceFormation.BackHeavy:
                    cells = Rows(count, Math.Max(1, count / 3), FRONT_ROW, BACK_ROW);
                    break;
                case ReferenceFormation.Spread:
                    cells = Zigzag(count);
                    break;
                default:
                    cells = Stack(count);
                    break;
            }

            if (mirrored)
            {
                for (int i = 0; i < cells.Length; i++)
                {
                    cells[i] = new Cell(SimulationRules.COLUMNS - 1 - cells[i].Column, cells[i].Row);
                }
            }

            return cells;
        }

        /// <summary>The first <paramref name="firstCount"/> units on one row and the rest on another, each row centred.</summary>
        private static Cell[] Rows(int count, int firstCount, int firstRow, int secondRow)
        {
            var cells = new Cell[count];
            int secondCount = count - firstCount;
            for (int i = 0; i < count; i++)
            {
                bool inFirst = i < firstCount;
                int rowCount = inFirst ? firstCount : secondCount;
                int index = inFirst ? i : i - firstCount;
                cells[i] = new Cell((SimulationRules.COLUMNS - rowCount) / 2 + index, inFirst ? firstRow : secondRow);
            }

            return cells;
        }

        /// <summary>Lanes spaced evenly from edge to edge; the first half of the units take the front row, the others the back row, alternating.</summary>
        private static Cell[] Zigzag(int count)
        {
            var cells = new Cell[count];
            int frontUnits = (count + 1) / 2;
            for (int i = 0; i < count; i++)
            {
                bool isFront = i < frontUnits;
                int slot = isFront ? i * 2 : (i - frontUnits) * 2 + 1;
                int column = count == 1 ? SimulationRules.COLUMNS / 2 : (slot * (SimulationRules.COLUMNS - 1) * 2 + (count - 1)) / (2 * (count - 1));
                cells[i] = new Cell(column, isFront ? FRONT_ROW : BACK_ROW);
            }

            return cells;
        }

        /// <summary>A block two lanes wide against the top edge, filled a row at a time from the front.</summary>
        private static Cell[] Stack(int count)
        {
            var cells = new Cell[count];
            for (int i = 0; i < count; i++)
            {
                cells[i] = new Cell(i % STACK_WIDTH, Math.Max(BACK_ROW, FRONT_ROW - i / STACK_WIDTH));
            }

            return cells;
        }
    }
}
