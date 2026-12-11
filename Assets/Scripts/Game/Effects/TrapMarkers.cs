using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The Snares traps lying on the board: one marker per cell, in its Ranger's team colour, under the units standing
    /// there. A trap's marker goes when it springs, and all of them go between fights.
    /// </summary>
    public sealed class TrapMarkers : MonoBehaviour
    {
        [SerializeField, Tooltip("The picture of a trap on the ground.")]
        private Sprite trapSprite;

        [SerializeField, Min(0.05f), Tooltip("How wide a trap is drawn, in cells.")]
        private float size = 0.45f;

        [SerializeField, Tooltip("Where a trap sits from the middle of its cell, in cells (x right, y up).")]
        private Vector2 offset = new Vector2(0f, -0.25f);

        [SerializeField, Range(0f, 1f), Tooltip("How opaque a trap is drawn.")]
        private float opacity = 0.9f;

        [SerializeField, Min(1), Tooltip("How many sorting steps a trap sits under the body of a unit standing on its cell.")]
        private int behindSteps = 4;

        private readonly Dictionary<Cell, SpriteRenderer> shown = new Dictionary<Cell, SpriteRenderer>();
        private readonly Stack<SpriteRenderer> spare = new Stack<SpriteRenderer>();

        /// <summary>How many traps are shown.</summary>
        public int Count => shown.Count;

        /// <summary>Whether a trap is shown on <paramref name="cell"/>.</summary>
        public bool Has(Cell cell)
        {
            return shown.ContainsKey(cell);
        }

        /// <summary>Shows a trap of team colour <paramref name="teamColor"/> on <paramref name="cell"/>; a cell holds one trap, so a second one only recolours it.</summary>
        public void Set(Cell cell, Color teamColor)
        {
            if (!shown.TryGetValue(cell, out SpriteRenderer marker))
            {
                marker = Take();
                Vector3 place = BoardLayout.CellToWorld(cell);
                marker.transform.position = place + (Vector3)offset;
                marker.sortingOrder = UnitView.BodySortingOrderAt(place.y) - behindSteps;
                shown[cell] = marker;
            }

            Color color = teamColor;
            color.a = opacity;
            marker.color = color;
        }

        /// <summary>The trap on <paramref name="cell"/> is gone. False when there was none.</summary>
        public bool Spring(Cell cell)
        {
            if (!shown.Remove(cell, out SpriteRenderer marker))
            {
                return false;
            }

            Put(marker);
            return true;
        }

        /// <summary>Takes every trap off the board.</summary>
        public void Clear()
        {
            foreach (SpriteRenderer marker in shown.Values)
            {
                Put(marker);
            }

            shown.Clear();
        }

        private SpriteRenderer Take()
        {
            SpriteRenderer marker = spare.Count > 0 ? spare.Pop() : NewMarker();
            marker.gameObject.SetActive(true);
            return marker;
        }

        private void Put(SpriteRenderer marker)
        {
            marker.gameObject.SetActive(false);
            spare.Push(marker);
        }

        private SpriteRenderer NewMarker()
        {
            var markerObject = new GameObject("Trap");
            markerObject.transform.SetParent(transform, false);
            var marker = markerObject.AddComponent<SpriteRenderer>();
            marker.sprite = trapSprite;
            float spriteWidth = trapSprite != null ? trapSprite.bounds.size.x : 1f;
            float scale = size * BoardLayout.CELL_WIDTH / spriteWidth;
            markerObject.transform.localScale = new Vector3(scale, scale, 1f);
            return marker;
        }
    }
}
