using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// The hover box over a Recruit die that shows a Gold, Gear or Training face: its name and what it gives. A die with a unit is
    /// inspected by the unit inspector instead, so the box stays hidden for it.
    /// </summary>
    public sealed class DieFaceHover
    {
        private readonly BattleFlow loop;
        private readonly DiceTrayView tray;
        private readonly HoverBox box;
        private int hoveredDie = -1;

        public DieFaceHover(BattleFlow loop, DiceTrayView tray, HoverBox box)
        {
            this.loop = loop;
            this.tray = tray;
            this.box = box;
            tray.OnFaceHovered += SetHovered;
        }

        /// <summary>Redraws the box for the die under the pointer (the dice may have been thrown again).</summary>
        public void Refresh()
        {
            DiceTray dice = loop.State.Dice;
            if (hoveredDie < 0 || loop.Phase != BattlePhase.Prep || dice == null || !dice.Shows(hoveredDie) || dice.ThrownFace(hoveredDie).ShowsUnit)
            {
                box.Hide();
                return;
            }

            DieFace face = dice.ThrownFace(hoveredDie);
            box.ShowAbove(FaceText.NameOf(face), FaceText.LineOf(face.Kind, loop.State.Bonuses), tray.DieRect(hoveredDie));
        }

        private void SetHovered(int die)
        {
            hoveredDie = die;
            Refresh();
        }
    }
}
