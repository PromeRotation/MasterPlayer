using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsSilkie => Definition.Key == "V12Silkie";
    internal bool HasSilkieDrawing => IsSilkie && Primary != null && !Completed;
    internal SuperiorFlightVoidzone SilkieWater { get; } = new(30531, 0x1E9230, 5, .8d);
    private readonly List<BozjaCast> silkieBorder = [], silkieDust = [], silkieWash = [];
    private readonly List<BozjaActor> silkiePuffs = [];
    private List<BozjaActor>? silkieWaters, silkieCotton;
    private readonly List<BozjaExaflare> silkieEwers = [], silkieTumbles = [];
    private readonly List<BozjaAoe> silkieEwerViews = [], silkieTumbleViews = [];
    private int silkieEwerVersion, silkieEwerPublished, silkieTumbleVersion, silkieTumblePublished;
    private BozjaRule SilkieRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearSilkie()
    {
        SilkieWater.Clear();
        silkieBorder.Clear(); silkieDust.Clear(); silkieWash.Clear(); silkiePuffs.Clear();
        silkieEwers.Clear(); silkieTumbles.Clear(); silkieEwerViews.Clear(); silkieTumbleViews.Clear();
        silkieWaters = silkieCotton = null;
        silkieEwerVersion = silkieEwerPublished = silkieTumbleVersion = silkieTumblePublished = 0;
    }

    private void BeginSilkieRule(BozjaActor actor, BozjaRule rule)
    {
        // Knockback components acquire their Enemies list at activation.
        if (rule.Component is "DustBluster" or "WashOut")
        {
            silkieWaters ??= Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E9230).ToList();
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        }
        if (actor.Cast != null) Start(actor, rule);
    }

    private void SilkieCreated(BozjaActor actor)
    {
        if (!IsSilkie) return;
        if (actor.Actor.Oid == 0x1E9230)
        {
            silkieWaters?.Add(actor);
            SilkieWater.Created(actor);
        }
        if (actor.Actor.Oid == 0x1EB76E) silkieCotton?.Add(actor);
    }

    private void SilkieDestroyed(BozjaActor actor)
    {
        if (!IsSilkie) return;
        silkieWaters?.Remove(actor); silkieCotton?.Remove(actor); SilkieWater.Destroyed(actor);
        // The puff component retains original references, including destroyed actors.
    }

    private bool StartSilkie(BozjaActor actor, BozjaRule rule)
    {
        if (!IsSilkie) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(GeometryTemplate? shape = null) => new(++serial, rule, actor, spell.Location with { Y = 0 },
            spell.Rotation ?? actor.Actor.Rotation, Activation(actor)) { ShapeOverride = shape };
        switch (rule.Component)
        {
            case "ArenaChange":
                if (SampleRadius != 20)
                {
                    silkieBorder.Clear();
                    silkieBorder.Add(Cast(new SilkieBorderTemplate(Center)) with { Origin = Center, Rotation = 0, Activation = Now.AddSeconds(1.8d) });
                }
                return true;
            case "DustBluster":
                silkieDust.Add(Cast());
                return true;
            case "WashOut":
                silkieWash.Add(Cast());
                return true;
            case "SpotRemover":
                SilkieWater.Start(spell.ActionId, actor, Activation(actor));
                return true;
            case "EasternEwers":
                if (spell.ActionId == 30536)
                {
                    silkieEwers.Add(new(Cast(new CircleTemplate(4)) with { Origin = actor.Actor.Position with { Y = 0 }, Rotation = 0 },
                        new(0, 0, 3.38788f), 14, 14, .8d));
                    ++silkieEwerVersion;
                }
                return true;
            case "PuffAndTumble":
                if (spell.ActionId == 30540)
                {
                    var (sin, cos) = Math.SinCos(actor.Actor.Rotation);
                    silkieTumbles.Add(new(Cast(new CircleTemplate(4)) with { Origin = actor.Actor.Position with { Y = 0 }, Rotation = 0 },
                        new Vector3((float)sin, 0, (float)cos) * 10, 5, 5, 2.2d));
                    ++silkieTumbleVersion;
                }
                return true;
            case "SilkenPuff": return true;
            default: return false;
        }
    }

    private bool FinishSilkie(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsSilkie) return false;
        if (!rule.Actions.Contains(spell.ActionId)) return rule.Kind == BozjaRuleKind.CastCounter;
        switch (rule.Component)
        {
            case "DustBluster":
            case "WashOut":
                var list = rule.Component == "DustBluster" ? silkieDust : silkieWash;
                var first = list.FindIndex(c => c.Source.Actor.Id == actor.Actor.Id);
                if (first >= 0) list.RemoveAt(first);
                return true;
            case "SpotRemover":
                SilkieWater.Finish(spell.ActionId, actor.Actor.Id);
                return true;
            case "PuffAndTumble":
                AdvanceSilkieLine(silkieTumbles, spell.Location, 1, false);
                return true;
            default: return rule.Kind == BozjaRuleKind.CastCounter;
        }
    }

    private void AdvanceSilkieLine(List<BozjaExaflare> lines, Vector3 position, float tolerance, bool ewer)
    {
        var index = lines.FindIndex(l => MathF.Abs(l.Cast.Origin.X - position.X) <= tolerance
            && MathF.Abs(l.Cast.Origin.Z - position.Z) <= tolerance);
        if (index < 0) return;
        var line = lines[index];
        var next = position + line.Advance;
        if (ewer && next.Z > -135) next.Z = -135;
        line.Cast = line.Cast with { Origin = next with { Y = 0 }, Activation = Now.AddSeconds(line.Interval) };
        if (--line.Left == 0) lines.RemoveAt(index);
        if (ewer) ++silkieEwerVersion; else ++silkieTumbleVersion;
    }

    private void SilkieEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsSilkie || !Active) return;
        if (action == 30537) AdvanceSilkieLine(silkieEwers, caster.Actor.Position, .1f, true);
        if (action == 30531)
            SilkieWater.Effect(action, (Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? default) with { Y = 0 }, Now);
    }

    private void SilkieMap(byte index, uint state)
    {
        if (!IsSilkie || !Active || index != 4 || state != 0x20001) return;
        Arena = new RectangleGeometry(Center, 0, 40, 40);
        silkieBorder.Clear();
    }

    private void SilkieTimeline(BozjaActor actor, ushort id)
    {
        if (!IsSilkie || !Active || id != 0x11D1 || actor.Actor.Oid != 0x39F0) return;
        silkieCotton ??= Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB76E).ToList();
        if (silkieCotton.Count == 0) silkiePuffs.Clear();
        else silkiePuffs.Add(actor);
    }

    private void UpdateSilkie()
    {
        if (!IsSilkie || !Active) return;
        SilkieWater.Update(Actors.Values);
        if (silkieEwerPublished != silkieEwerVersion)
        {
            silkieEwerViews.Clear();
            BozjaExaflarePublication.Publish(silkieEwers, Now, silkieEwerViews, ref serial);
            silkieEwerPublished = silkieEwerVersion;
        }
        if (silkieTumblePublished != silkieTumbleVersion)
        {
            silkieTumbleViews.Clear();
            BozjaExaflarePublication.Publish(silkieTumbles, Now, silkieTumbleViews, ref serial);
            silkieTumblePublished = silkieTumbleVersion;
        }
    }
}
