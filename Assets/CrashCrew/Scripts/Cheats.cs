namespace CrashCrew
{
    /// <summary>Switches the admin panel flips. They stay at their defaults (all off) unless the panel, which only exists in the
    /// Editor and Development builds, changes them, so a release build plays exactly as normal.</summary>
    public static class Cheats
    {
        public static bool PanelOpen, God;
        /// <summary>One-shot overrides for the next arena the panel builds; -1 means "as normal".</summary>
        public static int Biome = -1, Seed = -1, Style = -1, Rig = -1;
    }
}
