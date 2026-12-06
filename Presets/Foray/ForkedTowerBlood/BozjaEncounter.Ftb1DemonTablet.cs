using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private sealed record FtbOffsetRectTemplate(float Width, float LenFront, float LenBack) : GeometryTemplate
    {
        public override GeometryKind Kind => GeometryKind.Rectangle;
        public override IGeometryShape Resolve(Vector3 position, float rotation, float? lengthOverride)
        {
            var lenFront = lengthOverride ?? LenFront;
            var (sin, cos) = MathF.SinCos(rotation);
            var shift = (lenFront - LenBack) * 0.5f;
            return new RectangleGeometry(position + new Vector3(sin * shift, 0f, cos * shift), rotation, Width, lenFront + LenBack);
        }
    }

    private static readonly GeometryTemplate Ftb1LacunateShape = new FtbOffsetRectTemplate(30f, 34f, 3f);
    private static readonly GeometryTemplate Ftb1CometCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate Ftb1CometeorCircle = new CircleTemplate(43f);
    private static readonly GeometryTemplate Ftb1MeteorOutline = new CircleTemplate(2f);
    private static readonly GeometryTemplate Ftb1GravityCircle = new CircleTemplate(4f);

    private readonly List<EwExBait> ftb1ChiselBaits = [];
    private int ftb1RotateCounter;
    private BozjaCast? ftb1LacunateAoe;
    private readonly List<(BozjaActor Source, Vector3 Origin, float Rotation, DateTime Activation)> ftb1LandingKbs = [];
    private readonly List<FtbOpenWorldTower> ftb1DemonographTowers = [];
    internal readonly List<FtbOpenWorldTower> ftb1GravityGround = [];
    private readonly List<FtbOpenWorldTower> ftb1GravityFlying = [];
    private readonly HashSet<ulong> ftb1LevitatingIds = [];
    private readonly HashSet<ulong> ftb1GroundedIds = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> ftb1EraseGravityAoes = [];
    private BozjaActor? ftb1Meteor;
    internal readonly List<EwExBait> ftb1CometeorBaits = [];
    private readonly List<EwExStackEntry> ftb1CometStacks = [];
    private readonly List<(BozjaActor Target, float DirRad, DateTime Activation)> ftb1CometKbs = [];
    internal int ftb1CometFinishedStacks;
    private DateTime ftb1Dark2Act;
    internal int ftb1Dark2Casts;
    private readonly List<BozjaActor> ftb1DispelTargets = [];

    private void ClearFtb1()
    {
        ftb1ChiselBaits.Clear();
        ftb1RotateCounter = 0;
        ftb1LacunateAoe = null;
        ftb1LandingKbs.Clear();
        ftb1DemonographTowers.Clear();
        ftb1GravityGround.Clear();
        ftb1GravityFlying.Clear();
        ftb1LevitatingIds.Clear();
        ftb1GroundedIds.Clear();
        ftb1EraseGravityAoes.Clear();
        ftb1Meteor = null;
        ftb1CometeorBaits.Clear();
        ftb1CometStacks.Clear();
        ftb1CometKbs.Clear();
        ftb1CometFinishedStacks = 0;
        ftb1Dark2Act = default;
        ftb1Dark2Casts = 0;
        ftb1DispelTargets.Clear();
    }

    private void ClearFtb1Rule(string name)
    {
        switch (name)
        {
            case "DemonicDarkII": ftb1Dark2Act = default; ftb1Dark2Casts = 0; break;
            case "OccultChisel": ftb1ChiselBaits.Clear(); break;
            case "LacunateStream": ftb1RotateCounter = 0; ftb1LacunateAoe = null; break;
            case "LandingKnockback": ftb1LandingKbs.Clear(); break;
            case "DemonographTowers": ftb1DemonographTowers.Clear(); break;
            case "GravityTowers":
                ftb1GravityGround.Clear();
                ftb1GravityFlying.Clear();
                ftb1LevitatingIds.Clear();
                ftb1GroundedIds.Clear();
                break;
            case "EraseGravity": ftb1EraseGravityAoes.Clear(); break;
            case "PortentousCometeorBait": ftb1CometeorBaits.Clear(); break;
            case "PortentousComet": ftb1CometStacks.Clear(); ftb1CometFinishedStacks = 0; break;
            case "PortentousCometKnockback": ftb1CometKbs.Clear(); break;
            case "DarkDefenses": ftb1DispelTargets.Clear(); break;
        }
    }

    private void ReplayFtb1Rule(BozjaRule rule)
    {
        if (rule.Component == "GravityTowers")
        {
            ftb1LevitatingIds.Clear();
            ftb1GroundedIds.Clear();
            foreach (var id in FtbAllOpenWorldSoakerIds())
                ftb1GroundedIds.Add(id);
        }
        else if (rule.Component == "PortentousCometeorBait" && ftb1Meteor == null)
        {
            ftb1Meteor = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EBD76u);
        }
    }

    private void UpdateFtb1() { }

    private void Ftb1ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x1EBD76u)
            ftb1Meteor = actor;
    }

    private void Ftb1ActorDestroyed(BozjaActor actor)
    {
        if (ReferenceEquals(ftb1Meteor, actor))
            ftb1Meteor = null;
        ftb1DispelTargets.Remove(actor);
    }

    private void Ftb1MapEffect(byte index, uint state)
    {
        if (!FbHas("ArenaChanges"))
            return;
        if (index == 0x00)
        {
            if (state == 0x00020001u)
            {
                Arena = ForkedBloodCatalog.Ftb1DefaultArena;
                Center = ForkedBloodCatalog.Ftb1DefaultCenter;
                fbSampleRadius = ForkedBloodCatalog.Ftb1DefaultRadius;
            }
            else if (state == 0x00080004u)
            {
                Arena = ForkedBloodCatalog.Ftb1CompleteArena;
                Center = ForkedBloodCatalog.Ftb1Center;
                fbSampleRadius = 33f;
            }
        }
        else if (index == 0x01 && state == 0x00020001u)
        {
            Arena = ForkedBloodCatalog.Ftb1RotationArena;
            Center = ForkedBloodCatalog.Ftb1RotationCenter;
            fbSampleRadius = ForkedBloodCatalog.Ftb1RotationRadius;
        }
    }

    private void Ftb1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Wants(string c) => (onlyRule == null || onlyRule.Component == c) && FbHas(c);
        if (status.Id == 4354u && Wants("PortentousCometeorBait"))
        {
            if (gain && !ftb1CometeorBaits.Any(b => ReferenceEquals(b.Target, actor)))
                ftb1CometeorBaits.Add(new(Primary!, actor, Ftb1CometeorCircle, Now.AddSeconds(12d)));
        }
        else if (status.Id == 4355u && Wants("DarkDefenses"))
        {
            if (gain)
            {
                if (!ftb1DispelTargets.Contains(actor)) ftb1DispelTargets.Add(actor);
            }
            else
            {
                ftb1DispelTargets.Remove(actor);
            }
        }
    }

    private bool StartFtb1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DemonicDarkII" when spell.ActionId == 41734u:
                ftb1Dark2Act = FbCastFinish(actor, 0.8d);
                return true;
            case "OccultChisel" when spell.ActionId == 41736u && Actors.GetValueOrDefault(spell.TargetId) is { } chiselTarg:
                ftb1ChiselBaits.Add(new(actor, chiselTarg, new CircleTemplate(5f), FbCastFinish(actor)));
                return true;
            case "LacunateStream" when spell.ActionId is 41729u or 41730u:
                if (++ftb1RotateCounter == 2)
                {
                    var rot = (spell.Rotation ?? actor.Actor.Rotation) + (spell.ActionId == 41730u ? 90f : -90f) * MathConstants.DegToRad;
                    var origin = spell.Location with { Y = 0f };
                    ftb1LacunateAoe = SbExMakeCast(rule, actor, Ftb1LacunateShape, origin, rot, FbCastFinish(actor, 4.2d));
                }
                return true;
            case "LandingKnockback" when spell.ActionId == 43794u:
                ftb1LandingKbs.Add((actor, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, FbCastFinish(actor)));
                return true;
            case "DemonographTowers" when spell.ActionId == 41720u:
                ftb1DemonographTowers.Add(new(spell.Location with { Y = 0f }, 4f, 4, 8, null, FbCastFinish(actor)));
                return true;
            case "GravityTowers" when spell.ActionId is 41713u or 41711u:
                var flying = spell.ActionId == 41713u;
                (flying ? ftb1GravityFlying : ftb1GravityGround).Add(new(spell.Location with { Y = 0f }, 4f, 4, 8,
                    flying ? ftb1LevitatingIds : ftb1GroundedIds, FbCastFinish(actor)));
                return true;
            case "EraseGravity" when spell.ActionId == 41707u:
                ftb1EraseGravityAoes.Add((spell.Location with { Y = 0f }, FbCastFinish(actor)));
                return true;
            case "PortentousCometeorBait" when spell.ActionId == 41702u:
                ftb1CometeorBaits.Clear();
                return true;
            case "PortentousComet" when spell.ActionId is 41703u or 41704u && Actors.GetValueOrDefault(spell.TargetId) is { } cometStackTarg:
                ftb1CometStacks.Add(new(cometStackTarg, 4f, FbCastFinish(actor), 12, 12, 0));
                return true;
            case "PortentousCometKnockback" when spell.ActionId is 41703u or 41704u && Actors.GetValueOrDefault(spell.TargetId) is { } cometKbTarg:
                ftb1CometKbs.Add((cometKbTarg, spell.ActionId == 41703u ? 180f * MathConstants.DegToRad : 0f, FbCastFinish(actor)));
                return true;
        }
        return true;
    }

    private bool FinishFtb1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "OccultChisel" when spell.ActionId == 41736u:
                ftb1ChiselBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                return true;
            case "LandingKnockback" when spell.ActionId == 43794u:
                ftb1LandingKbs.RemoveAll(k => ReferenceEquals(k.Source, actor));
                return true;
            case "DemonographTowers" when spell.ActionId == 41720u:
                if (ftb1DemonographTowers.Count > 0) ftb1DemonographTowers.RemoveAt(0);
                return true;
            case "GravityTowers" when spell.ActionId is 41713u or 41711u:
                IncFbCount("GravityTowers");
                return true;
            case "EraseGravity" when spell.ActionId == 41707u:
                IncFbCount("EraseGravity");
                return true;
            case "PortentousComet" when spell.ActionId is 41703u or 41704u:
                if (ftb1CometStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId) > 0)
                    ++ftb1CometFinishedStacks;
                return true;
            case "PortentousCometKnockback" when spell.ActionId is 41703u or 41704u:
                ftb1CometKbs.RemoveAll(k => k.Target.Actor.Id == spell.TargetId);
                return true;
        }
        return true;
    }

    private void Ftb1Effect(BozjaActor caster, uint action, ulong mainTarget, Vector3 position, ReadOnlySpan<ulong> targets)
    {
        if (FbHas("DemonicDarkII"))
            FtbRaidwideEffect(ref ftb1Dark2Act, ref ftb1Dark2Casts, action, 41903u);
        if (action == 41736u && FbHas("OccultChisel")) IncFbCount("OccultChisel");
        if (action == 43794u && FbHas("LandingKnockback")) IncFbCount("LandingKnockback");
        if (action == 41720u && FbHas("DemonographTowers")) IncFbCount("DemonographTowers");
        if (action == 41726u && FbHas("LacunateStream"))
            IncFbCount("LacunateStream");
        if (action == 41707u && FbHas("GravityTowers"))
        {
            for (var i = 0; i < targets.Length; ++i)
            {
                var tid = targets[i];
                ftb1LevitatingIds.Add(tid);
                ftb1GroundedIds.Remove(tid);
            }
        }
    }

    private IEnumerable<FtbOpenWorldTower> Ftb1ActiveGravityTowers(BozjaActor viewer)
        => ftb1GroundedIds.Contains(viewer.Actor.Id) ? ftb1GravityGround : ftb1GravityFlying;

    private IEnumerable<BozjaAoe> Ftb1Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "OccultChisel":
                foreach (var a in EwExBaitVisible(viewer, rule, ftb1ChiselBaits, true, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "LacunateStream" when ftb1LacunateAoe != null:
                yield return new(ftb1LacunateAoe, false);
                break;
            case "EraseGravity":
                foreach (var (origin, act) in ftb1EraseGravityAoes)
                    yield return new(SbExMakeCast(rule, Primary!, Ftb1GravityCircle, origin, 0f, act), false, SafeColor: true);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ftb1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "OccultChisel":
                foreach (var o in EwExBaitOutlines(viewer, rule, ftb1ChiselBaits, true, false)) yield return o;
                break;
            case "DemonographTowers":
                foreach (var o in FtbOpenWorldTowerOutlines(viewer, rule, ftb1DemonographTowers)) yield return o;
                break;
            case "GravityTowers":
                foreach (var o in FtbOpenWorldTowerOutlines(viewer, rule, Ftb1ActiveGravityTowers(viewer))) yield return o;
                break;
            case "PortentousCometeorBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, ftb1CometeorBaits, true, onlyShowOutlines: true)) yield return o;
                if (ftb1CometeorBaits.Any(b => ReferenceEquals(b.Target, viewer)) && ftb1Meteor != null)
                    yield return (SbExMakeCast(rule, ftb1Meteor, Ftb1MeteorOutline, ftb1Meteor.Actor.Position with { Y = 0f }, 0f, ftb1CometeorBaits[0].Activation), false);
                break;
            case "PortentousComet":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ftb1CometStacks, [])) yield return o;
                break;
        }
    }

    private IEnumerable<BozjaHint> Ftb1Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "OccultChisel":
                foreach (var h in EwExBaitHints(viewer, ftb1ChiselBaits, true, 0)) yield return h;
                break;
            case "LandingKnockback":
                if (Ftb1Movements(viewer, rule).Any(m => Ftb1LandingDestinationUnsafe(m.To)))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "DemonographTowers":
                foreach (var h in FtbOpenWorldTowerHints(viewer, ftb1DemonographTowers)) yield return h;
                break;
            case "GravityTowers":
                foreach (var h in FtbOpenWorldTowerHints(viewer, Ftb1ActiveGravityTowers(viewer))) yield return h;
                break;
            case "PortentousCometeorBait":
                if (ftb1CometeorBaits.Any(b => ReferenceEquals(b.Target, viewer)))
                    yield return new("Take bait to side with meteor!", true);
                break;
            case "PortentousComet":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ftb1CometStacks, [])) yield return h;
                break;
            case "PortentousCometKnockback":
                if (Ftb1Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "DarkDefenses" when ftb1DispelTargets.Count > 0:
                yield return new($"Dispel {ftb1DispelTargets[0].Actor.Name}!", true);
                break;
        }
    }

    private IEnumerable<string> Ftb1GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "DemonicDarkII" && ftb1Dark2Act != default)
            yield return "Raidwide";
        else if (rule.Component == "OccultChisel" && ftb1ChiselBaits.Count > 0)
            yield return "Tankbuster cleave";
        else if (rule.Component == "EraseGravity" && ftb1EraseGravityAoes.Count > 0)
            yield return "Stand under a statue if assigned for floating towers!";
    }

    private bool Ftb1LandingDestinationUnsafe(Vector3 pos)
        => !Arena.Contains(pos, 0f) || Casts.Any(c => c.Rule.Component == "RayOfIgnorance" && c.Contains(pos));

    private IEnumerable<(Vector3 From, Vector3 To)> Ftb1Movements(BozjaActor viewer, BozjaRule rule)
    {
        var pos = viewer.Actor.Position with { Y = 0f };
        switch (rule.Component)
        {
            case "LandingKnockback" when ftb1LandingKbs.Count != 0:
                var vSlot = SbExSlot(viewer);
                if (vSlot >= 0 && EwExIsKnockbackImmune(viewer, ftb1LandingKbs[0].Activation))
                    yield break;
                var poly = ReferenceEquals(Arena, ForkedBloodCatalog.Ftb1RotationArena)
                    ? ForkedBloodCatalog.Ftb1RotationPoly
                    : ReferenceEquals(Arena, ForkedBloodCatalog.Ftb1DefaultArena)
                        ? ForkedBloodCatalog.Ftb1DefaultPoly
                        : null;
                foreach (var kb in ftb1LandingKbs)
                {
                    var (sin, cos) = EwExDir(kb.Rotation);
                    if (!SbExRectCheck(pos, kb.Origin, sin, cos, 30f, 0f, 15f))
                        continue;
                    var dir = new Vector3(sin, 0f, cos);
                    var dist = poly != null
                        ? MathF.Min(25f, SbExRayBounds(poly, Center, pos, dir) + 0.001f)
                        : Ftb1CompleteRectRayDist(pos, dir, 25f);
                    if (dist > 0f)
                        yield return (pos, pos + dist * dir);
                }
                break;
            case "PortentousCometKnockback" when ftb1LandingKbs.Count == 0 && ftb1CometKbs.Count != 0:
                var isTarget = ftb1CometKbs.Any(k => ReferenceEquals(k.Target, viewer));
                foreach (var kb in ftb1CometKbs)
                {
                    if ((isTarget && ReferenceEquals(kb.Target, viewer))
                        || (!isTarget && SbExInCircle(pos, kb.Target.Actor.Position, 4f)))
                    {
                        var (sin, cos) = EwExDir(kb.DirRad);
                        var dir = new Vector3(sin, 0f, cos);
                        var dist = 13f;
                        if (SbExRectCheck(pos + 13f * dir, Center, 0f, 1f, 3f, 3f, 15f))
                        {
                            var delta = (Center with { Y = 0f }) + 6f * dir - pos;
                            dist = delta.Length();
                        }
                        yield return (pos, pos + dist * dir);
                        yield break;
                    }
                }
                break;
        }
    }

    private float Ftb1CompleteRectRayDist(Vector3 origin, Vector3 dir, float maxDist)
    {
        var hit = maxDist;
        var minX = Center.X - 15f;
        var maxX = Center.X + 15f;
        var minZ = Center.Z - 33f;
        var maxZ = Center.Z + 33f;
        if (dir.X > 1e-6f) hit = MathF.Min(hit, (maxX - origin.X) / dir.X);
        else if (dir.X < -1e-6f) hit = MathF.Min(hit, (minX - origin.X) / dir.X);
        if (dir.Z > 1e-6f) hit = MathF.Min(hit, (maxZ - origin.Z) / dir.Z);
        else if (dir.Z < -1e-6f) hit = MathF.Min(hit, (minZ - origin.Z) / dir.Z);
        return MathF.Max(0f, hit);
    }

    private IEnumerable<BozjaZone> Ftb1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "OccultChisel":
                foreach (var z in EwExBaitNavigation(viewer, rule, ftb1ChiselBaits, true)) yield return z;
                break;
            case "LacunateStream" when ftb1LacunateAoe != null:
                var (lsin, lcos) = EwExDir(ftb1LacunateAoe.Rotation);
                yield return new($"fb/LacunateStream/{ftb1LacunateAoe.Generation}", rule.Component, ftb1LacunateAoe.Activation,
                    new SbExRectSdfTemplate(ftb1LacunateAoe.Origin, lsin, lcos, 34f, 3f, 15f), ftb1LacunateAoe.Origin, 0f);
                break;
            case "LandingKnockback" when ftb1LandingKbs.Count != 0:
                var ray = Casts.FirstOrDefault(c => c.Rule.Component == "RayOfIgnorance");
                if (ray != null && ray.Contains(viewer.Actor.Position))
                    yield break;
                var kb0 = ftb1LandingKbs[0];
                if (EwExIsKnockbackImmune(viewer, kb0.Activation))
                    yield break;
                var pos = viewer.Actor.Position;
                foreach (var kb in ftb1LandingKbs)
                {
                    var (sin, cos) = EwExDir(kb.Rotation);
                    if (!SbExRectCheck(pos, kb.Origin, sin, cos, 30f, 0f, 15f))
                        continue;
                    var anchor = (Center with { Y = 0f }) + new Vector3(3f * sin, 0f, 3f * cos);
                    yield return new("fb/LandingKnockback", rule.Component, kb0.Activation,
                        new SbExInvertedRectSdfTemplate(anchor, sin, cos, 5f, 0f, 15f), anchor, kb.Rotation);
                    yield break;
                }
                break;
            case "DemonographTowers":
                foreach (var z in FtbOpenWorldTowerNavigation(viewer, rule, ftb1DemonographTowers, "fb/DemonographTowers", prioritizeInsufficient: true))
                    yield return z;
                break;
            case "GravityTowers":
                foreach (var z in FtbOpenWorldTowerNavigation(viewer, rule, Ftb1ActiveGravityTowers(viewer), "fb/GravityTowers"))
                    yield return z;
                break;
            case "EraseGravity" when ftb1EraseGravityAoes.Count != 0:
                foreach (var t in Ftb1ActiveGravityTowers(viewer))
                    if (FtbTowerNumInside(t) < 8)
                        yield break;
                var invs = new ISbExDistanceTemplate[ftb1EraseGravityAoes.Count];
                for (var i = 0; i < ftb1EraseGravityAoes.Count; ++i)
                    invs[i] = new SbExInvertedCircleSdfTemplate(ftb1EraseGravityAoes[i].Origin, 4f);
                yield return new("fb/EraseGravity", rule.Component, ftb1EraseGravityAoes[0].Activation,
                    invs.Length == 1 ? (GeometryTemplate)invs[0] : new SbExIntersectionSdfTemplate(invs),
                    ftb1EraseGravityAoes[0].Origin, 0f);
                break;
            case "PortentousCometeorBait":
                if (ftb1CometeorBaits.Any(b => ReferenceEquals(b.Target, viewer)) && ftb1Meteor != null)
                    yield return new("fb/PortentousCometeorBait", rule.Component, ftb1CometeorBaits[0].Activation,
                        new SbExInvertedCircleSdfTemplate(ftb1Meteor.Actor.Position with { Y = 0f }, 1f),
                        ftb1Meteor.Actor.Position with { Y = 0f }, 0f);
                break;
            case "PortentousComet":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ftb1CometStacks, [])) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ftb1Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DemonicDarkII" when ftb1Dark2Act != default:
                yield return new(PartyMask(_ => true), ftb1Dark2Act, "Raidwide");
                break;
            case "OccultChisel":
                foreach (var b in ftb1ChiselBaits)
                {
                    var s = SbExSlot(b.Target);
                    if (s >= 0) yield return new(1UL << s, b.Activation, "Tankbuster");
                }
                break;
            case "DemonographTowers":
                foreach (var d in FtbOpenWorldTowerDamage(ftb1DemonographTowers)) yield return d;
                break;
            case "GravityTowers":
                var viewerId = UsesManagerParty0 ? Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0 : SourcePlayerId;
                if (Actors.GetValueOrDefault(viewerId) is { } v)
                    foreach (var d in FtbOpenWorldTowerDamage(Ftb1ActiveGravityTowers(v).ToArray())) yield return d;
                break;
            case "PortentousComet":
                foreach (var d in EwExUniformStackSpreadDamage(ftb1CometStacks, [])) yield return d;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Ftb1DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false, false);
        foreach (var a in Actors.Values.OrderBy(a => a.BirthOrder))
            if (!a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid is 0x470Bu or 0x470Cu)
                yield return (a, false, false);
    }

    private int? Ftb1TargetPriority(ReplayActorState actor)
    {
        if (FbHas("SummonedDemons") && actor.Oid is 0x470Bu or 0x470Cu)
            return 1;
        return null;
    }
}
