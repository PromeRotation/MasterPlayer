using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsShishuChochin => Definition.Key == "V20ShishuChochin";
    internal bool HasShishuChochinDrawing => IsShishuChochin && Primary != null && !Completed;

    private static readonly Vector3 ShishuLantern1 = new(723.5f, 0f, 57.5f);
    private static readonly Vector3 ShishuLantern2 = new(690.5f, 0f, 57.5f);
    private static readonly Vector3 ShishuLantern3 = new(681.2f, 0f, 51.6f);
    private static readonly GeometryTemplate ShishuLanternShape = new CircleTemplate(1f);

    private readonly List<Vector3> shishuLanterns = [];
    private GeometryTemplate shishuLanternTemplate = new ShishuLanternsTemplate([]);
    private DateTime shishuLanternActivation;
    private int shishuIllumeCasts;

    private void BeginShishuChochin()
    {
        if (!IsShishuChochin) return;
        shishuLanterns.Clear();
        shishuLanterns.Add(ShishuLantern1);
        shishuLanterns.Add(ShishuLantern2);
        shishuLanterns.Add(ShishuLantern3);
        shishuLanternTemplate = new ShishuLanternsTemplate([.. shishuLanterns]);
        shishuLanternActivation = default;
        shishuIllumeCasts = 0;
    }

    private void ClearShishuChochin()
    {
        shishuLanterns.Clear();
        shishuLanternTemplate = new ShishuLanternsTemplate([]);
        shishuLanternActivation = default;
        shishuIllumeCasts = 0;
    }

    private void UpdateShishuChochin()
    {
        if (!IsShishuChochin || !Active || Primary == null) return;
        if (!Actors.Values.Any(a => a.Actor.Oid == 0x3EFC && !a.Destroyed && !a.Actor.Dead))
        {
            Active = false;
            Completed = true;
            Casts.Clear();
            ClearShishuChochin();
            return;
        }
    }

    private bool StartShishuChochin(BozjaActor actor, BozjaRule rule)
    {
        if (!IsShishuChochin) return false;
        if (rule.Component == "Lanterns")
        {
            if (actor.Cast?.ActionId == 33618u)
                ++shishuIllumeCasts;
            return true;
        }
        return false;
    }

    private void ShishuChochinMapEffect(byte index, uint state)
    {
        if (!IsShishuChochin || !Active || state != 0x00020001u) return;
        Vector3? lantern = index switch
        {
            0x48 => ShishuLantern1,
            0x47 => ShishuLantern2,
            0x46 => ShishuLantern3,
            _ => null,
        };
        if (lantern is { } pos)
            shishuLanterns.Remove(pos);
        shishuLanternTemplate = new ShishuLanternsTemplate([.. shishuLanterns]);
        shishuLanternActivation = Now.AddSeconds(99d);
    }

    private IEnumerable<BozjaAoe> ShishuChochinVisible(BozjaRule rule)
    {
        if (!IsShishuChochin || !Active || rule.Component != "Lanterns") yield break;
        if (shishuLanternActivation == default)
            shishuLanternActivation = Now.AddSeconds(99d);
        yield return new(new(-1, rule, Primary!, Center, 0f, shishuLanternActivation)
        {
            ShapeOverride = shishuLanternTemplate,
        }, false, true, SafeColor: true);
    }

    internal IEnumerable<Vector3> ShishuChochinLanterns()
        => IsShishuChochin && Active ? shishuLanterns : [];

    internal IEnumerable<BozjaActor> ShishuChochinDrawEnemies()
        => HasShishuChochinDrawing ? Actors.Values.Where(a => a.Actor.Oid == 0x3EFC && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable) : [];
}
