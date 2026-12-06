using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly float[] EulogiaIntercardinalsDeg = [-45.003f, 44.998f, 134.999f, -135.005f];
    private static readonly float[] EulogiaCardinalsDeg = [-90.004f, -0.003f, 180f, 89.999f];

    private static readonly GeometryTemplate EulogiaWhorlDonut = new DonutTemplate(30f, 35f);
    private static readonly GeometryTemplate EulogiaHieroglyphTransShape = new JeunoClipperPolygonTemplate(ThaleiaCatalog.EulogiaTransitionSquarePoly, ThaleiaCatalog.EulogiaCenter);
    private static readonly GeometryTemplate EulogiaQuintCone = new FanTemplate(50f, MathF.PI);
    private static readonly GeometryTemplate EulogiaQuintDonut = new DonutTemplate(8f, 60f);
    private static readonly GeometryTemplate EulogiaLovesLightRect = RayRectangleTemplate.Symmetric(25f, 80f);
    private static readonly GeometryTemplate EulogiaRhythmSector = new PtDonutSectorTemplate(20f, 30f, MathF.PI * 0.5f);
    private static readonly GeometryTemplate EulogiaFlourishCircle = new CircleTemplate(25f);
    private static readonly GeometryTemplate EulogiaHieroglyphRect = RayRectangleTemplate.Symmetric(12f, 12f);
    private static readonly GeometryTemplate EulogiaMatronsDonut = new DonutTemplate(8f, 50f);
    private static readonly GeometryTemplate EulogiaTridentCircle = new CircleTemplate(18f);
    private static readonly GeometryTemplate EulogiaThousandfoldCone = new FanTemplate(60f, MathF.PI);
    private static readonly GeometryTemplate EulogiaAsAboveCircle = new CircleTemplate(6f);

    private (bool IsWhorl, DateTime Activation)? eulogiaArenaChange;
    private byte eulogiaQIndex;
    private Vector3 eulogiaQPos;
    private uint eulogiaQCast;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> eulogiaQuintessences = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> eulogiaLovesLight = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> eulogiaRhythm = [];
    private (Vector3 Origin, DateTime Activation)[] eulogiaFlourish = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> eulogiaHydro = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> eulogiaHieroglyphs = [];
    private bool eulogiaBindsAssigned;
    private readonly List<(Vector3 Origin, DateTime Activation)> eulogiaFlowers = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> eulogiaTridents = [];
    private (Vector3 Origin, DateTime Activation)? eulogiaByregotKb;
    private (Vector3 Origin, float Rotation, DateTime Activation)? eulogiaThousandfold;
    private (Vector3 Origin, DateTime Activation)? eulogiaClimbingKb;

    private sealed class EulogiaExaLine
    {
        public Vector3 Next;
        public Vector3 Advance;
        public DateTime TimeToMove;
        public int ExplosionsLeft;
    }

    private readonly List<EulogiaExaLine> eulogiaExas = [];
    private readonly List<BozjaAoe> eulogiaExaAoes = [];
    private bool eulogiaExasDirty;

    internal int EulogiaLovesLightCount => eulogiaLovesLight.Count;
    internal int EulogiaHieroglyphCount => eulogiaHieroglyphs.Count;
    internal bool EulogiaBindsAssigned => eulogiaBindsAssigned;
    internal int EulogiaTridentsCount => eulogiaTridents.Count;

    private void ClearEulogia()
    {
        eulogiaArenaChange = null;
        eulogiaQIndex = 0;
        eulogiaQPos = default;
        eulogiaQCast = 0;
        eulogiaQuintessences.Clear();
        eulogiaLovesLight.Clear();
        eulogiaRhythm.Clear();
        eulogiaFlourish = [];
        eulogiaHydro.Clear();
        eulogiaHieroglyphs.Clear();
        eulogiaBindsAssigned = false;
        eulogiaFlowers.Clear();
        eulogiaTridents.Clear();
        eulogiaByregotKb = null;
        eulogiaThousandfold = null;
        eulogiaClimbingKb = null;
        eulogiaExas.Clear();
        eulogiaExaAoes.Clear();
        eulogiaExasDirty = false;
        allianceFinishArenaShape = null;
        allianceFinishSampleRadius = 0f;
    }

    private void ClearEulogiaRule(string name)
    {
        switch (name)
        {
            case "ArenaChanges": eulogiaArenaChange = null; break;
            case "Quintessence":
                eulogiaQIndex = 0; eulogiaQPos = default; eulogiaQCast = 0;
                eulogiaQuintessences.Clear();
                break;
            case "LovesLight": eulogiaLovesLight.Clear(); break;
            case "RadiantRhythm": eulogiaRhythm.Clear(); break;
            case "RadiantFlourish": eulogiaFlourish = []; break;
            case "Hydrostasis": eulogiaHydro.Clear(); break;
            case "Hieroglyphika": eulogiaHieroglyphs.Clear(); eulogiaBindsAssigned = false; break;
            case "MatronsBreath": eulogiaFlowers.Clear(); break;
            case "TorrentialTrident": eulogiaTridents.Clear(); break;
            case "ByregotStrikeKnockback": eulogiaByregotKb = null; break;
            case "ThousandfoldThrust": eulogiaThousandfold = null; break;
            case "AsAboveSoBelow": eulogiaExas.Clear(); eulogiaExaAoes.Clear(); eulogiaExasDirty = false; break;
            case "ClimbingShot": eulogiaClimbingKb = null; break;
        }
    }

    private void UpdateEulogia()
    {
        if (eulogiaExasDirty)
        {
            eulogiaExasDirty = false;
            RebuildEulogiaExaAoes();
        }
    }

    private void RebuildEulogiaExaAoes()
    {
        eulogiaExaAoes.Clear();
        var rule = Definition.Rules.First(r => r.Component == "AsAboveSoBelow");
        for (var i = 0; i < eulogiaExas.Count; ++i)
        {
            var l = eulogiaExas[i];
            var shown = Math.Min(l.ExplosionsLeft, 5);
            var pos = l.Next;
            var time = l.TimeToMove > Now ? l.TimeToMove : Now;
            for (var s = 1; s < shown; ++s)
            {
                pos += l.Advance;
                time = time.AddSeconds(1.5d);
                eulogiaExaAoes.Add(new(new(-1, rule, Primary!, DungeonEncounter.QuantizedDungeonPosition(pos), 0f, time)
                    { ShapeOverride = EulogiaAsAboveCircle }, Danger: false, Risky: true));
            }
        }
        for (var i = 0; i < eulogiaExas.Count; ++i)
        {
            var l = eulogiaExas[i];
            if (l.ExplosionsLeft > 0)
                eulogiaExaAoes.Add(new(new(-1, rule, Primary!, DungeonEncounter.QuantizedDungeonPosition(l.Next), 0f, l.TimeToMove)
                    { ShapeOverride = EulogiaAsAboveCircle }, Danger: true, Risky: true));
        }
    }

    private void EulogiaStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (onlyRule == null || onlyRule.Component is "Hydrostasis" or "ByregotStrikeKnockback" or "ClimbingShot")
            ImmuneStatus(actor, status, gain);
        if (gain && status.Id == 2518u && (onlyRule == null || onlyRule.Component == "Hieroglyphika") && AllianceFinishHas("Hieroglyphika"))
            eulogiaBindsAssigned = true;
    }

    private void EulogiaTether(BozjaActor actor, (uint Id, ulong TargetId) tether, bool untether, BozjaRule? onlyRule) { }

    private void EulogiaIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!AllianceFinishHas("Hieroglyphika"))
            return;
        var dirX = icon switch { 487u => -1f, 490u => 1f, _ => 0f };
        if (dirX == 0f)
            return;
        // WDir.Rotate((dirX, 0)): (cx * 0 + cz * dirX, cz * 0 - cx * dirX) = (cz * dirX, -cx * dirX)
        Span<(float X, float Z)> canonical = [(-18f, 18f), (18f, -6f)];
        Span<(float X, float Z)> safespots = [(canonical[0].Z * dirX, -canonical[0].X * dirX), (canonical[1].Z * dirX, -canonical[1].X * dirX)];
        var act = Now.AddSeconds(17.1d);
        for (var z = -3; z <= 3; z += 2)
        {
            for (var x = -3; x <= 3; x += 2)
            {
                var cx = x * 6f;
                var cz = z * 6f;
                if (cx == safespots[0].X && cz == safespots[0].Z || cx == safespots[1].X && cz == safespots[1].Z)
                    continue;
                var pos = DungeonEncounter.QuantizedDungeonPosition(new(Center.X + cx, Center.Y, Center.Z + cz + 6f));
                eulogiaHieroglyphs.Add((pos, act));
            }
        }
    }

    private void EulogiaMapEffect(byte index, uint state)
    {
        if (index == 0x1B && AllianceFinishHas("ArenaChanges"))
        {
            if (state == 0x00080004u)
            {
                allianceFinishArenaShape = null;
                allianceFinishSampleRadius = 0f;
                Arena = Definition.Arena;
            }
            else if (state == 0x00100001u)
            {
                allianceFinishArenaShape = ThaleiaCatalog.EulogiaSmallCircleArena;
                allianceFinishSampleRadius = 30f;
                Arena = allianceFinishArenaShape;
            }
        }
        if (state == 0x00020001u && index is >= 0x4C and <= 0x57 && AllianceFinishHas("Quintessence"))
        {
            var offset = index switch
            {
                0x4C or 0x53 or 0x56 => new Vector3(9f, 0f, 9f),
                0x4D or 0x50 or 0x55 => new Vector3(-9f, 0f, 9f),
                0x4E or 0x52 or 0x57 => new Vector3(-9f, 0f, -9f),
                0x4F or 0x51 or 0x54 => new Vector3(9f, 0f, -9f),
                _ => default,
            };
            eulogiaQIndex = index;
            eulogiaQPos = DungeonEncounter.QuantizedDungeonPosition(Center + offset);
            InitEulogiaQuintessence();
        }
    }

    private void InitEulogiaQuintessence()
    {
        if (eulogiaQIndex == 0 || eulogiaQCast == 0)
            return;
        void AddAoe(float angleDeg, GeometryTemplate? shape = null)
        {
            var count = eulogiaQuintessences.Count;
            var act = count == 0 ? Now.AddSeconds(26.4d) : eulogiaQuintessences[0].Activation.AddSeconds(count * 3.5d);
            eulogiaQuintessences.Add((shape ?? EulogiaQuintCone, eulogiaQPos, angleDeg * MathConstants.DegToRad, act));
            eulogiaQIndex = 0;
            eulogiaQCast = 0;
        }
        switch (eulogiaQCast)
        {
            case 35338u:
                switch (eulogiaQIndex)
                {
                    case 0x4C: AddAoe(EulogiaIntercardinalsDeg[0]); break;
                    case 0x4D: AddAoe(EulogiaIntercardinalsDeg[3]); break;
                    case 0x4E: AddAoe(EulogiaIntercardinalsDeg[2]); break;
                    case 0x4F: AddAoe(EulogiaIntercardinalsDeg[1]); break;
                }
                break;
            case 35341u:
                switch (eulogiaQIndex)
                {
                    case 0x4C: AddAoe(EulogiaIntercardinalsDeg[2]); break;
                    case 0x4D: AddAoe(EulogiaIntercardinalsDeg[1]); break;
                    case 0x4E: AddAoe(EulogiaIntercardinalsDeg[0]); break;
                    case 0x4F: AddAoe(EulogiaIntercardinalsDeg[3]); break;
                }
                break;
            case 35344u or 35345u or 35346u:
                AddAoe(0f, EulogiaQuintDonut);
                break;
            case 35339u or 35340u:
                switch (eulogiaQIndex)
                {
                    case 0x50 or 0x57: AddAoe(EulogiaCardinalsDeg[2]); break;
                    case 0x51 or 0x52: AddAoe(EulogiaCardinalsDeg[3]); break;
                    case 0x53 or 0x54: AddAoe(EulogiaCardinalsDeg[1]); break;
                    case 0x55 or 0x56: AddAoe(EulogiaCardinalsDeg[0]); break;
                }
                break;
            case 35342u or 35343u:
                switch (eulogiaQIndex)
                {
                    case 0x50 or 0x57: AddAoe(EulogiaCardinalsDeg[1]); break;
                    case 0x55 or 0x56: AddAoe(EulogiaCardinalsDeg[3]); break;
                    case 0x51 or 0x52: AddAoe(EulogiaCardinalsDeg[0]); break;
                    case 0x53 or 0x54: AddAoe(EulogiaCardinalsDeg[2]); break;
                }
                break;
        }
    }

    private void EulogiaActorCreated(BozjaActor actor)
    {
        if (!AllianceFinishHas("MatronsBreath"))
            return;
        var safeOid = actor.Actor.Oid switch
        {
            0x1EB843u => 0x1EB845u,
            0x1EB844u => 0x1EB846u,
            _ => 0u,
        };
        if (safeOid != 0 && Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == safeOid) is { } safezone)
            eulogiaFlowers.Add((safezone.Actor.Position, Now.AddSeconds(11d)));
    }

    private bool StartEulogiaRule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "ArenaChanges" when aid is 35395u or 35375u:
                eulogiaArenaChange = (aid == 35375u, Activation(actor));
                return true;
            case "Quintessence" when aid is >= 35338u and <= 35346u:
                eulogiaQCast = aid;
                InitEulogiaQuintessence();
                return true;
            case "LovesLight" when aid is 35379u or 35380u or 35381u or 35382u:
                eulogiaLovesLight.Add((cast.Location, cast.Rotation ?? 0f, Activation(actor)));
                if (eulogiaLovesLight.Count == 4)
                    eulogiaLovesLight.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "RadiantRhythm" when aid == 35388u:
                if (eulogiaRhythm.Count == 0)
                {
                    var pattern1 = (int)cast.Location.Z == -945;
                    var actBase = Activation(actor, 2.8d);
                    for (var i = 1; i < 5; ++i)
                    {
                        var act = actBase.AddSeconds(2.1d * (i - 1));
                        var angle = ((pattern1 ? 225f : 135f) + i * 90f) * (MathF.PI / 180f);
                        var center = DungeonEncounter.QuantizedDungeonPosition(Center);
                        eulogiaRhythm.Add((center, angle, act));
                        eulogiaRhythm.Add((center, angle + MathF.PI, act));
                    }
                }
                return true;
            case "RadiantFlourish" when aid == 35388u:
                eulogiaFlourish = [.. eulogiaFlourish, (cast.Location, Activation(actor, 13.8d))];
                return true;
            case "Hydrostasis" when aid is 35384u or 35385u or 35386u:
                eulogiaHydro.Add((actor.Actor.Position, Activation(actor)));
                eulogiaHydro.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "ByregotStrikeKnockback" when aid == 35411u:
                eulogiaByregotKb = (actor.Actor.Position, Activation(actor));
                return true;
            case "ThousandfoldThrust" when aid == 35417u:
                eulogiaThousandfold = (cast.Location, cast.Rotation ?? 0f, Activation(actor));
                return true;
            case "AsAboveSoBelow" when aid is 36096u or 36097u:
            {
                var rot = cast.Rotation ?? 0f;
                var (s, c) = MathF.SinCos(rot);
                var adv = new Vector3(6f * s, 0f, 6f * c);
                var pos = actor.Actor.Position;
                var num = DistanceSquared(pos, Center) > 500f ? 4 : 6;
                var act = Activation(actor);
                eulogiaExas.Add(new() { Next = pos, Advance = adv, TimeToMove = act, ExplosionsLeft = num });
                eulogiaExas.Add(new() { Next = pos, Advance = -adv, TimeToMove = act, ExplosionsLeft = num });
                eulogiaExasDirty = true;
                return true;
            }
            case "ClimbingShot" when aid is 36106u or 36107u:
                eulogiaClimbingKb = (cast.Location, Activation(actor, 0.2d));
                return true;
            case "MatronsBreath" or "Hieroglyphika" or "TorrentialTrident":
                return true;
        }
        return false;
    }

    private bool FinishEulogiaRule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "ArenaChanges" when aid is 35395u or 35375u:
                eulogiaArenaChange = null;
                if (aid == 35395u)
                {
                    allianceFinishArenaShape = ThaleiaCatalog.EulogiaSquareArena;
                    allianceFinishSampleRadius = 24f;
                    Arena = allianceFinishArenaShape;
                }
                else
                {
                    allianceFinishArenaShape = ThaleiaCatalog.EulogiaSmallCircleArena;
                    allianceFinishSampleRadius = 30f;
                    Arena = allianceFinishArenaShape;
                }
                return true;
            case "Quintessence" when aid is >= 35354u and <= 35356u or >= 36069u and <= 36074u:
                IncAllianceFinishCount("Quintessence");
                if (eulogiaQuintessences.Count != 0)
                    eulogiaQuintessences.RemoveAt(0);
                return true;
            case "LovesLight" when aid is 35379u or 35380u or 35381u or 35382u:
                IncAllianceFinishCount("LovesLight");
                if (eulogiaLovesLight.Count != 0)
                    eulogiaLovesLight.RemoveAt(0);
                return true;
            case "SolarFans" when aid == 35388u:
                IncAllianceFinishCount("SolarFans");
                break;
            case "RadiantRhythm" when aid == 35391u:
                IncAllianceFinishCount("RadiantRhythm");
                if (eulogiaRhythm.Count != 0)
                    eulogiaRhythm.RemoveAt(0);
                return true;
            case "Hydrostasis" when aid is 35384u or 35385u or 35386u:
                IncAllianceFinishCount("Hydrostasis");
                if (eulogiaHydro.Count != 0)
                    eulogiaHydro.RemoveAt(0);
                return true;
            case "DestructiveBolt" when aid == 36093u:
                IncAllianceFinishCount("DestructiveBolt");
                break;
            case "HandOfTheDestroyer" when aid is 35401u or 35402u:
                IncAllianceFinishCount("HandOfTheDestroyer");
                break;
            case "ByregotStrikeKnockback" when aid == 35411u:
                IncAllianceFinishCount("ByregotStrikeKnockback");
                eulogiaByregotKb = null;
                return true;
        }
        return false;
    }

    private void EulogiaEffect(BozjaActor actor, uint action, ulong target)
    {
        if (action == 35393u && AllianceFinishHas("RadiantFlourish"))
        {
            IncAllianceFinishCount("RadiantFlourish");
            eulogiaFlourish = [];
        }
        else if (action == 35396u && AllianceFinishHas("Hieroglyphika"))
        {
            IncAllianceFinishCount("Hieroglyphika");
            eulogiaHieroglyphs.Clear();
        }
        else if (action is 35404u or 35405u && AllianceFinishHas("MatronsBreath"))
        {
            IncAllianceFinishCount("MatronsBreath");
            if (eulogiaFlowers.Count != 0)
                eulogiaFlowers.RemoveAt(0);
        }
        else if (action == 35407u && AllianceFinishHas("TorrentialTrident"))
        {
            eulogiaTridents.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), Now.AddSeconds(13.6d)));
        }
        else if (action == 35408u && AllianceFinishHas("TorrentialTrident"))
        {
            IncAllianceFinishCount("TorrentialTrident");
            if (eulogiaTridents.Count != 0)
                eulogiaTridents.RemoveAt(0);
        }
        else if (action is 35417u or 35418u && AllianceFinishHas("ThousandfoldThrust"))
        {
            IncAllianceFinishCount("ThousandfoldThrust");
            eulogiaThousandfold = null;
        }
        else if (action is 36096u or 36097u or 36098u or 36099u && AllianceFinishHas("AsAboveSoBelow"))
        {
            IncAllianceFinishCount("AsAboveSoBelow");
            var (s, c) = MathF.SinCos(actor.Actor.Rotation);
            var dir = new Vector3(s, 0f, c);
            if (action is 36096u or 36097u)
            {
                AdvanceEulogiaExa(actor.Actor.Position, dir);
                AdvanceEulogiaExa(actor.Actor.Position, -dir);
            }
            else
            {
                AdvanceEulogiaExa(actor.Actor.Position, dir);
            }
        }
        else if (action is 35429u or 35430u or 35431u or 35432u && AllianceFinishHas("ClimbingShot"))
        {
            IncAllianceFinishCount("ClimbingShot");
            eulogiaClimbingKb = null;
        }
        else if (action == 36091u && AllianceFinishHas("EudaimonEorzea"))
            IncAllianceFinishCount("EudaimonEorzea");
    }

    private void AdvanceEulogiaExa(Vector3 pos, Vector3 dir)
    {
        for (var i = 0; i < eulogiaExas.Count; ++i)
        {
            var l = eulogiaExas[i];
            if (DistanceSquared(l.Next, pos) <= 1f && (l.Advance.X * dir.X + l.Advance.Z * dir.Z) > 5f)
            {
                l.Next = pos + l.Advance;
                l.TimeToMove = Now.AddSeconds(1.5d);
                --l.ExplosionsLeft;
                if (l.ExplosionsLeft == 0)
                    eulogiaExas.RemoveAt(i);
                eulogiaExasDirty = true;
                return;
            }
        }
    }

    private IEnumerable<BozjaAoe> EulogiaVisible(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (eulogiaArenaChange is { } ac)
                {
                    var shape = ac.IsWhorl ? EulogiaWhorlDonut : EulogiaHieroglyphTransShape;
                    yield return new(new(-1, rule, Primary!, Center, 0f, ac.Activation) { ShapeOverride = shape }, false, true);
                }
                break;
            case "Quintessence":
            {
                var count = eulogiaQuintessences.Count;
                var max = Math.Min(count, 2);
                for (var i = 0; i < max; ++i)
                {
                    var (shape, origin, rot, act) = eulogiaQuintessences[i];
                    yield return new(new(-(i + 1), rule, Primary!, origin, rot, act) { ShapeOverride = shape },
                        Danger: i == 0 && count > 1, Risky: true);
                }
                break;
            }
            case "LovesLight":
            {
                var count = eulogiaLovesLight.Count;
                var max = Math.Min(count, 2);
                for (var i = 0; i < max; ++i)
                {
                    var (origin, rot, act) = eulogiaLovesLight[i];
                    yield return new(new(-(i + 1), rule, Primary!, origin, rot, act) { ShapeOverride = EulogiaLovesLightRect },
                        Danger: i == 0 && count > 1, Risky: true);
                }
                break;
            }
            case "RadiantRhythm":
            {
                var count = eulogiaRhythm.Count;
                var max = Math.Min(count, 4);
                for (var i = 0; i < max; ++i)
                {
                    var (origin, rot, act) = eulogiaRhythm[i];
                    yield return new(new(-(i + 1), rule, Primary!, origin, rot, act) { ShapeOverride = EulogiaRhythmSector },
                        Danger: count > 3 && i < 2, Risky: true);
                }
                break;
            }
            case "RadiantFlourish":
                for (var i = 0; i < eulogiaFlourish.Length; ++i)
                    yield return new(new(-(i + 1), rule, Primary!, eulogiaFlourish[i].Origin, 0f, eulogiaFlourish[i].Activation)
                        { ShapeOverride = EulogiaFlourishCircle }, false, true);
                break;
            case "Hieroglyphika":
                for (var i = 0; i < eulogiaHieroglyphs.Count; ++i)
                    yield return new(new(-(i + 1), rule, Primary!, eulogiaHieroglyphs[i].Origin, MathF.PI, eulogiaHieroglyphs[i].Activation)
                        { ShapeOverride = EulogiaHieroglyphRect }, false, true);
                break;
            case "MatronsBreath":
                if (eulogiaFlowers.Count != 0)
                    yield return new(new(-1, rule, Primary!, eulogiaFlowers[0].Origin, 0f, eulogiaFlowers[0].Activation)
                        { ShapeOverride = EulogiaMatronsDonut }, false, true);
                break;
            case "TorrentialTrident":
            {
                var count = eulogiaTridents.Count;
                var max = Math.Min(count, 5);
                for (var i = 0; i < max; ++i)
                    yield return new(new(-(i + 1), rule, Primary!, eulogiaTridents[i].Origin, 0f, eulogiaTridents[i].Activation)
                        { ShapeOverride = EulogiaTridentCircle }, Danger: i == 0 && count > 1, Risky: true);
                break;
            }
            case "ThousandfoldThrust":
                if (eulogiaThousandfold is { } tf)
                    yield return new(new(-1, rule, Primary!, tf.Origin, tf.Rotation, tf.Activation) { ShapeOverride = EulogiaThousandfoldCone }, false, true);
                break;
            case "AsAboveSoBelow":
                if (eulogiaExasDirty)
                {
                    eulogiaExasDirty = false;
                    RebuildEulogiaExaAoes();
                }
                foreach (var a in eulogiaExaAoes)
                    yield return a;
                break;
        }
    }

    private IEnumerable<BozjaHint> EulogiaHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "Hydrostasis":
            case "ByregotStrikeKnockback":
                if (EulogiaMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                    yield return new("About to be knocked into danger!");
                break;
            case "ClimbingShot":
                if (EulogiaMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)
                    || EulogiaVisible(viewer, Definition.Rules.First(r => r.Component == "AsAboveSoBelow")).Any(a => a.Cast.Contains(m.To))))
                    yield return new("About to be knocked into danger!");
                break;
        }
    }

    private IEnumerable<string> EulogiaGlobalHints(BozjaRule rule) => [];

    private IEnumerable<BozjaZone> EulogiaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges":
            case "Quintessence":
            case "LovesLight":
            case "RadiantRhythm":
            case "RadiantFlourish":
            case "Hieroglyphika":
            case "MatronsBreath":
            case "TorrentialTrident":
            case "ThousandfoldThrust":
            case "AsAboveSoBelow":
            {
                var i = 0;
                foreach (var a in EulogiaVisible(viewer, rule))
                    if (a.Risky)
                        yield return new($"a34eulogia/{rule.Component}/{i++}", rule.Component, a.Cast.Activation,
                            a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "Hydrostasis":
                for (var i = 0; i < eulogiaHydro.Count; ++i)
                {
                    var c = eulogiaHydro[i];
                    if (WindImmune(viewer, c.Activation))
                        continue;
                    if (i + 1 < eulogiaHydro.Count)
                    {
                        var c2 = eulogiaHydro[i + 1];
                        var dirAngle = MathF.Atan2(c2.Origin.X - c.Origin.X, c2.Origin.Z - c.Origin.Z);
                        yield return new($"a34eulogia/hydro/{i}", rule.Component, c.Activation,
                            new ThaleiaCircleKnockbackTemplate(Center, c.Origin, 28f, 29f, 35f, dirAngle, 15f * (MathF.PI / 180f)),
                            Center, 0f);
                    }
                    else
                    {
                        yield return new($"a34eulogia/hydro/{i}", rule.Component, c.Activation,
                            new ThaleiaCircleKnockbackTemplate(Center, c.Origin, 28f, 29f, 35f), Center, 0f);
                    }
                }
                break;
            case "ByregotStrikeKnockback":
                if (eulogiaByregotKb is { } bkb && !WindImmune(viewer, bkb.Activation))
                    yield return new("a34eulogia/byregotkb", rule.Component, bkb.Activation,
                        new ThaleiaCircleKnockbackTemplate(Center, bkb.Origin, 20f, 29f, 35f), Center, 0f);
                break;
            case "ClimbingShot":
                if (eulogiaClimbingKb is { } ckb && !WindImmune(viewer, ckb.Activation))
                {
                    var origins = EulogiaVisible(viewer, Definition.Rules.First(r => r.Component == "AsAboveSoBelow"))
                        .Select(a => a.Cast.Origin).ToArray();
                    yield return new("a34eulogia/climbingkb", rule.Component, ckb.Activation,
                        new ThaleiaCircleKnockbackTemplate(Center, ckb.Origin, 20f, 29f, 35f, Aoes: origins, AoeRadius: 6f),
                        Center, 0f);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> EulogiaDamage(BozjaRule rule)
    {
        yield break;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> EulogiaMovements(BozjaActor viewer, BozjaRule rule)
    {
        var pos = viewer.Actor.Position;
        if (rule.Component == "Hydrostasis")
        {
            foreach (var (origin, act) in eulogiaHydro)
            {
                if (WindImmune(viewer, act))
                    continue;
                if (TryKnockbackAway(pos, origin, 28f, out var to))
                {
                    yield return (pos, to);
                    pos = to;
                }
            }
        }
        else if (rule.Component == "ByregotStrikeKnockback" && eulogiaByregotKb is { } bkb && !WindImmune(viewer, bkb.Activation))
        {
            if (TryKnockbackAway(pos, bkb.Origin, 20f, out var to))
                yield return (pos, to);
        }
        else if (rule.Component == "ClimbingShot" && eulogiaClimbingKb is { } ckb && !WindImmune(viewer, ckb.Activation))
        {
            if (TryKnockbackAway(pos, ckb.Origin, 20f, out var to))
                yield return (pos, to);
        }
    }
}
