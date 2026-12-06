using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate LlymlaenDireRect = RayRectangleTemplate.Symmetric(80f, 40f);
    private static readonly GeometryTemplate LlymlaenNavTridentRect = RayRectangleTemplate.Symmetric(10f, 40f);
    private static readonly GeometryTemplate LlymlaenSeaFoamCircle = new BozjaCapsuleTemplate(1.5f, 3f);
    private static readonly GeometryTemplate LlymlaenFrothingRect = new ThaleiaBackRectTemplate(20f, 6f, 80f);
    private static readonly GeometryTemplate LlymlaenToTheLastRect = RayRectangleTemplate.Symmetric(10f, 80f);
    private static readonly GeometryTemplate LlymlaenTridentCircle = new CircleTemplate(18f);
    private static readonly GeometryTemplate LlymlaenSerpentRect = RayRectangleTemplate.Symmetric(20f, 80f);

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> llymlaenDireStraits = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> llymlaenNavKnockbacks = [];
    private (Vector3 Origin, DateTime Activation)? llymlaenSurgingKnockback;
    internal Vector3 LlymlaenCorridorDir { get; private set; }

    private sealed class LlymlaenExaLine
    {
        public Vector3 Next;
        public Vector3 Advance;
        public DateTime TimeToMove;
        public int ExplosionsLeft;
        public float Rotation;
    }

    private readonly List<LlymlaenExaLine> llymlaenExas = [];
    private readonly List<BozjaAoe> llymlaenExaAoes = [];
    private bool llymlaenExasDirty;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> llymlaenToTheLast = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> llymlaenTridents = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> llymlaenSerpents = [];

    internal int LlymlaenTridentsCount => llymlaenTridents.Count;
    internal int LlymlaenSerpentsCount => llymlaenSerpents.Count;

    private void ClearLlymlaen()
    {
        LlymlaenCorridorDir = default;
        llymlaenDireStraits.Clear();
        llymlaenNavKnockbacks.Clear();
        llymlaenSurgingKnockback = null;
        llymlaenExas.Clear();
        llymlaenExaAoes.Clear();
        llymlaenExasDirty = false;
        llymlaenToTheLast.Clear();
        llymlaenTridents.Clear();
        llymlaenSerpents.Clear();
        if (IsLlymlaen)
            ExitLlymlaenCorridor();
    }

    private void ClearLlymlaenRule(string name)
    {
        switch (name)
        {
            case "DireStraits": llymlaenDireStraits.Clear(); break;
            case "NavigatorsTridentKnockback": llymlaenNavKnockbacks.Clear(); break;
            case "SurgingWaveShockwave": llymlaenSurgingKnockback = null; break;
            case "SurgingWaveFrothingSea": llymlaenExas.Clear(); llymlaenExaAoes.Clear(); llymlaenExasDirty = false; break;
            case "ToTheLast": llymlaenToTheLast.Clear(); break;
            case "TorrentialTridentAOE": llymlaenTridents.Clear(); break;
            case "SerpentsTide": llymlaenSerpents.Clear(); break;
            case "SurgingWaveCorridor": LlymlaenCorridorDir = default; break;
        }
    }

    internal void EnterLlymlaenCorridor()
    {
        if (LlymlaenCorridorDir.X > 0f)
        {
            Center = ThaleiaCatalog.LlymlaenEastCorridorCenter;
            allianceFinishArenaPoly = ThaleiaCatalog.LlymlaenEastCorridorPoly;
            allianceFinishArenaPolyCenter = Center;
            allianceFinishArenaShape = ThaleiaCatalog.LlymlaenEastCorridorPoly.ToArenaGeometry(Center);
            allianceFinishSampleRadius = ThaleiaCatalog.LlymlaenCorridorRadius;
            Arena = allianceFinishArenaShape;
        }
        else
        {
            Center = ThaleiaCatalog.LlymlaenWestCorridorCenter;
            allianceFinishArenaPoly = ThaleiaCatalog.LlymlaenWestCorridorPoly;
            allianceFinishArenaPolyCenter = Center;
            allianceFinishArenaShape = ThaleiaCatalog.LlymlaenWestCorridorPoly.ToArenaGeometry(Center);
            allianceFinishSampleRadius = ThaleiaCatalog.LlymlaenCorridorRadius;
            Arena = allianceFinishArenaShape;
        }
    }

    internal void ExitLlymlaenCorridor()
    {
        Center = ThaleiaCatalog.LlymlaenDefaultCenter;
        allianceFinishArenaPoly = null;
        allianceFinishArenaPolyCenter = default;
        allianceFinishArenaShape = null;
        allianceFinishSampleRadius = 0f;
        Arena = Definition.Arena;
    }

    private void UpdateLlymlaen()
    {
        if (llymlaenExasDirty)
        {
            llymlaenExasDirty = false;
            RebuildLlymlaenExaAoes();
        }
    }

    private void RebuildLlymlaenExaAoes()
    {
        llymlaenExaAoes.Clear();
        var rule = Definition.Rules.First(r => r.Component == "SurgingWaveFrothingSea");
        void Emit(LlymlaenExaLine l, DateTime act, bool danger)
        {
            var origin = DungeonEncounter.QuantizedDungeonPosition(l.Next);
            llymlaenExaAoes.Add(new(new(-1, rule, Primary!, origin, l.Rotation, act) { ShapeOverride = LlymlaenFrothingRect },
                Danger: danger, Risky: true));
        }
        // Future lines (second in sequence) first, FutureColor = Colors.Danger
        for (var i = 0; i < llymlaenExas.Count; ++i)
        {
            var l = llymlaenExas[i];
            if (l.ExplosionsLeft > 1)
            {
                var orig = l.Next;
                l.Next = orig + l.Advance;
                var futureTime = (l.TimeToMove > Now ? l.TimeToMove : Now).AddSeconds(0.9d);
                Emit(l, futureTime, true);
                l.Next = orig;
            }
        }
        // Imminent lines second, ImminentColor = Colors.AOE
        for (var i = 0; i < llymlaenExas.Count; ++i)
        {
            var l = llymlaenExas[i];
            if (l.ExplosionsLeft > 0)
                Emit(l, l.TimeToMove, false);
        }
    }

    private void LlymlaenStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (onlyRule == null || onlyRule.Component == "NavigatorsTridentKnockback")
            ImmuneStatus(actor, status, gain);
    }

    private void LlymlaenIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (AllianceFinishHas("DeepDiveNormal") && icon == 161u)
        {
            var rule = Definition.Rules.First(r => r.Component == "DeepDiveNormal");
            // Cast targets are handled by StackWithCastTargets on OnCastStarted
            _ = rule;
        }
    }

    private void LlymlaenMapEffect(byte index, uint state)
    {
        if (index != 0x49)
            return;
        if (AllianceFinishHas("SurgingWaveCorridor") && state is 0x02000001u or 0x00200001u or 0x00800040u or 0x08000400u)
        {
            LlymlaenCorridorDir = state switch
            {
                0x00800040u => new(-1f, 0f, 0f),
                0x08000400u => new(1f, 0f, 0f),
                _ => default,
            };
        }
        if (AllianceFinishHas("SurgingWaveFrothingSea") && state is 0x00800040u or 0x08000400u)
        {
            var (first, rot) = state == 0x00800040u
                ? (new Vector3(-80f, 0f, -900f), 90f * (MathF.PI / 180f))
                : (new Vector3(80f, 0f, -900f), -90f * (MathF.PI / 180f));
            var (s, c) = MathF.SinCos(rot);
            llymlaenExas.Add(new()
            {
                Next = first,
                Advance = new(2.3f * s, 0f, 2.3f * c),
                TimeToMove = Now.AddSeconds(30d),
                ExplosionsLeft = 13,
                Rotation = rot,
            });
            llymlaenExasDirty = true;
        }
    }

    private bool StartLlymlaenRule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "DireStraits" when aid is 36045u or 36046u:
            {
                llymlaenDireStraits.Add((cast.Location, cast.Rotation ?? 0f, Activation(actor, 4.8d)));
                if (llymlaenDireStraits.Count > 1)
                {
                    if (llymlaenDireStraits[0].Activation > llymlaenDireStraits[1].Activation)
                        (llymlaenDireStraits[0], llymlaenDireStraits[1]) = (llymlaenDireStraits[1], llymlaenDireStraits[0]);
                    var a2 = llymlaenDireStraits[1];
                    var (s, c) = MathF.SinCos(a2.Rotation);
                    llymlaenDireStraits[1] = (a2.Origin + new Vector3(3f * s, 0f, 3f * c), a2.Rotation, a2.Activation);
                }
                return true;
            }
            case "NavigatorsTridentKnockback" when aid == 34833u:
            {
                var act = Activation(actor);
                llymlaenNavKnockbacks.Add((cast.Location, 0f, act));
                llymlaenNavKnockbacks.Add((cast.Location, MathF.PI, act));
                return true;
            }
            case "SurgingWaveShockwave" when aid == 34836u:
                llymlaenSurgingKnockback = (cast.Location, Activation(actor));
                return true;
            case "ToTheLast" when aid == 34838u:
                llymlaenToTheLast.Add((cast.Location, cast.Rotation ?? 0f, Activation(actor, 5d + 1.9d * llymlaenToTheLast.Count)));
                return true;
            case "SerpentsTide" when aid == 34853u:
                llymlaenSerpents.Add((cast.Location, cast.Rotation ?? 0f, Activation(actor)));
                return true;
            case "TorrentialTridentAOE":
                return true;
        }
        return false;
    }

    private bool FinishLlymlaenRule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "DireStraits" when aid is 34831u or 34832u:
                IncAllianceFinishCount("DireStraits");
                if (llymlaenDireStraits.Count != 0)
                    llymlaenDireStraits.RemoveAt(0);
                if (llymlaenDireStraits.Count == 1)
                {
                    var a0 = llymlaenDireStraits[0];
                    var (s, c) = MathF.SinCos(a0.Rotation);
                    llymlaenDireStraits[0] = (a0.Origin - new Vector3(1.5f * s, 0f, 1.5f * c), a0.Rotation, a0.Activation);
                }
                return true;
            case "NavigatorsTridentAOE" when aid == 34833u:
                IncAllianceFinishCount("NavigatorsTridentAOE");
                break;
            case "NavigatorsTridentKnockback" when aid == 34833u:
                IncAllianceFinishCount("NavigatorsTridentKnockback");
                llymlaenNavKnockbacks.Clear();
                return true;
            case "SurgingWaveAOE" when aid == 34835u:
                IncAllianceFinishCount("SurgingWaveAOE");
                break;
            case "SurgingWaveShockwave" when aid == 34836u:
                IncAllianceFinishCount("SurgingWaveShockwave");
                llymlaenSurgingKnockback = null;
                return true;
            case "ToTheLast" when aid == 34840u:
                IncAllianceFinishCount("ToTheLast");
                if (llymlaenToTheLast.Count != 0)
                    llymlaenToTheLast.RemoveAt(0);
                return true;
            case "Stormwhorl" when aid == 34846u:
                IncAllianceFinishCount("Stormwhorl");
                break;
            case "Maelstrom" when aid == 34858u:
                IncAllianceFinishCount("Maelstrom");
                break;
            case "Stormwinds" when aid == 34847u:
                IncAllianceFinishCount("Stormwinds");
                break;
        }
        return false;
    }

    private void LlymlaenEffect(BozjaActor actor, uint action, ulong target)
    {
        if (action == 34826u && AllianceFinishHas("SurgingWaveFrothingSea"))
        {
            IncAllianceFinishCount("SurgingWaveFrothingSea");
            if (llymlaenExas.Count != 0)
            {
                var line = llymlaenExas[0];
                line.Next += 2f * line.Advance;
                line.TimeToMove = Now.AddSeconds(0.9d);
                --line.ExplosionsLeft;
                if (line.ExplosionsLeft == 0)
                    llymlaenExas.RemoveAt(0);
                llymlaenExasDirty = true;
            }
        }
        else if (action == 34843u)
        {
            if (AllianceFinishHas("TorrentialTridentLanding"))
                IncAllianceFinishCount("TorrentialTridentLanding");
            if (AllianceFinishHas("TorrentialTridentAOE"))
                llymlaenTridents.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), Now.AddSeconds(13.8d)));
        }
        else if (action == 34844u && AllianceFinishHas("TorrentialTridentAOE"))
        {
            IncAllianceFinishCount("TorrentialTridentAOE");
            if (llymlaenTridents.Count != 0)
                llymlaenTridents.RemoveAt(0);
        }
        else if (action is 34854u or 34855u or 34856u or 34857u && AllianceFinishHas("SerpentsTide"))
        {
            IncAllianceFinishCount("SerpentsTide");
            llymlaenSerpents.Clear();
        }
        else if (action == 35948u && AllianceFinishHas("Godsbane"))
            IncAllianceFinishCount("Godsbane");
    }

    private IEnumerable<BozjaAoe> LlymlaenVisible(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "DireStraits":
                for (var i = 0; i < llymlaenDireStraits.Count; ++i)
                {
                    var (origin, rot, act) = llymlaenDireStraits[i];
                    yield return new(new(-(i + 1), rule, Primary!, origin, rot, act) { ShapeOverride = LlymlaenDireRect }, false, true);
                }
                break;
            case "SurgingWaveSeaFoam":
                foreach (var sf in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid == 0x4029u))
                    yield return new(new(-(long)sf.Actor.Id, rule, sf, sf.Actor.Position, sf.Actor.Rotation, default) { ShapeOverride = LlymlaenSeaFoamCircle }, false, true);
                break;
            case "SurgingWaveFrothingSea":
                if (llymlaenExasDirty)
                {
                    llymlaenExasDirty = false;
                    RebuildLlymlaenExaAoes();
                }
                foreach (var a in llymlaenExaAoes)
                    yield return a;
                break;
            case "ToTheLast":
            {
                var count = llymlaenToTheLast.Count;
                var max = Math.Min(count, 2);
                for (var i = 0; i < max; ++i)
                {
                    var (origin, rot, act) = llymlaenToTheLast[i];
                    yield return new(new(-(i + 1), rule, Primary!, origin, rot, act) { ShapeOverride = LlymlaenToTheLastRect },
                        Danger: i == 0 && count > 1, Risky: i == 0);
                }
                break;
            }
            case "TorrentialTridentAOE":
            {
                var count = llymlaenTridents.Count;
                var max = Math.Min(count, 5);
                for (var i = 0; i < max; ++i)
                {
                    var (origin, act) = llymlaenTridents[i];
                    yield return new(new(-(i + 1), rule, Primary!, origin, 0f, act) { ShapeOverride = LlymlaenTridentCircle },
                        Danger: i == 0 && count > 1, Risky: true);
                }
                break;
            }
            case "SerpentsTide":
                for (var i = 0; i < llymlaenSerpents.Count; ++i)
                {
                    var (origin, rot, act) = llymlaenSerpents[i];
                    yield return new(new(-(i + 1), rule, Primary!, origin, rot, act) { ShapeOverride = LlymlaenSerpentRect }, false, true);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> LlymlaenHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        if (rule.Component == "NavigatorsTridentKnockback")
        {
            if (LlymlaenMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)
                || llymlaenSerpents.Any(s => DungeonSourceGeometry.Contains(LlymlaenSerpentRect, s.Origin, s.Rotation, m.To))))
                yield return new("About to be knocked into danger!");
        }
        else if (rule.Component == "SurgingWaveShockwave")
        {
            if (LlymlaenMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
        }
    }

    private IEnumerable<string> LlymlaenGlobalHints(BozjaRule rule) => [];

    private IEnumerable<BozjaZone> LlymlaenNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "DireStraits":
            case "SurgingWaveFrothingSea":
            case "ToTheLast":
            case "TorrentialTridentAOE":
            case "SerpentsTide":
            {
                var i = 0;
                foreach (var a in LlymlaenVisible(viewer, rule))
                    if (a.Risky)
                        yield return new($"a32llymlaen/{rule.Component}/{i++}", rule.Component, a.Cast.Activation,
                            a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "SurgingWaveSeaFoam":
                foreach (var sf in Actors.Values.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid == 0x4029u))
                {
                    var origin = sf.Actor.Position;
                    foreach (var (length, time) in new[] { (1.5f, Now.AddSeconds(1.1d)), (3f, Now.AddSeconds(3d)),
                        (6f, Now.AddSeconds(10d)), (9f, DateTime.MaxValue) })
                        yield return new($"a32llymlaen/seafoam/{sf.Actor.Id}/{length}", rule.Component, time,
                            new BozjaCapsuleTemplate(1.5f, length), origin, sf.Actor.Rotation);
                    yield return new($"a32llymlaen/seafoam/{sf.Actor.Id}/obstacle", rule.Component, default,
                        new CircleTemplate(1.5f), origin, 0f, Obstacle: true);
                }
                break;
            case "NavigatorsTridentKnockback":
                if (llymlaenNavKnockbacks.Count > 0 && !WindImmune(viewer, llymlaenNavKnockbacks[0].Activation))
                {
                    var rects = llymlaenSerpents.Count > 0
                        ? llymlaenSerpents.Select(s =>
                        {
                            var (sin, cos) = MathF.SinCos(s.Rotation);
                            return (s.Origin, new Vector2(sin, cos));
                        }).ToArray()
                        : [];
                    yield return new("a32llymlaen/navkb", rule.Component, llymlaenNavKnockbacks[0].Activation,
                        new ThaleiaRectLeftRightZKnockbackTemplate(Center, 20f, 19f, 28f, rects, 80f, 10f), Center, 0f);
                }
                break;
            case "SurgingWaveShockwave":
                if (llymlaenSurgingKnockback is { } skb)
                {
                    var shrinkPoly = LlymlaenCorridorDir.X > 0f
                        ? ThaleiaCatalog.LlymlaenEastCorridorShrinkPoly
                        : ThaleiaCatalog.LlymlaenWestCorridorShrinkPoly;
                    yield return new("a32llymlaen/surgingkb", rule.Component, skb.Activation,
                        new SanDoriaPolygonKnockbackTemplate(Center, skb.Origin, 68f, shrinkPoly, ThaleiaCatalog.LlymlaenCorridorRadius + 15f),
                        Center, 0f);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> LlymlaenDamage(BozjaRule rule) => [];

    private IEnumerable<(Vector3 From, Vector3 To)> LlymlaenMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "NavigatorsTridentKnockback")
        {
            if (llymlaenNavKnockbacks.Count == 0 || WindImmune(viewer, llymlaenNavKnockbacks[0].Activation))
                yield break;
            var pos = viewer.Actor.Position;
            foreach (var (origin, rot, _) in llymlaenNavKnockbacks)
            {
                if (DungeonSourceGeometry.Contains(new FanTemplate(30f, MathF.PI), origin, rot, pos))
                {
                    var (s, c) = MathF.SinCos(rot);
                    var to = pos + new Vector3(20f * s, 0f, 20f * c);
                    yield return (pos, to);
                    pos = to;
                }
            }
        }
        else if (rule.Component == "SurgingWaveShockwave" && llymlaenSurgingKnockback is { } kb)
        {
            var from = viewer.Actor.Position;
            if (TryKnockbackAway(from, kb.Origin, 68f, out var to))
                yield return (from, to);
        }
    }
}
