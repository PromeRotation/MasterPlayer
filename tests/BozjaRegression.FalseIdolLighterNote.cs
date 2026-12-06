using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunFalseIdolLighterNote(Action<string, Action> run)
    {
        run("FalseIdol source LighterNote raw outline order duplicate origin axis and world ULP boundaries", FalseIdolNoteOutlines);
        run("FalseIdol source LighterNote Icon target slot64 shared activation and original caster movement", FalseIdolNoteBait);
        run("FalseIdol source LighterNote all four pose fields gate batch and cached exaflare refresh", FalseIdolNoteMovement);
        run("FalseIdol source LighterNote reverse caster FIFO exact Effect target clock cache and zero count", FalseIdolNoteLines);
        run("FalseIdol source LighterNote RayAABB signed zero NaN edges and outside finite work", FalseIdolNoteRays);
        run("FalseIdol source FrameStart full pose subtraction repeated timestamps original generation and NaN", FalseIdolNoteFramePose);
        run("FalseIdol source LighterNote clipped outline prefix preserves arena visuals without sentinel expansion", FalseIdolNoteClipping);
        run("FalseIdol source LighterNote dynamic center sampled at outline and stopped line publication", FalseIdolNoteDynamicCenter);
        run("FalseIdol source LighterNote moving pending caster blocks dirty old AOE cache until whole batch stops", FalseIdolNoteDirtyCache);
    }

    private static BossComponent FalseIdolNoteSource(BossModule module, string name)
        => (BossComponent)Activator.CreateInstance(typeof(BossModule).Assembly.GetType(
            "BossMod.Shadowbringers.Alliance.A35FalseIdol." + name, true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [module], null)!;

    private static void FalseIdolNoteOutlines()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            foreach (var oid in new[] { 0x318Eu, 0x318Fu })
                // Out-of-arena rays are checked numerically below. The source
                // drawing loop itself can expand its MaxValue sentinel hundreds
                // of millions of times on this CLR, so never invoke that sink.
                foreach (var offset in new[] { 0f, 3f, MathF.BitIncrement(-697f) + 700f, -26f, 27f, -27f })
                {
                    var source = FalseIdolNoteSource(module, "LighterNoteBait");
                    var position = new Vector3(-700f + offset, 37, -700f + offset);
                    var input = Cll1Fixture.Actor(31, oid, position);
                    var actor = new Actor(31, oid, 0, 0, "", 0, default, default, 1, new(position, .731f));
                    var native = new FalseIdolLighterNote();
                    source.OnActorCreated(actor); native.Created(new(input), START);
                    var sink = new MechanicDrawSink(new());
                    using (MechanicDrawSink.Install(sink)) source.DrawArenaForeground(0, f.Viewer);
                    var expected = sink.Commands.OfType<MechanicDrawZoneCircle>().ToArray();
                    Check(expected.Select(c => c.Center.ToVec3()).SequenceEqual(native.BaitOutlines()),
                        $"FalseIdol raw unquantized outline list {oid:X}/{offset:R}");
                    Check(expected.All(c => c.Outline && c.Radius == 6 && c.Thickness == 1),
                        "FalseIdol outline source style");
                    if (offset == 0)
                        Check(expected.Length == 9 && expected.Count(c => c.Center == new WPos(-700, -700)) == 2,
                            "FalseIdol both axes publish origin independently");
                }
        }
    }

    private static void FalseIdolNoteBait()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x318F, new(-701.123f, 7, -702.789f)));
        f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var source = FalseIdolNoteSource(module, "LighterNoteBait");
            var native = new FalseIdolLighterNote();
            var actor = f.Session.World.Actors.Find(31)!;
            var original = new BozjaActor(f.Actors.Single(a => a.Id == 31));
            source.OnActorCreated(actor); native.Created(original, START);
            f.Session.BeginFrame(START.AddSeconds(2));
            source.OnActorCreated(actor); native.Created(original, f.Session.World.CurrentTime);
            Check(native.BaitCasters.Count == 2 && native.BaitActivation == START.AddSeconds(6.9d),
                "FalseIdol duplicate Created and shared last creation clock");
            foreach (var slot in new[] { 0, 8, 23, 24, 63 })
            {
                f.Session.Execute(new PartyState.OpModify(slot, new PartyState.Member(777, 777, false, "")));
                source.OnEventIcon(actor, 1, 777); native.Icon(1, slot);
                var text = new BossComponent.TextHints(); source.AddHints(slot, f.Viewer, text);
                Check(text.Single().Item1 == "Bait exaflare away from raid!" && (native.Targets & (1UL << slot)) != 0,
                    "FalseIdol Icon uses targetID slot including explicit high slots");
                var ai = new AIHints(); source.AddAIHints(slot, f.Viewer, default, ai);
                Check(ai.ForbiddenZones.Count == native.BaitCasters.Count + 1
                    && ai.ForbiddenZones.All(z => z.Item2 == native.BaitActivation),
                    "FalseIdol bait shared activation includes marked center");
                foreach (var point in new[] { new WPos(-700, -700), new WPos(-676, -700), new WPos(-675, -700), new WPos(-710, -720) })
                {
                    Check(ai.ForbiddenZones[^1].Item1.Contains(point) == ((point - new WPos(-700, -700)).LengthSq() <= 24.5f * 24.5f),
                        "FalseIdol independent source center radius");
                    Check(ai.ForbiddenZones[0].Item1.Contains(point) == ((point - actor.Position).LengthSq() <= 36f),
                        "FalseIdol independent source original caster circle");
                }
                f.Session.Execute(new PartyState.OpModify(slot, PartyState.EmptySlot));
            }
            source.OnActorModelStateChange(actor, 0, 1, 0); native.Model(original, 1, f.Session.World.CurrentTime);
            Check(native.Targets == 0, "FalseIdol model event clears all targets");
            actor.PrevPosRot = actor.PosRot;
            actor.PosRot += new Vector4(0, 1, 0, 0);
            original.Actor = original.Actor with { Position = original.Actor.Position + Vector3.UnitY };
            source.Update(); native.Update(f.Session.World.CurrentTime, _ => false);
            Check(native.BaitCasters.Count == 2, "FalseIdol Y-only movement keeps original baits");
            actor.PrevPosRot = actor.PosRot;
            source.Update(); native.Update(f.Session.World.CurrentTime, _ => true);
            Check(native.BaitCasters.Count == 0, "FalseIdol stationary original baits removed together");
            var hints = new AIHints(); source.AddAIHints(63, f.Viewer, default, hints);
            Check(hints.ForbiddenZones.Count == 0, "FalseIdol source and native empty after removal");
        }
    }

    private static void CompareFalseIdolNote(Exaflare source, FalseIdolLighterNote native, Actor viewer)
    {
        Check(source.Lines.Count == native.Lines.Count, "FalseIdol raw exaflare line count");
        for (var i = 0; i < source.Lines.Count; ++i)
        {
            var e = source.Lines[i]; var a = native.Lines[i];
            Check(e.Next.ToVec3() == a.Next && e.Advance.ToVec3() == a.Advance && e.NextExplosion == a.Activation
                && e.ExplosionsLeft == a.Left, "FalseIdol raw exaflare fields at line " + i);
        }
        var expected = source.ActiveAOEs(0, viewer).ToArray();
        Check(expected.Length == native.Aoes.Count, "FalseIdol cached exaflare AOE length");
        for (var i = 0; i < expected.Length; ++i)
        {
            var e = expected[i]; var a = native.Aoes[i];
            Check(e.Origin.ToVec3() == a.Origin && e.Activation == a.Activation && e.Risky == a.Risky
                && e.Color == (a.Danger ? Colors.Danger : Colors.AOE), "FalseIdol cached future first imminent last item " + i);
        }
    }

    private static void FalseIdolNoteMovement()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x318F, new(-700, 0, -700)));
        f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            foreach (var delta in new[] { Vector4.UnitX, Vector4.UnitY, Vector4.UnitZ, Vector4.UnitW, new Vector4(float.NaN, 0, 0, 0) })
            {
                var now = f.Session.World.CurrentTime;
                var source = (Exaflare)FalseIdolNoteSource(module, "LighterNoteExaflare");
                var native = new FalseIdolLighterNote();
                var actor = f.Session.World.Actors.Find(31)!;
                actor.PosRot = new(-700, 0, -700, 0); actor.PrevPosRot = actor.PosRot;
                var original = new BozjaActor(f.Actors.Single(a => a.Id == 31));
                source.OnActorModelStateChange(actor, 0, 1, 0); native.Model(original, 1, now);
                actor.PosRot += delta;
                source.Update(); native.Update(now, _ => false);
                CompareFalseIdolNote(source, native, f.Viewer);
                Check(native.ExaflareCasters.Count == 1 && native.Lines.Count == 0,
                    "FalseIdol any moving pose component gates whole batch including NaN subtraction");
                actor.PosRot = new(-700, 0, -700, 0); actor.PrevPosRot = actor.PosRot;
                source.Update(); native.Update(now, _ => true);
                CompareFalseIdolNote(source, native, f.Viewer);
                Check(native.ExaflareCasters.Count == 0 && native.Lines.Count == 2, "FalseIdol stationary frame creates both directions");
                f.Session.BeginFrame(now.AddSeconds(100));
                source.Update(); native.Update(f.Session.World.CurrentTime, _ => true);
                CompareFalseIdolNote(source, native, f.Viewer);
                Check(native.Aoes[0].Activation < f.Session.World.CurrentTime, "FalseIdol unchanged version retains old cached times");
            }
        }
    }

    private static void FalseIdolNoteLines()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x318F, new(-700, 0, -700)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x318E, new(-726, 0, -700)));
        f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var source = (Exaflare)FalseIdolNoteSource(module, "LighterNoteExaflare");
            var native = new FalseIdolLighterNote();
            foreach (var id in new ulong[] { 31, 32 })
            {
                f.Session.BeginFrame(START.AddSeconds(id - 31));
                var actor = f.Session.World.Actors.Find(id)!;
                source.OnActorModelStateChange(actor, 0, 1, 0);
                native.Model(new(f.Actors.Single(a => a.Id == id)), 1, f.Session.World.CurrentTime);
            }
            source.Update(); native.Update(f.Session.World.CurrentTime, _ => true);
            CompareFalseIdolNote(source, native, f.Viewer);
            Check(native.Lines[0].Next.X == -726 && native.Lines[1].Left == 0
                && native.Aoes.Any(a => a.Origin == Vector3.Zero && a.Activation == default),
                "FalseIdol reverse caster insertion retains zero-count source default imminent");
            for (var i = 0; i < 16; ++i)
            {
                if (source.Lines.Count == 0) break;
                f.Session.BeginFrame(START.AddSeconds(10 + i));
                var p = source.Lines[0].Next.ToVec3() + new Vector3(i % 2 == 0 ? .025f : 0, 123, 0);
                var action = i % 3 == 0 ? 23512u : i % 2 == 0 ? 23513u : 23514u;
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, p, 0, 0, default));
                native.Effect(action, p, f.Session.World.CurrentTime);
                CompareFalseIdolNote(source, native, f.Viewer);
                source.Update(); native.Update(f.Session.World.CurrentTime, _ => true);
                CompareFalseIdolNote(source, native, f.Viewer);
            }
            native.Clear();
            Check(native.Lines.Count == 0 && native.ExaflareCasters.Count == 0 && native.Aoes.Count == 0, "FalseIdol note owner release");
        }
    }

    private static void FalseIdolNoteRays()
    {
        foreach (var x in new[] { -28f, -27f, -3f, -0f, 0f, 3f, 27f, 28f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            foreach (var z in new[] { -27f, 0f, 27f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                foreach (var direction in new[] { new WDir(0f, 1), new WDir(-0f, -1), new WDir(1, 0f), new WDir(-1, -0f) })
                {
                    var expected = Intersect.RayAABB(new WDir(x, z), direction, 27, 27);
                    var actual = FalseIdolLighterNote.RayAabb(x, z, direction.X, direction.Z);
                    Check(BitConverter.SingleToInt32Bits(expected) == BitConverter.SingleToInt32Bits(actual),
                        "FalseIdol exact source RayAABB NaN bits and signed zero");
                }
    }

    private static void FalseIdolNoteFramePose()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x318F, new(-700, 0, -700)));
        f.Frame(0);
        var source = f.Session.World.Actors.Find(31)!;
        var actor = new BozjaActor(f.Actors.Single(a => a.Id == 31));
        var motion = new FalseIdolActorMotion(); motion.Created(actor);
        foreach (var delta in new[] { Vector4.Zero, Vector4.UnitX, Vector4.UnitY, Vector4.UnitZ, Vector4.UnitW,
            new Vector4(float.NaN, 0, 0, 0), Vector4.Zero })
        {
            // BeginFrame is a real OpFrameStart, even with an identical clock.
            f.Session.BeginFrame(START); motion.BeginFrame([actor]);
            source.PosRot += delta;
            actor.Actor = actor.Actor with
            {
                Position = actor.Actor.Position + new Vector3(delta.X, delta.Y, delta.Z),
                Rotation = actor.Actor.Rotation + delta.W,
            };
            Check((source.LastFrameMovementVec4 == default) == motion.Stationary(actor),
                "FalseIdol real FrameStart previous pose and NaN subtraction");
        }
        var replacement = new BozjaActor(actor.Actor with { Position = new(-700, 0, -700) });
        motion.Created(replacement);
        Check(motion.Stationary(replacement) && !motion.Stationary(actor),
            "FalseIdol new same-ID generation initializes its own pose without replacing retained original");
        motion.Clear();
        source.PosRot = new(-700, 0, -700, 0);
        actor.Actor = actor.Actor with { Position = new(-700, 0, -700), Rotation = 0 };
        motion.Created(actor); motion.BeginFrame([actor]);
        source.PrevPosRot = source.PosRot; source.PosRot += Vector4.UnitY;
        actor.Actor = actor.Actor with { Position = actor.Actor.Position + Vector3.UnitY };
        replacement = new BozjaActor(actor.Actor);
        motion.Created(replacement); motion.BeginFrame([replacement]);
        Check(!motion.Stationary(actor) && motion.Stationary(replacement),
            "FalseIdol a finite moving retired original is not ticked by same-ID replacement");
        motion.Clear();
    }

    private static void FalseIdolNoteClipping()
    {
        var center = FalseIdolArena.OriginalCenter;
        var huge = new FalseIdolLighterNote();
        huge.Created(new(Cll1Fixture.Actor(31, 0x318E, new(541134272f, 0, -700))), START);
        var hugeActual = huge.BaitOutlines(center, 25).ToArray();
        var hugeExpected = Enumerable.Range(90189140, 22).Select(k => new WPos(541134272f, -700)
            + k * 6f * new WDir(-1, 0)).Select(p => p.ToVec3())
            .Where(p => MathF.Abs(p.X - center.X) <= 31).ToArray();
        Check(hugeExpected.SequenceEqual(hugeActual) && hugeActual.Count(p => p.X == -704) == 5,
            "FalseIdol exact rounded index search retains last huge finite visible duplicate");
        foreach (var oid in new[] { 0x318Eu, 0x318Fu })
            foreach (var offset in new[] { Vector3.Zero, new Vector3(3, 0, 3), new Vector3(28, 0, 28),
                new Vector3(30, 0, -100), new Vector3(100, 0, 30) })
            {
                var notes = new FalseIdolLighterNote();
                notes.Created(new(Cll1Fixture.Actor(31, oid, center + offset)), START);
                // All potentially visible circles fit in this finite prefix;
                // the source cardinal arithmetic and sentinel remain unchanged.
                var expected = new List<Vector3>();
                var sourceOffset = new WDir(offset.X, offset.Z);
                var dirs = oid == 0x318F ? new[] { new WDir(0, 1), new WDir(0, -1) }
                    : [new WDir(1, 0), new WDir(-1, 0)];
                for (var j = 0; j < 2; ++j)
                {
                    var sourceCount = (int)Intersect.RayAABB(sourceOffset, dirs[j], 27, 27) / 6 + (j == 0 ? 1 : 0);
                    for (var k = 0; k < Math.Min(128, sourceCount); ++k)
                    {
                        var p = (new WPos(-700 + offset.X, -700 + offset.Z) + k * 6f * dirs[j]).ToVec3();
                        if (MathF.Abs(p.X - center.X) <= 31 && MathF.Abs(p.Z - center.Z) <= 31) expected.Add(p);
                    }
                }
                var actual = notes.BaitOutlines(center, 25).ToArray();
                Check(expected.SequenceEqual(actual) && actual.Length <= 24,
                    "FalseIdol analytic cull retains visible order and duplicate centers");
            }
    }

    private static void FalseIdolNoteDynamicCenter()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x318F, new(-700, 0, -697))); f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var sourceBait = FalseIdolNoteSource(module, "LighterNoteBait");
            var source = (Exaflare)FalseIdolNoteSource(module, "LighterNoteExaflare");
            var actor = f.Session.World.Actors.Find(31)!;
            var original = new BozjaActor(f.Actors.Single(a => a.Id == 31));
            var native = new FalseIdolLighterNote();
            sourceBait.OnActorCreated(actor); native.Created(original, START);
            // Change after Created, before either query. Center is not locked
            // to the note's creation pose or to its original arena.
            module.Arena.Center = new(-700, -699);
            var sink = new MechanicDrawSink(new());
            using (MechanicDrawSink.Install(sink)) sourceBait.DrawArenaForeground(0, f.Viewer);
            Check(sink.Commands.OfType<MechanicDrawZoneCircle>().Select(c => c.Center.ToVec3())
                .SequenceEqual(native.BaitOutlines(module.Arena.Center.ToVec3())), "FalseIdol dynamic outline center");
            source.OnActorModelStateChange(actor, 0, 1, 0); native.Model(original, 1, START);
            source.Update(); native.Update(START, _ => true, module.Arena.Center.ToVec3());
            CompareFalseIdolNote(source, native, f.Viewer);
            Check(native.Lines[1].Left == 4, "FalseIdol shifted center changes the negative line count");
        }
    }

    private static void FalseIdolNoteDirtyCache()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x318F, new(-700, 0, -700)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x318E, new(-710, 0, -710))); f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var source = (Exaflare)FalseIdolNoteSource(module, "LighterNoteExaflare");
            var native = new FalseIdolLighterNote();
            var motion = new FalseIdolActorMotion();
            var originals = new[] { 31ul, 32ul }.Select(id => new BozjaActor(f.Actors.Single(a => a.Id == id))).ToArray();
            foreach (var original in originals) motion.Created(original);
            var first = f.Session.World.Actors.Find(31)!;
            var second = f.Session.World.Actors.Find(32)!;
            source.OnActorModelStateChange(first, 0, 1, 0); native.Model(originals[0], 1, START);
            source.Update(); native.Update(START, motion.Stationary);
            var cache = native.Aoes;
            f.Session.BeginFrame(START.AddSeconds(1)); motion.BeginFrame(originals);
            second.PosRot += Vector4.UnitY;
            originals[1].Actor = originals[1].Actor with { Position = originals[1].Actor.Position + Vector3.UnitY };
            source.OnActorModelStateChange(second, 0, 1, 0); native.Model(originals[1], 1, f.Session.World.CurrentTime);
            var point = source.Lines[0].Next.ToVec3();
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 23513), 0, 0, 0, point, 0, 0, default));
            native.Effect(23513, point, f.Session.World.CurrentTime);
            source.Update(); native.Update(f.Session.World.CurrentTime, motion.Stationary);
            CompareFalseIdolNote(source, native, f.Viewer);
            Check(ReferenceEquals(cache, native.Aoes) && native.ExaflareCasters.Count == 1,
                "FalseIdol dirty version waits while pending original still moves");
            f.Session.BeginFrame(START.AddSeconds(1)); motion.BeginFrame(originals);
            source.Update(); native.Update(f.Session.World.CurrentTime, motion.Stationary);
            CompareFalseIdolNote(source, native, f.Viewer);
            Check(!ReferenceEquals(cache, native.Aoes) && native.ExaflareCasters.Count == 0 && native.Lines.Count == 4,
                "FalseIdol repeated timestamp FrameStart releases whole batch and rebuilds dirty cache");
        }
    }
}
