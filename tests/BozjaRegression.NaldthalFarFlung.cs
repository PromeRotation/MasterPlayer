using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using NaldthalModule = BossMod.Endwalker.Alliance.A14Naldthal.A14Naldthal;
using static BossMod.BossComponent;

internal static partial class BozjaRegression
{
    private static void RunNaldthalFarFlung(Action<string, Action> run)
    {
        foreach (var visualFirst in new[] { false, true })
            run($"Naldthal source FarFlung pair order={visualFirst} exact raw distance roles damage live pose and clear",
                () => NaldthalFarFlungEvents(visualFirst));
        run("Naldthal source FarFlung high slots dead stale roles overlap closest tie and zero direction", NaldthalFarFlungSlots);
    }

    private static void CompareNaldthalFarFlung(GenericWildCharge source, NaldthalFarFlungFire native,
        IReadOnlyList<(int Slot, BozjaActor Actor)> members, WorldState world)
    {
        Check(source.Source?.InstanceID == native.Source?.Actor.Id && source.NumCasts == native.NumCasts,
            "Naldthal FarFlung source identity and actual Effect counter");
        Check(source.PlayerRoles.Select(r => (int)r).SequenceEqual(native.Roles.Select(r => (int)r)),
            "Naldthal FarFlung persistent role slots");
        var enumerate = typeof(GenericWildCharge).GetMethod("EnumerateAOEs", BYREGOT_FLAGS)!;
        var expected = ((IEnumerable<(WPos Origin, WDir Direction, float Length)>)enumerate.Invoke(source, [-1])!).ToArray();
        var lines = native.Lines(members).ToArray();
        Check(expected.Length == lines.Length, "Naldthal FarFlung ordered charge count");
        for (var i = 0; i < lines.Length; ++i)
            Check(expected[i].Origin.ToVec3() == lines[i].Origin
                && expected[i].Direction.X == lines[i].Direction.X && expected[i].Direction.Z == lines[i].Direction.Z
                && expected[i].Length == 40f && lines[i].HalfWidth == 3f, "Naldthal FarFlung original live source and direction");
        foreach (var (slot, viewer) in members)
        {
            var original = world.Actors.Find(viewer.Actor.Id)!;
            var hints = new TextHints(); source.AddHints(slot, original, hints);
            Check(hints.SequenceEqual(native.Hints(slot, viewer, members).Select(h => (h.Text, h.Risky))),
                "Naldthal FarFlung raw role hints");
            Check(native.Visible(slot, members).Count() == (source.Source != null
                && source.PlayerRoles[slot] != GenericWildCharge.PlayerRole.Ignore ? lines.Length : 0),
                "Naldthal FarFlung Ignore has no safe background");
            var ai = new AIHints(); source.AddAIHints(slot, original, default, ai);
            var navigation = native.Navigation(slot, viewer, members);
            Check(ai.ForbiddenZones.Count == (navigation.Count == 0 ? 0 : 1), "Naldthal FarFlung forbidden count");
            Check(ai.ForbiddenZones.All(z => z.Item2 == default), "Naldthal FarFlung default clock is not invented");
            var damage = native.Damage(members).ToArray();
            Check(ai.PredictedDamage.Select(d => (d.Players.Raw, d.Activation, d.Type.ToString()))
                .SequenceEqual(damage.Select(d => (d.Mask, d.Activation, d.Type))), "Naldthal FarFlung per-line living roster damage");
            uint color = 0;
            Check(source.CalcPriority(slot, original, slot, original, ref color) == PlayerPriority.Irrelevant,
                "Naldthal FarFlung no invented target priority");
            if (ai.ForbiddenZones.Count == 0) continue;
            void ComparePoint(Vector3 point)
            {
                var expectedDistance = ai.ForbiddenZones[0].Item1.Distance(new(point.X, point.Z));
                Check(expectedDistance == native.NavigationDistance(slot, viewer, members, point),
                    $"Naldthal FarFlung first differing raw distance slot={slot} point={point} expected={expectedDistance:R} actual={native.NavigationDistance(slot, viewer, members, point):R}");
            }
            for (var x = 738f; x <= 795; x += 2.137f)
                for (var z = -761f; z <= -705; z += 2.731f)
                    ComparePoint(new(x, 0, z));
            foreach (var x in new[] { 750f, 753f, MathF.BitDecrement(753f), MathF.BitIncrement(753f) })
                foreach (var z in new[] { -750f, -710f, MathF.BitDecrement(-710f), MathF.BitIncrement(-710f) })
                    ComparePoint(new(x, 0, z));
        }
    }

