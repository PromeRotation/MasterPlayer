using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;

internal static partial class BozjaRegression
{
    private static void RunFalseIdolShockwave(Action<string, Action> run)
    {
        run("FalseIdol source Shockwave queue first empty walls later snapshot reverse caster Finish and independent Effect", FalseIdolShockwaveEvents);
        run("FalseIdol source Shockwave first allowed rectangle later square bool SDF point and segment parity", FalseIdolShockwaveNavigation);
    }

    private static GenericKnockback FalseIdolShockwaveSource(BossModule module)
    {
        var type = typeof(BossModule).Assembly.GetType("BossMod.Shadowbringers.Alliance.A35FalseIdol.ArenaChanges", true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(module, null);
        return (GenericKnockback)FalseIdolNoteSource(module, "ShockwaveKB");
    }

    private static void FalseIdolShockwaveEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var source = FalseIdolShockwaveSource(module);
            var native = new FalseIdolShockwave();
            var arena = new FalseIdolArena(); arena.EnterPhaseTwo();
            module.Arena.Bounds = (ArenaBounds)module.GetType().GetField("ArenaP2", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
            var caster = f.Session.World.Actors.Find(1)!;
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, 23538), Location = new(-712.137f, 0, -710.277f) };
            void Start(Vector3 position)
            {
                caster.PosRot = new(position, .731f);
                source.OnCastStarted(caster, cast);
                native.Start(23538, cast.Location, position, arena.Center, module.CastFinishAt(cast));
            }
            void Compare()
            {
                var raw = (IEnumerable<GenericKnockback.Knockback>)source.GetType().GetField("_kbs", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
                var expected = raw.ToArray();
                Check(expected.Length == native.Casts.Count && source.NumCasts == native.NumCasts, "FalseIdol independent KB queue and Effect count");
                for (var i = 0; i < expected.Length; ++i)
                    Check(expected[i].Origin.ToVec3() == native.Casts[i].Origin && expected[i].Activation == native.Casts[i].Activation
                        && expected[i].SafeWalls.Select(w => (w.Vertex1.ToVec3(), w.Vertex2.ToVec3())).SequenceEqual(native.Casts[i].Walls),
                        "FalseIdol wall snapshot before first Start mutation " + i);
                Check(source.ActiveKnockbacks(0, f.Viewer).Length == Math.Min(1, native.Casts.Count), "FalseIdol only first KB active");
                foreach (var hitbox in new[] { .1f, .5f, 2f })
                    foreach (var position in new[] { new Vector3(-700, 0, -700), new Vector3(-720, 0, -720),
                        cast.Location, new Vector3(-712.137f, 0, -704) })
                    {
                        f.Viewer.PosRot = new(position, 0); f.Viewer.HitboxRadius = hitbox;
                        var e = source.CalculateMovements(0, f.Viewer);
                        var actual = native.Casts.FirstOrDefault()?.Landing(position, hitbox, (p, d) =>
                            arena.Geometry is AllianceArenaGeometry poly ? poly.Raycast(p, d)
                                : BozjaEncounter.AllianceRectangleRay((RectangleGeometry)arena.Geometry, p, d));
                        Check(e.Count == (actual == null ? 0 : 1) && (actual == null || e[0].to.ToVec3() == actual),
                            "FalseIdol raw landing with empty or frozen walls hitbox and exact origin");
                    }
            }
            Start(new(-712.137f, 0, -710.277f)); Start(new(-687.221f, 0, -689.433f));
            Check(native.Casts[0].Walls.Length == 0 && native.Casts[1].Walls.Length == 20, "FalseIdol first source wall copy remains empty");
            Compare();
            source.OnEventCast(caster, new(new(ActionType.Spell, 23538), 0, 0, 0, default, 0, 0, default)); native.Effect(23538);
            Compare();
            // Finish deliberately carries an unrelated caster. Source consumes
            // the queue head without consulting source identity.
            source.OnCastFinished(f.Viewer, cast); native.Finish(23538); Compare();
            source.OnCastFinished(f.Viewer, cast); native.Finish(23538); Compare();
            source.OnEventCast(caster, new(new(ActionType.Spell, 23538), 0, 0, 0, default, 0, 0, default)); native.Effect(23538);
            Check(native.NumCasts == 2, "FalseIdol Effect increments even with no cast");
            Start(new(-710, 0, -710)); Compare();
            Check(native.NumCasts == 0, "FalseIdol empty-wall Start resets Effect counter");
            native.Clear(); Check(native.Casts.Count == 0 && native.Walls.Count == 0, "FalseIdol Shockwave owner release");
        }
    }

    private static void FalseIdolShockwaveNavigation()
    {
        var nanSource = new SDKnockbackInAABBSquareAwayFromOrigin(new(-700, -700), new(float.NaN, -710), 35, 20);
        var nanNative = new CompoundKnockbackTemplate(new(-700, 0, -700), new(float.NaN, 0, -710), 35, 20);
        Check(nanSource.Distance(new(-700, -700)) == nanNative.SourceDistance(-700, -700)
            && !nanNative.Resolve(default, 0, null).Contains(new(-700, 0, -700), 0),
            "FalseIdol NaN length preserves source zero normalized direction");
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, _) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var source = FalseIdolShockwaveSource(module);
            var native = new FalseIdolShockwave();
            var caster = f.Session.World.Actors.Find(1)!;
            caster.PosRot = new(-713.123f, 0, -710.789f, .731f);
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, 23538), Location = new(-713.123f, 0, -710.789f) };
            source.OnCastStarted(caster, cast);
            native.Start(23538, cast.Location, caster.Position.ToVec3(), module.Arena.Center.ToVec3(), module.CastFinishAt(cast));
            for (var phase = 0; phase < 2; ++phase)
            {
                var hints = new AIHints(); source.AddAIHints(0, f.Viewer, default, hints);
                var template = native.Navigation(module.Arena.Center.ToVec3())!;
                var geometry = template.Resolve(default, 0, null);
                Check(hints.ForbiddenZones.Count == 1 && hints.ForbiddenZones[0].Item2 == native.Casts[0].Activation,
                    "FalseIdol exact first-only navigation activation");
                var sdf = hints.ForbiddenZones[0].Item1;
                if (phase == 0)
                {
                    var a = new Vector3(-708.3720703125f, 0, -707.0601196289062f);
                    var b = new Vector3(-709.1216430664062f, 0, -706.6395263671875f);
                    var middle = (a + b) * .5f;
                    Check(!sdf.Contains(new(a.X, a.Z)) && !sdf.Contains(new(b.X, b.Z))
                        && sdf.Contains(new(middle.X, middle.Z)) && geometry.IntersectsSegment(a, b, 0),
                        "FalseIdol allowed rectangle interior crossing with two safe endpoints");
                    Check(!geometry.IntersectsSegment(a, a + new Vector3(.0001f, 0, 0), 0),
                        "FalseIdol wholly safe short segment has no false positive");
                }
                for (var x = -725f; x < -674; x += .397f)
                    for (var z = -725f; z < -674; z += .419f)
                    {
                        var point = new Vector3(x, 0, z);
                        Check(sdf.Distance(new(x, z)) == template.SourceDistance(x, z)
                            && sdf.Contains(new(x, z)) == geometry.Contains(point, 0),
                            $"FalseIdol source projected point {x:R},{z:R} phase {phase}: source {sdf.Distance(new(x, z))} native {template.SourceDistance(x, z)}");
                        var end = point + new Vector3(.79f, 0, .37f);
                        // A segment with a sampled unsafe point must intersect;
                        // exact polynomial cuts also cover narrow transitions.
                        if (Enumerable.Range(0, 9).Any(i => sdf.Contains(new(x + .79f * i / 8, z + .37f * i / 8))))
                            Check(geometry.IntersectsSegment(point, end, 0), "FalseIdol no sampled unsafe segment escapes exact classifier");
                    }
                source.OnEventCast(caster, new(new(ActionType.Spell, 23538), 0, 0, 0, default, 0, 0, default)); native.Effect(23538);
            }
        }
    }
}
