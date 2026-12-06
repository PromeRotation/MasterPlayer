using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsRokkonMoko => Definition.Key is "V22MokoOtherPaths" or "V22MokoPath2";
    internal bool HasMokoDrawing => IsRokkonMoko && Primary != null && !Completed;
    private readonly List<BozjaCast> mokoSnapshots = [], mokoGiri = [];
    private readonly List<BozjaActor> mokoFlames = [];
    private readonly Dictionary<string, List<BozjaExaflare>> mokoLines = [];
    private readonly Dictionary<string, List<BozjaAoe>> mokoPublished = [];
    private readonly Dictionary<string, int> mokoRevision = [], mokoPublishedRevision = [];
    private BozjaCast? mokoBorder, mokoGiriInitial;
    private ushort mokoDirection;
    private BozjaRule MokoRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private void ClearMoko()
    {
        mokoSnapshots.Clear(); mokoGiri.Clear(); mokoFlames.Clear();
        mokoLines.Clear(); mokoPublished.Clear(); mokoRevision.Clear(); mokoPublishedRevision.Clear();
        mokoBorder = mokoGiriInitial = null; mokoDirection = 0;
    }

    private void BeginMokoRule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast != null) Start(actor, rule);
        if (rule.Component == "Giri")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) MokoStatus(status, true);
        if (rule.Component == "YamaKagura")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
    }

    private void MokoStatus(ReplayStatus status, bool gained)
    {
        if (!IsRokkonMoko || !Active || !gained || status.Id != 2970) return;
        mokoDirection = status.Param;
        MokoInitGiri();
    }

    private void MokoInitGiri()
    {
        if (mokoGiriInitial is not { } initial || mokoDirection is not (0x248 or 0x249 or 0x24A or 0x24B)) return;
        var second = mokoGiri.Count == 1;
        var offset = !second || mokoDirection == 0x248 ? 0 : mokoDirection switch
        {
            0x24A => 180f, 0x249 => -90f, _ => 90f,
        };
        mokoGiri.Add(initial with { Generation = ++serial, Rotation = initial.Rotation + offset * (MathF.PI / 180),
            Activation = second ? initial.Activation.AddSeconds(3.5d) : initial.Activation });
    }

    private bool StartMoko(BozjaActor actor, BozjaRule rule)
    {
        if (!IsRokkonMoko) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(GeometryTemplate shape, double delay = 0) => new(++serial, rule, actor,
            spell.Location with { Y = 0 }, spell.Rotation ?? actor.Actor.Rotation, Activation(actor, delay)) { ShapeOverride = shape };
        switch (rule.Component)
        {
            case "ArenaChange":
                if (SampleRadius > 20)
                    mokoBorder = Cast(new RokkonMokoBorderTemplate(Center), 2.1d) with { Origin = Center, Rotation = 0 };
                return true;
            case "Giri":
                if (spell.ActionId is >= 34183 and <= 34190)
                {
                    mokoGiriInitial = Cast(new FanTemplate(60, 270 * (MathF.PI / 180)));
                    MokoInitGiri();
                }
                return true;
            case "Explosion":
                mokoSnapshots.Add(Cast(RayRectangleTemplate.Symmetric(30, 60)));
                return true;
            case "UpwellFirst":
                mokoSnapshots.Add(Cast(RayRectangleTemplate.Symmetric(10, 60)));
                return true;
            case "YamaKagura":
                mokoSnapshots.Add(Cast(RayRectangleTemplate.Symmetric(5, 40)));
                return true;
            case "UpwellRest":
                if (spell.ActionId == 34207)
                {
                    var position = actor.Actor.Position with { Y = 0 };
                    var (sin, cos) = Math.SinCos(spell.Rotation ?? actor.Actor.Rotation);
                    var right = new Vector3(-(float)cos, 0, (float)sin);
                    var middle = MokoAlmostEqual(position, Center, 1);
                    AddMokoLine(rule, new(Cast(new RectangleTemplate(5, 60)) with
                        { Origin = position + right * 7.5f }, right * 5, middle || position.Z == 530 ? 5 : 1, 2, 2));
                    AddMokoLine(rule, new(Cast(new RectangleTemplate(5, 60)) with
                        { Origin = position - right * 7.5f, Rotation = (spell.Rotation ?? actor.Actor.Rotation) + MathF.PI },
                        -right * 5, middle || position.Z == 550 ? 5 : 1, 2, 2));
                }
                return true;
            case "Spiritflames":
            case "SpearmanOrdersFast":
            case "SpearmanOrdersSlow":
                return true;
            default: return false;
        }
    }

    private bool FinishMoko(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsRokkonMoko || rule.Kind != BozjaRuleKind.CastCounter) return false;
        if (rule.Component == "Giri" && mokoGiri.Count != 0)
        {
            mokoGiri.RemoveAt(0);
            if (mokoGiri.Count == 0) { mokoGiriInitial = null; mokoDirection = 0; }
        }
        if (rule.Component is "Explosion" or "UpwellFirst" or "YamaKagura")
        {
            var i = mokoSnapshots.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
            if (i >= 0) mokoSnapshots.RemoveAt(i);
        }
        if (rule.Component == "UpwellRest" && spell.ActionId == 34208)
        {
            var lines = MokoLines(rule.Component);
            var index = lines.FindIndex(l => MokoAlmostEqual(l.Cast.Origin, actor.Actor.Position, 3)
                && MathF.Abs(MathF.IEEERemainder(l.Cast.Rotation - actor.Actor.Rotation, 2 * MathF.PI)) <= MathF.PI / 180);
            if (index >= 0)
            {
                var line = lines[index];
                var (sin, cos) = Math.SinCos(line.Cast.Rotation);
                AdvanceMokoLine(rule.Component, index, actor.Actor.Position + new Vector3(-(float)cos, 0, (float)sin) * 2.5f);
            }
        }
        return true;
    }

    private List<BozjaExaflare> MokoLines(string component)
    {
        if (!mokoLines.TryGetValue(component, out var lines)) mokoLines[component] = lines = [];
        return lines;
    }

    private void AddMokoLine(BozjaRule rule, BozjaExaflare line)
    {
        MokoLines(rule.Component).Add(line);
        mokoRevision[rule.Component] = mokoRevision.GetValueOrDefault(rule.Component) + 1;
    }

    private void AdvanceMokoLine(string component, int index, Vector3 position)
    {
        var lines = MokoLines(component);
        var line = lines[index];
        line.Cast = line.Cast with { Origin = (position + line.Advance) with { Y = 0 }, Activation = Now.AddSeconds(line.Interval) };
        if (--line.Left == 0) lines.RemoveAt(index);
        mokoRevision[component] = mokoRevision.GetValueOrDefault(component) + 1;
    }

    private void MokoTimeline(BozjaActor actor, ushort id)
    {
        if (!IsRokkonMoko || !Active) return;
        if (actor.Actor.Oid == 0x3F87)
        {
            if (id == 0x1E46) mokoFlames.Add(actor);
            else if (id == 0x1E3C) mokoFlames.Remove(actor);
        }
        if (id != 0x25E9 || actor.Actor.Oid is not (0x3F82 or 0x3F83)) return;
        var fast = actor.Actor.Oid == 0x3F82;
        var rule = MokoRule(fast ? "SpearmanOrdersFast" : "SpearmanOrdersSlow");
        var (sin, cos) = Math.SinCos(actor.Actor.Rotation);
        var step = fast ? 3.474f : 2.316f;
        // The source shape includes a short length behind its origin.
        AddMokoLine(rule, new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, Now.AddSeconds(7.8d))
            { ShapeOverride = new MokoSpearTemplate(fast ? 3 : 2, fast ? .474f : .316f) },
            new Vector3((float)sin, 0, (float)cos) * step, fast ? 12 : 18, fast ? 4 : 2, .6d));
    }

    private void MokoEffect(BozjaActor actor, uint action)
    {
        if (!IsRokkonMoko || !Active || action is not (34199 or 34514)) return;
        var component = action == 34199 ? "SpearmanOrdersFast" : "SpearmanOrdersSlow";
        var lines = MokoLines(component);
        var index = lines.FindIndex(l => MokoAlmostEqual(l.Cast.Origin, actor.Actor.Position, 1));
        if (index >= 0) AdvanceMokoLine(component, index, actor.Actor.Position);
    }

    private void MokoMap(byte index, uint state)
    {
        if (!IsRokkonMoko || !Active || index != 0x5B || state != 0x20001) return;
        Arena = new RectangleGeometry(Center, 0, 40, 40);
        mokoBorder = null;
    }

    private void UpdateMoko()
    {
        if (!IsRokkonMoko || !Active) return;
        foreach (var (component, revision) in mokoRevision)
        {
            if (mokoPublishedRevision.GetValueOrDefault(component) == revision) continue;
            var output = new List<BozjaAoe>();
            BozjaExaflarePublication.Publish(MokoLines(component), Now, output, ref serial);
            if (component == "UpwellRest") output.RemoveAll(a => a.Cast.Activation > Now.AddSeconds(5d));
            mokoPublished[component] = output;
            mokoPublishedRevision[component] = revision;
        }
    }

    private static bool MokoAlmostEqual(Vector3 left, Vector3 right, float epsilon)
        => MathF.Abs(left.X - right.X) <= epsilon && MathF.Abs(left.Z - right.Z) <= epsilon;
}
