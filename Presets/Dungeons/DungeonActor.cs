using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Dungeons;

internal sealed record DungeonActor(ulong Id, uint Oid, Vector3 Position, bool Dead = false, bool Targetable = true, bool InCombat = false,
    DungeonCastObservation? Cast = null, ulong TargetId = 0, string Name = "", int PartySlot = -1, string PartyRole = "",
    uint[]? Statuses = null, bool Hostile = true, int? RenderFlags = null,
    IReadOnlyDictionary<uint, ushort>? StatusParams = null, float HitboxRadius = .5f, float Rotation = 0,
    byte EventState = 0, IReadOnlyDictionary<uint, ulong>? Tethers = null, IReadOnlyDictionary<uint, DateTime>? StatusExpirations = null,
    byte AnimationState1 = 0, byte ModelState = 0, uint ClassJob = 0, uint? EventAnimation = null, uint NameId = 0,
    byte AnimationState2 = 0, bool Buddy = false, IReadOnlyList<MasterPlayer.Replay.ReplayIncomingEffect>? IncomingEffects = null,
    IReadOnlyDictionary<uint, ulong>? StatusSources = null, uint? Hp = null, uint? MaxHp = null, bool AggroPlayer = false,
    bool FriendlyNpc = false, bool? IsEnemy = null, ushort? ObjectIndex = null, bool Player = false, uint? FateId = null, IReadOnlyList<MasterPlayer.Replay.ReplayStatus>? StatusSlots = null, ushort NativeType = 0,
    MasterPlayer.Replay.ReplayTether? FirstTether = null, ulong GameObjectId = 0);
