using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMerchantPari => Definition.PrimaryOid == 0x4A68;
    private readonly List<BozjaCast> pariCarpet = [];
    private readonly List<BozjaCast> pariWheel = [];
    private readonly List<BozjaCast> pariGales = [];
    private readonly List<BozjaCast> pariWind = [];
    private readonly List<BozjaActor> pariGems = [];
    private readonly List<BozjaActor> pariCarpets = [];
    private readonly FalseIdolActorMotion pariMotion = new();
    private BozjaActor? pariBird, pariSafeCarpet;
    private Vector3 pariLanding;
    private DateTime pariFirst;
    private float pariRotation;
    private uint pariPreviousIcon;
    private bool pariStartLeft, pariTracking, pariGaleActive, pariWeaveStart, pariWeaveActive;

    private void ClearMerchantPari()
    {
        pariCarpet.Clear();
        pariWheel.Clear();
        pariGales.Clear();
        pariWind.Clear();
        pariGems.Clear();
        pariCarpets.Clear();
        pariMotion.Clear();
        pariBird = pariSafeCarpet = null;
        pariLanding = default;
        pariFirst = default;
        pariRotation = 0;
        pariPreviousIcon = 0;
        pariStartLeft = pariTracking = pariGaleActive = pariWeaveStart = pariWeaveActive = false;
    }

    private bool StartMerchantPari(BozjaActor actor, BozjaRule rule)
    {
        if (!IsMerchantPari) return false;
        var action = actor.Cast!.ActionId;
        var position = actor.Actor.Position with { Y = 0 };
        switch (rule.Component)
        {
            case "WheelOfFireflight":
                if (action is 45919 or 45460) pariStartLeft = true;
                else if (action is 45918 or 45459) pariStartLeft = false;
                return true;
            case "GaleForce":
                if (action == 45513)
                {
                    pariGaleActive = false;
                    pariGales.Add(new(++serial, rule, actor, position, 0, default)
                        { ShapeOverride = new CircleTemplate(15) });
                }
                else if (action == 45514)
                {
                    pariTracking = true;
                    pariBird = actor;
                }
                return true;
            case "StrongWind":
                if (action == 46755)
                    for (var i = 0; i < 4; ++i)
                        pariWind.Add(new(++serial, rule, actor,
                            position + i * 6.4f * new Vector3((float)Math.Sin(actor.Actor.Rotation), 0, (float)Math.Cos(actor.Actor.Rotation)),
                            actor.Actor.Rotation, default) { ShapeOverride = new BozjaCapsuleTemplate(22, 26) });
                return true;
            case "ThievesWeaves":
                if (action == 45502) pariWeaveStart = true;
                else if (action == 45504)
                {
                    pariWeaveStart = false;
                    pariCarpets.Add(actor);
                    if (!pariGems.Any(g => AlmostEqual(g.Actor.Position, position)))
                        pariSafeCarpet = actor;
                }
                else if (action == 45506) pariWeaveActive = true;
                return true;
            case "CarpetRide":
                return true;
            default:
                return false;
        }
    }

    private bool FinishMerchantPari(BozjaRule rule, ReplayCast cast)
    {
        if (!IsMerchantPari) return false;
        switch (rule.Component)
        {
            case "CarpetRide":
                if (cast.ActionId == 45424 && pariCarpet.Count > 0) pariCarpet.RemoveAt(0);
                else if (cast.ActionId == 45446)
                {
                    pariCarpet.Clear();
                    pariLanding = default;
                    pariFirst = default;
                }
                return true;
            case "ThievesWeaves":
                if (cast.ActionId == 45547)
                {
                    pariGems.Clear();
                    pariCarpets.Clear();
                    pariSafeCarpet = null;
                    pariWeaveStart = pariWeaveActive = false;
                }
                return true;
            case "WheelOfFireflight":
            case "GaleForce":
            case "StrongWind":
                return true;
            default:
                return false;
        }
    }

    private void MerchantPariUntether((uint Id, ulong Target) tether)
    {
        if (!IsMerchantPari || !Active || tether.Id != 355
            || Actors.GetValueOrDefault(tether.Target) is not { } target) return;
        var initial = pariCarpet.Count == 0 ? Center : pariLanding;
        pariLanding = target.Actor.Position with { Y = 0 };
        if (pariFirst == default) pariFirst = Now.AddSeconds(11.25d);
        var offset = pariLanding - initial;
        var activation = pariFirst.AddSeconds(2d * (pariCarpet.Count - 1));
        var rule = Definition.Rules.Single(r => r.Component == "CarpetRide");
        pariCarpet.Add(new(++serial, rule, target, initial, MathF.Atan2(offset.X, offset.Z), activation)
            { ShapeOverride = RayRectangleTemplate.Symmetric(10, offset.Length()) });
        if (pariCarpet.Count == 3)
            pariCarpet.Add(new(++serial, rule, target, pariLanding, 0, activation.AddSeconds(2.75d))
                { ShapeOverride = new DonutTemplate(7.7f, 60) });
    }

    private void MerchantPariIcon(uint icon)
    {
        if (!IsMerchantPari || !Active || icon is not (624 or 625 or 644 or 645)) return;
        if (pariPreviousIcon == 0)
            pariRotation = (icon is 624 or 644) == pariStartLeft ? MathF.PI : 0;
        else if (pariPreviousIcon == icon) pariRotation += MathF.PI;
        pariPreviousIcon = icon;
        pariWheel.Add(new(++serial, Definition.Rules.Single(r => r.Component == "WheelOfFireflight"),
            Primary!, Center, pariRotation, default) { ShapeOverride = new FanTemplate(40, MathF.PI) });
    }

    private void MerchantPariEffect(uint action)
    {
        if (!IsMerchantPari || !Active) return;
        if (action is >= 45455 and <= 45458 && pariWheel.Count > 0)
        {
            pariWheel.RemoveAt(0);
            if (pariWheel.Count == 0) { pariRotation = 0; pariPreviousIcon = 0; }
        }
        if (action == 45509 && pariWind.Count > 0) pariWind.RemoveAt(0);
        if (action == 45513) { pariGales.Clear(); pariGaleActive = false; }
    }

    private void MerchantPariTimeline(BozjaActor actor, ushort id)
    {
        if (!IsMerchantPari || !Active) return;
        if (actor.Actor.Oid == 0x4A69 && id == 0x11D3 && pariWeaveStart) pariGems.Add(actor);
        if (actor.Actor.Oid == 0x4A88 && id == 0x1E39) { pariGales.Clear(); pariGaleActive = false; }
    }

    private void UpdateMerchantPari()
    {
        if (!IsMerchantPari || !Active || !pariTracking || pariBird == null || !pariMotion.Stationary(pariBird)) return;
        var geometry = RayRectangleTemplate.Symmetric(10, 35).Resolve(pariBird.Actor.Position with { Y = 0 }, pariBird.Actor.Rotation, null);
        pariGales.RemoveAll(c => geometry.Contains(c.Origin));
        pariTracking = false;
        pariGaleActive = true;
    }

    private IEnumerable<BozjaAoe> MerchantPariVisible(BozjaRule rule)
    {
        if (!IsMerchantPari || !Active) yield break;
        var casts = rule.Component switch
        {
            "CarpetRide" => pariCarpet,
            "WheelOfFireflight" => pariWheel.Take(1),
            "GaleForce" when pariGaleActive => pariGales,
            "StrongWind" => pariWind,
            _ => Enumerable.Empty<BozjaCast>(),
        };
        foreach (var cast in casts) yield return new(cast, false);
        if (rule.Component == "ThievesWeaves" && pariWeaveActive && pariSafeCarpet != null)
            foreach (var actor in pariCarpets.Where(a => !AlmostEqual(a.Actor.Position, pariSafeCarpet.Actor.Position)))
                yield return new(new(-actor.BirthOrder, rule, actor,
                    new(MathF.Round(actor.Actor.Position.X), 0, MathF.Round(actor.Actor.Position.Z)), 0, default)
                    { ShapeOverride = new DungeonCrossTemplate(40, 5) }, false);
    }
}
