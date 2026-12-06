using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal enum Drs6ArsenalOrderKind
{
    Unknown,
    SwordSecond,
    BowSecond,
    StaffSecond,
    StaffSwordBow,
    BowSwordStaff,
    SwordBowStaff,
    StaffBowSword,
    SwordStaffBow,
    BowStaffSword,
}
