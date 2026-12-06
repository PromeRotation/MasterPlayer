using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private readonly List<BozjaExaflare> wave1ExaLines = [];
    private int wave1ExaVersion, wave1ExaLastVersion, wave1ExaLastCount;
    private readonly List<BozjaAoe> wave1ExaPublished = [];

    private readonly List<Wave1QueuedAoe> wave1Breakthroughs = [];
    private readonly List<Wave1QueuedAoe> wave1Bulldozes = [];
    private readonly List<(Vector3 Origin, DateTime Activation, int Step, long Gen)> wave1Uplifts = [];
    private int wave1UpliftCasts, wave1UpliftLastVersion, wave1UpliftLastCount;
    private readonly List<BozjaAoe> wave1UpliftPublished = [];
    private readonly List<(BozjaActor Player, BozjaActor Enemy)> wave1Tethers = [];
    private ulong wave1TetheredSlots;
    private DateTime wave1TetherActivation;

    private static readonly GeometryTemplate[] Wave1UpliftShapes =
    [
        new CircleTemplate(10f),
        new DonutTemplate(10f, 20f),
        new DonutTemplate(20f, 30f),
    ];

    private void ClearQuestBossWave1Shb()
    {
        wave1ExaLines.Clear();
        wave1ExaPublished.Clear();
        wave1ExaVersion = wave1ExaLastVersion = wave1ExaLastCount = 0;
        wave1Breakthroughs.Clear();
        wave1Bulldozes.Clear();
        wave1Uplifts.Clear();
        wave1UpliftPublished.Clear();
        wave1UpliftCasts = wave1UpliftLastVersion = wave1UpliftLastCount = 0;
        wave1Tethers.Clear();
        wave1TetheredSlots = 0;
        wave1TetherActivation = default;
    }

    private bool StartQuestBossWave1ShbRule(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        var aid = cast.ActionId;
        if (IsAethericShadow && rule.Component == "WhelmingLoss")
        {
            if (aid == 17480u)
            {
                var rot = cast.Rotation ?? actor.Actor.Rotation;
                var (sin, cos) = ((float, float))Math.SinCos(rot);
                wave1ExaLines.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0f, Activation(actor)),
                    new Vector3(sin, 0f, cos) * 5f, 7, 3, 1d));
            }
            return true;
        }
        if (!IsSecondOrderRocksplitter) return false;
        switch (rule.Component)
        {
            case "Breakthrough":
            {
                var delta = (cast.Location with { Y = 0 }) - (actor.Actor.Position with { Y = 0 });
                var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                wave1Breakthroughs.Add(new(rule, RayRectangleTemplate.Symmetric(8f, len),
                    DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), MathF.Atan2(delta.X, delta.Z), Activation(actor), ++serial));
                return true;
            }
            case "Bulldoze":
                if (aid == 22957u)
                {
                    var delta = (cast.Location with { Y = 0 }) - (actor.Actor.Position with { Y = 0 });
                    var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                    wave1Bulldozes.Add(new(rule, RayRectangleTemplate.Symmetric(6f, len),
                        DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), MathF.Atan2(delta.X, delta.Z), Activation(actor), ++serial));
                }
                return true;
            case "Uplift":
                if (aid == 22961u)
                    wave1Uplifts.Add((cast.Location with { Y = 0 }, Activation(actor), 0, ++serial));
                return true;
            case "BombTether":
                return true;
        }
        return false;
    }

    private void FinishQuestBossWave1Shb(BozjaActor actor, ReplayCast spell)
    {
        var aid = spell.ActionId;
        if (aid is 22961u or 22962u or 22963u && wave1Uplifts.Count != 0)
        {
            ++wave1UpliftCasts;
            var order = aid == 22961u ? 0 : aid == 22962u ? 1 : 2;
            var origin = spell.Location with { Y = 0 };
            for (var i = 0; i < wave1Uplifts.Count; ++i)
            {
                var s = wave1Uplifts[i];
                if (s.Step == order && DistanceSquared(s.Origin, origin) <= 1f)
                {
                    var next = s.Step + 1;
                    if (next == Wave1UpliftShapes.Length) wave1Uplifts.RemoveAt(i);
                    else wave1Uplifts[i] = (s.Origin, Now.AddSeconds(2d), next, s.Gen);
                    break;
                }
            }
        }
    }

    private void QuestBossWave1ShbEffect(BozjaActor caster, uint action, Vector3? pos)
    {
        if (IsAethericShadow && action is 17480u or 17481u)
        {
            var p = caster.Actor.Position with { Y = 0 };
            for (var i = 0; i < wave1ExaLines.Count; ++i)
            {
                var line = wave1ExaLines[i];
                if (DistanceSquared(line.Cast.Origin, p) <= 1f)
                {
                    ++wave1ExaVersion;
                    if (--line.Left <= 0) wave1ExaLines.RemoveAt(i);
                    else line.Cast = line.Cast with { Origin = p + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                    return;
                }
            }
        }
        else if (IsSecondOrderRocksplitter)
        {
            if (action == 22948u && wave1Breakthroughs.Count != 0) wave1Breakthroughs.RemoveAt(0);
            else if (action is 22955u or 22956u && wave1Bulldozes.Count != 0) wave1Bulldozes.RemoveAt(0);
            else if (action == 22952u) wave1TetherActivation = default;
        }
    }

    private void Wave1Tether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (tether.Id != 97u || Actors.GetValueOrDefault(tether.Target) is not { } target) return;
        var sourceInParty = Party.Any(p => p.EntityId == source.Actor.Id);
        var player = sourceInParty ? source : target;
        var enemy = sourceInParty ? target : source;
        var slot = Party.OrderBy(p => p.Slot).FirstOrDefault(p => p.EntityId == player.Actor.Id)?.Slot ?? -1;
        if (remove)
        {
            wave1Tethers.Remove((player, enemy));
            if (slot is >= 0 and < 64) wave1TetheredSlots &= ~(1UL << slot);
        }
        else
        {
            wave1Tethers.Add((player, enemy));
            if (slot is >= 0 and < 64) wave1TetheredSlots |= 1UL << slot;
            if (wave1TetherActivation != default)
                wave1TetherActivation = Now.AddSeconds(15d);
        }
    }

    private void UpdateQuestBossWave1Shb()
    {
        if (IsAethericShadow && (wave1ExaLastCount != wave1ExaLines.Count || wave1ExaLastVersion != wave1ExaVersion))
        {
            wave1ExaLastCount = wave1ExaLines.Count;
            wave1ExaLastVersion = wave1ExaVersion;
            wave1ExaPublished.Clear();
            BozjaExaflarePublication.Publish(wave1ExaLines, Now, wave1ExaPublished, ref serial);
        }
        if (IsSecondOrderRocksplitter)
        {
            if (wave1UpliftLastCount != wave1Uplifts.Count || wave1UpliftLastVersion != wave1UpliftCasts)
            {
                wave1UpliftLastCount = wave1Uplifts.Count;
                wave1UpliftLastVersion = wave1UpliftCasts;
                wave1UpliftPublished.Clear();
                var upliftRule = Definition.Rules.Single(r => r.Component == "Uplift");
                foreach (var s in wave1Uplifts)
                    wave1UpliftPublished.Add(new(new(s.Gen, upliftRule, Primary!, s.Origin, 0f, s.Activation)
                    {
                        ShapeOverride = Wave1UpliftShapes[s.Step],
                    }, false));
            }
            var boss = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3107u);
            if ((boss != null && boss.Actor.Hp == 1) || ContentFinderId != 764)
            {
                Active = false;
                Completed = true;
                Casts.Clear();
                ClearQuestBossWave1();
            }
        }
    }

    private IEnumerable<BozjaAoe>? QuestBossWave1ShbVisible(BozjaRule rule)
    {
        if (IsAethericShadow)
        {
            if (rule.Component == "ForebodingAura")
                return Wave1Voidzones(0x2ACBu, checkEventState: false).Select(p =>
                    new BozjaAoe(new(-463000L - p.BirthOrder, rule, p, p.Actor.Position with { Y = 0 }, 0f, default)
                    {
                        ShapeOverride = new CircleTemplate(8f),
                    }, false));
            if (rule.Component == "WhelmingLoss")
                return wave1ExaPublished;
            return null;
        }
        if (IsSecondOrderRocksplitter)
        {
            if (rule.Component == "Breakthrough")
                return wave1Breakthroughs.Select(b => new BozjaAoe(
                    new(b.Gen, rule, Primary!, b.Origin, b.Rotation, b.Activation) { ShapeOverride = b.Shape }, false, SafeColor: true));
            if (rule.Component == "Bulldoze")
                return wave1Bulldozes.Select((b, i) => new BozjaAoe(
                    new(b.Gen, rule, Primary!, b.Origin, b.Rotation, b.Activation) { ShapeOverride = b.Shape },
                    Danger: i == 0 && wave1Bulldozes.Count > 1));
            if (rule.Component == "Uplift")
                return wave1UpliftPublished;
        }
        return null;
    }

    private IEnumerable<BozjaHint>? QuestBossWave1ShbHints(BozjaActor viewer, BozjaRule rule, BozjaAoe[] visible)
    {
        if (IsAethericShadow)
        {
            if (rule.Component == "ForebodingAura")
                return Wave1Voidzones(0x2ACBu, checkEventState: false).Any(p => DistanceSquared(viewer.Actor.Position, p.Actor.Position) <= 64f)
                    ? [new("GTFO from voidzone!")] : [];
            if (rule.Component == "WhelmingLoss")
                return visible.Any(a => a.Cast.Rule == rule && a.Risky
                    && DungeonSourceGeometry.Contains(a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation, viewer.Actor.Position))
                    ? [new("GTFO from exaflare!")] : [];
            if (rule.Component == "Adds") return [];
            return null;
        }
        if (IsSecondOrderRocksplitter)
        {
            if (rule.Component == "Breakthrough")
            {
                if (wave1Breakthroughs.Count == 0) return [];
                var safe = wave1Breakthroughs.Any(b => DungeonSourceGeometry.Contains(b.Shape, b.Origin, b.Rotation, viewer.Actor.Position));
                return [new("Share damage inside wildcharge!", !safe)];
            }
            if (rule.Component == "BombTether")
                return Wave1BombTetherHints(viewer);
        }
        return null;
    }

    private IEnumerable<BozjaHint> Wave1BombTetherHints(BozjaActor viewer)
    {
        if (wave1Tethers.Count == 0) yield break;
        var slot = Party.OrderBy(p => p.Slot).FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
        if (slot is < 0 or >= 64 || (wave1TetheredSlots & 1UL << slot) == 0)
        {
            yield return new("Grab the tether!");
            yield break;
        }
        var party = Wave1ActiveParty();
        if (party.Any(p => !ReferenceEquals(p, viewer) && DistanceSquared(p.Actor.Position, viewer.Actor.Position) <= 36f))
            yield return new("GTFO from raid!");
        yield return new("Hit by baited AOE");
        if (wave1Tethers.Any(t => !ReferenceEquals(t.Player, viewer)
            && DistanceSquared(t.Player.Actor.Position, viewer.Actor.Position) <= 36f))
            yield return new("GTFO from baited AOE!");
    }

    private IEnumerable<BozjaZone>? QuestBossWave1ShbNavigation(BozjaActor viewer, BozjaRule rule, BozjaAoe[] visible, List<BozjaActor> party)
    {
        if (IsAethericShadow)
        {
            if (rule.Component == "ForebodingAura")
                return Wave1Voidzones(0x2ACBu, checkEventState: false).Select(p =>
                    new BozjaZone($"wave1/aura/{p.BirthOrder}", rule.Component, default,
                        new CircleTemplate(8f), p.Actor.Position with { Y = 0 }, 0f, Obstacle: true));
            if (rule.Component == "Adds") return [];
            return null;
        }
        if (IsSecondOrderRocksplitter)
        {
            if (rule.Component == "Breakthrough")
            {
                if (wave1Breakthroughs.Count == 0) return [];
                var shapes = wave1Breakthroughs.Select(b =>
                {
                    var rect = (RayRectangleTemplate)b.Shape;
                    var (s, c) = ((float, float))Math.SinCos(b.Rotation);
                    return (ISbExDistanceTemplate)new SbExInvertedRectSdfTemplate(
                        b.Origin, s, c, rect.Length, 0f, rect.MaxLocalX);
                }).ToArray();
                return [new("wave1/breakthrough", rule.Component, wave1Breakthroughs[0].Activation,
                    new SbExUnionSdfTemplate(shapes), Center, 0f)];
            }
            if (rule.Component == "BombTether")
                return Wave1BombTetherNavigation(viewer, rule, party);
        }
        return null;
    }

    private IEnumerable<BozjaZone> Wave1BombTetherNavigation(BozjaActor viewer, BozjaRule rule, List<BozjaActor> party)
    {
        if (wave1Tethers.Count == 0) yield break;
        foreach (var t in wave1Tethers)
        {
            if (!ReferenceEquals(t.Player, viewer))
                yield return new($"wave1/bomb/{t.Player.Actor.Id}/{t.Enemy.Actor.Id}", rule.Component, wave1TetherActivation,
                    new CircleTemplate(6f), t.Player.Actor.Position with { Y = 0 }, 0f);
            else if (party.Count > 0 && !ReferenceEquals(party[0], viewer))
                yield return new($"wave1/bomb/self/{t.Enemy.Actor.Id}", rule.Component, wave1TetherActivation,
                    new CircleTemplate(6f), party[0].Actor.Position with { Y = 0 }, 0f);
        }
        var first = wave1Tethers[0];
        if (!ReferenceEquals(first.Player, viewer))
        {
            var alphy = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30FEu).OrderBy(a => a.BirthOrder).FirstOrDefault();
            if (alphy != null)
            {
                var delta = first.Enemy.Actor.Position - alphy.Actor.Position;
                var dist = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                if (dist > 1e-5f)
                {
                    var inv = 1f / dist;
                    var offset = alphy.Actor.HitboxRadius + 0.1f;
                    var ox = alphy.Actor.Position.X + offset * (delta.X * inv);
                    var oz = alphy.Actor.Position.Z + offset * (delta.Z * inv);
                    var ex = first.Enemy.Actor.Position.X - ox;
                    var ez = first.Enemy.Actor.Position.Z - oz;
                    var len = MathF.Sqrt(ex * ex + ez * ez);
                    yield return new("wave1/bomb-intercept", rule.Component, wave1TetherActivation,
                        new SbExInvertedRectSdfTemplate(new(ox, 0f, oz), ex / len, ez / len, len, 0f, 0.5f), Center, 0f);
                }
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> QuestBossWave1ShbLines()
    {
        if (!IsSecondOrderRocksplitter || wave1Tethers.Count == 0) yield break;
        var party = Wave1ActiveParty();
        foreach (var t in wave1Tethers)
        {
            var safe = party.Any(a => ReferenceEquals(a, t.Player) && a.Actor.Oid != 0x30FEu);
            yield return (t.Enemy.Actor.Position, t.Player.Actor.Position, safe, false);
        }
    }
}
