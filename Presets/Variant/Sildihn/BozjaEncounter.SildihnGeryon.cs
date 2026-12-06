using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsGeryon => Definition.Key == "V11Geryon";
    internal bool HasGeryonDrawing => IsGeryon && Primary != null && !Completed;
    internal SuperiorFlightVoidzone GeryonSludge { get; } = new(29910, 0x1EB7F0, 9, .2d);
    internal float GeryonRadius { get; private set; } = 19.5f;
    internal List<BozjaCast> GeryonKegs { get; } = [];
    private readonly List<Vector3> geryonHoles = [];
    private readonly List<BozjaCast> geryonBorder = [], geryonSewage = [], geryonSlam = [], geryonRunoff = [], geryonShockwave = [];
    private readonly BozjaCast?[] geryonIntake = new BozjaCast?[4];
    private readonly Vector3[] geryonVoidzones = new Vector3[4];
    private List<BozjaActor>? geryonGrounds;
    private readonly List<(BozjaCast Cast, float Increment, int Remaining)> geryonRotations = [];
    private readonly List<BozjaAoe> geryonRotationViews = [], geryonBoulderViews = [];
    private readonly List<BozjaExaflare> geryonBoulders = [];
    private bool geryonDrawKegs = true, geryonIntakeKegs, geryonBoulderKegs, geryonIntakeActive;
    private int geryonRotationCount, geryonRotationVersion, geryonRotationSize, geryonBoulderVersion, geryonBoulderPublished, geryonSewageCount;
    private BozjaRule GeryonRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearGeryon()
    {
        GeryonSludge.Clear(); GeryonKegs.Clear(); geryonHoles.Clear(); geryonBorder.Clear(); geryonSewage.Clear();
        geryonSlam.Clear(); geryonRunoff.Clear(); geryonShockwave.Clear(); geryonRotations.Clear();
        geryonRotationViews.Clear(); geryonBoulderViews.Clear(); geryonBoulders.Clear();
        Array.Clear(geryonIntake); Array.Clear(geryonVoidzones); geryonGrounds = null;
        geryonDrawKegs = true; geryonIntakeKegs = geryonBoulderKegs = geryonIntakeActive = false;
        geryonRotationCount = geryonRotationVersion = geryonRotationSize = geryonBoulderVersion = geryonBoulderPublished = geryonSewageCount = 0;
    }

    private void ResetGeryonArena(BozjaActor primary)
    {
        if (!IsGeryon) return;
        var x = primary.Actor.Position.X;
        Center = x < -150 ? new(-213, 0, 101) : x > 100 ? new(183, 0, 177) : default;
        GeryonRadius = x < -150 ? 24.5f : 19.5f;
        Arena = new RectangleGeometry(Center, 0, GeryonRadius * 2, GeryonRadius * 2);
    }

    private void BeginGeryonRule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "Shockwave") _ = GeryonGrounds();
        if (rule.Component == "Explosion") GeryonCreated(actor);
        if (rule.Component is "Shockwave" or "Intake" or "RunawayRunoff")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        if (actor.Cast != null) Start(actor, rule);
    }

    private List<BozjaActor> GeryonGrounds()
        => geryonGrounds ??= Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB7F0).ToList();

    private void GeryonCreated(BozjaActor actor)
    {
        if (!IsGeryon || !Active) return;
        if (actor.Actor.Oid == 0x1EB7F0)
        {
            if (geryonGrounds != null && !geryonGrounds.Contains(actor)) geryonGrounds.Add(actor);
            GeryonSludge.Created(actor);
        }
        if (actor.Actor.Oid is not (0x398C or 0x39C9)) return;
        GeryonKegs.Add(new(++serial, GeryonRule("Explosion"), actor,
            DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position) with { Y = 0 }, 0,
            Now.AddSeconds(geryonIntakeKegs ? 11.3d : geryonBoulderKegs ? 12.3d : 14.3d))
        { ShapeOverride = actor.Actor.Oid == 0x398C ? new CircleTemplate(15) : new DonutTemplate(3, 17) });
    }

    private void GeryonDestroyed(BozjaActor actor)
    {
        if (!IsGeryon) return;
        geryonGrounds?.Remove(actor);
        GeryonSludge.Destroyed(actor);
    }

    private bool StartGeryon(BozjaActor actor, BozjaRule rule)
    {
        if (!IsGeryon) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(GeometryTemplate? shape = null) => new(++serial, rule, actor, spell.Location with { Y = 0 },
            spell.Rotation ?? actor.Actor.Rotation, Activation(actor)) { ShapeOverride = shape };
        switch (rule.Component)
        {
            case "Explosion":
                GeryonRevealKegs(actor);
                return true;
            case "Gigantomill":
                if (spell.ActionId is 29897 or 29898)
                    geryonRotations.Add((Cast(new DungeonCrossTemplate(72, 5)),
                        (spell.ActionId == 29898 ? -22.5f : 22.5f) * (MathF.PI / 180), 5));
                return true;
            case "ColossalSlam":
                geryonSlam.Add(Cast(new FanTemplate(60, MathF.PI / 3)));
                return true;
            case "RunawaySludge":
                GeryonSludge.Start(spell.ActionId, actor, Activation(actor));
                return true;
            case "Shockwave":
                geryonShockwave.Add(Cast(RayRectangleTemplate.Symmetric(80, 40)) with { Origin = Center, Rotation = -90f * (MathF.PI / 180) });
                geryonShockwave.Add(Cast(RayRectangleTemplate.Symmetric(80, 40)) with { Origin = Center, Rotation = 90f * (MathF.PI / 180) });
                var grounds = GeryonGrounds();
                for (var i = 0; i < 4; ++i) geryonVoidzones[i] = grounds[i].Actor.Position with { Y = 0 };
                return true;
            case "RunawayRunoff":
                geryonRunoff.Add(Cast());
                return true;
            case "ArenaChanges":
            case "Intake":
            case "RollingBoulder":
            case "SuddenlySewage":
                return true;
            default: return false;
        }
    }

    private void GeryonRevealKegs(BozjaActor actor)
    {
        if (geryonDrawKegs || GeryonKegs.Count == 0) return;
        var id = actor.Cast!.ActionId;
        var delay = id switch
        {
            29904 or 29900 or 29901 => 5.4d, 29905 => 5.6d, 29897 or 29898 => -1.5d,
            29896 => 6.7d, 29911 => 4.5d, _ => 0,
        };
        if (delay == 0) return;
        geryonDrawKegs = true;
        for (var i = 0; i < GeryonKegs.Count; ++i)
            GeryonKegs[i] = GeryonKegs[i] with { Activation = Activation(actor, delay) };
        if (id is 29900 or 29901)
        {
            var rotation = MathF.Round(actor.Actor.Rotation * (180f / MathF.PI) / 90) * 90 * (MathF.PI / 180);
            var (sin, cos) = Math.SinCos(rotation);
            var dir = new Vector3((float)sin, 0, (float)cos);
            for (var i = 0; i < GeryonKegs.Count; ++i)
            {
                var keg = GeryonKegs[i];
                if (!GeryonKnockbackTemplate.InRect(keg.Origin, Primary!.Actor.Position, dir, 40, 7)) continue;
                var origin = new Vector3(MathF.Round(keg.Origin.X), 0, MathF.Round(keg.Origin.Z));
                origin += new Vector3(dir.Z, 0, -dir.X) * (id == 29900 ? -9 : 9);
                GeryonKegs[i] = keg with { Origin = DungeonEncounter.QuantizedDungeonPosition(origin) with { Y = 0 } };
                return;
            }
        }
        if (id == 29896)
            for (var i = 0; i < GeryonKegs.Count; ++i)
                GeryonKegs[i] = GeryonKegs[i] with
                { ShapeOverride = GeryonKegs[i].Shape is CircleTemplate ? new DonutTemplate(3, 17) : new CircleTemplate(15) };
    }

    private bool FinishGeryon(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsGeryon) return false;
        if (rule.Kind == BozjaRuleKind.CastCounter && !rule.Actions.Contains(spell.ActionId)) return true;
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (spell.ActionId == 29903 && GeryonRadius == 24.5f)
                    geryonBorder.Add(new(++serial, rule, actor, Center, 0, Now.AddSeconds(4d))
                        { ShapeOverride = new RokkonMokoBorderTemplate(new(-213, 0, 101)) });
                return true;
            case "Explosion":
                if (spell.ActionId is 29908 or 29909)
                {
                    GeryonKegs.Clear(); geryonDrawKegs = geryonIntakeKegs = geryonBoulderKegs = false;
                }
                return true;
            case "ColossalSlam":
                var slam = geryonSlam.FindIndex(c => c.Source.Actor.Id == actor.Actor.Id);
                if (slam >= 0) geryonSlam.RemoveAt(slam);
                return true;
            case "RunawaySludge":
                GeryonSludge.Finish(spell.ActionId, actor.Actor.Id);
                return true;
            case "Shockwave":
                geryonShockwave.Clear(); Array.Clear(geryonVoidzones);
                return true;
            case "RunawayRunoff":
                var first = geryonRunoff.FindIndex(c => c.Source.Actor.Id == actor.Actor.Id);
                if (first >= 0) geryonRunoff.RemoveAt(first);
                return true;
            default: return rule.Kind == BozjaRuleKind.CastCounter;
        }
    }

    private void GeryonMap(byte index, uint state)
    {
        if (!IsGeryon || !Active || Primary == null) return;
        var arenaRule = GeryonRule("ArenaChanges");
        Vector3? quadrant = index is >= 5 and <= 8 ? new(index is 5 or 7 ? 173 : 193, 0, index <= 6 ? 167 : 187) : null;
        if (index == 0x13 && state == 0x80004)
        {
            GeryonRadius = 20; Arena = new RectangleGeometry(Center, 0, 40, 40); geryonBorder.Clear();
        }
        else if (quadrant is { } p && state == 0x800040)
        {
            geryonHoles.Add(p);
            geryonBorder.Add(new(++serial, arenaRule, Primary, p, 0, Now.AddSeconds(3d))
                { ShapeOverride = new RectangleTemplate(20, 20) });
        }
        else if (quadrant != null && state == 0x8000400 && geryonHoles.Count != 0)
        {
            geryonBorder.Clear();
            (Arena, GeryonRadius) = SildihnGeryonArena.Cut(Center, geryonHoles);
            Center = Arena.Position;
            geryonHoles.Clear();
        }
        else if (quadrant != null && state == 0x80004)
        {
            Center = new(183, 0, 177); GeryonRadius = 19.5f; Arena = new RectangleGeometry(Center, 0, 39, 39);
        }
        if (index == 9 && state is 0x200010 or 0x20001)
        {
            geryonDrawKegs = geryonIntakeKegs = true;
            var x = state == 0x200010 ? 20 : -20;
            var rotation = (x == 20 ? -90.004f : 89.999f) * (MathF.PI / 180);
            for (var i = 0; i < 4; ++i)
                geryonIntake[i] = new(++serial, GeryonRule("Intake"), Primary,
                    DungeonEncounter.QuantizedDungeonPosition(new(x, 0, 15 - i * 10)) with { Y = 0 },
                    rotation, Now.AddSeconds(14.2d)) { ShapeOverride = RayRectangleTemplate.Symmetric(10, 40) };
            geryonIntakeActive = true;
        }
        if (index == 10 && state is 0x20001 or 0x200010 or 0x2000100 or 0x800040)
        {
            geryonDrawKegs = geryonBoulderKegs = true;
            var z1 = state is 0x20001 or 0x200010 ? -15 : -5;
            var z2 = state is 0x20001 or 0x2000100 ? 5 : 15;
            AddBoulder(new(15, 0, z1 - 5), -10);
            AddBoulder(new(-15, 0, z2 - 5), 10);
            void AddBoulder(Vector3 origin, float step)
            {
                geryonBoulders.Add(new(new(++serial, GeryonRule("RollingBoulder"), Primary, origin,
                    -.003f * (MathF.PI / 180), Now.AddSeconds(16.2d))
                    { ShapeOverride = RayRectangleTemplate.Symmetric(10, 10) }, new(step, 0, 0), 4, 4, .3d));
                ++geryonBoulderVersion;
            }
        }
        if (quadrant is { } q && state == 0x20001)
            geryonSewage.Add(new(++serial, GeryonRule("SuddenlySewage"), Primary,
                DungeonEncounter.QuantizedDungeonPosition(q - Vector3.UnitZ * 10) with { Y = 0 },
                -.003f * (MathF.PI / 180), Now.AddSeconds(8d)) { ShapeOverride = RayRectangleTemplate.Symmetric(20, 20) });
    }

    private void GeryonEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsGeryon || !Active) return;
        if (action is 29897 or 29898 or 29899)
        {
            ++geryonRotationCount;
            if (geryonRotations.Count != 0)
            {
                var sequence = geryonRotations[0];
                if (--sequence.Remaining == 0) geryonRotations.RemoveAt(0);
                else geryonRotations[0] = (sequence.Cast with
                { Rotation = sequence.Cast.Rotation + sequence.Increment, Activation = Now.AddSeconds(1.7d) },
                    sequence.Increment, sequence.Remaining);
            }
        }
        if (action == 29910)
            GeryonSludge.Effect(action, (Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? default) with { Y = 0 }, Now);
        if (action == 29913) { Array.Clear(geryonIntake); geryonIntakeActive = false; }
        if (action == 29912 && (++geryonSewageCount & 1) == 0) geryonSewage.RemoveRange(0, 2);
        if (action != 29914) return;
        var p = caster.Actor.Position - Vector3.UnitZ * 5;
        var index = geryonBoulders.FindIndex(l => MathF.Abs(l.Cast.Origin.X - p.X) <= 1 && MathF.Abs(l.Cast.Origin.Z - p.Z) <= 1);
        if (index < 0) return;
        var line = geryonBoulders[index];
        line.Cast = line.Cast with { Origin = (p + line.Advance) with { Y = 0 }, Activation = Now.AddSeconds(.3d) };
        if (--line.Left == 0) geryonBoulders.RemoveAt(index);
        ++geryonBoulderVersion;
    }

    private void UpdateGeryon()
    {
        if (!IsGeryon || !Active) return;
        GeryonSludge.Update(Actors.Values);
        if (geryonRotationSize != geryonRotations.Count || geryonRotationVersion != geryonRotationCount)
        {
            geryonRotationSize = geryonRotations.Count; geryonRotationVersion = geryonRotationCount;
            PublishRotations(geryonRotations, geryonRotationViews, 1.7d);
        }
        if (geryonBoulderPublished != geryonBoulderVersion)
        {
            geryonBoulderViews.Clear();
            BozjaExaflarePublication.Publish(geryonBoulders, Now, geryonBoulderViews, ref serial);
            geryonBoulderPublished = geryonBoulderVersion;
        }
    }
}
