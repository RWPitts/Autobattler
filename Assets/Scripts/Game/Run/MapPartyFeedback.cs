using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The juice of the party actions on the map, as on the prep screen: a release dissolves the unit where it stood with
    /// a coin and a chime (the hearts counter swells on its own as the top bar redraws), gear flies on and off, a training
    /// plays its burst, and a refusal buzzes (its toast says why). It follows the training events of the run's party.
    /// </summary>
    public sealed class MapPartyFeedback : IPartyFeedback, IDisposable
    {
        private readonly PartyContext party;
        private readonly IUnitViews views;
        private readonly SoundPlayer sounds;
        private readonly GearFeedback gear;
        private readonly TrainEffect trainEffect;
        private readonly ReleaseEffect releaseEffect;
        private PrepState followed;

        public MapPartyFeedback(PartyContext party, IUnitViews views, SoundPlayer sounds, GearFeedback gear, TrainEffect trainEffect, ReleaseEffect releaseEffect)
        {
            this.party = party;
            this.views = views;
            this.sounds = sounds;
            this.gear = gear;
            this.trainEffect = trainEffect;
            this.releaseEffect = releaseEffect;
        }

        /// <summary>Follows the trainings of this party (or none). The run's party outlives the scene, so it is always let go of here.</summary>
        public void Follow(PrepState state)
        {
            if (followed != null)
            {
                followed.OnTrained -= HandleTrained;
            }

            followed = state;
            if (followed != null)
            {
                followed.OnTrained += HandleTrained;
            }
        }

        public void Dispose()
        {
            Follow(null);
        }

        public void Released(Slot slot, OwnedUnit unit)
        {
            sounds.Play(SoundCue.CoinSell);
            sounds.Play(SoundCue.HeartGained);
            UnitAsset asset = party.Catalog.Get(unit.Entry.Id);
            releaseEffect.Play(views.RectOf(slot), asset.PortraitSprite, asset.IconTint(party.PlayerColor));
        }

        public void Failed(PrepResult result)
        {
            sounds.Play(SoundCue.Error);
        }

        public void Equipped(Vector2 from, Slot unit, OwnedGear piece)
        {
            gear.Equipped(from, unit, piece);
        }

        public void Unequipped(Vector2 from, OwnedGear piece)
        {
            gear.Unequipped(from, piece);
        }

        private void HandleTrained(TrainInfo training)
        {
            UnitAsset asset = party.Catalog.Get(training.Entry.Id);
            trainEffect.Play(training, asset.PortraitSprite, asset.IconTint(party.PlayerColor));
        }
    }
}
