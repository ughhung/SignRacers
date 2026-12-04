namespace SignRacers.Core
{
    /// <summary>
    /// The track the player chose for a Solo race (a position in TrackCatalog).
    /// Static on purpose: it must survive the scene change from the menu to the race.
    /// </summary>
    public static class SoloTrackChoice
    {
        public static int TrackId;
    }
}
