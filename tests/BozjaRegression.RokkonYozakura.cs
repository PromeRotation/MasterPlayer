using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunYozakura(Action<string, Action> run)
    {
        run("Yozakura ordinary hot cold delayed tankbuster and three arenas", YozakuraOrdinary);
        run("Yozakura mud predictions original caster event spawn and knockback", YozakuraMud);
        run("Yozakura rotating lance queued advance cached clock and whirl counter", YozakuraRotations);
        run("Yozakura ordered seals recursive second wave and seasons retained color", YozakuraSeals);
        run("Yozakura root icon chase custom central rectangle and dead target", YozakuraRoot);
        run("Yozakura mud residual original raw CastInfo and explicit missing input", YozakuraMudResidual);
        run("Yozakura displacement zero direction and projected three route walls", YozakuraProjection);
        run("Yozakura custom SDF boundary and nonfinite union inputs", YozakuraGeometry);
        run("Yozakura gaol module priority and source gaze directions", YozakuraTargets);
    }

    private static CastrumFixture YozakuraFixture(bool combat = true)
        => new(combat, alliance: RokkonYozakuraCatalog.Definition) { ContentFinderOverride = 945 };

    private static void YozakuraOrdinary()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = YozakuraFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(33705, target: 101) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source != null, "Yozakura source CFC945");
            f.Change(20, a => a with { Cast = null }); f.Frame(1);
            Check(f.Native.Damage(f.NativeViewer).Any(), "Yozakura delayable survives Finish");
            f.Frame(2, packet: new MechanicEventActionEffect(20, 1, 33705, 101, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, 33705, 101));
            Check(!f.Native.Damage(f.NativeViewer).Any(), "Yozakura hit clears locked target");
            f.Frame(3, packet: new MechanicEventMapEffect(0x35, 0x00020001),
                native: () => f.Native.MapEffect(0x35, 0x00020001));
            var at = 4d;
            foreach (var action in RokkonYozakuraCatalog.Definition.Rules
                .Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Gaze)
                .SelectMany(r => r.Actions))
            {
                f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); ++at;
            }
        }
        foreach (var x in new[] { -775f, 737f })
        {
            using var f = YozakuraFixture();
            var center = x < 0 ? new Vector3(-775, 0, 16) : new Vector3(737, 0, 220);
            for (var i = 0; i < f.Actors.Count; ++i)
                f.Actors[i] = f.Actors[i] with { Position = f.Actors[i].Position - f.Center + center };
            f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(33705, 1) }); f.Frame(1);
            Check(f.Source != null && f.Native.SampleRadius == (x > 700 ? 19.5f : 22.5f), "Yozakura initial route bounds");
        }
    }

    private static void YozakuraMud()
    {
        using var f = YozakuraFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3EE1, f.Center + Vector3.UnitX * 6));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3EE3, f.Center + Vector3.UnitZ * 5) with { Rotation = .8f });
        f.Change(20, a => a with { Cast = f.Spell(33674, 1, target: 101) }); f.Frame(1);
        f.Change(101, a => a with { Position = f.Center + new Vector3(.23f, 0, 7.18f) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        f.Frame(3.1, packet: new MechanicEventActionEffect(20, 1, 33674, 101, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 33674, 101));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EB907, f.Center + new Vector3(.23f, 0, 7.18f)) with { Kind = 7 });
        f.Frame(4);
        f.Change(20, a => a with { Cast = f.Spell(33683, 5) }); f.Frame(5);
        f.Change(100, a => a with { Position = f.Center + new Vector3(2, 0, 1) }); f.Frame(6);
        f.Change(32, a => a with { EventState = 7 }); f.Frame(7);
        f.Change(30, a => a with { Dead = true }); f.Frame(8);
        f.Actors.RemoveAll(a => a.Id is 30 or 31 or 32); f.Frame(9);
    }

    private static void YozakuraRotations()
    {
        using var f = YozakuraFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(33687, 1) }); f.Frame(1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(33688, 2) }); f.Frame(2);
        f.Frame(50);
        for (var i = 0; i < 11; ++i) f.Effect(51 + i, i == 0 ? 33689u : 33690u);
        for (var i = 0; i < 6; ++i)
        {
            f.Change(20, a => a with { Cast = f.Spell(i == 0 ? 33679u : 33680u, 70 + i * 2) }); f.Frame(70 + i * 2);
            f.Change(20, a => a with { Cast = null }); f.Frame(71 + i * 2);
        }
    }

    private static void YozakuraSeals()
    {
        using var f = YozakuraFixture(); f.Frame(0);
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), (uint)(0x1EB88B + i), f.Center) with { Kind = 7 });
        f.Frame(1);
        void Animation(ulong id, uint state, double at)
            => f.Frame(at, packet: new MechanicEventEObjAnimation(id, (ushort)(state >> 16), (ushort)state),
                native: () => f.Native.EAnim(id, state));
        for (var i = 0; i < 4; ++i) Animation((ulong)(30 + i), 0x00100020, 2 + i);
        Animation(30, 0x00400080, 6);
        Animation(33, 0x00400080, 7);
        f.Change(20, a => a with { Cast = f.Spell(33653, 8) }); f.Frame(8);
        f.Change(20, a => a with { Cast = null }); f.Frame(9);
        var at = 10d;
        for (var i = 0; i < 10; ++i)
        {
            f.Change(20, a => a with { Cast = f.Spell(i % 2 == 0 ? 33667u : 33668u, at) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); ++at;
        }
        for (var i = 0; i < 10; ++i)
        {
            f.Change(20, a => a with { Cast = f.Spell((uint)(33669 + i % 4), at) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1); ++at;
        }
    }

    private static void YozakuraRoot()
    {
        using var f = YozakuraFixture(); f.Frame(0);
        f.Frame(1, packet: new MechanicEventIcon(197, 100, 100), native: () => f.Native.Icon(100, 197, 100));
        f.Change(20, a => a with { Cast = f.Spell(33701, 2, point: f.Actors.Single(a => a.Id == 100).Position) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        f.Frame(4, packet: new MechanicEventActionEffect(20, 1, 33701, 100, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 33701, 100));
        f.Change(100, a => a with { Dead = true }); f.Frame(5);
    }

    private static void YozakuraMudResidual()
    {
        using var f = YozakuraFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(33674, 1) }); f.Frame(1);
        var source = f.Source!.Components.OfType<VoidzoneAtCastTarget>().Single();
        var caster = f.Session.World.Actors.Find(20)!;
        source.OnCastStarted(caster, caster.CastInfo!);
        f.Native.Start(f.Native.Actors[20]);
        source.OnCastFinished(caster, caster.CastInfo!);
        f.Native.Finish(f.Native.Actors[20], f.Native.Actors[20].Cast!);
        caster.CastInfo = new() { Action = new(ActionType.Ability, 999), TargetID = 101, Location = new(13, 0, 17) };
        f.Native.Actors[20].RawCast = f.Native.Actors[20].RawCast! with
            { ActionId = 999, IsSpell = false, TargetId = 101, Location = new(13, 0, 17) };
        f.Native.Actors[20].Cast = null;
        f.Compare();
        caster.CastInfo = null;
        f.Native.Actors[20].RawCast = null;
        var sourceFailed = false;
        try { _ = source.ActiveAOEs(0, f.Viewer).Length; }
        catch (NullReferenceException) { sourceFailed = true; }
        var views = f.Native.YozakuraMud.Visible(f.Native.Actors);
        Check(sourceFailed && views.Length == 0 && f.Native.YozakuraMud.CastCount == 1
            && f.Native.SequenceError?.Contains("no current CastInfo") == true,
            "Yozakura missing original caster input retains state and exposes failure");
    }

    private static void YozakuraProjection()
    {
        foreach (var center in new[] { new Vector3(47, 0, 93), new Vector3(-775, 0, 16), new Vector3(737, 0, 220) })
        {
            using var f = YozakuraFixture();
            for (var i = 0; i < f.Actors.Count; ++i)
                f.Actors[i] = f.Actors[i] with { Position = f.Actors[i].Position - f.Center + center };
            f.Change(20, a => a with { Cast = f.Spell(33683, point: center) }); f.Frame(0);
            f.Change(100, a => a with { Position = center }); f.Frame(1);
            Check(!f.Native.YozakuraMovements(f.NativeViewer).Any(), "Yozakura zero vector skips movement");
            foreach (var offset in new[] { new Vector3(15, 0, 0), new Vector3(0, 0, -15), new Vector3(14, 0, 14) })
            {
                var from = center + offset;
                var to = from + Vector3.Normalize(offset) * 15;
                var sourceFrom = new WPos(from.X, from.Z);
                var sourceTo = new WPos(to.X, to.Z);
                var direction = sourceTo - sourceFrom;
                var length = direction.Length();
                direction /= length;
                var distance = f.Source!.Arena.IntersectRayBounds(sourceFrom, direction);
                var expected = f.Source.Arena.InBounds(sourceTo) ? to : distance <= length
                    ? (sourceFrom + direction * distance).ToVec3() : (Vector3?)null;
                Check(expected == f.Native.ForkedNormalAevisProjectedMarker(from, to, f.Native.SampleRadius),
                    "Yozakura projected marker source square ray intersection");
            }
        }
    }

    private static void YozakuraGeometry()
    {
        var center = new Vector3(47, 0, 93);
        var sourceRoot = new SDRect(new(66, 93), new(28, 93), 20);
        var nativeRoot = new RokkonYozakuraRootTemplate(center);
        var mud = center + new Vector3((float)Math.Sin(.7f), 0, (float)Math.Cos(.7f)) * 10;
        var direction = Angle.FromDirection(new WDir(mud.X - center.X, mud.Z - center.Z));
        var sourceUnion = new SDUnion([new SDCone(new(47, 93), 20, direction, 20f.Degrees()), new SDInvertedCircle(new(47, 93), 5)]);
        var nativeUnion = new RokkonYozakuraKnockbackTemplate(center, [mud]);
        foreach (var x in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 28f, 47f, 52f, 66f, MathF.BitIncrement(66) })
            foreach (var z in new[] { float.NaN, float.PositiveInfinity, 73f, 93f, 113f })
            {
                var point = new WPos(x, z);
                Same(sourceRoot.Distance(point), nativeRoot.Distance(x, z), "root");
                Same(sourceUnion.Distance(point), nativeUnion.Distance(x, z), "union");
            }
        static void Same(float expected, float actual, string label)
            => Check(expected == actual || float.IsNaN(expected) && float.IsNaN(actual), $"Yozakura {label} exact exceptional SDF {expected}/{actual}");
    }

    private static void YozakuraTargets()
    {
        using var f = YozakuraFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3EE2, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x7777, f.Center));
        f.Frame(0);
        var ai = new AIHints();
        foreach (var actor in f.Session.World.Actors.Where(a => a.OID != 0))
            ai.PotentialTargets.Add(new(actor, -3, false));
        f.Source!.GetType().GetMethod("CalculateModuleAIHints",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(f.Source, [0, f.Viewer, default(PartyRolesConfig.Assignment), ai]);
        Check(ai.PotentialTargets.All(t => t.Priority == f.Native.TargetPriority(f.Native.Actors[t.Actor.InstanceID].Actor)),
            "Yozakura source gaol priority and all other potential targets");
        Check(f.Native.YozakuraDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 1, 30 }),
            "Yozakura draws primary and living gaol only");
        foreach (var action in new uint[] { 33693, 33694 })
        {
            var at = action - 33692;
            f.Change(20, a => a with { Cast = f.Spell(action, at) }); f.Frame(at);
            ai = new();
            foreach (var component in f.Source.Components) component.AddAIHints(0, f.Viewer, default, ai);
            ai.Normalize();
            Check(ai.ForbiddenDirections.Select(d => (d.center.Rad, d.halfWidth.Rad, d.activation))
                .SequenceEqual(f.Native.GazeDirections(f.NativeViewer.Actor)), "Yozakura source cast gaze forbidden direction and clock source="
                    + string.Join("/", ai.ForbiddenDirections.Select(d => $"{d.center.Rad:R},{d.halfWidth.Rad:R},{d.activation:O}"))
                    + " native=" + string.Join("/", f.Native.GazeDirections(f.NativeViewer.Actor).Select(d => $"{d.Center:R},{d.HalfWidth:R},{d.Activation:O}")));
        }
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        Check(!f.Native.GazeDirections(f.NativeViewer.Actor).Any(), "Yozakura gaze Finish removes original caster");
    }
}
