using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsShinryuParadox => Definition == ShinryuParadoxCatalog.Definition;
    internal bool HasShinryuDrawing => IsShinryuParadox && !Completed && Primary != null;

    private static readonly Vector3 ShinryuDefaultCenter = new(820f, 0f, -820f);
    private static readonly Vector3 ShinryuLaunchpad = new(820f, 0f, -826f);
    private static readonly IGeometryShape ShinryuDefaultArena = new RectangleGeometry(ShinryuDefaultCenter, 0f, 60f, 40f);
    private static readonly GeometryTemplate ShinryuLaunchPadStayDanger = new CircleTemplate(2f);
    private static readonly GeometryTemplate ShinryuLaunchPadDropDown = new DonutTemplate(6f, 100f);
    private static readonly GeometryTemplate ShinryuLaunchPadHopUp = new DonutTemplate(2f, 100f);
    private static readonly GeometryTemplate ShinryuLaunchPadTopDanger = new CircleTemplate(6f);
    private static readonly GeometryTemplate ShinryuStarflareRect = RayRectangleTemplate.Symmetric(10f, 60f);
    private static readonly GeometryTemplate ShinryuDarkNovaCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate ShinryuCosmicFlameCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate ShinryuAtomicRayRect = RayRectangleTemplate.Symmetric(15f, 60f);
    private static readonly GeometryTemplate[] ShinryuBurstShapes =
    [
        new CircleTemplate(10f),
        new DonutTemplate(10f, 20f),
        new DonutTemplate(20f, 30f),
    ];

    private float shinryuRadius = 30f;
    private ClipperPolygon? shinryuArenaPoly;
    private readonly List<BozjaCast> shinryuCosmicBreaths = [];
    private readonly List<BozjaCast> shinryuCosmicTails = [];
    private readonly List<BozjaCast> shinryuAtomicTails = [];
    private readonly List<BozjaCast> shinryuTwilightNebulas = [];
    private readonly int[] shinryuTwilightColors = [.. Enumerable.Repeat(-1, 64)];
    private readonly List<BozjaCast> shinryuStarflaresP1 = [];
    private readonly List<BozjaCast> shinryuStarflaresP2 = [];
    private readonly (bool Stay, DateTime Expiration, Vector3 LastPos)[] shinryuStayMove = new (bool, DateTime, Vector3)[64];
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Generation)> shinryuDarkNovas = [];
    private ulong shinryuCelestialForbidden;
    private readonly Dictionary<long, ulong> shinryuTowerMasks = [];
    private readonly List<(BozjaCast Cast, int Order)> shinryuBurst = [];
    private readonly List<BozjaExaflare> shinryuCosmicFlames = [];
    private readonly List<BozjaAoe> shinryuFlamesPublished = [];
    private int shinryuFlamesVersion, shinryuFlamesLastCount = -1, shinryuFlamesLastVersion = -1;
    private readonly List<(BozjaActor Caster, Vector3 Predicted, DateTime Activation, long Generation)> shinryuAtomicRays = [];
    private DateTime shinryuGyreChargeActivation;
    private readonly List<BozjaCast> shinryuSuperNovas = [];
    private int shinryuSuperNovaCasts;

    private BozjaRule ShinryuRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float ShinryuExtraCastTime(uint actionId) => actionId switch
    {
        49105 or 49106 or 49108 or 49109 or 49128 or 49129 or 49151 or 49152 or 49157 or 49158 => 1f,
        _ => 0f,
    };

    private static int ShinryuLevel(Vector3 pos) => pos.Y < -890f ? 0 : 1;

    private void ClearShinryuParadox()
    {
        shinryuRadius = 30f;
        shinryuArenaPoly = null;
        shinryuCosmicBreaths.Clear();
        shinryuCosmicTails.Clear();
        shinryuAtomicTails.Clear();
        shinryuTwilightNebulas.Clear();
        Array.Fill(shinryuTwilightColors, -1);
        shinryuStarflaresP1.Clear();
        shinryuStarflaresP2.Clear();
        Array.Clear(shinryuStayMove);
        shinryuDarkNovas.Clear();
        shinryuCelestialForbidden = 0;
        shinryuTowerMasks.Clear();
        shinryuBurst.Clear();
        shinryuCosmicFlames.Clear();
        shinryuFlamesPublished.Clear();
        shinryuFlamesVersion = 0;
        shinryuFlamesLastCount = shinryuFlamesLastVersion = -1;
        shinryuAtomicRays.Clear();
        shinryuGyreChargeActivation = default;
        shinryuSuperNovas.Clear();
        shinryuSuperNovaCasts = 0;
    }

    private bool ShinryuCombatCompleted()
        => IsShinryuParadox && Primary is { } p && (p.Destroyed || p.Actor.Dead)
            && Actors.Values.Where(a => a.Actor.Oid == 0x4D96).All(k => k.Destroyed || k.Actor.Dead);

    private void ShinryuStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsShinryuParadox || !Active)
            return;
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        if (!gain || slot < 0)
            return;
        switch (status.Id)
        {
            case 5352:
                shinryuTwilightColors[slot] = 1;
                break;
            case 5353:
                shinryuTwilightColors[slot] = 0;
                break;
            case 2852:
                shinryuCelestialForbidden |= 1UL << slot;
                break;
        }
    }

    private void ShinryuMap(byte index, uint state)
    {
        if (!IsShinryuParadox || !Active || index != 0x00)
            return;
        if (state == 0x00200010u)
        {
            var outline = BlackCatNormalArena.RectangleContour(ShinryuDefaultCenter, 30f, 20f);
            var hole = LindwurmNormalArena.PolygonContour(ShinryuLaunchpad, 6f, 26);
            var poly = ClipperPolygon.Difference([outline], [hole], out var center, out _, out _, out var radius);
            shinryuArenaPoly = poly;
            shinryuRadius = radius > 0f ? radius : 30f;
            Center = center;
            Arena = poly.ToArenaGeometry(center);
        }
        else if (state == 0x02000100u)
        {
            shinryuArenaPoly = null;
            shinryuRadius = 30f;
            Center = ShinryuDefaultCenter;
            Arena = ShinryuDefaultArena;
        }
    }

    private void ShinryuIcon(BozjaActor actor, uint icon)
    {
        if (!IsShinryuParadox || !Active)
            return;
        switch (icon)
        {
            case 682:
            {
                var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
                if (slot >= 0)
                    shinryuStayMove[slot] = (true, Now.AddSeconds(7d), actor.Actor.Position);
                break;
            }
            case 683:
            {
                var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
                if (slot >= 0)
                    shinryuStayMove[slot] = (false, Now.AddSeconds(7d), actor.Actor.Position);
                break;
            }
            case 344 when Primary != null:
                shinryuDarkNovas.Add((Primary, actor, Now.AddSeconds(5.1d), ++serial));
                break;
            case 305:
                shinryuSuperNovas.Add(new(++serial, ShinryuRule("SuperNova"), actor, actor.Actor.Position, 0f, Now.AddSeconds(6.1f))
                {
                    Target = actor,
                    ShapeOverride = ShinryuCosmicFlameCircle,
                });
                break;
            case 720:
            {
                var mov = actor.Actor.Position - actor.PrevPosition;
                var pos = actor.Actor.Position;
                var dt = Now.AddSeconds(5.3f);
                Vector3? predicted = null;
                if (Near2D(pos, 800f, -840f, 2f) && mov.X > 0f)
                    predicted = new(842.5f, pos.Y, -840f);
                else if (Near2D(pos, 826f, -840f, 2f) && mov.X < 0f)
                    predicted = new(812.5f, pos.Y, -840f);
                else if (Near2D(pos, 850f, -820f, 2f))
                    predicted = new(850f, pos.Y, mov.Z < 0f ? -806f : -834f);
                else if (Near2D(pos, 850f, -832f, 2f))
                    predicted = new(850f, pos.Y, -820f);
                else if (Near2D(pos, 814f, -840f, 2f) && mov.X > 0f)
                    predicted = new(827.5f, pos.Y, -840f);
                if (predicted is { } pred)
                    shinryuAtomicRays.Add((actor, pred, dt, ++serial));
                break;
            }
        }

        static bool Near2D(Vector3 p, float x, float z, float eps)
        {
            var dx = p.X - x;
            var dz = p.Z - z;
            return dx * dx + dz * dz <= eps * eps;
        }
    }

    private bool StartShinryu(BozjaActor actor, BozjaRule rule)
    {
        if (!IsShinryuParadox)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "CosmicBreath":
                shinryuCosmicBreaths.Add(NewCast(actor, rule, spell));
                return true;
            case "CosmicTail":
                shinryuCosmicTails.Add(NewCast(actor, rule, spell));
                return true;
            case "AtomicTail":
                shinryuAtomicTails.Add(NewCast(actor, rule, spell));
                return true;
            case "TwilightNebula":
                shinryuTwilightNebulas.Add(NewCast(actor, rule, spell));
                return true;
            case "UpDownCounter":
                return true;
            case "StarflareTimeGroups":
                shinryuStarflaresP1.Add(NewCast(actor, rule, spell));
                shinryuStarflaresP1.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "StarflareTimeGroupsP2":
                shinryuStarflaresP2.Add(NewCast(actor, rule, spell));
                shinryuStarflaresP2.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "CelestialTrail":
            {
                var cast = NewCast(actor, rule, spell);
                Casts.Add(cast);
                foreach (var t in Towers)
                    shinryuTowerMasks[t.Generation] = shinryuCelestialForbidden;
                return true;
            }
            case "Burst" when aid == 49171:
                shinryuBurst.Add((new(++serial, rule, actor, spell.Location, 0f, Activation(actor)) { ShapeOverride = ShinryuBurstShapes[0] }, 0));
                return true;
            case "CosmicFlame" when aid == 49168:
                shinryuCosmicFlames.Add(new(new(++serial, rule, actor, actor.Actor.Position, actor.Actor.Rotation, Activation(actor))
                {
                    ShapeOverride = ShinryuCosmicFlameCircle,
                }, WindurstArenaHelper.Direction(actor.Actor.Rotation) * 8f, 8, 3, 2.1f));
                ++shinryuFlamesVersion;
                return true;
            case "GyreCharge" when aid == 49128:
                shinryuGyreChargeActivation = Activation(actor, 6.3f);
                return true;
            case "AtomicRayCast" when aid == 49165:
                shinryuAtomicRays.RemoveAll(p => ReferenceEquals(p.Caster, actor));
                return false;
        }
        return false;

        BozjaCast NewCast(BozjaActor caster, BozjaRule r, ReplayCast s) => new(++serial, r, caster, s.Location, s.Rotation ?? caster.Actor.Rotation, Activation(caster));
    }

    private bool FinishShinryu(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsShinryuParadox)
            return false;
        switch (rule.Component)
        {
            case "CosmicBreath":
            case "CosmicTail":
            case "AtomicTail":
            case "TwilightNebula":
            case "UpDownCounter":
            case "Burst":
            case "CosmicFlame":
            case "GyreCharge":
                return true;
            case "StarflareTimeGroups":
                shinryuStarflaresP1.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "StarflareTimeGroupsP2":
                shinryuStarflaresP2.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
        }
        return false;
    }

    private void ShinryuEffect(ulong source, uint action)
    {
        if (!IsShinryuParadox || !Active)
            return;
        switch (action)
        {
            case 49107:
                shinryuCosmicBreaths.RemoveAll(c => c.Source.Actor.Id == source);
                break;
            case 49110:
                shinryuCosmicTails.RemoveAll(c => c.Source.Actor.Id == source);
                break;
            case 49130:
                shinryuAtomicTails.RemoveAll(c => c.Source.Actor.Id == source);
                break;
            case 49115:
                shinryuTwilightNebulas.Clear();
                break;
            case 49121 or 49161:
                Array.Clear(shinryuStayMove);
                break;
            case 49136:
                if (shinryuDarkNovas.Count > 0)
                    shinryuDarkNovas.RemoveAt(0);
                break;
            case 49171 or 49172 or 49173:
            {
                var order = action switch
                {
                    49171u => 0,
                    49172u => 1,
                    _ => 2,
                };
                if (Actors.GetValueOrDefault(source) is { } caster)
                {
                    var pos = caster.Actor.Position;
                    var idx = shinryuBurst.FindIndex(s => s.Order == order && AlmostEqual(s.Cast.Origin, pos));
                    if (idx >= 0)
                    {
                        if (order == 2) shinryuBurst.RemoveAt(idx);
                        else shinryuBurst[idx] = (shinryuBurst[idx].Cast with
                        {
                            Generation = ++serial,
                            ShapeOverride = ShinryuBurstShapes[order + 1],
                            Activation = Now.AddSeconds(2d),
                        }, order + 1);
                    }
                }
                break;
            }
            case 49168 or 49169:
                if (Actors.GetValueOrDefault(source) is { } flameCaster)
                {
                    var pos = flameCaster.Actor.Position;
                    var idx = shinryuCosmicFlames.FindIndex(l => AlmostEqual(l.Cast.Origin, pos));
                    if (idx >= 0)
                    {
                        var line = shinryuCosmicFlames[idx];
                        line.Cast = line.Cast with
                        {
                            Generation = ++serial,
                            Origin = pos + line.Advance,
                            Activation = Now.AddSeconds(line.Interval),
                        };
                        if (--line.Left <= 0)
                            shinryuCosmicFlames.RemoveAt(idx);
                        ++shinryuFlamesVersion;
                    }
                }
                break;
            case 49133:
                shinryuGyreChargeActivation = default;
                break;
            case 49183:
                ++shinryuSuperNovaCasts;
                if (shinryuSuperNovaCasts >= 3)
                    shinryuSuperNovas.Clear();
                break;
        }
    }

    private void UpdateShinryu()
    {
        if (!IsShinryuParadox)
            return;
        for (var i = shinryuDarkNovas.Count - 1; i >= 0; --i)
            if (shinryuDarkNovas[i].Target.Actor.Dead)
                shinryuDarkNovas.RemoveAt(i);
        if (shinryuFlamesLastCount != shinryuCosmicFlames.Count || shinryuFlamesLastVersion != shinryuFlamesVersion)
        {
            shinryuFlamesLastCount = shinryuCosmicFlames.Count;
            shinryuFlamesLastVersion = shinryuFlamesVersion;
            shinryuFlamesPublished.Clear();
            BozjaExaflarePublication.Publish(shinryuCosmicFlames, Now, shinryuFlamesPublished, ref serial);
        }
    }

    private (int DangerFloor, BozjaCast Cast)[] ShinryuFloorAoes(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "CosmicBreath" && shinryuCosmicBreaths.Count > 0)
            return [(1, shinryuCosmicBreaths[0])];
        if (rule.Component == "CosmicTail" && shinryuCosmicTails.Count > 0)
            return [(0, shinryuCosmicTails[0])];
        if (rule.Component == "AtomicTail" && shinryuAtomicTails.Count > 0)
            return [(0, shinryuAtomicTails[0])];
        if (rule.Component == "TwilightNebula" && shinryuTwilightNebulas.Count > 0)
        {
            var slot = Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
            if (slot < 0)
                return [];
            var danger = 1 - shinryuTwilightColors[slot];
            return danger > 1 ? [] : [(danger, shinryuTwilightNebulas[0])];
        }
        return [];
    }

    private static GeometryTemplate ShinryuFloorShape(int danger, int floor) => (danger, floor) switch
    {
        (1, 0) => ShinryuLaunchPadStayDanger,
        (1, 1) => ShinryuLaunchPadDropDown,
        (0, 0) => ShinryuLaunchPadHopUp,
        _ => ShinryuLaunchPadTopDanger,
    };

    private IEnumerable<BozjaCast> ShinryuTimewindowGroup(List<BozjaCast> list)
    {
        if (list.Count == 0)
            yield break;
        var deadline = list[0].Activation.AddSeconds(1d);
        for (var i = 0; i < list.Count && list[i].Activation < deadline; ++i)
            yield return list[i];
    }

    private IEnumerable<BozjaAoe> ShinryuVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsShinryuParadox)
            yield break;
        switch (rule.Component)
        {
            case "CosmicBreath":
            case "CosmicTail":
            case "AtomicTail":
            case "TwilightNebula":
                if (viewer != null)
                {
                    var floor = ShinryuLevel(viewer.Actor.Position);
                    foreach (var (danger, cast) in ShinryuFloorAoes(viewer, rule))
                        yield return new(cast with
                        {
                            Origin = ShinryuLaunchpad,
                            Rotation = 0f,
                            ShapeOverride = ShinryuFloorShape(danger, floor),
                            Activation = cast.Source.Cast != null ? Activation(cast.Source) : cast.Activation,
                        }, false);
                }
                break;
            case "StarflareTimeGroups":
                foreach (var c in ShinryuTimewindowGroup(shinryuStarflaresP1))
                    yield return new(c, false);
                break;
            case "StarflareTimeGroupsP2":
                foreach (var c in ShinryuTimewindowGroup(shinryuStarflaresP2))
                    yield return new(c, false);
                break;
            case "Burst":
                foreach (var (cast, _) in shinryuBurst)
                    yield return new(cast, false);
                break;
            case "CosmicFlame":
                foreach (var aoe in shinryuFlamesPublished)
                    yield return aoe;
                break;
            case "AtomicRay":
                foreach (var (caster, pred, act, gen) in shinryuAtomicRays)
                    yield return new(new(gen, rule, caster, pred, caster.Actor.Rotation, act) { ShapeOverride = ShinryuAtomicRayRect }, false);
                break;
        }
    }

    internal IEnumerable<(Vector3 Origin, float Radius, bool Filled)> ShinryuDarkNovaOutlines(BozjaRule rule)
    {
        if (!IsShinryuParadox || !Active || rule.Component != "DarkNova" || Primary is { Actor.Dead: true })
            yield break;
        foreach (var (_, target, _, _) in shinryuDarkNovas)
            yield return (target.Actor.Position, 6f, false);
    }

    private IEnumerable<BozjaHint> ShinryuHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShinryuParadox)
            yield break;
        switch (rule.Component)
        {
            case "DarkNova":
            {
                var own = shinryuDarkNovas.Any(b => ReferenceEquals(b.Target, viewer) && Members().Any(m =>
                    !ReferenceEquals(m, viewer) && DistanceSquared(m.Actor.Position, viewer.Actor.Position) <= 36f));
                var other = shinryuDarkNovas.Any(b => !ReferenceEquals(b.Target, viewer) &&
                    DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= 36f);
                if (own) yield return new("Bait away from raid!");
                if (other) yield return new("GTFO from baited aoe!");
                break;
            }
            case "SuperNova":
                foreach (var h in UniformStackHints(viewer, shinryuSuperNovas, 6f, minSize: 8))
                    yield return h;
                break;
            case "VortexStayMove":
            {
                var slot = Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
                if (slot >= 0 && shinryuStayMove[slot].Expiration != default)
                {
                    var state = shinryuStayMove[slot];
                    yield return state.Stay
                        ? new("Stop everything!", viewer.Actor.Cast != null || viewer.Actor.TargetId != 0)
                        : new("Move!", viewer.Actor.Position.Y == viewer.PrevPosition.Y);
                    if (viewer.Actor.Dead)
                        shinryuStayMove[slot] = default;
                }
                break;
            }
        }
    }

    internal (string Mode, DateTime Activation)? ShinryuSpecialMode(BozjaActor viewer)
    {
        if (!IsShinryuParadox || !Active)
            return null;
        var slot = ViewerSlot(viewer);
        return slot is >= 0 and < 64 && shinryuStayMove[slot].Expiration != default
            ? (shinryuStayMove[slot].Stay ? "Pyretic" : "Freezing", shinryuStayMove[slot].Expiration)
            : null;
    }

    private IEnumerable<BozjaZone> ShinryuNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShinryuParadox)
            yield break;
        switch (rule.Component)
        {
            case "CosmicBreath":
            case "CosmicTail":
            case "AtomicTail":
            case "TwilightNebula":
            {
                var floor = ShinryuLevel(viewer.Actor.Position);
                foreach (var (danger, cast) in ShinryuFloorAoes(viewer, rule))
                    yield return new($"shinryu/floor/{rule.Component}/{cast.Generation}", rule.Component,
                        cast.Source.Cast != null ? Activation(cast.Source) : cast.Activation,
                        ShinryuFloorShape(danger, floor), ShinryuLaunchpad, 0f);
                break;
            }
            case "StarflareTimeGroups":
                foreach (var c in ShinryuTimewindowGroup(shinryuStarflaresP1))
                    yield return new($"shinryu/starflare/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "StarflareTimeGroupsP2":
                foreach (var c in ShinryuTimewindowGroup(shinryuStarflaresP2))
                    yield return new($"shinryu/starflarep2/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "DarkNova" when Primary is { Actor.Dead: false }:
                foreach (var (_, target, act, gen) in shinryuDarkNovas)
                {
                    if (!ReferenceEquals(target, viewer))
                        yield return new($"shinryu/darknova/{gen}", rule.Component, act, ShinryuDarkNovaCircle, target.Actor.Position, 0f);
                    else
                        foreach (var m in Members())
                            if (!ReferenceEquals(m, viewer))
                                yield return new($"shinryu/darknova/own/{gen}/{m.BirthOrder}", rule.Component, act,
                                    ShinryuDarkNovaCircle, m.Actor.Position, 0f);
                }
                break;
            case "Burst":
                foreach (var (cast, _) in shinryuBurst)
                    yield return new($"shinryu/burst/{cast.Generation}", rule.Component, cast.Activation, cast.Shape, cast.Origin, 0f);
                break;
            case "CosmicFlame":
                foreach (var aoe in shinryuFlamesPublished)
                    yield return new($"shinryu/flame/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "AtomicRay":
                foreach (var (caster, pred, act, gen) in shinryuAtomicRays)
                    yield return new($"shinryu/atomicray/{gen}", rule.Component, act, ShinryuAtomicRayRect, pred, caster.Actor.Rotation);
                break;
            case "SuperNova":
                foreach (var z in UniformStackNavigation(viewer, "shinryu/supernova", rule, shinryuSuperNovas, 6f))
                    yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> ShinryuDamage(BozjaRule rule)
    {
        if (!IsShinryuParadox)
            yield break;
        switch (rule.Component)
        {
            case "DarkNova" when shinryuDarkNovas.Count > 0 && Primary is { Actor.Dead: false }:
            {
                ulong mask = 0;
                foreach (var (_, target, _, _) in shinryuDarkNovas)
                    if (Party.FirstOrDefault(p => p.EntityId == target.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0)
                    yield return new(mask, shinryuDarkNovas[0].Activation, "Raidwide");
                break;
            }
            case "GyreCharge" when shinryuGyreChargeActivation != default:
            {
                ulong all = 0;
                foreach (var p in Party)
                    if (p.Slot is >= 0 and < 64)
                        all |= 1UL << p.Slot;
                if (all != 0)
                    yield return new(all, shinryuGyreChargeActivation, "Raidwide");
                break;
            }
        }
    }

    internal bool ShinryuCanSoak(BozjaCast tower, BozjaActor actor)
    {
        var slot = ViewerSlot(actor);
        return slot is >= 0 and < 64 && (!shinryuTowerMasks.TryGetValue(tower.Generation, out var mask) || (mask & (1UL << slot)) == 0);
    }

    internal IEnumerable<BozjaActor> ShinryuDrawEnemies()
    {
        if (!HasShinryuDrawing)
            yield break;
        if (Primary != null)
            yield return Primary;
        foreach (var hk in Actors.Values.Where(a => a.Actor.Oid == 0x4D96).OrderBy(a => a.BirthOrder))
            yield return hk;
    }

    internal int? ShinryuTargetPriority(BozjaActor? viewer, ReplayActorState actor)
    {
        var level = viewer != null ? ShinryuLevel(viewer.Actor.Position) : 1;
        return actor.Oid switch
        {
            0x4D92 => level == 0 ? -2 : 0,
            0x4D93 => level == 0 ? 0 : -2,
            _ => null,
        };
    }
}
