using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The map as plain data for a save file (floor by floor, stop by stop). The fields are public because the game
    /// layer serializes them with Unity's JSON tools, which read fields.
    /// </summary>
    [Serializable]
    public sealed class MapSaveData
    {
        public StopSaveData[] stops;
    }

    /// <summary>One map stop as plain data: where it is, what it is, its enemy group or event, and the positions it links to on the next floor.</summary>
    [Serializable]
    public sealed class StopSaveData
    {
        public int floor;
        public int index;
        public StopType type;
        public string groupId;
        public string eventId;
        public int[] links;
    }
}
