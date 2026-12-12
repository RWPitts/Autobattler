using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The fires burning on the board (the Fireball family's second effect): flames on the cell under the units standing there, with a ring
    /// in the colour of the team whose fire it is. The simulation keeps one fire per cell and side and its events don't name the side, so a
    /// fire is told apart by its cell and its team colour; lighting it again only hands it to the unit that lit it last, and it ends with the
    /// event of that unit.
    /// </summary>
    public sealed class CellFireLooks
    {
        private readonly EffectPlayer player;
        private readonly List<Fire> fires = new List<Fire>();

        public CellFireLooks(EffectPlayer player)
        {
            this.player = player;
        }

        /// <summary>How many fires are burning.</summary>
        public int Count => fires.Count;

        /// <summary>Whether a fire of <paramref name="teamColor"/> burns on <paramref name="cell"/>.</summary>
        public bool Has(Cell cell, Color teamColor)
        {
            return IndexOf(cell, teamColor) >= 0;
        }

        /// <summary>Lights the cell for the team of <paramref name="teamColor"/>, or hands the fire already burning there to <paramref name="ownerId"/>.</summary>
        public void Light(Cell cell, Color teamColor, int ownerId)
        {
            int index = IndexOf(cell, teamColor);
            if (index >= 0)
            {
                fires[index] = fires[index].WithOwner(ownerId);
                return;
            }

            Vector3 place = BoardLayout.CellToWorld(cell);
            int edge = player.Loop(EffectNames.CELL_FIRE_EDGE, place, teamColor);
            int flames = player.Loop(EffectNames.CELL_FIRE, place, teamColor);
            fires.Add(new Fire(cell, teamColor, ownerId, edge, flames));
        }

        /// <summary>The fire <paramref name="ownerId"/> lit last on <paramref name="cell"/> burns out. False when none matches.</summary>
        public bool End(Cell cell, int ownerId)
        {
            for (int i = 0; i < fires.Count; i++)
            {
                if (fires[i].Cell == cell && fires[i].OwnerId == ownerId)
                {
                    Stop(fires[i]);
                    fires.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Puts every fire out, for a replay or a new fight.</summary>
        public void Clear()
        {
            foreach (Fire fire in fires)
            {
                Stop(fire);
            }

            fires.Clear();
        }

        private int IndexOf(Cell cell, Color teamColor)
        {
            return fires.FindIndex(fire => fire.Cell == cell && fire.TeamColor == teamColor);
        }

        private void Stop(Fire fire)
        {
            player.Stop(fire.EdgeHandle);
            player.Stop(fire.FlameHandle);
        }

        private readonly struct Fire
        {
            public Fire(Cell cell, Color teamColor, int ownerId, int edgeHandle, int flameHandle)
            {
                Cell = cell;
                TeamColor = teamColor;
                OwnerId = ownerId;
                EdgeHandle = edgeHandle;
                FlameHandle = flameHandle;
            }

            public Cell Cell { get; }
            public Color TeamColor { get; }
            public int OwnerId { get; }
            public int EdgeHandle { get; }
            public int FlameHandle { get; }

            public Fire WithOwner(int ownerId)
            {
                return new Fire(Cell, TeamColor, ownerId, EdgeHandle, FlameHandle);
            }
        }
    }
}
