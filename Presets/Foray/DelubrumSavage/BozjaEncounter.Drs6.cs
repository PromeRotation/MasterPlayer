using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate Drs6ArsenalCone = new FanTemplate(70f, 270f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs6ArsenalCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate Drs6WrathCone = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs6FlamesRect = RayRectangleTemplate.Symmetric(50f, 45f);
    private static readonly GeometryTemplate Drs6CellRect = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate Drs6ImpactCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Drs6OrbCircle = new CircleTemplate(22f);

    private static readonly int[,] Drs6ShotRemap =
    {
        { 0, 1, 2, 3, 4 },
        { 4, 2, 3, 0, 1 },
        { 3, 4, 1, 2, 0 },
        { 3, 4, 1, 2, 0 },
        { 4, 2, 3, 0, 1 },
    };

    private (Vector3 Origin, float Rotation, DateTime Activation)? drs6ArenaChange;
    internal Drs6ArsenalOrderKind Drs6ArsenalOrder { get; private set; }
    private (GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)? drs6ArsenalAoe;
    internal bool Drs6ArsenalAoeActive => drs6ArsenalAoe != null;

    private (BozjaActor Source, BozjaActor Target, DateTime Activation)? drs6Wrath;
    private string drs6WrathComp = "";

    private (Vector3 Origin, float Rotation, DateTime Activation)? drs6Flames;
    private bool drs6FlamesRisky;
    internal bool Drs6FlamesActive => drs6Flames != null;

    private readonly Dictionary<ulong, (int BaseTemp, int Brand)> drs6PlayerTemps = [];
    private int Drs6PlayerTemp(BozjaActor actor)
        => drs6PlayerTemps.TryGetValue(actor.Actor.Id, out var s) ? s.BaseTemp + s.Brand : 0;

    // ShimmeringShot (0=Unknown,1=EWNormal,2=EWInverted,3=WENormal,4=WEInverted)
    private readonly int[] drs6ShotAdjust = new int[5];
    private uint drs6ArrowsInited;
    private int drs6ShotPattern;
    private double drs6ShotSpawnDelay;
    private DateTime drs6ShotActivation;

    // FreedomOfBozja
    private readonly List<(BozjaActor Orb, int Temp)> drs6FreedomOrbs = [];
    private DateTime drs6FreedomActivation;

    // QuickMarch
    private readonly List<(float Dir, float Duration, DateTime Activation)>[] drs6MarchPending
        = Enumerable.Range(0, 64).Select(_ => new List<(float, float, DateTime)>()).ToArray();
    private readonly DateTime[] drs6MarchForcedEnd = new DateTime[64];
    private int drs6MarchActiveCount;
    internal int Drs6NumActiveForcedMarches => drs6MarchActiveCount;

    // ElementalImpact
    private readonly List<(Vector3 Origin, DateTime Activation)> drs6Impacts = [];

    // BladeOfEntropy
    private readonly List<(BozjaActor Caster, Vector3 Dir, int Temp)> drs6Blades = [];

    private void ClearDrs6()
    {
        drs6ArenaChange = null;
        Drs6ArsenalOrder = Drs6ArsenalOrderKind.Unknown;
        drs6ArsenalAoe = null;
        drs6Wrath = null;
        drs6WrathComp = "";
        drs6Flames = null;
        drs6FlamesRisky = false;
        drs6PlayerTemps.Clear();
        Array.Clear(drs6ShotAdjust);
        drs6ArrowsInited = 0;
        drs6ShotPattern = 0;
        drs6ShotSpawnDelay = 0;
        drs6ShotActivation = default;
        drs6FreedomOrbs.Clear();
        drs6FreedomActivation = default;
        foreach (var list in drs6MarchPending) list.Clear();
        Array.Clear(drs6MarchForcedEnd);
        drs6MarchActiveCount = 0;
        drs6Impacts.Clear();
        drs6Blades.Clear();
    }

    private void ClearDrs6Rule(string name)
    {
        switch (name)
        {
            case "ArenaChanges":
                drs6ArenaChange = null;
                break;
            case "AllegiantArsenal":
                drs6ArsenalAoe = null;
                break;
            case "WrathOfBozja" or "WrathOfBozjaBow":
                drs6Wrath = null;
                drs6WrathComp = "";
                break;
            case "FlamesOfBozja1" or "FlamesOfBozja2":
                drs6Flames = null;
                break;
            case "QuickMarchBow1" or "QuickMarchBow2" or "QuickMarchStaff1":
                foreach (var list in drs6MarchPending) list.Clear();
                Array.Clear(drs6MarchForcedEnd);
                drs6MarchActiveCount = 0;
                break;
            case "ShimmeringShot1" or "ShimmeringShot2":
                Array.Clear(drs6ShotAdjust);
                drs6ArrowsInited = 0;
                drs6ShotPattern = 0;
                drs6ShotActivation = default;
                break;
            case "ElementalImpact":
                drs6Impacts.Clear();
                break;
            case "FreedomOfBozja1" or "FreedomOfBozja2":
                drs6FreedomOrbs.Clear();
                drs6FreedomActivation = default;
                break;
            case "BladeOfEntropy":
                drs6Blades.Clear();
                break;
        }
    }

    private void InitDrs6FreedomOfBozja()
    {
        drs6FreedomOrbs.Clear();
        drs6FreedomActivation = Now.AddSeconds(10d);
        void AddOrb(uint oid, int temp)
        {
            var orb = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid);
            if (orb != null) drs6FreedomOrbs.Add((orb, temp));
        }
        AddOrb(0x30E1u, -1);
        AddOrb(0x30E2u, -2);
        AddOrb(0x30E3u, +1);
        AddOrb(0x30E4u, +2);
    }

    private void UpdateDrs6()
    {
        if (Primary == null || Primary.Destroyed || Primary.Actor.Dead || Primary.Actor.Hp == 0)
        {
            Active = false;
            Completed = true;
            DrsPart2Timeline?.Stop();
            Casts.Clear();
            return;
        }

        if (DrsPart2Has("ShimmeringShot1") || DrsPart2Has("ShimmeringShot2"))
        {
            drs6ShotSpawnDelay = DrsPart2Has("ShimmeringShot2") ? 14.0d : 12.8d;
            InitDrs6Arrow(0x30DDu, +1);
            InitDrs6Arrow(0x30DEu, +2);
            InitDrs6Arrow(0x30DFu, -1);
            InitDrs6Arrow(0x30E0u, -2);
        }
    }

    private void InitDrs6Arrow(uint oid, int temp)
    {
        var bit = 1u << (temp + 2);
        if ((drs6ArrowsInited & bit) != 0)
            return;
        var arrow = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == oid);
        if (arrow == null)
            return;
        var dz = arrow.Actor.Position.Z - DrsPart2Catalog.Drs6Center.Z;
        var srcRow = dz < -15f ? 0 : dz < -5f ? 1 : dz < 5f ? 2 : dz < 15f ? 3 : 4;
        var destRow = Drs6ShotRemap[drs6ShotPattern, srcRow];
        drs6ShotAdjust[destRow] = temp;
        drs6ArrowsInited |= bit;
        drs6ShotActivation = Now.AddSeconds(drs6ShotSpawnDelay);
    }

    private void Drs6ActorCreated(BozjaActor actor) { }

    private void Drs6MapEffect(byte index, uint state)
    {
        if (state == 0x00020001u)
        {
            if (index == 0x11)
            {
                Arena = DrsPart2Catalog.Drs6DefaultArena;
                drsPart2SampleRadius = 25f;
                drs6ArenaChange = null;
            }
            else if (index == 0x12)
            {
                Arena = DrsPart2Catalog.Drs6EastRemovedArena;
                Center = DrsPart2Catalog.Drs6EastRemovedCenter;
                drsPart2SampleRadius = 25f;
            }
            else if (index == 0x13)
            {
                Arena = DrsPart2Catalog.Drs6WestRemovedArena;
                Center = DrsPart2Catalog.Drs6WestRemovedCenter;
                drsPart2SampleRadius = 25f;
            }
            else if (index == 0x16) drs6ShotPattern = 2; // EWInverted
            else if (index == 0x17) drs6ShotPattern = 4; // WEInverted
        }
        else if (state == 0x00080004u && index is 0x12 or 0x13)
        {
            Arena = DrsPart2Catalog.Drs6DefaultArena;
            Center = DrsPart2Catalog.Drs6Center;
            drsPart2SampleRadius = 25f;
        }
        if (state == 0x00200010u)
        {
            if (index == 0x16) drs6ShotPattern = 1; // EWNormal
            else if (index == 0x17) drs6ShotPattern = 3; // WENormal
        }
    }

    private void Drs6Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        switch (status.Id)
        {
            case 2205u or 2212u or 2268u or 2274u:
            {
                var cur = drs6PlayerTemps.GetValueOrDefault(actor.Actor.Id);
                var val = !gain ? 0 : status.Id == 2205u ? +1 : status.Id == 2212u ? +2 : status.Id == 2268u ? -1 : -2;
                drs6PlayerTemps[actor.Actor.Id] = (val, cur.Brand);
                break;
            }
            case 2277u or 2291u or 2292u or 2296u:
            {
                var cur = drs6PlayerTemps.GetValueOrDefault(actor.Actor.Id);
                var val = !gain ? 0 : status.Id == 2277u ? +1 : status.Id == 2291u ? +2 : status.Id == 2292u ? -1 : -2;
                drs6PlayerTemps[actor.Actor.Id] = (cur.BaseTemp, val);
                break;
            }
            case 1293u or 1295u or 1294u or 1296u or 1257u:
            {
                var slot = ViewerSlot(actor);
                if (slot is < 0 or >= 64)
                    return;
                if (status.Id == 1257u)
                {
                    if (gain)
                    {
                        drs6MarchForcedEnd[slot] = status.ExpiresAt;
                        ++drs6MarchActiveCount;
                    }
                    else
                    {
                        drs6MarchForcedEnd[slot] = default;
                        --drs6MarchActiveCount;
                    }
                    return;
                }
                var kind = status.Id == 1293u ? 0 : status.Id == 1295u ? 1 : status.Id == 1294u ? 2 : 3;
                var dir = kind * 90f * MathConstants.DegToRad;
                var list = drs6MarchPending[slot];
                if (gain)
                {
                    list.Add((dir, 3f, status.ExpiresAt));
                    list.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                }
                else
                {
                    var idx = list.FindIndex(m => MathF.Abs(m.Dir - dir) < 1e-4f);
                    if (idx >= 0) list.RemoveAt(idx);
                }
                break;
            }
        }
    }

    private bool StartDrs6Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!DrsPart2IsActive(rule.Component))
            return true;
        var cast = actor.Cast!;
        var rot = cast.Rotation ?? actor.Actor.Rotation;
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (ReferenceEquals(Arena, DrsPart2Catalog.Drs6StartingArena))
                    drs6ArenaChange = (Center, 0f, Activation(actor, 0.7d));
                return true;
            case "AllegiantArsenal":
            {
                var nextOrder = Drs6ArsenalOrderKind.Unknown;
                switch (cast.ActionId)
                {
                    case 22917u:
                        nextOrder = Drs6ArsenalOrder switch
                        {
                            Drs6ArsenalOrderKind.Unknown => Drs6ArsenalOrderKind.SwordSecond,
                            Drs6ArsenalOrderKind.BowSecond => Drs6ArsenalOrderKind.StaffBowSword,
                            Drs6ArsenalOrderKind.StaffSecond => Drs6ArsenalOrderKind.BowStaffSword,
                            _ => Drs6ArsenalOrderKind.Unknown,
                        };
                        drs6ArsenalAoe = (Drs6ArsenalCone, cast.Location, rot + MathF.PI, Activation(actor, 5.2d));
                        break;
                    case 22918u:
                        nextOrder = Drs6ArsenalOrder switch
                        {
                            Drs6ArsenalOrderKind.Unknown => Drs6ArsenalOrderKind.BowSecond,
                            Drs6ArsenalOrderKind.SwordSecond => Drs6ArsenalOrderKind.StaffSwordBow,
                            Drs6ArsenalOrderKind.StaffSecond => Drs6ArsenalOrderKind.SwordStaffBow,
                            _ => Drs6ArsenalOrderKind.Unknown,
                        };
                        drs6ArsenalAoe = (Drs6ArsenalCone, cast.Location, rot, Activation(actor, 5.2d));
                        break;
                    case 22919u:
                        nextOrder = Drs6ArsenalOrder switch
                        {
                            Drs6ArsenalOrderKind.Unknown => Drs6ArsenalOrderKind.StaffSecond,
                            Drs6ArsenalOrderKind.SwordSecond => Drs6ArsenalOrderKind.BowSwordStaff,
                            Drs6ArsenalOrderKind.BowSecond => Drs6ArsenalOrderKind.SwordBowStaff,
                            _ => Drs6ArsenalOrderKind.Unknown,
                        };
                        drs6ArsenalAoe = (Drs6ArsenalCircle, cast.Location, rot, Activation(actor, 5.2d));
                        break;
                }
                if (nextOrder != Drs6ArsenalOrderKind.Unknown)
                    Drs6ArsenalOrder = nextOrder;
                return true;
            }
            case "WrathOfBozja" or "WrathOfBozjaBow":
            {
                var target = Actors.GetValueOrDefault(cast.TargetId);
                if (target != null)
                {
                    drs6Wrath = (actor, target, Activation(actor));
                    drs6WrathComp = rule.Component;
                }
                return true;
            }
            case "FlamesOfBozja1" or "FlamesOfBozja2":
                drs6Flames = (cast.Location, rot, Activation(actor));
                drs6FlamesRisky = rule.Component == "FlamesOfBozja2";
                return true;
            case "ElementalImpact":
                drs6Impacts.Add((cast.Location, Activation(actor, 0.3f)));
                return true;
            case "BladeOfEntropy":
            {
                var temp = cast.ActionId switch
                {
                    22851u or 22855u => -1,
                    22875u or 22871u => -2,
                    22854u or 22850u => +1,
                    22874u or 22870u => +2,
                    _ => 0,
                };
                if (temp != 0)
                {
                    var (sin, cos) = Math.SinCos(rot);
                    drs6Blades.Add((actor, new((float)sin, 0f, (float)cos), temp));
                }
                return true;
            }
            case "GleamingArrow":
                return false;
            default:
                return true;
        }
    }

    private bool FinishDrs6Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!DrsPart2IsActive(rule.Component))
            return true;
        switch (rule.Component)
        {
            case "WrathOfBozja" or "WrathOfBozjaBow":
                if (drs6Wrath is { Source: var s } && ReferenceEquals(s, actor))
                {
                    drs6Wrath = null;
                    drs6WrathComp = "";
                    IncDrsPart2Count(rule.Component);
                }
                return true;
            case "FlamesOfBozja1" or "FlamesOfBozja2":
                drs6Flames = null;
                return true;
            case "BladeOfEntropy":
                drs6Blades.RemoveAll(b => ReferenceEquals(b.Caster, actor));
                return true;
            case "GleamingArrow":
                IncDrsPart2Count(rule.Component);
                return false;
            default:
                return true;
        }
    }

    private void Drs6Effect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        switch (action)
        {
            case 22858u or 22859u or 22860u when DrsPart2Has("AllegiantArsenal"):
                drs6ArsenalAoe = null;
                break;
            case 22841u:
                if (DrsPart2Has("FlamesOfBozja1")) IncDrsPart2Count("FlamesOfBozja1");
                if (DrsPart2Has("FlamesOfBozja2")) IncDrsPart2Count("FlamesOfBozja2");
                break;
            case 22842u or 22843u or 22844u or 22845u or 22846u or 22847u or 22848u or 22849u:
                if (DrsPart2Has("ShimmeringShot1")) IncDrsPart2Count("ShimmeringShot1");
                if (DrsPart2Has("ShimmeringShot2")) IncDrsPart2Count("ShimmeringShot2");
                break;
            case 20308u or 20060u or 20307u or 20306u when DrsPart2Has("ElementalImpact"):
                IncDrsPart2Count("ElementalImpact");
                drs6Impacts.Clear();
                break;
            case 22829u or 22830u or 22831u or 22832u or 22833u or 22834u or 22835u or 22836u:
                if (DrsPart2Has("FreedomOfBozja1")) IncDrsPart2Count("FreedomOfBozja1");
                if (DrsPart2Has("FreedomOfBozja2")) IncDrsPart2Count("FreedomOfBozja2");
                break;
        }
    }

    private bool Drs6ShimmeringUnsafe(BozjaActor viewer, Vector3 pos)
    {
        var offX = pos.X - Center.X;
        var inFlames = drs6ShotPattern switch
        {
            1 or 2 => offX > -15f,
            3 or 4 => offX < +15f,
            _ => false,
        };
        if (inFlames)
            return true;
        if (drs6ArrowsInited != 0x1Bu)
            return false;
        var dz = pos.Z - DrsPart2Catalog.Drs6Center.Z;
        var row = dz < -15f ? 0 : dz < -5f ? 1 : dz < 5f ? 2 : dz < 15f ? 3 : 4;
        return drs6ShotAdjust[row] != -Drs6PlayerTemp(viewer);
    }

    private bool Drs6FreedomUnsafe(BozjaActor viewer, Vector3 pos)
    {
        var pt = Drs6PlayerTemp(viewer);
        for (var i = 0; i < drs6FreedomOrbs.Count; ++i)
        {
            var o = drs6FreedomOrbs[i];
            var inside = DistanceSquared(pos, o.Orb.Actor.Position) <= 484f;
            if (inside != (o.Temp == -pt))
                return true;
        }
        return false;
    }

    private IEnumerable<BozjaAoe> Drs6Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component) || Primary == null)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (drs6ArenaChange is { } ac)
                    yield return new(new(-1, rule, Primary, ac.Origin, ac.Rotation, ac.Activation)
                        { ShapeOverride = DrsPart2Catalog.Drs6ArenaChange1Template }, false, true);
                break;
            case "AllegiantArsenal":
                if (drs6ArsenalAoe is { } aa)
                    yield return new(new(-1, rule, Primary, aa.Origin, aa.Rotation, aa.Activation)
                        { ShapeOverride = aa.Shape }, false, true);
                break;
            case "FlamesOfBozja1" or "FlamesOfBozja2":
                if (drs6Flames is { } f)
                    yield return new(new(-1, rule, Primary, f.Origin, f.Rotation, f.Activation)
                        { ShapeOverride = Drs6FlamesRect }, false, drs6FlamesRisky);
                break;
            case "ShimmeringShot1" or "ShimmeringShot2":
                if (viewer != null && drs6ArrowsInited == 0x1Bu)
                {
                    var cell = Array.IndexOf(drs6ShotAdjust, -Drs6PlayerTemp(viewer));
                    if (cell >= 0)
                    {
                        var xOff = drs6ShotPattern is 1 or 2 ? -20f : +20f;
                        var zOff = 10f * (cell - 2);
                        yield return new(new(-1, rule, Primary, DrsPart2Catalog.Drs6Center + new Vector3(xOff, 0f, zOff), 0f, drs6ShotActivation)
                            { ShapeOverride = Drs6CellRect }, false, false, SafeColor: true);
                    }
                }
                break;
            case "ElementalImpact":
                for (var i = 0; i < drs6Impacts.Count; ++i)
                    yield return new(new(-(i + 1), rule, Primary, drs6Impacts[i].Origin, 0f, drs6Impacts[i].Activation)
                        { ShapeOverride = Drs6ImpactCircle }, false, true);
                break;
            case "FreedomOfBozja1" or "FreedomOfBozja2":
                if (viewer != null && drs6FreedomOrbs.Count > 0)
                {
                    var pt = Drs6PlayerTemp(viewer);
                    var risky = rule.Component == "FreedomOfBozja2";
                    for (var i = 0; i < drs6FreedomOrbs.Count; ++i)
                    {
                        var o = drs6FreedomOrbs[i];
                        yield return new(new(-(i + 1), rule, o.Orb, o.Orb.Actor.Position, o.Orb.Actor.Rotation, drs6FreedomActivation)
                            { ShapeOverride = Drs6OrbCircle }, false, risky, SafeColor: o.Temp == -pt);
                    }
                }
                break;
            case "BladeOfEntropy":
                if (viewer != null && drs6Blades.Count > 0)
                {
                    var pt = Math.Clamp(Drs6PlayerTemp(viewer), -2, +2);
                    var seq = 0;
                    for (var x = -2; x <= +2; ++x)
                        for (var z = -2; z <= +2; ++z)
                        {
                            var cc = Center + new Vector3(10f * x, 0f, 10f * z);
                            var temp = 0;
                            var numClips = 0;
                            DateTime act = default;
                            for (var i = 0; i < drs6Blades.Count; ++i)
                            {
                                var b = drs6Blades[i];
                                act = Activation(b.Caster);
                                var d = cc - b.Caster.Actor.Position;
                                if (b.Dir.X * d.X + b.Dir.Z * d.Z > 0f)
                                {
                                    temp = b.Temp;
                                    if (++numClips > 1)
                                        break;
                                }
                            }
                            if (numClips > 1)
                                yield return new(new(-(seq++ + 1), rule, Primary, cc, 0f, act)
                                    { ShapeOverride = Drs6CellRect }, false, true);
                            else if (act != default && temp == -pt)
                                yield return new(new(-(seq++ + 1), rule, Primary, cc, 0f, act)
                                    { ShapeOverride = Drs6CellRect }, false, false, SafeColor: true);
                        }
                }
                break;
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> Drs6ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrs6 || !Active || !DrsPart2Has(rule.Component) || drs6Wrath is not { } w || rule.Component != drs6WrathComp)
            yield break;
        if (JobRoleHelper.IsTank(viewer.Actor.ClassJob))
        {
            var d = w.Target.Actor.Position - w.Source.Actor.Position;
            var rot = MathF.Atan2(d.X, d.Z);
            yield return (new(-(long)w.Source.Actor.Id, rule, w.Source, w.Source.Actor.Position, rot, w.Activation)
                { ShapeOverride = Drs6WrathCone }, !ReferenceEquals(w.Target, viewer));
        }
    }

    private IEnumerable<BozjaHint> Drs6Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "WrathOfBozja" or "WrathOfBozjaBow" when drs6Wrath is { } w && rule.Component == drs6WrathComp:
            {
                var d = w.Target.Actor.Position - w.Source.Actor.Position;
                var rot = MathF.Atan2(d.X, d.Z);
                var shape = new BozjaCast(-1, rule, w.Source, w.Source.Actor.Position, rot, w.Activation)
                    { ShapeOverride = Drs6WrathCone };
                var isTank = JobRoleHelper.IsTank(viewer.Actor.ClassJob);
                if (ReferenceEquals(w.Target, viewer))
                {
                    var otherTank = Members().Any(m => !ReferenceEquals(m, viewer)
                        && JobRoleHelper.IsTank(m.Actor.ClassJob) && shape.Contains(m.Actor.Position));
                    yield return new("Stack with other tanks or press invuln!", !otherTank);
                }
                else if (isTank)
                    yield return new("Stack with tank!", !shape.Contains(viewer.Actor.Position));
                else
                    yield return new("GTFO from tank!", shape.Contains(viewer.Actor.Position));
                break;
            }
            case "ShimmeringShot1":
                if (Drs6ShimmeringUnsafe(viewer, viewer.Actor.Position))
                    yield return new("Go to safe zone!");
                break;
            case "QuickMarchBow1" or "QuickMarchBow2" or "QuickMarchStaff1":
            {
                var moves = Drs6Movements(viewer, rule).ToArray();
                if (moves.Length > 0)
                {
                    var last = moves[^1];
                    if (last.From != last.To)
                    {
                        var unsafeDest = rule.Component switch
                        {
                            "QuickMarchBow1" => drs6Flames is { } f
                                ? new BozjaCast(-1, rule, Primary!, f.Origin, f.Rotation, f.Activation) { ShapeOverride = Drs6FlamesRect }.Contains(last.To)
                                : !Arena.Contains(last.To, 0),
                            "QuickMarchBow2" => !Arena.Contains(last.To, 0) || Drs6ShimmeringUnsafe(viewer, last.To),
                            _ => !Arena.Contains(last.To, 0) || Drs6FreedomUnsafe(viewer, last.To),
                        };
                        if (unsafeDest)
                            yield return new("Aim for safe spot!");
                    }
                }
                break;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, float Direction)> Drs6Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component is not ("QuickMarchBow1" or "QuickMarchBow2" or "QuickMarchStaff1"))
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 64)
            yield break;
        var pending = drs6MarchPending[slot];
        var forcedEnd = drs6MarchForcedEnd[slot];
        if (pending.Count == 0 && forcedEnd <= Now)
            yield break;
        var from = viewer.Actor.Position;
        var dir = viewer.Actor.Rotation;
        if (forcedEnd > Now)
        {
            var dist = 6.6f * (float)(forcedEnd - Now).TotalSeconds;
            var (s, c) = Math.SinCos(dir);
            var to = from + dist * new Vector3((float)s, 0f, (float)c);
            yield return (from, to, dir);
            from = to;
        }
        for (var i = 0; i < pending.Count; ++i)
        {
            dir += pending[i].Dir;
            var dist = 6.6f * pending[i].Duration;
            var (s, c) = Math.SinCos(dir);
            var to = from + dist * new Vector3((float)s, 0f, (float)c);
            yield return (from, to, dir);
            from = to;
        }
    }

    private IEnumerable<BozjaZone> Drs6Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        if (rule.Component is "WrathOfBozja" or "WrathOfBozjaBow" && drs6Wrath is { } w && rule.Component == drs6WrathComp)
        {
            if (!ReferenceEquals(w.Target, viewer))
            {
                var d = w.Target.Actor.Position - w.Source.Actor.Position;
                var rot = MathF.Atan2(d.X, d.Z);
                var isTank = JobRoleHelper.IsTank(viewer.Actor.ClassJob);
                GeometryTemplate shape = isTank
                    ? new WindurstInvertedConeTemplate(w.Source.Actor.Position, 60f, rot, 45f * MathConstants.DegToRad)
                    : Drs6WrathCone;
                yield return new($"drs6/{rule.Component}", rule.Component, w.Activation, shape,
                    isTank ? default : w.Source.Actor.Position, isTank ? 0f : rot);
            }
            yield break;
        }
        var idx = 0;
        foreach (var a in Drs6Visible(viewer, rule))
            if (a.Risky && a.Cast.Shape != null)
                yield return new($"drs6/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation,
                    a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation);
    }

    private IEnumerable<BozjaDamage> Drs6Damage(BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        if (rule.Component is "WrathOfBozja" or "WrathOfBozjaBow" && drs6Wrath is { } w && rule.Component == drs6WrathComp)
        {
            var mask = PartyMask(p => JobRoleHelper.IsTank(p.Actor.ClassJob));
            if (mask != 0)
                yield return new(mask, w.Activation, "Tankbuster");
        }
    }

    private IEnumerable<BozjaActor> Drs6ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        if (rule.Component is "WrathOfBozja" or "WrathOfBozjaBow" && drs6Wrath is { } w && rule.Component == drs6WrathComp
            && !ReferenceEquals(w.Target, viewer))
            yield return w.Target;
    }
}
