using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMerchantsTale => IsMerchantObjects || IsMerchantSword || IsMerchantDarya || IsMerchantPari || Definition.Key is "V11Genie" or "V10Rukhkh" or "V15DeadlyDandan";
    internal bool HasMerchantsDrawing => IsMerchantsTale && Primary != null && !Completed;
    private readonly List<BozjaCast> merchantsAoes = [];
    private readonly List<BozjaExaflare> merchantsExas = [];
    private readonly List<BozjaAoe> merchantsExaViews = [];
    private readonly List<(BozjaCast Cast, int Stage)> merchantsSequences = [];
    private readonly List<BozjaAoe> merchantsSequenceViews = [];
    private readonly List<BozjaActor> merchantsTentacles = [];
    private bool merchantsNorthShort, merchantsNorth, merchantsBackwards, merchantsSeedsActive, merchantsTentaclesActive;
    private Vector3 merchantsInitial, merchantsEstimated;
    private DateTime merchantsTentacleActivation;
    private int merchantsRockCount, merchantsExaVersion, merchantsExaLastVersion, merchantsExaLastCount;
    private int merchantsSequenceVersion, merchantsSequenceLastVersion, merchantsSequenceLastCount;
    private static readonly GeometryTemplate[] MERCHANTS_RINGS =
        [new CircleTemplate(8), new DonutTemplate(8, 16), new DonutTemplate(16, 24), new DonutTemplate(24, 32)];

    private void ClearMerchants()
    {
        ClearMerchantObjects();
        ClearMerchantPari();
        ClearMerchantDarya();
        ClearMerchantSword();
        merchantsAoes.Clear();
        merchantsExas.Clear();
        merchantsExaViews.Clear();
        merchantsSequences.Clear();
        merchantsSequenceViews.Clear();
        merchantsTentacles.Clear();
        merchantsNorthShort = merchantsNorth = merchantsBackwards = merchantsSeedsActive = merchantsTentaclesActive = false;
        merchantsInitial = merchantsEstimated = default;
        merchantsTentacleActivation = default;
        merchantsRockCount = merchantsExaVersion = merchantsExaLastVersion = merchantsExaLastCount = 0;
        merchantsSequenceVersion = merchantsSequenceLastVersion = merchantsSequenceLastCount = 0;
    }

    private void ResetMerchantsArena(BozjaActor primary)
    {
        if (Definition.Key == "V11Genie")
        {
            Center = primary.Actor.Position.X < -700 ? new(-750, 0, -415) : new(160, 0, 787);
            Arena = new RectangleGeometry(Center, 0, 35, 35);
        }
        else if (Definition.Key == "V10Rukhkh")
        {
            Center = primary.Actor.Position.X < -500 ? new(-635, 0, -415) : new(5, 0, -530);
            Arena = new CircleGeometry(Center, 17.5f);
        }
    }

    private void BeginMerchantsRule(BozjaActor actor, BozjaRule rule)
    {
        if (IsMerchantObjects && rule.Component is "RockHints" or "GemHints") MerchantObjectCreated(actor);
        if (IsMerchantSword && rule.Component == "DebuffTracker")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) SwordStatus(actor, status, true);
        if (IsMerchantSword && rule.Component == "WillOfTheUnderworldRocks")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>().Where(s => s.Id is 4966 or 4967)) SwordStatus(actor, status, true);
        if (IsMerchantSword && rule.Component == "UnyieldingWill" && actor.ObservedTether.Id != 0)
            SwordTether(actor, actor.ObservedTether.Id);
        if (IsMerchantSword && rule.Component is "ConcentrativityKnockback" or "ConcentrativityRocks")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        if (actor.NativeNpc)
        {
            DaryaCreated(actor, rule);
            if (rule.Component == "WindborneSeeds") MerchantsCreated(actor);
            if (actor.Cast != null) Start(actor, rule);
        }
        if (rule.Component == "Voyage" && actor.ObservedTether.Id != 0)
            MerchantsTether(actor, actor.ObservedTether.Id);
        if (rule.Component is "Devour" or "AlluringOrder")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) MerchantsStatus(actor, status, true);
        if (IsMerchantDarya && rule.Component == "BigWave")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
    }

    private void MerchantsCreated(BozjaActor actor)
    {
        MerchantObjectCreated(actor);
        DaryaCreated(actor);
        if (Definition.Key != "V10Rukhkh" || !Active || actor.Actor.Oid != 0x4ADA) return;
        var rule = Definition.Rules.Single(r => r.Component == "WindborneSeeds");
        merchantsAoes.Add(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, default)
            { ShapeOverride = new CircleTemplate(9) });
    }

    private bool StartMerchants(BozjaActor actor, BozjaRule rule)
    {
        if (!IsMerchantsTale) return false;
        if (StartMerchantSword(actor, rule) || StartMerchantPari(actor, rule) || StartMerchantDarya(actor, rule)) return true;
        var cast = actor.Cast!;
        if (IsMerchantObjects && rule.Component == "Inhale") MerchantInhaling = true;
        var position = actor.Actor.Position with { Y = 0 };
        switch (rule.Component)
        {
            case "Voyage":
                var north = position.Z < Center.Z;
                if (position.Z == Center.Z || north == merchantsNorth)
                {
                    merchantsAoes.Add(new(++serial, rule, actor, position, actor.Actor.Rotation, default)
                        { ShapeOverride = RayRectangleTemplate.Symmetric(12, 40) });
                }
                else
                {
                    var shortTrack = north == merchantsNorthShort;
                    merchantsAoes.Add(new(++serial, rule, actor, position, actor.Actor.Rotation, default)
                        { ShapeOverride = RayRectangleTemplate.Symmetric(12, shortTrack ? 8 : 20) });
                    merchantsAoes.Add(new(++serial, rule, actor,
                        position + new Vector3(shortTrack ? 3.78f : 17.743f, 0, north ? -1.757f : 1.757f),
                        actor.Actor.Rotation + (north ? -MathF.PI / 4 : MathF.PI / 4), default)
                        { ShapeOverride = RayRectangleTemplate.Symmetric(12, 22) });
                }
                return true;
            case "Pyromagicks":
                if (cast.ActionId == 44261)
                    merchantsExas.Add(new(new(++serial, rule, actor, position, 0, Activation(actor))
                        { ShapeOverride = new CircleTemplate(6) },
                        8 * new Vector3((float)Math.Sin(actor.Actor.Rotation), 0, (float)Math.Cos(actor.Actor.Rotation)), 5, 2, 2.3d));
                return true;
            case "SonicHowl":
                if (cast.ActionId == 45761) merchantsEstimated = position;
                return true;
            case "WindborneSeeds":
                if (cast.ActionId == 47234) merchantsSeedsActive = true;
                return true;
            case "SandBurst":
            case "BigBurst":
            case "FallingRock":
                return true;
            case "Devour":
                if (cast.ActionId != 45589) return true;
                var angle = actor.Actor.Rotation - (merchantsBackwards ? 67.5f : 112.5f) * (MathF.PI / 180);
                var direction = new Vector3((float)Math.Sin(angle), 0, (float)Math.Cos(angle));
                direction /= MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
                var length = MerchantsRayCircle(position, direction, Center);
                var mid = position + direction * length;
                merchantsAoes.Add(new(++serial, rule, actor, position, MathF.Atan2(direction.X, direction.Z), default)
                    { ShapeOverride = RayRectangleTemplate.Symmetric(20, length) });
                var endAngle = angle + (merchantsBackwards ? -157.5f : 157.5f) * (MathF.PI / 180);
                var endDirection = new Vector3((float)Math.Sin(endAngle), 0, (float)Math.Cos(endAngle));
                endDirection /= MathF.Sqrt(endDirection.X * endDirection.X + endDirection.Z * endDirection.Z);
                var endLength = MerchantsRayCircle(mid, endDirection, Center);
                merchantsAoes.Add(new(++serial, rule, actor, mid, MathF.Atan2(endDirection.X, endDirection.Z), default)
                    { ShapeOverride = RayRectangleTemplate.Symmetric(20, endLength) });
                return true;
            case "UnfathomableHorror":
                if (cast.ActionId == 48044)
                    merchantsSequences.Add((new(++serial, rule, actor, cast.Location with { Y = 0 }, 0, Activation(actor)), 0));
                return true;
            case "StingingTentacle":
                if (cast.ActionId == 45607) merchantsTentacleActivation = Activation(actor);
                return true;
            default:
                return false;
        }
    }

    internal static float MerchantsRayCircle(Vector3 from, Vector3 direction, Vector3 center)
    {
        var offset = from - center;
        var halfB = offset.X * direction.X + offset.Z * direction.Z;
        var d = halfB * halfB - (offset.X * offset.X + offset.Z * offset.Z) + 30 * 30;
        if (d < 0) return float.MaxValue;
        var distance = -halfB + MathF.Sqrt(d);
        return distance >= 0 ? distance : float.MaxValue;
    }

    private bool FinishMerchants(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (!IsMerchantsTale) return false;
        if (IsMerchantObjects && rule.Component == "Inhale") MerchantInhaling = false;
        if (FinishMerchantSword(actor, rule, cast) || FinishMerchantPari(rule, cast) || FinishMerchantDarya(actor, rule, cast)) return true;
        switch (rule.Component)
        {
            case "Voyage":
            case "Devour":
            case "Pyromagicks":
                return true;
            case "SandBurst":
                if (cast.ActionId is 45749 or 45750) merchantsAoes.RemoveAll(c => c.Rule == rule);
                return true;
            case "BigBurst":
                if (cast.ActionId == 45758) merchantsAoes.RemoveAll(c => c.Rule == rule);
                return true;
            case "SonicHowl":
                if (cast.ActionId == 45761) merchantsInitial = merchantsEstimated = default;
                return true;
            case "WindborneSeeds":
                if (cast.ActionId == 45762)
                {
                    merchantsAoes.RemoveAll(c => c.Rule == rule);
                    merchantsSeedsActive = false;
                }
                return true;
            case "FallingRock":
                return true;
            case "UnfathomableHorror":
                if (merchantsSequences.Count == 0 || cast.ActionId is < 48044 or > 48047) return true;
                var stage = (int)cast.ActionId - 48044;
                ++merchantsSequenceVersion;
                var index = merchantsSequences.FindIndex(s => s.Stage == stage
                    && MathF.Abs(s.Cast.Origin.X - cast.Location.X) <= 1
                    && MathF.Abs(s.Cast.Origin.Z - cast.Location.Z) <= 1);
                if (index >= 0)
                {
                    if (stage == 3) merchantsSequences.RemoveAt(index);
                    else merchantsSequences[index] = (merchantsSequences[index].Cast with { Activation = Now.AddSeconds(2d) }, stage + 1);
                }
                return true;
            case "StingingTentacle":
                if (cast.ActionId == 45608)
                {
                    merchantsTentaclesActive = false;
                    merchantsTentacles.Clear();
                    merchantsTentacleActivation = default;
                }
                return true;
            default:
                return false;
        }
    }

    private void MerchantsEffect(BozjaActor caster, uint action, ulong target)
    {
        MerchantObjectEffect(action);
        MerchantPariEffect(action);
        DaryaEffect(caster, action);
        SwordEffect(action);
        if (!IsMerchantsTale || !Active) return;
        if (Definition.Key == "V11Genie" && action is 44261 or 44265)
        {
            var position = caster.Actor.Position with { Y = 0 };
            var index = merchantsExas.FindIndex(l =>
                MathF.Abs(l.Cast.Origin.X - position.X) <= 1 && MathF.Abs(l.Cast.Origin.Z - position.Z) <= 1);
            if (index >= 0)
            {
                var line = merchantsExas[index];
                line.Cast = line.Cast with { Origin = position + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                --line.Left;
                ++merchantsExaVersion;
                if (line.Left == 0) merchantsExas.RemoveAt(index);
            }
        }
        if (Definition.Key == "V10Rukhkh")
        {
            if (action == 45959)
                for (var i = 0; i < merchantsAoes.Count; ++i)
                    if (merchantsAoes[i].Rule.Component == "SandBurst" && merchantsAoes[i].Source.Actor.Id == target)
                        merchantsAoes[i] = merchantsAoes[i] with { ShapeOverride = new CircleTemplate(17) };
            if (action == 45755 && merchantsInitial == default)
            {
                merchantsInitial = caster.Actor.Position with { Y = 0 };
                var delta = merchantsInitial - Center;
                var sin = (float)Math.Sin(MathF.PI);
                var cos = (float)Math.Cos(MathF.PI);
                merchantsEstimated = Center + new Vector3(delta.X * cos + delta.Z * sin, 0, delta.Z * cos - delta.X * sin);
            }
            if (action == 45759 && ++merchantsRockCount >= 12)
                merchantsAoes.RemoveAll(c => c.Rule.Component == "FallingRock");
        }
        if (Definition.Key == "V15DeadlyDandan" && action == 45600)
        {
            var index = merchantsAoes.FindIndex(c => c.Rule.Component == "Devour");
            if (index >= 0) merchantsAoes.RemoveAt(index);
        }
    }

    private void MerchantsStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        DaryaStatus(actor, status, gain);
        SwordStatus(actor, status, gain);
        if (!IsMerchantsTale || !Active) return;
        if (Definition.Key == "V11Genie" && !gain && status.Id == 2056)
            merchantsAoes.RemoveAll(c => c.Rule.Component == "Voyage");
        if (Definition.Key == "V15DeadlyDandan" && gain && actor.Actor.Oid == 0x4ACF && status.Id == 2195)
            merchantsBackwards = status.Param == 0x3F8;
    }

    private void MerchantsTether(BozjaActor actor, uint id)
    {
        SwordTether(actor, id);
        if (Definition.Key == "V11Genie" && Active && id == 86)
            merchantsNorth = actor.Actor.Position.Z < Center.Z;
    }

    private void MerchantsAnimation(ulong id, uint state)
    {
        DaryaAnimation(id, state);
        if (Definition.Key != "V11Genie" || !Active || Actors.GetValueOrDefault(id)?.Actor.Oid != 0x1EBF6C) return;
        if (state == 0x10002) merchantsNorthShort = true;
        else if (state == 0x400020) merchantsNorthShort = false;
    }

    private void MerchantsTimeline(BozjaActor actor, ushort id)
    {
        MerchantPariTimeline(actor, id);
        if (Definition.Key != "V10Rukhkh" || !Active) return;
        string? component = null;
        if (actor.Actor.Oid == 0x4AD6 && id == 0x11D1) component = "SandBurst";
        else if (actor.Actor.Oid == 0x4AD9 && id == 0x1E46) component = "BigBurst";
        if (component == null) return;
        var rule = Definition.Rules.Single(r => r.Component == component);
        merchantsAoes.Add(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, default)
            { ShapeOverride = new CircleTemplate(component == "SandBurst" ? 5 : 13) });
    }

    private void MerchantsMap(byte index, uint state)
    {
        MerchantObjectMap(index, state);
        if (Definition.Key != "V10Rukhkh" || !Active || index > 5 || state != 0x20001) return;
        var rule = Definition.Rules.Single(r => r.Component == "FallingRock");
        merchantsAoes.Add(new(++serial, rule, Primary!, new(25, 0, -545 + 6 * index), -90.004f * (MathF.PI / 180), default)
            { ShapeOverride = RayRectangleTemplate.Symmetric(6, 60) });
    }

    private void MerchantsIcon(uint icon)
    {
        MerchantPariIcon(icon);
        if (Definition.Key != "V15DeadlyDandan" || !Active || icon != 599 || merchantsTentaclesActive) return;
        merchantsTentaclesActive = true;
        merchantsTentacles.AddRange(Actors.Values.Where(a => a.Actor.Oid == 0x4B96 && !a.Destroyed));
    }

    private void UpdateMerchants()
    {
        UpdateMerchantObjects();
        UpdateMerchantPari();
        UpdateMerchantSword();
        if (IsMerchantDarya) SeekerBaits.RemoveAll(b => b.Rule.Component == "Hydrocannon" && b.Target.Actor.Dead);
        if (!IsMerchantsTale || !Active) return;
        if (merchantsExas.Count != merchantsExaLastCount || merchantsExaVersion != merchantsExaLastVersion)
        {
            merchantsExaViews.Clear();
            BozjaExaflarePublication.Publish(merchantsExas, Now, merchantsExaViews, ref serial);
            merchantsExaLastCount = merchantsExas.Count;
            merchantsExaLastVersion = merchantsExaVersion;
        }
        if (merchantsSequences.Count != merchantsSequenceLastCount || merchantsSequenceVersion != merchantsSequenceLastVersion)
        {
            merchantsSequenceViews.Clear();
            foreach (var sequence in merchantsSequences)
                merchantsSequenceViews.Add(new(sequence.Cast with { ShapeOverride = MERCHANTS_RINGS[sequence.Stage] }, false));
            merchantsSequenceLastCount = merchantsSequences.Count;
            merchantsSequenceLastVersion = merchantsSequenceVersion;
        }
    }

    private IEnumerable<BozjaActor> MerchantsBubbles()
        => Actors.Values.Where(a => a.Actor.Oid == 0x4AD1 && !a.Destroyed && a.Actor.RenderFlags == 0 && a.Actor.EventState != 7);

    private IEnumerable<BozjaAoe> MerchantsVisible(BozjaRule rule)
    {
        if (!IsMerchantsTale || !Active) yield break;
        foreach (var aoe in MerchantPariVisible(rule)) yield return aoe;
        foreach (var aoe in DaryaVisible(rule)) yield return aoe;
        foreach (var cast in merchantsAoes.Where(c => c.Rule == rule && (rule.Component != "WindborneSeeds" || merchantsSeedsActive)))
            yield return new(cast, false, true);
        if (rule.Component == "Pyromagicks")
            foreach (var aoe in merchantsExaViews) yield return aoe;
        if (rule.Component == "UnfathomableHorror")
            foreach (var aoe in merchantsSequenceViews) yield return aoe;
        if (rule.Component == "SonicHowl" && merchantsEstimated != default)
            yield return new(new(-1, rule, Primary!, merchantsEstimated, 0, default) { ShapeOverride = new CircleTemplate(24) }, false);
        if (rule.Component == "StingingTentacle" && merchantsTentaclesActive)
            foreach (var actor in merchantsTentacles)
                yield return new(new(-actor.BirthOrder, rule, actor, actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation, merchantsTentacleActivation)
                    { ShapeOverride = RayRectangleTemplate.Symmetric(14, 50) }, false);
        if (rule.Component == "AiryBubbles")
            foreach (var actor in MerchantsBubbles())
                yield return new(new(-actor.BirthOrder, rule, actor, actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation, default)
                    { ShapeOverride = new BozjaCapsuleTemplate(5, 4) }, false);
    }

    private IEnumerable<BozjaZone> MerchantsNavigation(BozjaRule rule)
    {
        if (!IsMerchantsTale || !Active) yield break;
        if (IsMerchantSword) yield break;
        foreach (var zone in DaryaNavigation(rule)) yield return zone;
        if (IsMerchantDarya && rule.Component is "SirenSphere" or "BigWave") yield break;
        if (IsMerchantDarya && rule.Component == "CeaselessCurrent")
        {
            var n = 0;
            foreach (var aoe in merchantsExaViews.Where(a => a.Danger))
                yield return new($"darya/exa/{n++}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            yield break;
        }
        if (rule.Component == "AiryBubbles")
        {
            foreach (var actor in MerchantsBubbles())
            {
                float[] lengths = [2, 4, 8, 12];
                DateTime[] times = [Now.AddSeconds(1.1d), Now.AddSeconds(3d), Now.AddSeconds(10d), DateTime.MaxValue];
                for (var i = 0; i < 4; ++i)
                    yield return new($"merchants/bubble/{actor.BirthOrder}/{i}", rule.Component, times[i],
                        new BozjaCapsuleTemplate(5, lengths[i]), actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation);
                yield return new($"merchants/bubble/{actor.BirthOrder}/obstacle", rule.Component, default,
                    new CircleTemplate(5), actor.Actor.Position with { Y = 0 }, 0, Obstacle: true);
            }
            yield break;
        }
        var index = 0;
        foreach (var aoe in MerchantsVisible(rule).Where(a => a.Risky))
            yield return new($"merchants/{rule.Component}/{index++}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (IsMerchantPari && rule.Component == "WheelOfFireflight" && pariWheel.Count > 0)
            yield return new("pari/wheel/center", rule.Component, default, new DonutTemplate(3, 60), Center, 0);
        if (rule.Component == "DryTyphoon" && Casts.Count(c => c.Rule == rule) > 4)
            yield return new("merchants/dry/center", rule.Component, default, new DonutTemplate(5, 20), Center, 0);
    }
}