    private static void NaldthalFarFlungEvents(bool visualFirst)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericWildCharge)NaldthalComponent(module, "FarFlungFire");
        var native = new NaldthalFarFlungFire();
        var caster = f.Session.World.Actors.Find(20)!;
        var actor = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        var members = f.Party.Select(p => (p.Slot, Actor: new BozjaActor(f.Actors.Single(a => a.Id == p.EntityId)))).ToArray();
        void Position(Actor original, BozjaActor current, Vector3 point)
        {
            original.PosRot = new(point, 0); current.Actor = current.Actor with { Position = point };
        }
        Position(caster, actor, new(750.137f, 0, -750.731f));
        foreach (var (slot, member) in members)
            Position(f.Session.World.Actors.Find(member.Actor.Id)!, member, new(750f + slot, 0, -730));
        void Compare() => CompareNaldthalFarFlung(source, native, members, f.Session.World);
        void Start(uint action)
        {
            source.OnCastStarted(caster, NaldthalSpell(action)); native.Start(action, members); Compare();
        }
        void Effect(uint action, ulong target)
        {
            source.OnEventCast(caster, new(new(ActionType.Spell, action), target, 0, 0, default, 0, 0, default));
            native.Effect(actor, action, target, members); Compare();
        }
        if (visualFirst) Effect(29612, 100); else Start(29611);
        Check(native.Roles.All(r => r == NaldthalChargeRole.Ignore), "Naldthal FarFlung incomplete pair leaves roles unchanged");
        if (visualFirst) Start(29611); else Effect(29612, 100);
        Check(native.Roles[0] == NaldthalChargeRole.Target && native.Roles[1] == NaldthalChargeRole.Share,
            "Naldthal FarFlung complete real visual pair initializes roles");
        Position(caster, actor, new(751.137f, 0, -749.731f)); Compare();
        Position(f.Viewer, members[0].Actor, caster.Position.ToVec3()); Compare();
        Check(native.Lines(members).Single().Direction == Vector3.Zero,
            "Naldthal FarFlung coincident target preserves zero normalized direction");
        Position(caster, actor, Vector3.Zero);
        Position(f.Viewer, members[0].Actor, new(float.Epsilon, 0, 0)); Compare();
        Check(native.Lines(members).Single().Direction == Vector3.Zero
            && native.Lines(members).Single().Contains(new(999, 0, -999)),
            "Naldthal FarFlung nonzero delta with squared underflow retains degenerate all-point source predicate");
        var originalActor = actor;
        var replacement = new BozjaActor(actor.Actor with { Position = new(999, 0, 999) });
        Check(!ReferenceEquals(native.Source, replacement) && ReferenceEquals(native.Source, originalActor),
            "Naldthal FarFlung original source does not rebind to same ID generation");
        Start(999); Effect(999, 101);
        Effect(29613, 0);
        Check(!native.Real && native.Source == null && native.NumCasts == 1
            && native.Roles[0] == NaldthalChargeRole.Target, "Naldthal FarFlung AOE clears source only and retains role history");
        Effect(29612, 101); // No real flag: output source returns, roles retain their previous values.
        Check(!native.Real && native.Roles[0] == NaldthalChargeRole.Target,
            "Naldthal FarFlung fake visual retains previous role initialization");
        Start(29643); Start(29723);
        Check(native.Roles[1] == NaldthalChargeRole.Target, "Naldthal FarFlung later real variants initialize current target");
        native.Clear();
        Check(native.Source == null && native.TargetId == 0 && native.Roles.All(r => r == NaldthalChargeRole.Ignore)
            && native.NumCasts == 0 && !native.Real, "Naldthal FarFlung Reset clears all state");
    }

    private static void NaldthalFarFlungSlots()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericWildCharge)NaldthalComponent(module, "FarFlungFire");
        var native = new NaldthalFarFlungFire();
        var caster = f.Session.World.Actors.Find(20)!;
        caster.PosRot = new(new Vector3(750, 0, -750), 0);
        var actor = new BozjaActor(f.Actors.Single(a => a.Id == 20) with { Position = caster.Position.ToVec3() });
        foreach (var p in f.Party) f.Session.Execute(new PartyState.OpModify(p.Slot, PartyState.EmptySlot));
        var members = new List<(int Slot, BozjaActor Actor)>();
        foreach (var (slot, id, position) in new (int, ulong, Vector3)[]
        {
            (0,100,new(750,0,-730)), (8,101,new(749,0,-730)), (23,102,new(751,0,-730)),
            (24,103,new(750,0,-720)), (63,104,new(753,0,-725))
        })
        {
            var original = f.Session.World.Actors.Find(id)!;
            original.PosRot = new(position, 0);
            f.Session.Execute(new PartyState.OpModify(slot, new(id, id, false, "")));
            members.Add((slot, new BozjaActor(f.Actors.Single(a => a.Id == id) with { Position = position })));
        }
        void Compare() => CompareNaldthalFarFlung(source, native, members, f.Session.World);
        void Init(ulong target)
        {
            source.OnEventCast(caster, new(new(ActionType.Spell, 29612), target, 0, 0, default, 0, 0, default));
            native.Effect(actor, 29612, target, members);
            source.OnCastStarted(caster, NaldthalSpell(29611)); native.Start(29611, members); Compare();
        }
        members[2].Actor.Actor = members[2].Actor.Actor with { Dead = true };
        f.Session.World.Actors.Find(102)!.IsDead = true;
        Init(100);
        Check(native.Roles[23] == NaldthalChargeRole.Share
            && native.Roles[24] == NaldthalChargeRole.Ignore && native.Roles[63] == NaldthalChargeRole.Ignore,
            "Naldthal FarFlung initializes dead alliance member but excludes NPC high slots");
        Check((native.Damage(members).Single().Mask & (1UL << 63)) != 0,
            "Naldthal FarFlung Ignore slot63 still receives per-line predicted damage");
        members[0].Actor.Actor = members[0].Actor.Actor with { Dead = true };
        f.Viewer.IsDead = true;
        Init(100);
        Check(native.Roles[0] == NaldthalChargeRole.Target && !native.Lines(members).Any(),
            "Naldthal FarFlung dead target initializes role but emits no line");
        members[0].Actor.Actor = members[0].Actor.Actor with { Dead = false };
        f.Viewer.IsDead = false; Compare();
        Check(native.Lines(members).Count() == 1, "Naldthal FarFlung revival restores target line without new Start");
        Check(native.Navigation(0, members[0].Actor, members).Single().Direction.X < 0,
            "Naldthal FarFlung dead equally close share is excluded");
        members[2].Actor.Actor = members[2].Actor.Actor with { Dead = false, Targetable = false };
        f.Session.World.Actors.Find(102)!.IsDead = false;
        f.Session.World.Actors.Find(102)!.IsTargetable = false;
        Compare();
        Check(native.Navigation(0, members[0].Actor, members).Single().Direction.X < 0,
            "Naldthal FarFlung closest tie keeps first slot and untargetable living remains member");
        // Stale roles can coexist after the alliance loses a slot before reinitializing.
        f.Session.Execute(new PartyState.OpModify(0, PartyState.EmptySlot));
        var first = members[0]; members.RemoveAt(0);
        Init(101);
        f.Session.Execute(new PartyState.OpModify(0, new(100, 100, false, "")));
        members.Insert(0, first); Compare();
        Check(native.Lines(members).Count() == 2, "Naldthal FarFlung absent slot preserves earlier target and restores second line");
        Check(native.Hints(23, members[2].Actor, members).Single().Text == "Stay in single charge!",
            "Naldthal FarFlung overlap is unsafe despite union membership");
        var overlap = new Vector3(750, 0, -735);
        Check(native.NavigationDistance(23, members[2].Actor, members, overlap) < 0,
            "Naldthal FarFlung raw exactly-one SDF rejects overlap");
        first.Actor.Actor = first.Actor.Actor with { Dead = true };
        f.Session.World.Actors.Find(100)!.IsDead = true; Compare();
        Check(native.Lines(members).Count() == 1, "Naldthal FarFlung current dead target removes its line without clearing role");
    }
}
