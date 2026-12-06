using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAd01Darya => Definition.PrimaryOid == 0x4A94;

    private static readonly GeometryTemplate Ad01DaryaExaRect = new RectangleTemplate(40f, 8f);
    private static readonly GeometryTemplate Ad01DaryaHydrofallCircle = new CircleTemplate(12f);
    private static readonly GeometryTemplate Ad01DaryaInnerCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate Ad01DaryaOuterDonut = new DonutTemplate(10f, 40f);
    private static readonly GeometryTemplate Ad01DaryaEchoRect = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate Ad01DaryaTreasureCircle = new CircleTemplate(18f);
    private static readonly GeometryTemplate Ad01DaryaTreasureDonut = new DonutTemplate(4f, 20f);
    private static readonly GeometryTemplate Ad01DaryaSpearRect = new RectangleTemplate(8f, 8f);
    private static readonly GeometryTemplate Ad01DaryaHydrobulletCircle = new CircleTemplate(15f);
    private static readonly GeometryTemplate Ad01DaryaHydrobulletSpreadNavCircle = new CircleTemplate(16f);
    private static readonly GeometryTemplate Ad01DaryaTidalSpoutCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate Ad01DaryaShackleCircle = new CircleTemplate(25f);

    private static float Ad01DaryaExtraCastTime(uint action) => action switch
    {
        45773 => 0.5f,
        45771 or 45812 or 45815 or 45801 or 45821 or 45819 or 45823 or 45826 or 45834 or 45828 or 45831 => 1f,
        _ => 0f,
    };

    private readonly List<BozjaCast> ad01DaryaHydro = [];
    private readonly List<BozjaCast> ad01DaryaTides = [];
    private readonly List<BozjaCast> ad01DaryaTreasure = [];
    private readonly List<BozjaCast> ad01DaryaSpears = [];
    private readonly List<(Vector3 Position, DateTime Activation)> ad01DaryaTidalWavePuddles = [];
    private readonly List<BozjaCast> ad01DaryaTidalWaves = [];
    private readonly List<BozjaExaflare> ad01DaryaExas = [];
    private readonly List<BozjaAoe> ad01DaryaExaViews = [];
    private int ad01DaryaExaVersion, ad01DaryaExaLastVersion, ad01DaryaExaLastCount;

    // EchoedSerenade
    private readonly List<BozjaActor> ad01DaryaSteeds = [];
    private readonly List<BozjaActor> ad01DaryaStalwarts = [];
    private readonly List<BozjaActor> ad01DaryaStewards = [];
    private readonly List<BozjaActor> ad01DaryaSoldiers = [];
    private readonly List<BozjaCast> ad01DaryaEchoAoes = [];
    private DateTime ad01DaryaEchoCastFinished;
    private int ad01DaryaEchoCounter = -1;

    // Hydrobullet (15f spread targeting only marked players)
    private ulong ad01DaryaHydrobulletTargetsMask;
    private DateTime ad01DaryaHydrobulletActivation;
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01DaryaHydrobulletSpreads = [];

    // HydrobulletSpread (45811) & TidalSpout (47089)
    private ulong ad01DaryaSpoutForbiddenMask;
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01DaryaSpreads = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01DaryaSpoutStacks = [];

    // SeaShackles (StretchTetherDuo 376/377 with non-source extra)
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> ad01DaryaShackleBaits = [];
    private readonly List<(BozjaActor Actor, uint TetherId)> ad01DaryaShackleTethers = [];
    private readonly List<(BozjaActor Actor, DateTime Activation)> ad01DaryaShackleDelays = [];

    // AlluringOrder (ForcedMarch)
    private readonly Dictionary<ulong, BozjaMarchState> ad01DaryaMarch = [];

    private void ClearAd01Darya()
    {
        ad01DaryaHydro.Clear();
        ad01DaryaTides.Clear();
        ad01DaryaTreasure.Clear();
        ad01DaryaSpears.Clear();
        ad01DaryaTidalWavePuddles.Clear();
        ad01DaryaTidalWaves.Clear();
        ad01DaryaExas.Clear();
        ad01DaryaExaViews.Clear();
        ad01DaryaExaVersion = ad01DaryaExaLastVersion = ad01DaryaExaLastCount = 0;

        ad01DaryaSteeds.Clear();
        ad01DaryaStalwarts.Clear();
        ad01DaryaStewards.Clear();
        ad01DaryaSoldiers.Clear();
        ad01DaryaEchoAoes.Clear();
        ad01DaryaEchoCastFinished = default;
        ad01DaryaEchoCounter = -1;

        ad01DaryaHydrobulletTargetsMask = 0;
        ad01DaryaHydrobulletActivation = default;
        ad01DaryaHydrobulletSpreads.Clear();

        ad01DaryaSpoutForbiddenMask = 0;
        ad01DaryaSpreads.Clear();
        ad01DaryaSpoutStacks.Clear();

        ad01DaryaShackleBaits.Clear();
        ad01DaryaShackleTethers.Clear();
        ad01DaryaShackleDelays.Clear();

        ad01DaryaMarch.Clear();
    }

    private void BeginAd01DaryaRule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.NativeNpc && rule.Component == "EchoedSerenade")
            Ad01DaryaCreated(actor, rule);
        if (actor.NativeNpc && actor.Actor.Oid == 0x1EBF1B && rule.Component == "Hydrofall")
            Ad01DaryaCreated(actor, rule);
        if (rule.Component == "TidalWave")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ImmuneStatus(actor, status, true);
        if (rule.Component == "SeaShackles" && actor.ObservedTether.Target != 0)
            Ad01DaryaTether(actor, actor.ObservedTether, false, rule);
        if (rule.Component == "AlluringOrder")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                Ad01DaryaStatus(actor, status, true, rule);
        if (actor.Cast != null)
            Start(actor, rule);
    }

    private void Ad01DaryaCreated(BozjaActor actor, BozjaRule? onlyRule = null)
    {
        if (!IsAd01Darya || !Active || !actor.NativeNpc)
            return;
        if (onlyRule == null || onlyRule.Component == "EchoedSerenade")
        {
            switch (actor.Actor.Oid)
            {
                case 0x4A95: ad01DaryaSteeds.Add(actor); break;
                case 0x4A96: ad01DaryaStalwarts.Add(actor); break;
                case 0x4A97: ad01DaryaStewards.Add(actor); break;
                case 0x4A98: ad01DaryaSoldiers.Add(actor); break;
            }
        }
        if ((onlyRule == null || onlyRule.Component == "Hydrofall") && actor.Actor.Oid == 0x1EBF1B)
            ad01DaryaHydro.Add(new(++serial, Definition.Rules.Single(r => r.Component == "Hydrofall"),
                actor, actor.Actor.Position with { Y = 0 }, 0f, default) { ShapeOverride = Ad01DaryaHydrofallCircle });
    }

    private void Ad01DaryaDestroyed(BozjaActor actor)
    {
        if (!IsAd01Darya || !Active)
            return;
        switch (actor.Actor.Oid)
        {
            case 0x4A95: ad01DaryaSteeds.Clear(); break;
            case 0x4A96: ad01DaryaStalwarts.Clear(); break;
            case 0x4A97: ad01DaryaStewards.Clear(); break;
            case 0x4A98: ad01DaryaSoldiers.Clear(); break;
            case 0x1EBF1E: ad01DaryaSpears.Clear(); break;
        }
    }

    private void Ad01DaryaDeath(BozjaActor actor)
    {
        if (!IsAd01Darya || !Active)
            return;
        if (actor.Actor.Oid == 0x1EBF1E)
            ad01DaryaTidalWavePuddles.Clear();
    }

    internal void Ad01DaryaVfx(ulong source, uint id)
    {
        if (!IsAd01Darya || !Active || Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x4A94 })
            return;
        var list = id switch
        {
            2741 => ad01DaryaSteeds,
            2742 => ad01DaryaStalwarts,
            2743 => ad01DaryaStewards,
            2744 => ad01DaryaSoldiers,
            _ => null,
        };
        if (list == null)
            return;
        ++ad01DaryaEchoCounter;
        if (list.Count == 0)
            return;
        var rule = Definition.Rules.Single(r => r.Component == "EchoedSerenade");
        var activation = ad01DaryaEchoCastFinished.AddSeconds(3.8d + ad01DaryaEchoCounter * 2d);
        foreach (var add in list)
            ad01DaryaEchoAoes.Add(new(++serial, rule, add, add.Actor.Position with { Y = 0 }, add.Actor.Rotation, activation)
            { ShapeOverride = Ad01DaryaEchoRect });
    }

    private bool StartAd01Darya(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAd01Darya)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        var pos = actor.Actor.Position with { Y = 0 };
        switch (rule.Component)
        {
            case "CeaselessCurrent":
                if (aid == 45824)
                {
                    var rounded = MathF.Round(actor.Actor.Rotation * (180f / MathF.PI)) * (MathF.PI / 180f);
                    var (sin, cos) = Math.SinCos(rounded);
                    ad01DaryaExas.Add(new(new(++serial, rule, actor, pos, spell.Rotation ?? actor.Actor.Rotation, Activation(actor))
                    { ShapeOverride = Ad01DaryaExaRect },
                        8f * new Vector3((float)sin, 0f, (float)cos), 5, 2, 2.1d));
                }
                return true;
            case "NearFarTide":
                if (aid is 45829 or 45832)
                {
                    var firstShape = aid == 45829 ? Ad01DaryaInnerCircle : Ad01DaryaOuterDonut;
                    var secondShape = aid == 45829 ? Ad01DaryaOuterDonut : Ad01DaryaInnerCircle;
                    var act = Activation(actor);
                    ad01DaryaTides.Add(new(++serial, rule, actor, pos, 0f, act) { ShapeOverride = firstShape });
                    ad01DaryaTides.Add(new(++serial, rule, actor, pos, 0f, act.AddSeconds(3d)) { ShapeOverride = secondShape });
                }
                return true;
            case "EchoedSerenade":
                if (aid == 45773)
                    ad01DaryaEchoCastFinished = Activation(actor);
                return true;
            case "Hydrobullet":
                if (aid == 45816 && Actors.TryGetValue(spell.TargetId, out var hbTarget))
                {
                    var slot = ViewerSlot(hbTarget);
                    if (slot != -1)
                    {
                        ad01DaryaHydrobulletTargetsMask |= 1UL << slot;
                        ad01DaryaHydrobulletActivation = Activation(actor);
                        ad01DaryaHydrobulletSpreads.Add((hbTarget, ad01DaryaHydrobulletActivation));
                    }
                }
                return true;
            case "AquaSpear":
                if (aid == 45818)
                    ad01DaryaSpears.Add(new(++serial, rule, actor, pos, 0f, default) { ShapeOverride = Ad01DaryaSpearRect });
                return true;
            case "TidalWave":
                if (aid == 45820)
                    ad01DaryaTidalWaves.Add(new(++serial, rule, actor, spell.Location with { Y = 0 }, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                else if (aid == 45818)
                    ad01DaryaTidalWavePuddles.Add((pos, Activation(actor)));
                return true;
            case "HydrobulletSpread":
                if (aid == 45811 && Actors.TryGetValue(spell.TargetId, out var sTarget))
                    ad01DaryaSpreads.Add((sTarget, Activation(actor)));
                return true;
            case "TidalSpout":
                if (aid == 47089 && Actors.TryGetValue(spell.TargetId, out var spTarget))
                    ad01DaryaSpoutStacks.Add((spTarget, Activation(actor)));
                else if (aid == 45811)
                {
                    var slot = ViewerSlotById(spell.TargetId);
                    if ((uint)slot < 64)
                        ad01DaryaSpoutForbiddenMask |= 1UL << slot;
                }
                return true;
            case "Hydrofall":
            case "SunkenTreasure":
            case "SeaShackles":
            case "AlluringOrder":
                return true;
            default:
                return false;
        }
    }

    private int ViewerSlotById(ulong id)
        => Party.FirstOrDefault(p => p.Slot is >= 0 and < 64 && p.EntityId == id)?.Slot ?? -1;

    private bool FinishAd01Darya(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsAd01Darya)
            return false;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "Hydrofall":
                if (aid == 45810) ad01DaryaHydro.Clear();
                return true;
            case "EchoedSerenade":
                if (aid is 45805 or 45806 or 45807 or 45808)
                {
                    ad01DaryaEchoCounter = -1;
                    if (ad01DaryaEchoAoes.Count > 0)
                        ad01DaryaEchoAoes.RemoveAt(0);
                }
                return true;
            case "Hydrobullet":
                if (aid == 45816)
                {
                    ad01DaryaHydrobulletTargetsMask = 0;
                    ad01DaryaHydrobulletActivation = default;
                    var idx = ad01DaryaHydrobulletSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                    if (idx >= 0) ad01DaryaHydrobulletSpreads.RemoveAt(idx);
                }
                return true;
            case "TidalWave":
                if (aid == 45820)
                {
                    var idx = ad01DaryaTidalWaves.FindIndex(c => ReferenceEquals(c.Source, actor));
                    if (idx >= 0) ad01DaryaTidalWaves.RemoveAt(idx);
                }
                return true;
            case "HydrobulletSpread":
                if (aid == 45811)
                {
                    var idx = ad01DaryaSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                    if (idx >= 0) ad01DaryaSpreads.RemoveAt(idx);
                }
                return true;
            case "TidalSpout":
                if (aid == 47089)
                {
                    var idx = ad01DaryaSpoutStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                    if (idx >= 0) ad01DaryaSpoutStacks.RemoveAt(idx);
                }
                return true;
            case "CeaselessCurrent":
            case "NearFarTide":
            case "SunkenTreasure":
            case "SeaShackles":
            case "AquaSpear":
            case "AlluringOrder":
                return true;
            default:
                return false;
        }
    }

    private void Ad01DaryaEffect(BozjaActor caster, uint action)
    {
        if (!IsAd01Darya || !Active)
            return;
        if (action == 45836 && SeekerBaits.FindIndex(b => b.Rule.Component == "Hydrocannon") is >= 0 and var baitIdx)
            SeekerBaits.RemoveAt(baitIdx);
        if (action is 45829 or 45830 or 45832 or 45833 && ad01DaryaTides.Count > 0)
            ad01DaryaTides.RemoveAt(0);
        if (action is 45813 or 45814 && ad01DaryaTreasure.Count > 0)
            ad01DaryaTreasure.RemoveAt(0);
        if (action is 45824 or 45825)
        {
            var pos = caster.Actor.Position with { Y = 0 };
            var idx = ad01DaryaExas.FindIndex(l => AlmostEqual(l.Cast.Origin, pos));
            if (idx >= 0)
            {
                var line = ad01DaryaExas[idx];
                line.Cast = line.Cast with { Origin = pos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                --line.Left;
                if (line.Left == 0) ad01DaryaExas.RemoveAt(idx);
                ++ad01DaryaExaVersion;
            }
        }
    }

    private void Ad01DaryaIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsAd01Darya || !Active || Primary == null || icon != 471)
            return;
        SeekerBaits.Add(new(++serial, Definition.Rules.Single(r => r.Component == "Hydrocannon"),
            Primary, Actors.GetValueOrDefault(target) ?? actor, 0, Now.AddSeconds(5.1d)));
    }

    private void Ad01DaryaAnimation(ulong source, uint state)
    {
        if (!IsAd01Darya || !Active || state != 0x00100020 || !Actors.TryGetValue(source, out var actor))
            return;
        GeometryTemplate? shape = actor.Actor.Oid switch
        {
            0x1EBF1C => Ad01DaryaTreasureCircle,
            0x1EBF1D => Ad01DaryaTreasureDonut,
            _ => null,
        };
        if (shape == null)
            return;
        ad01DaryaTreasure.Add(new(++serial, Definition.Rules.Single(r => r.Component == "SunkenTreasure"),
            actor, actor.Actor.Position with { Y = 0 }, 0f, Now.AddSeconds(7.7d)) { ShapeOverride = shape });
    }

    private void Ad01DaryaStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsAd01Darya || !Active)
            return;
        if ((onlyRule == null || onlyRule.Component == "AlluringOrder") && status.Id is 2162 or 2163 or 2164 or 1257 or 3629)
        {
            if (!ad01DaryaMarch.TryGetValue(actor.Actor.Id, out var march))
                ad01DaryaMarch.Add(actor.Actor.Id, march = new());
            var dirKind = status.Id switch
            {
                2163 => 1,
                2162 => 2,
                2164 => 3,
                _ => 4,
            };
            march.Apply(dirKind, gain, status.ExpiresAt, 3f);
        }
    }

    private void Ad01DaryaTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove, BozjaRule? onlyRule = null)
    {
        if (!IsAd01Darya || !Active || (onlyRule != null && onlyRule.Component != "SeaShackles"))
            return;
        if (tether.Id is not (376 or 377) || !Actors.TryGetValue(tether.Target, out var targetNode))
            return;
        var sourceIsRaid = Party.Any(p => p.Slot is >= 0 and < 64 && p.EntityId == source.Actor.Id);
        var (player, target) = sourceIsRaid ? (source, targetNode) : (targetNode, source);

        if (remove)
        {
            ad01DaryaShackleBaits.RemoveAll(b => ReferenceEquals(b.Source, target) && ReferenceEquals(b.Target, player));
            ad01DaryaShackleTethers.Remove((targetNode, tether.Id));
            ad01DaryaShackleBaits.RemoveAll(b => ReferenceEquals(b.Source, player) && ReferenceEquals(b.Target, target));
            ad01DaryaShackleTethers.Remove((targetNode, tether.Id));
            return;
        }

        AddBaitAndTether(player, target);
        AddBaitAndTether(target, player);

        void AddBaitAndTether(BozjaActor owner, BozjaActor other)
        {
            var actIdx = ad01DaryaShackleDelays.FindIndex(d => ReferenceEquals(d.Actor, owner));
            if (actIdx < 0)
            {
                ad01DaryaShackleDelays.Add((owner, Now.AddSeconds(30d)));
                actIdx = ad01DaryaShackleDelays.Count - 1;
            }
            var act = ad01DaryaShackleDelays[actIdx].Activation;
            ad01DaryaShackleBaits.Add((other, owner, act));
            ad01DaryaShackleTethers.Add((owner, tether.Id));
        }
    }

    private void UpdateAd01Darya()
    {
        if (!IsAd01Darya || !Active)
            return;
        SeekerBaits.RemoveAll(b => b.Rule.Component == "Hydrocannon" && b.Target.Actor.Dead);
        if (ad01DaryaExas.Count != ad01DaryaExaLastCount || ad01DaryaExaVersion != ad01DaryaExaLastVersion)
        {
            ad01DaryaExaViews.Clear();
            BozjaExaflarePublication.Publish(ad01DaryaExas, Now, ad01DaryaExaViews, ref serial);
            ad01DaryaExaLastCount = ad01DaryaExas.Count;
            ad01DaryaExaLastVersion = ad01DaryaExaVersion;
        }
        for (var i = ad01DaryaShackleDelays.Count - 1; i >= 0; --i)
            if (ad01DaryaShackleDelays[i].Activation.AddSeconds(1d) <= Now)
                ad01DaryaShackleDelays.RemoveAt(i);
    }

    private IEnumerable<BozjaAoe> Ad01DaryaVisible(BozjaRule rule)
    {
        if (!IsAd01Darya || !Active)
            yield break;
        switch (rule.Component)
        {
            case "CeaselessCurrent":
                foreach (var aoe in ad01DaryaExaViews) yield return aoe;
                yield break;
            case "Hydrofall":
                foreach (var c in ad01DaryaHydro) yield return new(c, false);
                yield break;
            case "NearFarTide":
                foreach (var c in ad01DaryaTides.Take(1)) yield return new(c, false);
                yield break;
            case "EchoedSerenade":
                if (ad01DaryaEchoAoes.Count != 0)
                {
                    var act = ad01DaryaEchoAoes[0].Activation;
                    foreach (var c in ad01DaryaEchoAoes.Where(a => a.Activation == act)) yield return new(c, false);
                }
                yield break;
            case "SunkenTreasure":
                if (ad01DaryaTreasure.Count != 0)
                {
                    var act = ad01DaryaTreasure[0].Activation;
                    foreach (var c in ad01DaryaTreasure.Where(a => a.Activation == act)) yield return new(c, false);
                }
                yield break;
            case "AquaSpear":
                foreach (var c in ad01DaryaSpears) yield return new(c, false);
                yield break;
        }
    }

    internal IEnumerable<(Vector3 Center, float Radius, bool Safe)> Ad01DaryaOutlines(BozjaActor viewer)
    {
        if (!IsAd01Darya || !Active)
            yield break;
        var slot = ViewerSlot(viewer);
        if ((uint)slot < 64 && (ad01DaryaHydrobulletTargetsMask & (1UL << slot)) != 0)
            foreach (var (t, _) in ad01DaryaHydrobulletSpreads)
                yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 15f, false);
        foreach (var (t, _) in ad01DaryaSpoutStacks)
        {
            var forbid = (uint)slot < 64 && (ad01DaryaSpoutForbiddenMask & (1UL << slot)) != 0;
            var danger = forbid || !ReferenceEquals(t, viewer) && (ad01DaryaSpreads.Any(s => ReferenceEquals(s.Target, viewer)) || ad01DaryaSpoutStacks.Any(s => ReferenceEquals(s.Target, viewer)));
            yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 6f, !danger);
        }
        foreach (var (t, _) in ad01DaryaSpreads)
            yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 15f, false);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Ad01DaryaShackleLines(BozjaActor viewer)
    {
        if (!IsAd01Darya || !Active)
            yield break;
        var viewerBaits = ad01DaryaShackleBaits.Where(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer)).ToArray();
        if (viewerBaits.Length == 0)
            yield break;
        var safe = ad01DaryaShackleTethers.Contains((viewer, 377u)) && !ad01DaryaShackleTethers.Contains((viewer, 376u));
        if (!safe && !ad01DaryaShackleTethers.Contains((viewer, 376u)))
            yield break;
        foreach (var (source, target, _) in viewerBaits)
            yield return (source.Actor.Position, target.Actor.Position, safe);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> Ad01DaryaMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Darya || !Active)
            yield break;
        if (rule.Component == "AlluringOrder" && ad01DaryaMarch.TryGetValue(viewer.Actor.Id, out var march))
        {
            foreach (var move in march.Movements(viewer.Actor.Position with { Y = 0 }, viewer.Actor.Rotation, Now))
                yield return move;
            yield break;
        }
        if (rule.Component != "TidalWave")
            yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var cast in ad01DaryaTidalWaves)
        {
            if (WindImmune(viewer, cast.Activation))
                continue;
            var (sin, cos) = Math.SinCos(cast.Rotation);
            var to = from + 25f * new Vector3((float)sin, 0f, (float)cos);
            yield return (from, to, viewer.Actor.Rotation);
            from = to;
        }
    }

    private IEnumerable<BozjaZone> Ad01DaryaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Darya || !Active)
            yield break;
        switch (rule.Component)
        {
            case "CeaselessCurrent":
            {
                var i = 0;
                foreach (var aoe in ad01DaryaExaViews.Where(a => a.Danger))
                    yield return new($"ad01darya/exa/{i++}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            }
            case "Hydrofall":
            case "NearFarTide":
            case "EchoedSerenade":
            case "SunkenTreasure":
            case "AquaSpear":
            {
                var i = 0;
                foreach (var aoe in Ad01DaryaVisible(rule).Where(a => a.Risky))
                    yield return new($"ad01darya/{rule.Component}/{i++}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            }
            case "Hydrobullet":
            {
                var slot = ViewerSlot(viewer);
                if ((uint)slot < 64 && (ad01DaryaHydrobulletTargetsMask & (1UL << slot)) != 0 && ad01DaryaHydrobulletSpreads.Count != 0)
                {
                    var i = 0;
                    foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64 && pm.Slot != slot).OrderBy(pm => pm.Slot))
                        if ((ad01DaryaHydrobulletTargetsMask & (1UL << p.Slot)) != 0 && Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead)
                            yield return new($"ad01darya/hb/{i++}", rule.Component, ad01DaryaHydrobulletActivation,
                                Ad01DaryaHydrobulletCircle, a.Actor.Position, 0f);
                }
                break;
            }
            case "SeaShackles":
            {
                var i = 0;
                foreach (var (source, target, act) in ad01DaryaShackleBaits)
                    if (!source.Actor.Dead && ReferenceEquals(target, viewer))
                        yield return new($"ad01darya/shackle/{i++}", rule.Component, act, Ad01DaryaShackleCircle, source.Actor.Position, 0f);
                break;
            }
            case "TidalWave":
                if (ad01DaryaTidalWavePuddles.Count != 0 && ad01DaryaTidalWaves.Count != 0)
                {
                    var kbOrigin = ad01DaryaTidalWaves[0].Origin;
                    var dx = kbOrigin.X - Center.X;
                    var dz = kbOrigin.Z - Center.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var dirX = len > 0f ? dx / len : 0f;
                    var dirZ = len > 0f ? dz / len : 0f;
                    for (var i = 0; i < ad01DaryaTidalWavePuddles.Count; ++i)
                    {
                        var puddle = ad01DaryaTidalWavePuddles[i].Position;
                        yield return new($"ad01darya/tw/{i}", rule.Component, default,
                            new Ad01DaryaTidalWaveTemplate(puddle, dirX, dirZ, 30f, 4f, 4f), puddle, 0f);
                    }
                }
                break;
            case "HydrobulletSpread":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, [], ad01DaryaSpreads, 0f, Ad01DaryaHydrobulletSpreadNavCircle))
                    yield return z;
                break;
            case "TidalSpout":
                foreach (var z in Ad01DaryaTidalSpoutNavigation(viewer, rule.Component))
                    yield return z;
                break;
        }
    }

    private IEnumerable<BozjaZone> Ad01DaryaTidalSpoutNavigation(BozjaActor viewer, string component)
    {
        if (ad01DaryaSpoutStacks.Count == 0)
            yield break;
        var members = Party.Where(p => p.Slot is >= 0 and < 64)
            .OrderBy(p => p.Slot)
            .Select(p => (p.Slot, Actor: Actors.GetValueOrDefault(p.EntityId)))
            .Where(x => x.Actor is { Actor.Dead: false })
            .Select(x => (x.Slot, Actor: x.Actor!))
            .ToArray();
        if (members.Length < 2)
            yield break;

        var viewerSlot = ViewerSlot(viewer);
        var isStackTarget = false;
        for (var i = 0; i < ad01DaryaSpoutStacks.Count; ++i)
        {
            var s = ad01DaryaSpoutStacks[i];
            if (ReferenceEquals(s.Target, viewer))
            {
                isStackTarget = true;
                var candidates = members
                    .Where(m => !ReferenceEquals(m.Actor, viewer)
                        && (ad01DaryaSpoutForbiddenMask & (1UL << m.Slot)) == 0
                        && !ad01DaryaSpoutStacks.Any(st => ReferenceEquals(st.Target, m.Actor)))
                    .Select(m => m.Actor.Actor.Position)
                    .ToArray();
                if (candidates.Length > 0)
                    yield return new($"ad01/spout/stacktarget/{i}", component, s.Activation, null, default, 0f,
                        candidates, JoinRadius: 3f);
            }
        }

        var joinCenters = new List<Vector3>();
        for (var i = 0; i < ad01DaryaSpoutStacks.Count; ++i)
        {
            var s = ad01DaryaSpoutStacks[i];
            if (ReferenceEquals(s.Target, viewer))
                continue;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position);
            if ((uint)viewerSlot < 64 && (ad01DaryaSpoutForbiddenMask & (1UL << viewerSlot)) != 0)
            {
                yield return new($"ad01/spout/avoid/{i}", component, s.Activation,
                    new CircleTemplate(isStackTarget ? 12f : 6f), tPos, 0f);
                continue;
            }
            var numInside = members.Count(m => DistanceSquared(m.Actor.Actor.Position, tPos) <= 36f);
            var isInside = DistanceSquared(viewer.Actor.Position, tPos) <= 36f;
            if (!isInside && numInside < 3 || isInside && numInside <= 3)
            {
                joinCenters.Add(tPos);
                continue;
            }
            yield return new($"ad01/spout/avoid/{i}", component, s.Activation,
                new CircleTemplate(isStackTarget ? 12f : 6f), tPos, 0f);
        }
        if (joinCenters.Count > 0)
            yield return new($"ad01/spout/join", component, ad01DaryaSpoutStacks[0].Activation, null, default, 0f,
                joinCenters.ToArray(), JoinRadius: 6f);
    }

    private IEnumerable<BozjaHint> Ad01DaryaHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Darya || !Active)
            yield break;
        switch (rule.Component)
        {
            case "Hydrobullet":
            {
                var slot = ViewerSlot(viewer);
                if ((uint)slot < 64 && (ad01DaryaHydrobulletTargetsMask & (1UL << slot)) != 0 && ad01DaryaHydrobulletSpreads.Count != 0)
                    foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64 && pm.Slot != slot).OrderBy(pm => pm.Slot))
                        if ((ad01DaryaHydrobulletTargetsMask & (1UL << p.Slot)) != 0 && Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead)
                            yield return new("Spread!", DistanceSquared(viewer.Actor.Position, a.Actor.Position) <= 225f);
                break;
            }
            case "SeaShackles":
            {
                var bait = ad01DaryaShackleBaits.FirstOrDefault(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer));
                if (bait.Target == null)
                    yield break;
                var distSq = DistanceSquared(bait.Source.Actor.Position, viewer.Actor.Position);
                if (distSq < 625f && ad01DaryaShackleTethers.Contains((viewer, 376u)))
                    yield return new("Stretch tether further!");
                else if (distSq >= 625f || ad01DaryaShackleTethers.Contains((viewer, 377u)))
                    yield return new("Tether is stretched!", false);
                break;
            }
            case "TidalWave":
                if (Ad01DaryaMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "HydrobulletSpread":
                foreach (var h in UniformStackSpreadHints(viewer, [], ad01DaryaSpreads, 0f, 15f))
                    yield return h;
                break;
            case "TidalSpout":
                foreach (var h in Ad01DaryaTidalSpoutHints(viewer))
                    yield return h;
                break;
            case "AlluringOrder":
            {
                var moves = Ad01DaryaMovements(viewer, rule).ToArray();
                if (moves.Length > 0 && moves[^1].From != moves[^1].To && !Arena.Contains(moves[^1].To, 0f))
                    yield return new("Aim for safe spot!");
                break;
            }
        }
    }

    private IEnumerable<BozjaHint> Ad01DaryaTidalSpoutHints(BozjaActor viewer)
    {
        var viewerSlot = ViewerSlot(viewer);
        var ownStack = ad01DaryaSpoutStacks.FirstOrDefault(s => ReferenceEquals(s.Target, viewer));
        if (ownStack.Target != null)
        {
            var numStacked = 1;
            var stackedBad = false;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position);
            foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64))
            {
                if (Actors.TryGetValue(pm.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer)
                    && DistanceSquared(a.Actor.Position, tPos) <= 36f)
                {
                    ++numStacked;
                    stackedBad |= (ad01DaryaSpoutForbiddenMask & (1UL << pm.Slot)) != 0
                        || ad01DaryaSpoutStacks.Any(s => ReferenceEquals(s.Target, a));
                }
            }
            yield return new("Stack!", stackedBad || numStacked < 1 || numStacked > 3);
            goto gtfoCheck;
        }

        var activeParty = Party.Where(p => p.Slot is >= 0 and < 64)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Actor.Dead: false })
            .Cast<BozjaActor>()
            .ToArray();
        var numParticipating = 0;
        var numUnsatisfied = 0;
        foreach (var s in ad01DaryaSpoutStacks)
        {
            if ((uint)viewerSlot < 64 && (ad01DaryaSpoutForbiddenMask & (1UL << viewerSlot)) != 0)
                continue;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position);
            if (DistanceSquared(viewer.Actor.Position, tPos) <= 36f)
            {
                ++numParticipating;
                continue;
            }
            var numInside = 1 + activeParty.Count(p => !ReferenceEquals(p, s.Target) && DistanceSquared(p.Actor.Position, tPos) <= 36f);
            if (numInside < 1)
                ++numUnsatisfied;
        }
        if (numParticipating > 1) yield return new("Stack!");
        else if (numParticipating == 1) yield return new("Stack!", false);
        else if (numUnsatisfied > 0) yield return new("Stack!");

    gtfoCheck:
        if ((uint)viewerSlot < 64 && (ad01DaryaSpoutForbiddenMask & (1UL << viewerSlot)) != 0)
        {
            foreach (var s in ad01DaryaSpoutStacks)
                if (!ReferenceEquals(s.Target, viewer)
                    && DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position)) <= 36f)
                {
                    yield return new("GTFO from forbidden stacks!");
                    yield break;
                }
        }
    }

    private IEnumerable<BozjaDamage> Ad01DaryaDamage(BozjaRule rule)
    {
        yield break;
    }
}
