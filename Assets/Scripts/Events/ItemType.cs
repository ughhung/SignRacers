namespace SignRacers.Events
{
    /// <summary>
    /// The item list. Values are stored as ints in the kart's networked inventory,
    /// so don't reorder existing entries once you start saving anything.
    /// </summary>
    public enum ItemType
    {
        None = 0,
        SuperBoost = 1, // much bigger boost than a normal sign boost
        SlowOthers = 2, // slows every other kart for a few seconds
        Shield = 3,     // blocks the next hit from another player (lasts a few seconds)
        Shot = 4,       // spins out the kart just ahead of you
        Magnet = 5,     // a huge boost, but you must sign several words in a row to use it
    }
}
