using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunMateusPrimitives(Action<string, Action> run)
    {
        run("Mateus source IceSpiral all 228 coordinates clocks windows and final unpromoted item", MateusSpiralFull);
        run("Mateus source IceSpiral hidden query history duplicate create and no timeout", MateusSpiralQueryHistory);
        run("Mateus source IceSpiral empty Effects poison subsequent creation and exact reset", MateusSpiralEmptyEffects);
        run("Mateus source mixed towers exact event list first-position consumption and cold animation absence", MateusTowerEvents);
        run("Mateus source mixed towers dynamic party64 duplicate slots hints navigation damage and geometry", MateusTowerOutputs);
        run("Mateus source mixed tower complement ignores NaN child retaining finite solver hole", MateusTowerNonFinite);
        run("Mateus source Froth physical status slots locked duplicate positions clock and Sprint intent", MateusFrothOutputs);
        run("Mateus source BlizzardSphere original references duplicates cache death asymmetric untether", MateusSphereEvents);
        run("Mateus source BlizzardSphere old Party source side and missing target input", MateusSphereSides);
    }

    private static (BossModule Module, T Component) MateusSource<T>(CastrumFixture f, string component) where T : BossComponent
    {
        var assembly = typeof(BossModule).Assembly;
        var type = assembly.GetType("BossMod.Stormblood.Alliance.A11Mateus.A11Mateus", true)!;
        var module = (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Session.World.Actors.Find(30)!])!;
        var instance = (T)Activator.CreateInstance(assembly.GetType(type.Namespace + "." + component, true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [module], null)!;
        return (module, instance);
    }

    private static CastrumFixture MateusPrimitiveFixture()
    {
        var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1F9B, new(-320, 0, 240)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1F9E, new(-317, 0, 240)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EA1A1, new(-315, 0, 240)));
        f.Actors.Add(Cll1Fixture.Actor(33, 0x1FA6, new(-316, 0, 240)));
        f.Actors.Add(Cll1Fixture.Actor(34, 0x1FA3, new(-313, 0, 240)));
        f.Frame(0, compare: false);
        return f;
    }

    private static int MateusSourceCasts(GenericAOEs source) => source.NumCasts;

    private static void CompareMateusSpiral(GenericAOEs source, MateusIceSpiral native, CastrumFixture f, bool query = true)
    {
        Check(MateusSourceCasts(source) == native.Casts, "Mateus spiral exact Effect counter");
        var raw = (List<GenericAOEs.AOEInstance>)source.GetType().GetField("_aoes")!.GetValue(source)!;
        var expected = query ? source.ActiveAOEs(0, f.Viewer).ToArray() : raw.ToArray();
        var actual = query ? native.Visible() : native.Aoes.ToArray();
        Check(expected.Length == actual.Length, "Mateus spiral exact hidden/visible count");
        for (var i = 0; i < expected.Length; ++i)
        {
            var e = expected[i]; var a = actual[i];
            Check(e.Origin.ToVec3() == a.Origin && e.Rotation.Rad == a.Rotation && e.Activation == a.Activation
                && e.Risky == a.Risky && (e.Color == Colors.Danger) == a.Danger,
                $"Mateus spiral event {native.Casts}, item {i}: identity/order/clock/risk/color");
            var geometry = a.Shape.Resolve(a.Origin, a.Rotation, null);
            foreach (var offset in new[] { Vector3.Zero, Vector3.UnitX * 1.9f, Vector3.UnitX * 2.1f, Vector3.UnitZ * -2.1f })
            {
                var point = a.Origin + offset;
                Check(e.Shape.Check(new(point.X, point.Z), e.Origin, e.Rotation) == geometry.Contains(point, 0),
                    $"Mateus spiral event {native.Casts}, item {i}: circle boundary");
            }
        }
    }

    private static void MateusSpiralEffect(GenericAOEs source, MateusIceSpiral native, Actor actor, uint action = 9780)
    {
        source.OnEventCast(actor, new ActorCastEvent(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
        native.Effect(action);
    }

    private static void MateusSpiralFull()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<GenericAOEs>(f, "IceSpiral");
        using (module)
        {
            var native = new MateusIceSpiral();
            var actor = f.Session.World.Actors.Find(31)!;
            f.Frame(.137, compare: false);
            source.OnActorCreated(actor); native.Created(actor.OID, f.Session.World.CurrentTime);
            CompareMateusSpiral(source, native, f, false);
            for (var i = 0; i < 228; ++i)
            {
                CompareMateusSpiral(source, native, f);
                Check(native.Visible().Length == Math.Min(20, 228 - i), "Mateus spiral sliding window");
                Check(native.Visible()[0].Danger == (i != 227), "Mateus spiral final item never promoted");
                MateusSpiralEffect(source, native, actor);
            }
            CompareMateusSpiral(source, native, f);
            Check(native.Aoes.Count == 0 && native.Casts == 0, "Mateus spiral exact 228 reset");
            source.OnActorCreated(actor); native.Created(actor.OID, f.Session.World.CurrentTime);
            CompareMateusSpiral(source, native, f, false);
            native.Clear();
            Check(native.Casts == 0 && native.Aoes.Count == 0, "Mateus spiral owner clear");
        }
    }

    private static void MateusSpiralQueryHistory()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<GenericAOEs>(f, "IceSpiral");
        using (module)
        {
            var native = new MateusIceSpiral();
            var actor = f.Session.World.Actors.Find(31)!;
            var other = f.Session.World.Actors.Find(32)!;
            source.OnActorCreated(other); native.Created(other.OID, START);
            CompareMateusSpiral(source, native, f);
            source.OnActorCreated(actor); native.Created(actor.OID, START);
            MateusSpiralEffect(source, native, other, 10046);
            CompareMateusSpiral(source, native, f, false);
            Check(!native.Aoes[0].Danger, "Mateus spiral no hidden query promotion");
            for (var i = 0; i < 207; ++i) MateusSpiralEffect(source, native, other);
            CompareMateusSpiral(source, native, f);
            Check(!native.Aoes[0].Danger && native.Aoes[207].Danger, "Mateus spiral only queried current item promoted");
            source.OnActorCreated(actor); native.Created(actor.OID, START.AddSeconds(500));
            f.Frame(500, compare: false);
            CompareMateusSpiral(source, native, f);
            Check(native.Aoes.Count == 228 && native.Aoes[207].Activation < f.Session.World.CurrentTime,
                "Mateus spiral duplicate create and elapsed activation do not consume queue");
            MateusSpiralEffect(source, native, actor);
            CompareMateusSpiral(source, native, f, false);
            Check(native.Aoes[207].Danger && !native.Aoes[208].Danger, "Mateus spiral promotion sticks in original list");
        }
    }

    private static void MateusSpiralEmptyEffects()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<GenericAOEs>(f, "IceSpiral");
        using (module)
        {
            var native = new MateusIceSpiral();
            var actor = f.Session.World.Actors.Find(31)!;
            for (var i = 0; i < 227; ++i) MateusSpiralEffect(source, native, actor);
            CompareMateusSpiral(source, native, f);
            source.OnActorCreated(actor); native.Created(actor.OID, START);
            CompareMateusSpiral(source, native, f);
            Check(native.Visible().Length == 1 && !native.Visible()[0].Danger,
                "Mateus spiral empty Effect history retained on creation");
            MateusSpiralEffect(source, native, actor);
            CompareMateusSpiral(source, native, f);
            for (var i = 0; i < 228; ++i) MateusSpiralEffect(source, native, actor);
            Check(native.Casts == 0 && source.NumCasts == 0, "Mateus spiral empty exact cycle resets");
        }
    }

    private static void CompareMateusTowers(GenericTowers source, MateusTowers native, CastrumFixture f, bool outputs = true)
    {
        Check(source.Towers.Count == native.Items.Count, "Mateus towers ordered list length");
        var party = source.Module.Raid.WithSlot().ToArray().Select(p => (p.Item1, p.Item2.Position.ToVec3())).ToArray();
        for (var i = 0; i < source.Towers.Count; ++i)
        {
            var e = source.Towers[i]; var a = native.Items[i];
            Check(e.Position.ToVec3() == a.Position && ((AOEShapeCircle)e.Shape).Radius == a.Radius
                && e.MinSoakers == a.Soakers && e.MaxSoakers == a.Soakers && e.Activation == a.Activation
                && e.ForbiddenSoakers.Raw == 0 && e.ActorID == 0,
                $"Mateus mixed tower {i} raw shape/count/mask/clock");
            Check(e.NumInside(source.Module) == party.Count(p => a.Inside(p.Item2)), $"Mateus mixed tower {i} current Party count");
        }
        if (!outputs) return;
        var expectedHints = new BossComponent.TextHints();
        source.AddHints(0, f.Viewer, expectedHints);
        var actualHints = native.Hints(f.Viewer.Position.ToVec3(), party.Select(p => p.Item2).ToArray()).ToArray();
        Check(expectedHints.Select(h => (h.Item1, h.Item2)).SequenceEqual(actualHints.Select(h => (h.Text, h.Risky))),
            "Mateus mixed towers exact hint order and Risky");
        var ai = new AIHints();
        source.AddAIHints(0, f.Viewer, default, ai);
        var zones = native.Navigation(f.Viewer.Position.ToVec3(), party.Select(p => p.Item2).ToArray()).ToArray();
        Check(ai.ForbiddenZones.Count == zones.Length, "Mateus mixed towers one joint complement or independent avoids");
        for (var i = 0; i < zones.Length; ++i)
        {
            var zone = zones[i];
            Check(ai.ForbiddenZones[i].Item2 == zone.Activation && !zone.Goal, "Mateus mixed towers exact first clock danger");
            var geometry = zone.Join == null ? zone.Convert(new(-320, 0, 240), 42).Single()
                : new BozjaVirtueTowerGeometry(zone, new(-320, 0, 240), 42);
            for (var x = -327f; x < -307; x += .311f)
                for (var z = 233f; z < 249; z += .347f)
                {
                    var distance = ai.ForbiddenZones[i].Item1.Distance(new(x, z));
                    Check(distance == zone.Distance(x, z), $"Mateus mixed tower SDF item {i}/{x}/{z}");
                    Check((distance <= 0) == geometry.Contains(new(x, 0, z), 0), $"Mateus mixed tower exact solver geometry {i}/{x}/{z}");
                }
            if (zone.Join != null)
            {
                Check(geometry.GetContours().Count > 1, "Mateus mixed tower complement contours retain safe holes");
                if (zone.JoinCircles.Any(c => c.Center.X == -315 && c.Radius == 2))
                    Check(!geometry.IntersectsSegment(new(-313.5f, 0, 240), new(-313.1f, 0, 240), 0),
                        "Mateus mixed tower r2 interior segment outside danger beyond first r1 radius");
            }
        }
        var damage = native.Damage(party);
        Check(ai.PredictedDamage.Count == (damage == null ? 0 : 1), "Mateus mixed towers single damage record even empty mask");
        if (damage != null)
            Check(ai.PredictedDamage[0].Players.Raw == damage.Mask && ai.PredictedDamage[0].Activation == damage.Activation,
                "Mateus mixed towers exact union mask and first clock");
        var views = native.Views(f.Viewer.Position.ToVec3(), party.Select(p => p.Item2).ToArray()).ToArray();
        for (var i = 0; i < views.Length; ++i)
        {
            var e = source.Towers[i]; var a = views[i];
            var inside = e.IsInside(f.Viewer); var count = e.NumInside(source.Module);
            var safe = count < e.MaxSoakers || inside && count <= e.MaxSoakers;
            Check(a.Background == (!inside && count >= e.MaxSoakers)
                && a.Outline == (safe || inside && count > e.MaxSoakers) && a.Safe == safe,
                $"Mateus mixed tower {i} foreground/background/risk order");
        }
    }

    private static void MateusTowerEvents()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<GenericTowers>(f, "IceBubbleBlizzardIIITowers");
        using (module)
        {
            var native = new MateusTowers();
            var bubble = f.Session.World.Actors.Find(31)!;
            var eventObject = f.Session.World.Actors.Find(32)!;
            var now = f.Session.World.CurrentTime;
            // Current EObj state alone does not replay historical EAnim.
            CompareMateusTowers(source, native, f);
            source.OnActorCreated(eventObject); native.Created(eventObject.OID, eventObject.Position.ToVec3(), now);
            source.OnActorCreated(bubble); native.Created(bubble.OID, bubble.Position.ToVec3(), now);
            foreach (var state in new uint[] { 0, 0x00040008, 0x00040008, 0x00010002, 0x04000800 })
            {
                source.OnActorEAnim(eventObject, state); native.Animation(eventObject.OID, state, eventObject.Position.ToVec3(), now);
                CompareMateusTowers(source, native, f, false);
            }
            source.OnActorCreated(bubble); native.Created(bubble.OID, bubble.Position.ToVec3(), now);
            source.OnActorDestroyed(bubble); native.Destroyed(bubble.OID, bubble.Position.ToVec3());
            CompareMateusTowers(source, native, f, false);
            Check(native.Items.Count == 1, "Mateus towers duplicate positions consume only first");
            f.Change(31, a => a with { Position = a.Position + Vector3.UnitZ }); f.Frame(100, compare: false);
            source.OnActorDestroyed(bubble); native.Destroyed(bubble.OID, bubble.Position.ToVec3());
            CompareMateusTowers(source, native, f, false);
            Check(native.Items.Count == 1, "Mateus towers moving destruction retains old locked position without TTL");
            eventObject.PosRot = new(native.Items[0].Position, 0);
            source.OnEventCast(eventObject, new(new(ActionType.Spell, 10046), 0, 0, 0, default, 0, 0, default));
            native.Effect(10046, eventObject.Position.ToVec3());
            CompareMateusTowers(source, native, f);
            native.Clear();
            Check(native.Items.Count == 0, "Mateus mixed tower owner clear");
        }
    }

    private static void MateusTowerOutputs()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<GenericTowers>(f, "IceBubbleBlizzardIIITowers");
        using (module)
        {
            var native = new MateusTowers();
            var bubble = f.Session.World.Actors.Find(31)!;
            var eventObject = f.Session.World.Actors.Find(32)!;
            bubble.PosRot = new(new Vector3(-320, 0, 240), 0);
            eventObject.PosRot = new(new Vector3(-315, 0, 240), 0);
            foreach (var reverse in new[] { false, true })
            {
                source.Towers.Clear(); native.Clear();
                if (reverse)
                {
                    source.OnActorEAnim(eventObject, 0x00040008);
                    native.Animation(eventObject.OID, 0x00040008, eventObject.Position.ToVec3(), START);
                }
                source.OnActorCreated(bubble); native.Created(bubble.OID, bubble.Position.ToVec3(), START);
                if (!reverse)
                {
                    source.OnActorEAnim(eventObject, 0x00040008);
                    native.Animation(eventObject.OID, 0x00040008, eventObject.Position.ToVec3(), START);
                }
                foreach (var count in new[] { 0, 1, 2, 3, 4 })
                    foreach (var viewerX in new[] { -325f, -320f, -313.5f })
                    {
                        for (var i = 0; i < 8; ++i)
                        {
                            var actor = f.Session.World.Actors.Find((ulong)(100 + i))!;
                            actor.PosRot = new(new Vector3(i == 0 ? viewerX : i <= count ? -315 : -300, 0, 240), 0);
                        }
                        CompareMateusTowers(source, native, f);
                    }
                // Party slot inputs count duplicates; current death suppresses both.
                foreach (var slot in new[] { 8, 23, 24, 63 })
                    f.Session.Execute(new PartyState.OpModify(slot, new PartyState.Member(101, 101, false, "")));
                f.Session.World.Actors.Find(101)!.PosRot = new(new Vector3(-315, 0, 240), 0);
                CompareMateusTowers(source, native, f);
                f.Session.World.Actors.Find(101)!.IsDead = true;
                CompareMateusTowers(source, native, f);
                f.Session.World.Actors.Find(101)!.IsDead = false;
                foreach (var slot in new[] { 8, 23, 24, 63 })
                    f.Session.Execute(new PartyState.OpModify(slot, PartyState.EmptySlot));
            }
        }
    }

    private static void MateusFrothOutputs()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<GenericAOEs>(f, "Froth");
        using (module)
        {
            var native = new MateusFroth();
            var bubble = f.Session.World.Actors.Find(34)!;
            void Compare()
            {
                var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
                Check(expected.Length == (native.Visible(f.NativeViewer) ? native.Positions.Count : 0), "Mateus Froth visible physical status");
                for (var i = 0; i < expected.Length; ++i)
                    Check(expected[i].Origin.X.Equals(native.Positions[i].X) && native.Positions[i].Y == 0
                        && expected[i].Origin.Z.Equals(native.Positions[i].Z) && !expected[i].Risky
                        && expected[i].Color == Colors.SafeFromAOE && expected[i].Activation == default,
                        $"Mateus Froth locked position safe/nonRisky/default clock {i}");
                var text = new BossComponent.TextHints();
                source.AddHints(0, f.Viewer, text);
                Check(text.Count == (native.Visible(f.NativeViewer) ? 1 : 0), "Mateus Froth unconditional visible hint even already inside");
                var ai = new AIHints();
                source.AddAIHints(0, f.Viewer, default, ai);
                var zone = native.Navigation(f.NativeViewer, f.Session.World.CurrentTime);
                Check(ai.ForbiddenZones.Count == (zone == null ? 0 : 1), "Mateus Froth joint complement");
                Check(ai.ActionsToExecute.Entries.Count == (native.ActionIntent(f.NativeViewer) == null ? 0 : 1), "Mateus Froth Sprint intent presence");
                if (zone == null) return;
                var request = ai.ActionsToExecute.Entries.Single();
                Check(request.Action.ID == 3 && request.Priority == ActionQueue.Priority.High && ReferenceEquals(request.Target, f.Viewer),
                    "Mateus Froth source Sprint action priority and target preserved as diagnostic intent");
                Check(ai.ForbiddenZones[0].Item2 == zone.Activation && !zone.Goal, "Mateus Froth exact dynamic query clock");
                for (var x = -320f; x < -305; x += .137f)
                    for (var z = 236f; z < 245; z += .193f)
                        Check(ai.ForbiddenZones[0].Item1.Distance(new(x, z)) == zone.Distance(x, z), "Mateus Froth exact source SDF");
            }
            void Status(int slot, ushort extra)
            {
                f.Viewer.Statuses[slot] = new(1429, extra, START.AddSeconds(-1), 33);
                f.NativeViewer.Statuses[slot] = new ReplayStatus(1429, extra, 33, START.AddSeconds(-1)) { SlotIndex = slot };
            }
            Compare();
            source.OnActorCreated(bubble); native.Created(bubble.OID, bubble.Position.ToVec3());
            foreach (var extra in new ushort[] { 4, 5, 9, 10, 11, ushort.MaxValue })
            {
                Status(59, extra); Compare();
            }
            Status(0, 4); Compare();
            Status(0, 5); Compare();
            f.Viewer.PosRot = new(bubble.Position.ToVec3(), 0);
            f.NativeViewer.Actor = f.NativeViewer.Actor with { Position = bubble.Position.ToVec3() };
            Compare();
            source.OnActorCreated(bubble); native.Created(bubble.OID, bubble.Position.ToVec3());
            source.OnActorDestroyed(bubble); native.Destroyed(bubble.OID, bubble.Position.ToVec3());
            Compare();
            Check(native.Positions.Count == 1, "Mateus Froth removes only first exact position");
            bubble.PosRot = new(bubble.Position.ToVec3() + Vector3.UnitX, 0);
            source.OnActorDestroyed(bubble); native.Destroyed(bubble.OID, bubble.Position.ToVec3());
            Compare();
            Check(native.Positions.Count == 1, "Mateus Froth moving destroy retains old circle");
            bubble.PosRot = new(new Vector3(float.NaN, 0, 240), 0);
            source.OnActorCreated(bubble); native.Created(bubble.OID, bubble.Position.ToVec3());
            Compare();
            var complement = new BozjaVirtueTowerGeometry(native.Navigation(f.NativeViewer, START)!, new(-320, 0, 240), 29.5f);
            Check(complement.GetContours().Count == 2,
                "Mateus Froth NaN child retains finite complement hole in solver contours");
            native.Clear();
        }
    }

    private static void MateusTowerNonFinite()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<GenericTowers>(f, "IceBubbleBlizzardIIITowers");
        using (module)
        {
            var native = new MateusTowers();
            var bubble = f.Session.World.Actors.Find(31)!;
            var eventObject = f.Session.World.Actors.Find(32)!;
            bubble.PosRot = new(new Vector3(float.NaN, 0, 0), 0);
            eventObject.PosRot = new(Vector3.Zero, 0);
            source.OnActorCreated(bubble); native.Created(bubble.OID, bubble.Position.ToVec3(), START);
            source.OnActorEAnim(eventObject, 0x00040008); native.Animation(eventObject.OID, 0x00040008, Vector3.Zero, START);
            var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
            var zone = native.Navigation(new(4, 0, 0), []).Single();
            foreach (var point in new[] { new Vector3(4, 0, 0), new Vector3(1.5f, 0, 0), new Vector3(-3, 0, 2) })
                Check(ai.ForbiddenZones.Single().Item1.Distance(new(point.X, point.Z)) == zone.Distance(point.X, point.Z),
                    "Mateus NaN child preserves exact SDIntersection finite sibling");
            var geometry = new BozjaVirtueTowerGeometry(zone, Vector3.Zero, 29.5f);
            Check(geometry.Contains(new(4, 0, 0), 0) && !geometry.Contains(new(1.5f, 0, 0), 0)
                && geometry.GetContours().Count == 2, "Mateus NaN contour ignores invalid circle while retaining source complement and hole");
        }
    }

    private static void CompareMateusSphere(StretchTetherSingle source, MateusSphere native, CastrumFixture f)
    {
        Check(source.CurrentBaits.Count == native.Baits.Count && source.TetherOnActor.Count == native.Tethers.Count
            && source.ActivationDelayOnActor.Count == native.Delays.Count, "Mateus Sphere three independent list counts");
        for (var i = 0; i < source.CurrentBaits.Count; ++i)
        {
            var e = source.CurrentBaits[i]; var a = native.Baits[i];
            Check(e.Source.InstanceID == a.Source.Actor.Id && e.Target.InstanceID == a.Target.Actor.Id
                && e.Activation == a.Activation, $"Mateus Sphere raw original identity/order/first clock {i}");
        }
        Check(source.TetherOnActor.Select(t => (t.Item1.InstanceID, t.Item2))
            .SequenceEqual(native.Tethers.Select(t => (t.Actor.Actor.Id, t.Tether))), "Mateus Sphere raw asymmetric tuples");
        Check(source.ActivationDelayOnActor.Select(t => (t.Item1.InstanceID, t.Item2))
            .SequenceEqual(native.Delays.Select(t => (t.Actor.Actor.Id, t.Activation))), "Mateus Sphere cache original player and clock");
        var text = new BossComponent.TextHints();
        source.AddHints(0, f.Viewer, text);
        Check(text.Count == (native.Kite(f.NativeViewer) ? 1 : 0) && (text.Count == 0 || text[0] == ("Kite the add!", true)),
            "Mateus Sphere raw Kite hint retained for dead source");
        var ai = new AIHints();
        source.AddAIHints(0, f.Viewer, default, ai);
        var zones = native.Navigation(f.NativeViewer).ToArray();
        Check(ai.ForbiddenZones.Count == zones.Length && ai.PredictedDamage.Count == 0 && ai.ActionsToExecute.Entries.Count == 0,
            "Mateus Sphere only target avoid circle no invented damage or action");
        for (var i = 0; i < zones.Length; ++i)
        {
            Check(ai.ForbiddenZones[i].Item2 == zones[i].Activation, "Mateus Sphere first player clock survives duplicate");
            foreach (var point in new[] { new WPos(-316, 240), new WPos(-320, 240), new WPos(-300, 250) })
                Check(ai.ForbiddenZones[i].Item1.Distance(point) == zones[i].Distance(point.X, point.Z),
                    "Mateus Sphere exact source circle SDF");
        }
    }

    private static void MateusSphereEvents()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<StretchTetherSingle>(f, "BlizzardSphere");
        using (module)
        {
            var native = new MateusSphere();
            var sphere = f.Session.World.Actors.Find(33)!;
            var actual = f.Native.Actors[33];
            var tether = new ActorTetherInfo(8, 100);
            void Add()
            {
                source.OnTethered(sphere, tether);
                native.Tether(actual, 8, f.NativeViewer, false, f.Session.World.CurrentTime, false);
                CompareMateusSphere(source, native, f);
            }
            Add();
            f.Frame(.5, compare: false); Add();
            Check(native.Baits[0].Activation == native.Baits[1].Activation, "Mateus Sphere duplicate direct callback appends with cached first clock");
            f.Frame(1, compare: false);
            source.Update(); native.Update(f.Session.World.CurrentTime);
            CompareMateusSphere(source, native, f);
            Check(native.Baits.Count == 2 && native.Delays.Count == 0, "Mateus Sphere cache alone expires at exact one second");
            Add();
            f.Viewer.IsDead = true; f.NativeViewer.Actor = f.NativeViewer.Actor with { Dead = true };
            CompareMateusSphere(source, native, f);
            sphere.IsDead = true; actual.Actor = actual.Actor with { Dead = true };
            CompareMateusSphere(source, native, f);
            Check(native.Kite(f.NativeViewer) && native.Navigation(f.NativeViewer).Count() == 0, "Mateus Sphere dead source hides active output but keeps Kite");
            sphere.IsDead = false; actual.Actor = actual.Actor with { Dead = false };
            source.OnUntethered(sphere, tether);
            native.Tether(actual, 8, f.NativeViewer, false, f.Session.World.CurrentTime, true);
            CompareMateusSphere(source, native, f);
            Check(native.Baits.Count == 0 && native.Tethers.Count == 2, "Mateus Sphere untether removes all baits but only first tuple");
            native.Clear();
            Check(native.Delays.Count == 0 && native.Tethers.Count == 0, "Mateus Sphere owner clear");
        }
    }

    private static void MateusSphereSides()
    {
        using var f = MateusPrimitiveFixture();
        var (module, source) = MateusSource<StretchTetherSingle>(f, "BlizzardSphere");
        using (module)
        {
            var native = new MateusSphere();
            var sphere = f.Session.World.Actors.Find(33)!;
            var actual = f.Native.Actors[33];
            var invalid = f.Session.World.Actors.Find(31)!;
            var tether = new ActorTetherInfo(8, 100);
            source.OnTethered(invalid, tether);
            native.Tether(f.Native.Actors[31], 8, f.NativeViewer, false, START, false);
            source.OnTethered(sphere, new ActorTetherInfo(8, 999));
            native.Tether(actual, 8, null, false, START, false);
            CompareMateusSphere(source, native, f);
            f.Session.Execute(new PartyState.OpModify(63, new PartyState.Member(33, 33, false, "")));
            source.OnTethered(sphere, tether);
            native.Tether(actual, 8, f.NativeViewer, true, START, false);
            CompareMateusSphere(source, native, f);
            Check(ReferenceEquals(native.Baits[0].Source, f.NativeViewer) && ReferenceEquals(native.Baits[0].Target, actual),
                "Mateus Sphere living source in old Party reverses sides");
            source.OnUntethered(sphere, tether);
            native.Tether(actual, 8, f.NativeViewer, true, START, true);
            CompareMateusSphere(source, native, f);
            Check(native.Tethers.Count == 1, "Mateus Sphere reversed side untether leaves player tuple");
        }
    }
}
