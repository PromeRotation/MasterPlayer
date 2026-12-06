using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsVampNormal => Definition == VampNormalCatalog.Definition;
    internal bool HasVampDrawing => IsVampNormal && !Completed && Primary != null;

    private readonly List<BozjaCast> vampArenaAoes = [];
    private float vampLength = 20f;
    private float vampCenterZ = 100f;
    private int vampWakeCount;
    private float vampRadius = 20f;
    private int vampBrutalRainCounter;

    // Client Action.ExtraCastTime100ms (verified via Lumina): CrowdKill=49 (4.9s), InsatiableThirst=22 (2.2s), BrutalRain=12 (1.2s); all other M09N actions=0.
    private static float VampExtraCastTime(uint action) => action switch { 45886 => 4.9f, 45892 => 2.2f, 45917 => 1.2f, _ => 0f };

    private BozjaRule VampRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearVampNormal()
    {
        vampArenaAoes.Clear();
        vampLength = 20f;
        vampCenterZ = 100f;
        vampWakeCount = 0;
        vampRadius = 20f;
        vampBrutalRainCounter = 0;
    }

    private bool StartVampNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsVampNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "ArenaChanges" && actor.Cast!.ActionId == 45875)
        {
            var shape = RayRectangleTemplate.Symmetric(10, 50);
            var activation = Now.AddSeconds(7d);
            vampArenaAoes.Clear();
            vampArenaAoes.Add(new(++serial, rule, actor, new(85, 0, 80), 0, activation) { ShapeOverride = shape });
            vampArenaAoes.Add(new(++serial, rule, actor, new(115, 0, 80), 0, activation) { ShapeOverride = shape });
        }
        return true;
    }

    private bool FinishVampNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsVampNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "ArenaChanges" && spell.ActionId == 45877)
        {
            vampWakeCount += 1;
            if (vampWakeCount < 4)
            {
                vampLength -= 5f;
                vampCenterZ += 5f;
                Center = new(100, 0, vampCenterZ);
                Arena = new RectangleGeometry(Center, 0, 20f, vampLength * 2f);
                vampRadius = MathF.Max(10f, vampLength);
            }
        }
        return true;
    }

    private void VampMap(byte index, uint state)
    {
        if (!IsVampNormal || !Active || Primary == null) return;
        if (index == 0x00 && state == 0x00020001u)
        {
            Center = new(100, 0, 100);
            Arena = new RectangleGeometry(Center, 0, 20f, 40f);
            vampRadius = 20f;
            vampArenaAoes.Clear();
            vampLength = 20f;
            vampCenterZ = 100f;
            vampWakeCount = 0;
        }
        else if ((index == 0x00 || index == 0x10) && state == 0x00080004u)
        {
            Center = new(100, 0, 100);
            Arena = new RectangleGeometry(Center, 0, 40f, 40f);
            vampRadius = 20f;
            vampArenaAoes.Clear();
            vampLength = 20f;
            vampCenterZ = 100f;
            vampWakeCount = 0;
        }
        else if (index == 0x10 && state == 0x00020001u)
        {
            Center = new(100, 0, 100);
            Arena = new CircleGeometry(Center, 20f);
            vampRadius = 20f;
        }
    }

    private void VampIcon(BozjaActor actor, uint icon)
    {
        if (!IsVampNormal || !Active || icon != 305) return;
        Casts.Add(new(++serial, VampRule("BrutalRain"), actor, actor.Actor.Position, 0, Now) { Target = actor });
    }

    private void VampEffect(uint action, ulong target)
    {
        if (!IsVampNormal || !Active || action != 45917) return;
        if (++vampBrutalRainCounter != 1) return;
        var rule = VampRule("BrutalRain");
        var index = Casts.FindIndex(c => c.Rule == rule && c.Target?.Actor.Id == target);
        if (index < 0) index = Casts.FindIndex(c => c.Rule == rule);
        if (index >= 0)
        {
            Casts.RemoveAt(index);
            vampBrutalRainCounter = 0;
            ++NumFinishedStacks;
            finishedStacks[rule] = FinishedStacks(rule) + 1;
        }
    }

    private void UpdateVampNormal()
    {
        if (!IsVampNormal || !Active) return;
        var rule = VampRule("BrutalRain");
        Casts.RemoveAll(c => c.Rule == rule && c.Target?.Actor.Dead == true);
    }

    private IEnumerable<BozjaActor> VampVoidzones(uint oid)
        => Actors.Values.Where(a => a.Actor.Oid == oid && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder);

    private IEnumerable<BozjaAoe> VampVisible(BozjaRule rule)
    {
        if (!IsVampNormal) yield break;
        if (rule.Component == "ArenaChanges")
        {
            foreach (var cast in vampArenaAoes)
                yield return new(cast, false, true);
        }
        else if (rule.Component is "NeckBiter" or "CoffinMaker")
        {
            var len = rule.Component == "NeckBiter" ? 2f : 7f;
            var shape = new BozjaCapsuleTemplate(3f, len);
            foreach (var actor in VampVoidzones(rule.EnemyOid))
                yield return new(new(-actor.BirthOrder, rule, actor, actor.Actor.Position, actor.Actor.Rotation, default)
                {
                    ShapeOverride = shape,
                }, false, true);
        }
    }

    private IEnumerable<BozjaHint> VampHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsVampNormal) yield break;
        if (rule.Component is "NeckBiter" or "CoffinMaker")
        {
            var len = rule.Component == "NeckBiter" ? 2f : 7f;
            var shape = new BozjaCapsuleTemplate(3f, len);
            if (VampVoidzones(rule.EnemyOid).Any(a => shape.Distance(a.Actor.Position, a.Actor.Rotation, viewer.Actor.Position) <= 0))
                yield return new("GTFO from voidzone!");
        }
    }

    private IEnumerable<BozjaZone> VampNavigation(BozjaRule rule)
    {
        if (!IsVampNormal) yield break;
        if (rule.Component == "ArenaChanges")
        {
            foreach (var cast in vampArenaAoes)
                yield return new($"vamp/arena/{cast.Generation}", rule.Component, cast.Activation, cast.Shape, cast.Origin, cast.Rotation);
        }
        else if (rule.Component is "NeckBiter" or "CoffinMaker")
        {
            var baseLen = rule.Component == "NeckBiter" ? 2f : 7f;
            float[] lengths = [baseLen * .5f, baseLen, 2f * baseLen, 3f * baseLen];
            DateTime[] clocks = [Now.AddSeconds(1.1d), Now.AddSeconds(3d), Now.AddSeconds(10d), DateTime.MaxValue];
            foreach (var actor in VampVoidzones(rule.EnemyOid))
            {
                for (var i = 0; i < lengths.Length; ++i)
                    yield return new($"vamp/{rule.Component}/{actor.BirthOrder}/{i}", rule.Component, clocks[i],
                        new BozjaCapsuleTemplate(3f, lengths[i]), actor.Actor.Position, actor.Actor.Rotation);
                yield return new($"vamp/{rule.Component}/{actor.BirthOrder}/obstacle", rule.Component, default,
                    new CircleTemplate(3f), actor.Actor.Position, 0, Obstacle: true);
            }
        }
    }
}
