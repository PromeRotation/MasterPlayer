using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate Ftb4SquareShape = new RectangleTemplate(20f, 20f);
    private static readonly GeometryTemplate Ftb4SmallSquareShape = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate Ftb4CritDonut = new DonutTemplate(10f, 32f);
    private static readonly GeometryTemplate Ftb4CritCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Ftb4StaffRect = RayRectangleTemplate.Symmetric(4f, 40f);
    private static readonly GeometryTemplate Ftb4ReactionRect = RayRectangleTemplate.Symmetric(6f, 55f);
    private static readonly GeometryTemplate Ftb4HolyStackCircle = new CircleTemplate(6f);

    // UnsealedAura
    private DateTime ftb4UnsealedAuraAct;
    internal int ftb4UnsealedAuraCasts;

    // Unseal
    private bool? ftb4UnsealClose;
    private DateTime ftb4UnsealAct;
    internal int ftb4UnsealCasts;
    private readonly List<BozjaActor> ftb4UnsealTargets = [];

    // AssassinsDagger
    private readonly List<(BozjaActor Source, RayRectangleTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, bool Danger)> ftb4DaggerAoes = [];
    internal int ftb4DaggerCasts;

    // CriticalAxeLanceBlow
    private readonly List<(BozjaActor Source, GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> ftb4CritAoes = [];
    internal int ftb4CritCasts;

    // ForkedFury
    private bool ftb4FuryActive;
    private DateTime ftb4FuryAct;
    internal int ftb4FuryCasts;
    private readonly List<BozjaActor> ftb4FuryTargets = [];

    // AuraBurstHoly / AuraBurstHolyRaidwide / ArcaneRecoil / ArcaneReaction
    private bool? ftb4ConduitIsHoly;
    internal DateTime ftb4ConduitRaidwideAct;
    internal int ftb4ConduitRaidwideCasts;
    private readonly List<BozjaActor> ftb4RecoilConduits = [];
    private readonly List<BozjaActor> ftb4RecoilTargets = [];
    internal int ftb4RecoilCasts;
    private BozjaActor? ftb4UniversalConduit;
    private readonly List<EwExBait> ftb4ReactionBaits = [];

    // SagesStaff
    internal readonly FtbLineStackState ftb4StaffState = new(0u, 41567u, 11.4d, 40f, 2f, 2, 4, 1);
    internal int ftb4StaffCasts;

    // RuneAxe
    private int ftb4RuneNumStatuses;
    internal readonly List<(int Order, BozjaActor Actor, DateTime ExpireAt)> ftb4RuneBig = [];
    internal readonly List<(int Order, BozjaActor Actor, DateTime ExpireAt)> ftb4RuneSmall = [];
    internal int ftb4RuneCurrentOrder;
    internal ulong ftb4RuneIsTargetAny;
    internal ulong ftb4RuneIsTargetSmall;
    internal int ftb4RuneCasts;
    private bool ftb4RunePrepare;
    private DateTime ftb4RunePrepareAct;
    private readonly List<(GeometryTemplate Shape, DateTime Activation)>[] ftb4RuneHintsForStatus = [[], [], [], []];
    private readonly List<(GeometryTemplate Shape, DateTime Activation)>[] ftb4RuneHintsNoStatus = [[], []];
    internal bool ftb4RuneShow = true;
    internal bool ftb4RuneSmallShow = true;

    // HolyLance / HolyIV / HolyIVHints
    internal bool ftb4HolyLanceShow;
    private DateTime ftb4HolyPrepareAct;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> ftb4HolyLanceAoes = [];
    internal readonly List<(int Order, BozjaActor Actor, DateTime ExpireAt, int SquareIndex)> ftb4HolyIvStatus = [];
    private readonly List<EwExStackEntry> ftb4HolyIvStacks = [];
    internal int ftb4HolyIvNumCasts;
    private int ftb4HolyIvNumTargets;
    private ulong ftb4HolyIvCurrentTargets;
    internal readonly int[] ftb4HolyIvInitialPositions = new int[8];

    private void ClearFtb4()
    {
        ftb4UnsealedAuraAct = default;
        ftb4UnsealedAuraCasts = 0;
        ftb4UnsealClose = null;
        ftb4UnsealAct = default;
        ftb4UnsealCasts = 0;
        ftb4UnsealTargets.Clear();
        ftb4DaggerAoes.Clear();
        ftb4DaggerCasts = 0;
        ftb4CritAoes.Clear();
        ftb4CritCasts = 0;
        ftb4FuryActive = false;
        ftb4FuryAct = default;
        ftb4FuryCasts = 0;
        ftb4FuryTargets.Clear();
        ftb4ConduitIsHoly = null;
        ftb4ConduitRaidwideAct = default;
        ftb4ConduitRaidwideCasts = 0;
        ftb4RecoilConduits.Clear();
        ftb4RecoilTargets.Clear();
        ftb4RecoilCasts = 0;
        ftb4UniversalConduit = null;
        ftb4ReactionBaits.Clear();
        ftb4StaffState.Clear();
        ftb4StaffCasts = 0;
        ftb4RuneNumStatuses = 0;
        ftb4RuneBig.Clear();
        ftb4RuneSmall.Clear();
        ftb4RuneCurrentOrder = 0;
        ftb4RuneIsTargetAny = 0;
        ftb4RuneIsTargetSmall = 0;
        ftb4RuneCasts = 0;
        ftb4RunePrepare = false;
        ftb4RunePrepareAct = default;
        foreach (var list in ftb4RuneHintsForStatus) list.Clear();
        foreach (var list in ftb4RuneHintsNoStatus) list.Clear();
        ftb4RuneShow = true;
        ftb4RuneSmallShow = true;
        ftb4HolyLanceShow = false;
        ftb4HolyPrepareAct = default;
        ftb4HolyLanceAoes.Clear();
        ftb4HolyIvStatus.Clear();
        ftb4HolyIvStacks.Clear();
        ftb4HolyIvNumCasts = 0;
        ftb4HolyIvNumTargets = 0;
        ftb4HolyIvCurrentTargets = 0;
        Array.Clear(ftb4HolyIvInitialPositions);
    }

    private void ClearFtb4Rule(string name)
    {
        switch (name)
        {
            case "UnsealedAura":
                ftb4UnsealedAuraAct = default;
                ftb4UnsealedAuraCasts = 0;
                break;
            case "Unseal":
                ftb4UnsealClose = null;
                ftb4UnsealAct = default;
                ftb4UnsealCasts = 0;
                ftb4UnsealTargets.Clear();
                break;
            case "AssassinsDagger":
                ftb4DaggerAoes.Clear();
                ftb4DaggerCasts = 0;
                break;
            case "CriticalAxeLanceBlow":
                ftb4CritAoes.Clear();
                ftb4CritCasts = 0;
                break;
            case "ForkedFury":
                ftb4FuryActive = false;
                ftb4FuryAct = default;
                ftb4FuryCasts = 0;
                ftb4FuryTargets.Clear();
                break;
            case "AuraBurstHoly":
                ftb4ConduitIsHoly = null;
                break;
            case "AuraBurstHolyRaidwide":
                ftb4ConduitRaidwideAct = default;
                ftb4ConduitRaidwideCasts = 0;
                break;
            case "ArcaneRecoil":
                ftb4ConduitIsHoly = null;
                ftb4RecoilConduits.Clear();
                ftb4RecoilTargets.Clear();
                ftb4RecoilCasts = 0;
                break;
            case "ArcaneReaction":
                ftb4UniversalConduit = null;
                ftb4ReactionBaits.Clear();
                break;
            case "SagesStaff":
                ftb4StaffState.Clear();
                ftb4StaffCasts = 0;
                break;
            case "RuneAxeStatus":
                ftb4RuneNumStatuses = 0;
                ftb4RuneBig.Clear();
                ftb4RuneSmall.Clear();
                ftb4RuneCurrentOrder = 0;
                ftb4RuneIsTargetAny = 0;
                ftb4RuneIsTargetSmall = 0;
                ftb4RuneCasts = 0;
                break;
            case "RuneAxeAOEs":
                ftb4RunePrepare = false;
                ftb4RunePrepareAct = default;
                foreach (var list in ftb4RuneHintsForStatus) list.Clear();
                foreach (var list in ftb4RuneHintsNoStatus) list.Clear();
                ftb4RuneShow = true;
                break;
            case "RuneAxeSmallSpreadAOEs":
                ftb4RuneSmallShow = true;
                break;
            case "HolyLance":
                ftb4HolyLanceShow = false;
                ftb4HolyPrepareAct = default;
                ftb4HolyLanceAoes.Clear();
                break;
            case "HolyIV":
                ftb4HolyIvStatus.Clear();
                ftb4HolyIvStacks.Clear();
                ftb4HolyIvNumCasts = 0;
                ftb4HolyIvNumTargets = 0;
                ftb4HolyIvCurrentTargets = 0;
                Array.Clear(ftb4HolyIvInitialPositions);
                break;
        }
    }

    private static bool Ftb4InSquare(Vector3 pos, int squareIdx)
        => SbExRectCheck(pos, ForkedBloodCatalog.Ftb4SquarePositions[squareIdx],
            ForkedBloodCatalog.Ftb4SquareDirs[squareIdx].X, ForkedBloodCatalog.Ftb4SquareDirs[squareIdx].Y,
            10f, 10f, 10f);

    private static int Ftb4SquareIndex(Vector3 pos)
    {
        for (var i = 0; i < 3; ++i)
            if (Ftb4InSquare(pos, i))
                return i;
        return -1;
    }

    private List<BozjaActor> Ftb4LivingPlayers()
    {
        var list = new List<BozjaActor>(48);
        foreach (var a in Actors.Values)
            if (!a.Destroyed && a.Actor.Oid == 0u && !a.Actor.Dead)
                list.Add(a);
        return list;
    }

    private void ReplayFtb4Rule(BozjaRule rule)
    {
        if (rule.Component == "ArcaneReaction")
            ftb4UniversalConduit ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x46F9u);
        if (rule.Component == "ArcaneRecoil" && ftb4ConduitIsHoly is bool holy)
        {
            var targetOid = holy ? 0x46EBu : 0x46ECu;
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == targetOid && !ftb4RecoilConduits.Contains(a))
                    ftb4RecoilConduits.Add(a);
        }
    }

    private void Ftb4ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x46F9u && FbHas("ArcaneReaction"))
            ftb4UniversalConduit = actor;
        if (FbHas("ArcaneRecoil") && ftb4ConduitIsHoly is bool holy)
        {
            var targetOid = holy ? 0x46EBu : 0x46ECu;
            if (actor.Actor.Oid == targetOid && !ftb4RecoilConduits.Contains(actor))
                ftb4RecoilConduits.Add(actor);
        }
        if (FbHas("HolyLance") && actor.Actor.Oid == 0x46E4u)
        {
            var count = ftb4HolyLanceAoes.Count;
            var act = count == 0 ? Now.AddSeconds(13d) : ftb4HolyLanceAoes[0].Activation.AddSeconds(2d * count);
            var idx = Ftb4SquareIndex(actor.Actor.Position);
            if (idx >= 0)
                ftb4HolyLanceAoes.Add((Ftb4SquareShape, SbExQuantized(ForkedBloodCatalog.Ftb4SquarePositions[idx]),
                    ForkedBloodCatalog.Ftb4SquareAnglesRad[idx], act));
            else
                ftb4HolyLanceAoes.Add((ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f, act));
        }
    }

    private void Ftb4ActorDestroyed(BozjaActor actor)
    {
        if (ReferenceEquals(ftb4UniversalConduit, actor))
        {
            ftb4UniversalConduit = null;
            ftb4ReactionBaits.Clear();
        }
        ftb4RecoilConduits.Remove(actor);
    }

    private void Ftb4PlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (FbHas("SagesStaff") && id == 0x11D4 && actor.Actor.Oid == 0x46E5u)
            ftb4StaffState.Baits.Add((new(actor, actor, Ftb4StaffRect, Now.AddSeconds(11.4d)), 1));
    }

    private void UpdateFtb4()
    {
        var needPlayers = (FbHas("Unseal") && ftb4UnsealClose != null)
            || (FbHas("ForkedFury") && ftb4FuryActive)
            || (FbHas("ArcaneReaction") && ftb4UniversalConduit != null)
            || (FbHas("ArcaneRecoil") && ftb4ConduitIsHoly != null)
            || (FbHas("SagesStaff") && ftb4StaffState.Baits.Count != 0);
        if (!needPlayers || Primary == null)
            return;

        var players = Ftb4LivingPlayers();
        var primaryPos = Primary.Actor.Position;

        if (FbHas("Unseal") && ftb4UnsealClose is bool close)
        {
            ftb4UnsealTargets.Clear();
            List<BozjaActor>[] squareActors = [[], [], []];
            for (var i = 0; i < players.Count; ++i)
            {
                var p = players[i];
                var sq = Ftb4SquareIndex(p.Actor.Position);
                if (sq >= 0) squareActors[sq].Add(p);
            }
            for (var i = 0; i < 3; ++i)
            {
                var square = squareActors[i];
                var countS = square.Count;
                var distances = new (BozjaActor Actor, float DistSq)[countS];
                for (var j = 0; j < countS; ++j)
                    distances[j] = (square[j], DistanceSquared(square[j].Actor.Position, primaryPos));
                var countTargets = Math.Min(2, countS);
                for (var j = 0; j < countTargets; ++j)
                {
                    var selIdx = j;
                    for (var k = j + 1; k < countS; ++k)
                    {
                        var isBetter = close ? distances[k].DistSq < distances[selIdx].DistSq : distances[k].DistSq > distances[selIdx].DistSq;
                        if (isBetter) selIdx = k;
                    }
                    if (selIdx != j) (distances[selIdx], distances[j]) = (distances[j], distances[selIdx]);
                    ftb4UnsealTargets.Add(distances[j].Actor);
                }
            }
        }

        if (FbHas("ForkedFury") && ftb4FuryActive)
        {
            ftb4FuryTargets.Clear();
            List<BozjaActor>[] squareActors = [[], [], []];
            for (var i = 0; i < players.Count; ++i)
            {
                var p = players[i];
                var sq = Ftb4SquareIndex(p.Actor.Position);
                if (sq >= 0) squareActors[sq].Add(p);
            }
            for (var i = 0; i < 3; ++i)
            {
                var square = squareActors[i];
                var countS = square.Count;
                if (countS == 0) continue;
                int minIdx = 0, maxIdx = 0;
                float minDist = DistanceSquared(square[0].Actor.Position, primaryPos), maxDist = minDist;
                for (var j = 1; j < countS; ++j)
                {
                    var d = DistanceSquared(square[j].Actor.Position, primaryPos);
                    if (d < minDist) { minDist = d; minIdx = j; }
                    if (d > maxDist) { maxDist = d; maxIdx = j; }
                }
                ftb4FuryTargets.Add(square[minIdx]);
                if (maxIdx != minIdx) ftb4FuryTargets.Add(square[maxIdx]);
            }
        }

        if (FbHas("ArcaneReaction") && ftb4UniversalConduit != null)
        {
            ftb4ReactionBaits.Clear();
            BozjaActor? closest = null;
            var minDistSq = float.MaxValue;
            var pos = ftb4UniversalConduit.Actor.Position;
            for (var i = 0; i < players.Count; ++i)
            {
                var d = DistanceSquared(players[i].Actor.Position, pos);
                if (d < minDistSq) { minDistSq = d; closest = players[i]; }
            }
            if (closest != null)
                ftb4ReactionBaits.Add(new(ftb4UniversalConduit, closest, Ftb4ReactionRect, default));
        }

        if (FbHas("ArcaneRecoil") && ftb4ConduitIsHoly != null)
        {
            ftb4RecoilTargets.Clear();
            for (var i = 0; i < ftb4RecoilConduits.Count; ++i)
            {
                var pos = ftb4RecoilConduits[i].Actor.Position;
                var distances = new (BozjaActor Actor, float DistSq)[players.Count];
                for (var j = 0; j < players.Count; ++j)
                    distances[j] = (players[j], DistanceSquared(players[j].Actor.Position, pos));
                var countTargets = Math.Min(2, players.Count);
                for (var j = 0; j < countTargets; ++j)
                {
                    var selIdx = j;
                    for (var k = j + 1; k < players.Count; ++k)
                        if (distances[k].DistSq < distances[selIdx].DistSq)
                            selIdx = k;
                    if (selIdx != j) (distances[selIdx], distances[j]) = (distances[j], distances[selIdx]);
                    ftb4RecoilTargets.Add(distances[j].Actor);
                }
            }
        }

        if (FbHas("SagesStaff") && ftb4StaffState.Baits.Count != 0)
        {
            for (var i = 0; i < ftb4StaffState.Baits.Count; ++i)
            {
                var (b, rem) = ftb4StaffState.Baits[i];
                BozjaActor? closest = null;
                var minDistSq = float.MaxValue;
                var staffPos = b.Source.Actor.Position;
                for (var j = 0; j < players.Count; ++j)
                {
                    var d = DistanceSquared(players[j].Actor.Position, staffPos);
                    if (d < minDistSq) { minDistSq = d; closest = players[j]; }
                }
                if (closest != null)
                    ftb4StaffState.Baits[i] = (b with { Target = closest }, rem);
            }
        }
    }

    private void Ftb4Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Watch(string name) => FbHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (Watch("RuneAxeStatus"))
        {
            if (gain && status.Id is 4337u or 4336u)
            {
                var expire = status.ExpiresAt;
                var order = (expire - Now).TotalSeconds switch
                {
                    < 10d => 0,
                    < 15d => 1,
                    _ => 2
                };
                var list = status.Id == 4337u ? ftb4RuneBig : ftb4RuneSmall;
                list.Add((order, actor, expire));
                ++ftb4RuneNumStatuses;
                var slot = SbExSlot(actor);
                if (slot is >= 0 and < 64)
                {
                    ftb4RuneIsTargetAny |= 1UL << slot;
                    if (status.Id == 4336u)
                        ftb4RuneIsTargetSmall |= 1UL << slot;
                }
            }
            else if (!gain && status.Id is 4337u or 4336u)
            {
                var list = status.Id == 4337u ? ftb4RuneBig : ftb4RuneSmall;
                for (var i = 0; i < list.Count; ++i)
                {
                    if (ReferenceEquals(list[i].Actor, actor))
                    {
                        list.RemoveAt(i);
                        var slot = SbExSlot(actor);
                        if (slot is >= 0 and < 64)
                        {
                            ftb4RuneIsTargetAny &= ~(1UL << slot);
                            if (status.Id == 4336u)
                                ftb4RuneIsTargetSmall &= ~(1UL << slot);
                        }
                        break;
                    }
                }
            }
        }
        if (Watch("RuneAxeAOEs") && gain && status.Id is 4337u or 4336u)
        {
            ftb4RunePrepare = false;
            ftb4RunePrepareAct = default;
        }
        if (Watch("HolyLance") && gain && status.Id == 4338u)
            ftb4HolyPrepareAct = default;
        if (Watch("HolyIV") && status.Id == 4338u)
        {
            if (gain)
            {
                var expire = status.ExpiresAt;
                var order = (expire - Now).TotalSeconds switch
                {
                    < 20d => 0,
                    < 30d => 1,
                    _ => 2
                };
                var id = actor.Actor.Id;
                for (var i = 0; i < ftb4HolyIvStatus.Count; ++i)
                {
                    if (ftb4HolyIvStatus[i].Actor.Actor.Id == id)
                    {
                        ftb4HolyIvStatus[i] = ftb4HolyIvStatus[i] with { Actor = actor };
                        for (var j = 0; j < ftb4HolyIvStacks.Count; ++j)
                        {
                            if (ftb4HolyIvStacks[j].Target.Actor.Id == id)
                            {
                                ftb4HolyIvStacks[j] = ftb4HolyIvStacks[j] with { Target = actor };
                                return;
                            }
                        }
                        return;
                    }
                }
                var sq = Ftb4SquareIndex(actor.Actor.Position);
                ++ftb4HolyIvNumTargets;
                ftb4HolyIvStatus.Add((order, actor, expire, sq));
                Array.Fill(ftb4HolyIvInitialPositions, -1);
                var lastSquare = -1;
                foreach (var (ps, p) in SbExLivingParty())
                {
                    if (ps < 0 || ps >= 8) continue;
                    var pSq = Ftb4SquareIndex(p.Actor.Position);
                    if (pSq >= 0)
                        ftb4HolyIvInitialPositions[ps] = lastSquare = pSq;
                }
                for (var i = 0; i < 8; ++i)
                    if (ftb4HolyIvInitialPositions[i] == -1)
                        ftb4HolyIvInitialPositions[i] = lastSquare;
            }
            else if (actor.Actor.Dead)
            {
                var id = actor.Actor.Id;
                for (var i = 0; i < ftb4HolyIvStatus.Count; ++i)
                {
                    if (ftb4HolyIvStatus[i].Actor.Actor.Id == id)
                    {
                        ftb4HolyIvStatus.RemoveAt(i);
                        return;
                    }
                }
            }
        }
    }

    private bool StartFtb4(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "UnsealedAura" when spell.ActionId == 39911u:
                ftb4UnsealedAuraAct = FbCastFinish(actor);
                return true;
            case "Unseal" when spell.ActionId is 41538u or 41537u:
                ftb4UnsealClose = spell.ActionId == 41537u;
                ftb4UnsealAct = FbCastFinish(actor, 8d);
                return true;
            case "AssassinsDagger" when spell.ActionId == 41569u:
                var dir = spell.Location - actor.Actor.Position;
                var len = MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z);
                var shape = RayRectangleTemplate.Symmetric(6f, len);
                var angle = SbExAngleFromDirection(dir.X, dir.Z);
                var origin = SbExQuantized(actor.Actor.Position);
                var act = FbCastFinish(actor);
                for (var i = 0; i < 6; ++i)
                    ftb4DaggerAoes.Add((actor, shape, origin, angle + i * (-50f * MathConstants.DegToRad), act.AddSeconds(i * 3.9d), false));
                if (ftb4DaggerAoes.Count == 18)
                    Ftb4QuickSortDaggers(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ftb4DaggerAoes));
                return true;
            case "CriticalAxeLanceBlow" when spell.ActionId is 41547u or 41543u:
                var critAct = FbCastFinish(actor, 1.2d);
                if (spell.ActionId == 41547u)
                {
                    for (var i = 0; i < 3; ++i)
                        ftb4CritAoes.Add((actor, Ftb4SquareShape, ForkedBloodCatalog.Ftb4SquarePositions[i], ForkedBloodCatalog.Ftb4SquareAnglesRad[i], critAct));
                    ftb4CritAoes.Add((actor, Ftb4CritDonut, spell.Location, 0f, critAct));
                }
                else
                {
                    ftb4CritAoes.Add((actor, ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f, critAct));
                    ftb4CritAoes.Add((actor, Ftb4CritCircle, spell.Location, 0f, critAct));
                }
                return true;
            case "ForkedFury" when spell.ActionId == 41573u:
                ftb4FuryAct = FbCastFinish(actor, 0.6d);
                ftb4FuryActive = true;
                return true;
            case "AuraBurstHoly" when spell.ActionId is 41563u or 41562u:
                ftb4ConduitIsHoly = spell.ActionId == 41563u;
                return true;
            case "AuraBurstHolyRaidwide" when spell.ActionId is 41563u or 41562u:
                ftb4ConduitRaidwideAct = FbCastFinish(actor, 1d);
                return true;
            case "ArcaneRecoil" when spell.ActionId is 41563u or 41562u:
                var isHoly = spell.ActionId == 41563u;
                ftb4ConduitIsHoly = isHoly;
                var targetOid = isHoly ? 0x46EBu : 0x46ECu;
                ftb4RecoilConduits.Clear();
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == targetOid)
                        ftb4RecoilConduits.Add(a);
                return true;
            case "RuneAxeAOEs" when spell.ActionId == 41551u:
                ftb4RunePrepare = true;
                ftb4RunePrepareAct = FbCastFinish(actor);
                var runeAct1 = ftb4RunePrepareAct.AddSeconds(10.2d);
                var runeAct2 = ftb4RunePrepareAct.AddSeconds(14.2d);
                var runeAct3 = ftb4RunePrepareAct.AddSeconds(22.2d);
                ftb4RuneHintsForStatus[0].Add((ForkedBloodCatalog.Ftb4BigSpreadHint, runeAct1));
                ftb4RuneHintsForStatus[2].Add((ForkedBloodCatalog.Ftb4BigSpreadHint, runeAct3));
                ftb4RuneHintsNoStatus[0].Add((ForkedBloodCatalog.Ftb4CircleMinusSquares, runeAct1));
                ftb4RuneHintsNoStatus[1].Add((ForkedBloodCatalog.Ftb4CircleMinusSquares, runeAct3));
                ftb4RuneHintsForStatus[1].Add((ForkedBloodCatalog.Ftb4CircleMinusSquaresSpread, runeAct2));
                ftb4RuneHintsForStatus[3].Add((ForkedBloodCatalog.Ftb4CircleMinusSquaresSpread, runeAct3));
                return true;
            case "HolyLance" when spell.ActionId == 41551u:
                ftb4HolyPrepareAct = FbCastFinish(actor);
                return true;
        }
        return true;
    }

    private bool FinishFtb4(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "UnsealedAura" when spell.ActionId == 39911u:
                ++ftb4UnsealedAuraCasts;
                ftb4UnsealedAuraAct = default;
                return true;
            case "Unseal" when ftb4UnsealClose == null && spell.ActionId == 41574u:
                ftb4UnsealClose = Primary?.Statuses.Any(s => s != null && s.Id == 4339u && s.Param == 0x353u) == true;
                ftb4UnsealAct = FbCastFinish(actor, 6.2d);
                return true;
            case "ForkedFury" when spell.ActionId == 41574u:
                ++ftb4FuryCasts;
                return true;
        }
        return true;
    }

    private void Ftb4Effect(BozjaActor caster, uint action)
    {
        if (FbHas("Unseal") && action is 41542u or 41540u)
            ++ftb4UnsealCasts;
        if (FbHas("AssassinsDagger") && action is 41569u or 41570u or 41571u && ++ftb4DaggerCasts % 6 == 0 && ftb4DaggerAoes.Count > 0)
            ftb4DaggerAoes.RemoveRange(0, Math.Min(3, ftb4DaggerAoes.Count));
        if (FbHas("CriticalAxeLanceBlow") && action is 41550u or 41549u or 41545u or 41544u)
            ++ftb4CritCasts;
        if (FbHas("AuraBurstHolyRaidwide") && action is 39909u or 39910u)
        {
            ++ftb4ConduitRaidwideCasts;
            ftb4ConduitRaidwideAct = default;
        }
        if (FbHas("ArcaneRecoil") && action == 41564u)
        {
            ++ftb4RecoilCasts;
            for (var i = 0; i < ftb4RecoilConduits.Count; ++i)
            {
                if (SbExInCircle(ftb4RecoilConduits[i].Actor.Position, caster.Actor.Position, 1f))
                {
                    ftb4RecoilConduits.RemoveAt(i);
                    break;
                }
            }
        }
        if (FbHas("ArcaneReaction") && action == 41565u)
        {
            ftb4UniversalConduit = null;
            ftb4ReactionBaits.Clear();
        }
        if (FbHas("SagesStaff") && action == 41567u)
            ++ftb4StaffCasts;
        if (FbHas("RuneAxeStatus") && action is 41553u or 41552u)
        {
            var curOrder = 3;
            for (var i = 0; i < ftb4RuneSmall.Count; ++i)
                if (curOrder > ftb4RuneSmall[i].Order)
                    curOrder = ftb4RuneSmall[i].Order;
            for (var i = 0; i < ftb4RuneBig.Count; ++i)
                if (curOrder > ftb4RuneBig[i].Order)
                    curOrder = ftb4RuneBig[i].Order;
            ++ftb4RuneCasts;
            ftb4RuneCurrentOrder = curOrder;
        }
        if (FbHas("HolyLance") && action == 41558u && ftb4HolyLanceAoes.Count > 0)
            ftb4HolyLanceAoes.RemoveAt(0);
        if (FbHas("HolyIV"))
        {
            if (action == 41559u)
            {
                ftb4HolyIvStacks.Clear();
                ftb4HolyIvCurrentTargets = 0;
            }
            else if (action == 41558u)
            {
                ++ftb4HolyIvNumCasts;
                var order = ftb4HolyIvNumCasts switch { 1 => 0, 5 => 1, 9 => 2, _ => -1 };
                if (order >= 0)
                {
                    for (var i = 0; i < ftb4HolyIvStatus.Count; ++i)
                    {
                        var p = ftb4HolyIvStatus[i];
                        if (p.Order == order)
                        {
                            ftb4HolyIvStacks.Add(new(p.Actor, 6f, p.ExpireAt, 16, 16, 0));
                            var ps = SbExSlot(p.Actor);
                            if (ps is >= 0 and < 64) ftb4HolyIvCurrentTargets |= 1UL << ps;
                        }
                    }
                }
            }
        }
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> Ftb4RuneAxeVisibleAoes(BozjaActor viewer)
    {
        if (!ftb4RuneShow) yield break;
        if (ftb4RunePrepare)
        {
            yield return (ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f, ftb4RunePrepareAct);
            yield break;
        }
        var slot = SbExSlot(viewer);
        var isTarget = slot is >= 0 and < 64 && (ftb4RuneIsTargetAny & (1UL << slot)) != 0;
        if (isTarget)
        {
            var playerOrder = 3;
            var isSmall = (ftb4RuneIsTargetSmall & (1UL << slot)) != 0;
            var list = isSmall ? ftb4RuneSmall : ftb4RuneBig;
            for (var i = 0; i < list.Count; ++i)
                if (ReferenceEquals(list[i].Actor, viewer)) { playerOrder = list[i].Order; break; }
            if (ftb4RuneCurrentOrder == playerOrder)
                foreach (var (shape, act) in ftb4RuneHintsForStatus[playerOrder == 2 && isSmall ? 3 : playerOrder])
                    yield return (shape, Center, 0f, act);
        }
        else if (ftb4RuneCurrentOrder is 0 or 2)
        {
            foreach (var (shape, act) in ftb4RuneHintsNoStatus[ftb4RuneCurrentOrder == 0 ? 0 : 1])
                yield return (shape, Center, 0f, act);
        }
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> Ftb4RuneSmallVisibleAoes(BozjaActor viewer)
    {
        if (!ftb4RuneSmallShow) yield break;
        var slot = SbExSlot(viewer);
        var isSmall = slot is >= 0 and < 64 && (ftb4RuneIsTargetSmall & (1UL << slot)) != 0;
        if (isSmall)
        {
            var playerOrder = 3;
            for (var i = 0; i < ftb4RuneSmall.Count; ++i)
                if (ReferenceEquals(ftb4RuneSmall[i].Actor, viewer)) { playerOrder = ftb4RuneSmall[i].Order; break; }
            if (ftb4RuneCurrentOrder != playerOrder) yield break;
            for (var i = 0; i < ftb4RuneSmall.Count; ++i)
            {
                var s = ftb4RuneSmall[i];
                if (s.Order != playerOrder || ReferenceEquals(s.Actor, viewer)) continue;
                var sq = Ftb4SquareIndex(s.Actor.Actor.Position);
                if (sq >= 0) yield return (Ftb4SmallSquareShape, ForkedBloodCatalog.Ftb4SquarePositions[sq], ForkedBloodCatalog.Ftb4SquareAnglesRad[sq], s.ExpireAt);
            }
        }
        else
        {
            for (var i = 0; i < ftb4RuneSmall.Count; ++i)
            {
                var s = ftb4RuneSmall[i];
                if (s.Order != ftb4RuneCurrentOrder) continue;
                var sq = Ftb4SquareIndex(s.Actor.Actor.Position);
                if (sq >= 0) yield return (Ftb4SquareShape, ForkedBloodCatalog.Ftb4SquarePositions[sq], ForkedBloodCatalog.Ftb4SquareAnglesRad[sq], s.ExpireAt);
            }
        }
    }

    private (GeometryTemplate Shape, DateTime Activation)? Ftb4HolyIvHintShape(BozjaActor viewer)
    {
        if (ftb4HolyIvStacks.Count == 0) return null;
        var slot = SbExSlot(viewer);
        if (slot < 0 || slot >= ftb4HolyIvInitialPositions.Length) return null;
        var index = ftb4HolyIvInitialPositions[slot];
        if ((uint)index >= 3u) return null;
        for (var i = 0; i < ftb4HolyIvStatus.Count; ++i)
        {
            var s = ftb4HolyIvStatus[i];
            if (s.SquareIndex == index)
            {
                var casts = ftb4HolyIvNumCasts;
                var isOutside = (index == 1 && casts < 3) || (index == 0 && casts is > 3 and < 7) || (index == 2 && casts is > 7 and < 11);
                return (isOutside ? ForkedBloodCatalog.Ftb4StackOutsideSquare[index] : ForkedBloodCatalog.Ftb4StackInsideSquare[index],
                    ftb4HolyIvStacks[0].Activation);
            }
        }
        return null;
    }

    private IEnumerable<BozjaAoe> Ftb4Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Unseal" when ftb4UnsealClose != null:
                yield return new(SbExMakeCast(rule, Primary!, ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f, ftb4UnsealAct), false);
                break;
            case "AssassinsDagger" when ftb4DaggerAoes.Count != 0:
                var max = Math.Min(6, ftb4DaggerAoes.Count);
                if (ftb4DaggerAoes.Count > 3)
                    for (var i = 0; i < 3; ++i)
                        ftb4DaggerAoes[i] = ftb4DaggerAoes[i] with { Danger = true };
                for (var i = 0; i < max; ++i)
                {
                    var d = ftb4DaggerAoes[i];
                    yield return new(SbExMakeCast(rule, d.Source, d.Shape, d.Origin, d.Rotation, d.Activation), d.Danger);
                }
                break;
            case "CriticalAxeLanceBlow":
                foreach (var c in ftb4CritAoes)
                    yield return new(SbExMakeCast(rule, c.Source, c.Shape, c.Origin, c.Rotation, c.Activation), false);
                break;
            case "ForkedFury" when ftb4FuryActive:
                yield return new(SbExMakeCast(rule, Primary!, ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f, ftb4FuryAct), false);
                break;
            case "ArcaneReaction":
                foreach (var a in EwExBaitVisible(viewer, rule, ftb4ReactionBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "SagesStaff":
                foreach (var a in FtbLineStackVisible(viewer, rule, ftb4StaffState))
                    yield return a;
                break;
            case "RuneAxeAOEs":
                foreach (var (shape, origin, rot, act) in Ftb4RuneAxeVisibleAoes(viewer))
                    yield return new(SbExMakeCast(rule, Primary!, shape, origin, rot, act), false);
                break;
            case "RuneAxeSmallSpreadAOEs":
                foreach (var (shape, origin, rot, act) in Ftb4RuneSmallVisibleAoes(viewer))
                    yield return new(SbExMakeCast(rule, Primary!, shape, origin, rot, act), false);
                break;
            case "HolyLance" when ftb4HolyLanceShow:
                if (ftb4HolyPrepareAct != default)
                    yield return new(SbExMakeCast(rule, Primary!, ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f, ftb4HolyPrepareAct), false);
                else if (ftb4HolyLanceAoes.Count != 0)
                {
                    var a = ftb4HolyLanceAoes[0];
                    yield return new(SbExMakeCast(rule, Primary!, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                }
                break;
            case "HolyIVHints":
                if (Ftb4HolyIvHintShape(viewer) is { } hint)
                    yield return new(SbExMakeCast(rule, Primary!, hint.Shape, Center, 0f, hint.Activation), false);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ftb4ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArcaneReaction":
                foreach (var o in EwExBaitOutlines(viewer, rule, ftb4ReactionBaits, false, false))
                    yield return o;
                break;
            case "HolyIV":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ftb4HolyIvStacks, []))
                    yield return o;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Ftb4ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Unseal":
                foreach (var t in ftb4UnsealTargets) yield return (t, false, false);
                break;
            case "ForkedFury":
                foreach (var t in ftb4FuryTargets) yield return (t, false, false);
                break;
            case "ArcaneRecoil":
                foreach (var t in ftb4RecoilTargets) yield return (t, false, false);
                break;
            case "ArcaneReaction" when ftb4UniversalConduit != null && viewer.Statuses.Any(s => s?.Id == 4359u):
                yield return (ftb4UniversalConduit, true, null);
                break;
        }
    }

    private static void Ftb4QuickSortDaggers(
        Span<(BozjaActor Source, RayRectangleTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, bool Danger)> span)
    {
        Sort(span, 0, span.Length - 1);
        static void Sort(Span<(BozjaActor Source, RayRectangleTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, bool Danger)> s, int left, int right)
        {
            while (left < right)
            {
                var pivotAct = s[right].Activation;
                var store = left;
                for (var i = left; i < right; ++i)
                {
                    if (s[i].Activation.CompareTo(pivotAct) < 0)
                    {
                        if (store != i) (s[store], s[i]) = (s[i], s[store]);
                        ++store;
                    }
                }
                (s[store], s[right]) = (s[right], s[store]);
                if (store - left < right - store)
                {
                    Sort(s, left, store - 1);
                    left = store + 1;
                }
                else
                {
                    Sort(s, store + 1, right);
                    right = store - 1;
                }
            }
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Ftb4DrawEnemies()
    {
        if (Primary != null && !Primary.Destroyed)
            yield return (Primary, false, false);
        if (FbHas("AuraBurstHoly") && ftb4ConduitIsHoly != null)
        {
            foreach (var a in ftb4RecoilConduits)
                if (!a.Destroyed)
                    yield return (a, true, false);
        }
    }

    private int? Ftb4TargetPriority(ReplayActorState actor)
    {
        if (FbHas("AuraBurstHoly") && ftb4ConduitIsHoly is bool holy)
        {
            var targetOid = holy ? 0x46EBu : 0x46ECu;
            return actor.Oid == targetOid ? 1 : 0;
        }
        return null;
    }

    private IEnumerable<BozjaHint> Ftb4Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (viewer.Actor.Dead) yield break;
        switch (rule.Component)
        {
            case "Unseal" when ftb4UnsealClose is bool close:
                if (EwExTank(viewer))
                {
                    var sq = Ftb4SquareIndex(viewer.Actor.Position);
                    if (sq < 0) yield break;
                    var primaryPos = Primary!.Actor.Position;
                    var sqActors = new List<BozjaActor>();
                    foreach (var p in Ftb4LivingPlayers())
                        if (Ftb4InSquare(p.Actor.Position, sq))
                            sqActors.Add(p);
                    if (sqActors.Count < 2) yield break;
                    var distances = new (BozjaActor Actor, float DistSq)[sqActors.Count];
                    for (var i = 0; i < sqActors.Count; ++i)
                        distances[i] = (sqActors[i], DistanceSquared(sqActors[i].Actor.Position, primaryPos));
                    var countT = Math.Min(2, sqActors.Count);
                    var isTarget = false;
                    var anyNonTank = false;
                    for (var i = 0; i < countT; ++i)
                    {
                        var selIdx = i;
                        for (var j = i + 1; j < sqActors.Count; ++j)
                        {
                            var isBetter = close ? distances[j].DistSq < distances[selIdx].DistSq : distances[j].DistSq > distances[selIdx].DistSq;
                            if (isBetter) selIdx = j;
                        }
                        if (selIdx != i) (distances[selIdx], distances[i]) = (distances[i], distances[selIdx]);
                        var t = distances[i].Actor;
                        if (ReferenceEquals(t, viewer)) isTarget = true;
                        else if (!EwExTank(t)) anyNonTank = true;
                    }
                    yield return new(close ? "Bait close!" : "Bait far!", !isTarget && anyNonTank);
                }
                else if (ftb4UnsealTargets.Any(t => ReferenceEquals(t, viewer)))
                    yield return new(close ? "Stay away!" : "Go close!", true);
                break;

            case "ForkedFury" when ftb4FuryActive:
                if (EwExTank(viewer))
                {
                    var sq = Ftb4SquareIndex(viewer.Actor.Position);
                    if (sq < 0) yield break;
                    var primaryPos = Primary!.Actor.Position;
                    var sqActors = new List<BozjaActor>();
                    foreach (var p in Ftb4LivingPlayers())
                        if (Ftb4InSquare(p.Actor.Position, sq))
                            sqActors.Add(p);
                    if (sqActors.Count < 2) yield break;
                    int minIdx = 0, maxIdx = 0;
                    float minDist = DistanceSquared(sqActors[0].Actor.Position, primaryPos), maxDist = minDist;
                    for (var i = 1; i < sqActors.Count; ++i)
                    {
                        var d = DistanceSquared(sqActors[i].Actor.Position, primaryPos);
                        if (d < minDist) { minDist = d; minIdx = i; }
                        if (d > maxDist) { maxDist = d; maxIdx = i; }
                    }
                    var tClose = sqActors[minIdx];
                    var tFar = sqActors[maxIdx];
                    var isTarget = ReferenceEquals(tClose, viewer) || ReferenceEquals(tFar, viewer);
                    var nonTankClose = !EwExTank(tClose);
                    var nonTankFar = !EwExTank(tFar);
                    yield return new(nonTankClose ? "Bait close!" : nonTankFar ? "Bait far!" : "Bait tankbusters!", !isTarget && (nonTankClose || nonTankFar));
                }
                else if (ftb4FuryTargets.Any(t => ReferenceEquals(t, viewer)))
                    yield return new("Stay between tanks!", true);
                break;

            case "ArcaneRecoil" when ftb4RecoilTargets.Count != 0:
                if (EwExTank(viewer))
                {
                    var isTarget = false;
                    var anyNonTank = false;
                    for (var i = 0; i < ftb4RecoilTargets.Count; ++i)
                    {
                        var t = ftb4RecoilTargets[i];
                        if (ReferenceEquals(t, viewer)) isTarget = true;
                        else if (!EwExTank(t)) anyNonTank = true;
                    }
                    if (ftb4RecoilConduits.Count > 0)
                        yield return new($"Bait a {ftb4RecoilConduits[0].Actor.Name}", !isTarget && anyNonTank);
                }
                else if (ftb4RecoilTargets.Any(t => ReferenceEquals(t, viewer)))
                    yield return new("GTFO from conduit!", true);
                break;

            case "ArcaneReaction" when ftb4ReactionBaits.Count != 0:
                foreach (var h in EwExBaitHints(viewer, ftb4ReactionBaits, false, 0))
                    yield return h;
                var bait = ftb4ReactionBaits[0];
                var isBerserker = viewer.Statuses.Any(s => s?.Id == 4359u);
                if (!isBerserker && ReferenceEquals(bait.Target, viewer))
                    yield return new($"GTFO from {ftb4UniversalConduit!.Actor.Name}!", true);
                else if (isBerserker && !ReferenceEquals(bait.Target, viewer) && !bait.Target.Statuses.Any(s => s?.Id == 4359u))
                    yield return new($"Get closer to {ftb4UniversalConduit!.Actor.Name}!!", true);
                break;

            case "SagesStaff":
                foreach (var h in FtbLineStackHints(viewer, ftb4StaffState))
                    yield return h;
                break;

            case "HolyIV":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ftb4HolyIvStacks, []))
                    yield return h;
                break;
        }
    }

    private IEnumerable<string> Ftb4GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UnsealedAura" when ftb4UnsealedAuraAct != default:
                yield return "Raidwide";
                break;
            case "Unseal" when ftb4UnsealClose is bool close:
                yield return $"Targets two {(close ? "closest" : "farthest")} players per square!";
                break;
            case "ForkedFury" when ftb4FuryActive:
                yield return "Targets closest and farthest player per square!";
                break;
            case "AuraBurstHoly" when ftb4ConduitIsHoly != null:
                foreach (var a in ftb4RecoilConduits)
                    if (!a.Destroyed && a.Actor.Hp > 1u)
                    {
                        yield return $"Destroy the {a.Actor.Name}s, tanks infront!";
                        yield break;
                    }
                break;
            case "AuraBurstHolyRaidwide" when ftb4ConduitRaidwideAct != default && (ftb4ConduitRaidwideAct - Now).TotalSeconds < 6d:
                yield return "Raidwide";
                break;
            case "RuneAxeStatus" when ftb4RuneNumStatuses > 7:
                yield return "Too many targets, mechanic potentially unsolveable!";
                break;
            case "HolyIV" when ftb4HolyIvNumTargets > 9:
                yield return "Too many targets, mechanic potentially unsolveable!";
                break;
        }
    }

    private IEnumerable<BozjaZone> Ftb4Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Unseal" when ftb4UnsealClose != null:
                yield return new("ftb4/unseal", rule.Component, ftb4UnsealAct, ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f);
                break;
            case "AssassinsDagger" when ftb4DaggerAoes.Count != 0:
                var max = Math.Min(6, ftb4DaggerAoes.Count);
                for (var i = 0; i < max; ++i)
                {
                    var d = ftb4DaggerAoes[i];
                    yield return new($"ftb4/dagger/{i}", rule.Component, d.Activation, d.Shape, d.Origin, d.Rotation);
                }
                break;
            case "CriticalAxeLanceBlow":
                for (var i = 0; i < ftb4CritAoes.Count; ++i)
                {
                    var c = ftb4CritAoes[i];
                    yield return new($"ftb4/crit/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                }
                break;
            case "ForkedFury" when ftb4FuryActive:
                yield return new("ftb4/fury", rule.Component, ftb4FuryAct, ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f);
                break;
            case "ArcaneReaction":
                foreach (var z in EwExBaitNavigation(viewer, rule, ftb4ReactionBaits, false))
                    yield return z;
                break;
            case "SagesStaff":
                foreach (var z in FtbLineStackNavigation(viewer, rule, ftb4StaffState))
                    yield return z;
                break;
            case "RuneAxeAOEs":
                var raIdx = 0;
                foreach (var (shape, origin, rot, act) in Ftb4RuneAxeVisibleAoes(viewer))
                    yield return new($"ftb4/rune/{raIdx++}", rule.Component, act, shape, origin, rot);
                break;
            case "RuneAxeSmallSpreadAOEs":
                var rsIdx = 0;
                foreach (var (shape, origin, rot, act) in Ftb4RuneSmallVisibleAoes(viewer))
                    yield return new($"ftb4/runesmall/{rsIdx++}", rule.Component, act, shape, origin, rot);
                break;
            case "HolyLance" when ftb4HolyLanceShow:
                if (ftb4HolyPrepareAct != default)
                    yield return new("ftb4/holylance/prep", rule.Component, ftb4HolyPrepareAct, ForkedBloodCatalog.Ftb4CircleMinusSquares, Center, 0f);
                else if (ftb4HolyLanceAoes.Count != 0)
                {
                    var a = ftb4HolyLanceAoes[0];
                    yield return new("ftb4/holylance", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                break;
            case "HolyIV":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ftb4HolyIvStacks, []))
                    yield return z;
                break;
            case "HolyIVHints":
                if (Ftb4HolyIvHintShape(viewer) is { } hint)
                    yield return new("ftb4/holyivhint", rule.Component, hint.Activation, hint.Shape, Center, 0f);
                break;
        }
    }

    private static ulong Ftb4MaskFromActors(BozjaEncounter enc, List<BozjaActor> targets)
    {
        ulong mask = 0;
        for (var i = 0; i < targets.Count; ++i)
        {
            var slot = enc.SbExSlot(targets[i]);
            if (slot is >= 0 and < 64) mask |= 1UL << slot;
        }
        return mask;
    }

    private IEnumerable<BozjaDamage> Ftb4Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UnsealedAura" when ftb4UnsealedAuraAct != default:
                yield return new(PartyMask(_ => true), ftb4UnsealedAuraAct, "Raidwide");
                break;
            case "Unseal" when ftb4UnsealClose != null:
                yield return new(Ftb4MaskFromActors(this, ftb4UnsealTargets), ftb4UnsealAct, "Tankbuster");
                break;
            case "ForkedFury" when ftb4FuryActive:
                yield return new(Ftb4MaskFromActors(this, ftb4FuryTargets), ftb4FuryAct, "Tankbuster");
                break;
            case "AuraBurstHolyRaidwide" when ftb4ConduitRaidwideAct != default:
                yield return new(PartyMask(_ => true), ftb4ConduitRaidwideAct, "Raidwide");
                break;
            case "ArcaneRecoil" when ftb4ConduitIsHoly != null && ftb4RecoilTargets.Count != 0:
                yield return new(Ftb4MaskFromActors(this, ftb4RecoilTargets), default, "Tankbuster");
                break;
            case "ArcaneReaction":
                foreach (var d in EwExBaitDamage(ftb4ReactionBaits, false, null))
                    yield return d;
                break;
            case "SagesStaff":
                foreach (var d in FtbLineStackDamage(ftb4StaffState))
                    yield return d;
                break;
            case "HolyIV":
                foreach (var d in EwExUniformStackSpreadDamage(ftb4HolyIvStacks, []))
                    yield return d;
                break;
        }
    }
}
