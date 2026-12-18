#nullable enable
using System;
using System.Linq;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared Map contract. Auto-select-unique is profile data; collision
    /// detection is a process-wide runtime setting from the original Kernel.
    /// </summary>
    public static class MapBridgeContract
    {
        public static readonly string[] OptionNames = { "collisionDetection", "autoSelectUnique" };
        public static readonly string[] ActionNames = { "refresh", "moveTo", "resetNavMesh" };
        public static readonly string[] ViewTypeNames = { "Monsters", "Players", "Party", "NPCs", "COS", "Portals", "All" };

        public static bool IsOption(string name) => OptionNames.Contains(name, StringComparer.Ordinal);
        public static bool IsAction(string name) => ActionNames.Contains(name, StringComparer.Ordinal);
        public static bool IsValidViewType(int viewType) => viewType >= 0 && viewType < ViewTypeNames.Length;
        public static bool IsFrameAgeValid(TimeSpan age) => age >= TimeSpan.Zero && age <= TimeSpan.FromSeconds(30);
        public static bool IsValidMapPoint(double x, double y) =>
            !double.IsNaN(x) && !double.IsInfinity(x) && !double.IsNaN(y) && !double.IsInfinity(y) && x >= 0 && x <= 1 && y >= 0 && y <= 1;
    }
}
