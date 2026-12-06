using System.Numerics;
using BossMod;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void CrescentDisplacementEdges()
    {
        using (var f = CrescentCEFixture(CrescentDisplacementCatalog.Definitions[1]))
        {
            f.Frame(0);
            var source = f.Source!;
            var aside = source.Components.Single(c => c.GetType().Name == "KnockAside");
            var circle = source.Components.Single(c => c.GetType().Name == "CircularKnockback");
            var caster = f.Session.World.Actors.Find(20)!;
            var native = new CrescentGemstoneKnockbacks();
            foreach (var action in new uint[] { 0x4BCA1, 0x4BCA0 })
            {
                var spell = new ActorCastInfo
                {
                    Action = new(ActionType.Spell, action), Location = caster.Position.ToVec3(),
                    Rotation = default, TotalTime = 2
                };
                aside.OnCastStarted(caster, spell);
                circle.OnCastStarted(caster, spell);
                var actor = new BozjaActor(f.Actors.Single(a => a.Id == 20))
                    { Cast = f.Spell(action) with { Rotation = 0 } };
                native.Start(actor, source.CastFinishAt(spell), false);
                native.Start(actor, source.CastFinishAt(spell), true);
            }
            var sourceAside = ((BossMod.Components.GenericKnockback)aside).ActiveKnockbacks(0, f.Viewer).ToArray();
            var sourceCircle = ((BossMod.Components.GenericKnockback)circle).ActiveKnockbacks(0, f.Viewer).ToArray();
            Check(sourceAside.Length == 1 && native.Asides.Count == 1
                && sourceCircle.Length == 1 && native.Circles.Count == 1,
                "High-byte source callbacks pair aside and retain circle independently");
            Check(sourceAside[0].Activation == native.Asides[0].Activation
                && sourceCircle[0].Activation == native.Circles[0].Activation,
                "High-byte source callbacks preserve both activation clocks");
        }
        var center = new Vector3(238, 0, 352);
        foreach (var rotation in new[] { 0f, .731f, -1.3f })
            foreach (var combined in new[] { false, true })
            {
                var origin = center + new Vector3(3, 0, -15);
                var circle = center + new Vector3(-4, 0, 15);
                var facing = new WDir(MathF.Sin(rotation), MathF.Cos(rotation));
                var halfWidth = combined ? 19.5f : 19f;
                var sourceType = typeof(BossModule).Assembly.GetType(
                    "BossMod.Dawntrail.Foray.CriticalEngagement.CE206RebelliousFamiliar."
                    + (combined ? "SDAsideThenAwayFromOriginInAABBSquare" : "SDAsideKnockbackInAABBSquare"))!;
                object[] arguments = combined
                    ? [new WPos(center.X, center.Z), new WPos(origin.X, origin.Z), facing, 15f,
                        new WPos(circle.X, circle.Z), 30f, halfWidth]
                    : [new WPos(center.X, center.Z), new WPos(origin.X, origin.Z), facing, 15f, halfWidth];
                var source = (ShapeDistance)Activator.CreateInstance(sourceType, arguments)!;
                var template = new CrescentGemstoneProjectionTemplate(center, origin, rotation,
                    halfWidth, combined ? circle : null);
                var geometry = template.Resolve(default, 0, null);
                for (var x = -31f; x < 31; x += .397f)
                    for (var z = -31f; z < 31; z += .419f)
                    {
                        var point = center + new Vector3(x, 0, z);
                        Check(source.Distance(new(point.X, point.Z)) == template.SourceDistance(point.X, point.Z)
                            && source.Contains(new(point.X, point.Z)) == geometry.Contains(point, 0),
                            $"Gemstone projection {rotation}/{combined} at {point}");
                    }
                for (var i = 0; i < 100; ++i)
                {
                    var a = center + new Vector3(-29 + i * .57f, 0, -29);
                    var b = center + new Vector3(29 - i * .53f, 0, 29);
                    if (Enumerable.Range(0, 513).Any(j =>
                    {
                        var p = Vector3.Lerp(a, b, j / 512f);
                        return source.Contains(new(p.X, p.Z));
                    }))
                        Check(geometry.IntersectsSegment(a, b, 0), "Gemstone sampled dangerous segment intersects");
                }
            }
        foreach (var rotation in new[] { 0f, .731f, -1.3f })
        {
            var direction = new WDir(MathF.Sin(rotation), MathF.Cos(rotation));
            var source = new SDKnockbackInCircleFixedDirection(new(center.X, center.Z), 24 * direction, 22);
            var template = new CrescentGustTemplate(center, new(direction.X * 24, 0, direction.Z * 24));
            var geometry = template.Resolve(default, 0, null);
            for (var x = -30f; x < 30; x += .397f)
                for (var z = -30f; z < 30; z += .419f)
                {
                    var point = center + new Vector3(x, 0, z);
                    Check(source.Distance(new(point.X, point.Z)) == template.SourceDistance(point.X, point.Z),
                        $"Gust source projection {rotation} at {point}");
                    if (x * x + z * z < 1024)
                        Check(source.Contains(new(point.X, point.Z)) == geometry.Contains(point, 0),
                            "Gust clipped geometry preserves source predicate");
                }
        }
    }
}
