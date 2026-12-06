using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCompoundTransfers(Action<string, Action> run)
    {
        run("Compound source transfer three independent tether lists raw snapshots reverse matching", CompoundTransferOrder);
        run("Compound source transfer pending caster survives Finish and exact position match", CompoundPendingCaster);
        run("Compound source transfer rectangle waits original boss then first Puppet orientation", CompoundRectOrientation);
        run("Compound source transfer R011 hidden full list promotion and independent Finish", CompoundLaserVisibility);
        run("Compound source transfer tower six cap raw move clock and stale tether after Effect", CompoundTowerLifetimes);
        run("Compound source transfer old Actor generation and destroyed original target", CompoundTransferIdentity);
        run("Compound source transfer spiral unresolved target quantization and Finish clear", CompoundSpiralLifetime);
    }

    private sealed class CompoundTransferOracle : IDisposable
    {
        internal readonly CastrumFixture Fixture = AegisOracleFixture();
        internal readonly CompoundTransfers Native = new();
        internal readonly BossModule Module;
        internal readonly GenericAOEs Blade;
        internal readonly GenericAOEs Spiral;
        internal readonly GenericAOEs Laser;
        internal readonly GenericTowers Tower;
        internal readonly List<BozjaActor> Puppets = [];
        internal BozjaActor Boss => Fixture.Native.Actors[30];
        internal DateTime Now => Fixture.Session.World.CurrentTime;

        internal CompoundTransferOracle()
        {
            Fixture.Actors.Add(Cll1Fixture.Actor(30, 0x2EC6, new(210.137f, 0, -710.271f)));
            Fixture.Actors.Add(Cll1Fixture.Actor(31, 0x233C, new(201.137f, 0, -700.271f)));
            Fixture.Actors.Add(Cll1Fixture.Actor(32, 0x233C, new(220, 0, -720)));
            Fixture.Frame(0, compare: false);
            var type = typeof(BossModule).Assembly.GetType("BossMod.Shadowbringers.Alliance.A24TheCompound2P.A24TheCompound2P", true)!;
            Module = (BossModule)Activator.CreateInstance(type, [Fixture.Session.World, Fixture.Session.World.Actors.Find(1)!])!;
            type.GetField("BossP2")!.SetValue(Module, Fixture.Session.World.Actors.Find(30));
            BossComponent Component(string name) => (BossComponent)Activator.CreateInstance(
                type.Assembly.GetType(type.Namespace + "." + name, true)!, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                null, [Module], null)!;
            Blade = (GenericAOEs)Component("PrimeBladeTransfer");
            Spiral = (GenericAOEs)Component("RelentlessSpiralTransfer");
            Laser = (GenericAOEs)Component("R011Laser");
            Tower = (GenericTowers)Component("EnergyCompression");
        }

        internal void Frame(double at)
        {
            Fixture.Frame(at, compare: false);
            Blade.Update(); Laser.Update(); Tower.Update();
            Native.Update(Boss, () => Puppets, Now);
            Compare();
        }

        internal void Tether(ulong source, uint id, ulong target)
        {
            var actor = Fixture.Session.World.Actors.Find(source)!;
            var tether = new ActorTetherInfo(id, target);
            Blade.OnTethered(actor, tether); Spiral.OnTethered(actor, tether);
            Laser.OnTethered(actor, tether); Tower.OnTethered(actor, tether);
            Native.Tether(Fixture.Native.Actors[source], id, Fixture.Native.Actors.GetValueOrDefault(target), Now);
            Compare();
        }

        internal void Start(uint action, ulong source = 31, Vector3? location = null)
        {
            Fixture.Change(source, a => a with { Cast = Fixture.Spell(action, total: .01f, point: location ?? new(250, 0, -750)) });
            Fixture.Frame((Now - START).TotalSeconds, compare: false);
            var actor = Fixture.Session.World.Actors.Find(source)!;
            var cast = actor.CastInfo!;
            Blade.OnCastStarted(actor, cast); Laser.OnCastStarted(actor, cast);
            var remaining = cast.NPCRemainingTime;
            Native.Start(action, actor.Position.ToVec3(), cast.LocXZ.ToVec3(), cast.Rotation.Rad, Now.AddSeconds(remaining), Now.AddSeconds(remaining + .6d));
            Compare();
        }

        internal void Finish(uint action)
        {
            var actor = Fixture.Session.World.Actors.Find(20)!;
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action) };
            Blade.OnCastFinished(actor, cast); Spiral.OnCastFinished(actor, cast);
            Laser.OnCastFinished(actor, cast); Tower.OnCastFinished(actor, cast);
            Native.Finish(action);
            Compare();
        }

        internal void Created(ulong id)
        {
            Tower.OnActorCreated(Fixture.Session.World.Actors.Find(id)!);
            Native.Created(Fixture.Native.Actors[id], Now);
            Compare();
        }

        internal void Effect()
        {
            Tower.OnEventCast(Fixture.Session.World.Actors.Find(20)!, new(new(ActionType.Spell, 20903), 0, 0, 0, default, 0, 0, default));
            Native.Effect(20903);
            Compare();
        }

        internal void Compare()
        {
            CompareList(Blade.ActiveAOEs(0, Fixture.Viewer).ToArray(), Native.Blades, "blade");
            CompareList(Spiral.ActiveAOEs(0, Fixture.Viewer).ToArray(), Native.Spirals, "spiral");
            CompareList(Laser.ActiveAOEs(0, Fixture.Viewer).ToArray(), Native.MovedLasers != 0 ? Native.Lasers : [], "laser");
            var towers = Tower.ActiveTowers(0, Fixture.Viewer);
            Check(towers.Length == Native.Towers.Count, "Compound actual towers always shown including unmoved second group");
            for (var i = 0; i < towers.Length; ++i)
                Check(towers[i].Position.ToVec3() == Native.Towers[i].Origin && towers[i].Activation == Native.Towers[i].Activation
                    && towers[i].Shape is AOEShapeCircle { Radius: 5 } && towers[i].MinSoakers == 1 && towers[i].MaxSoakers == 1,
                    $"Compound tower source field mismatch index {i}");
            foreach (var (source, count) in new[] { (Blade, Native.BladeTethers.Count), (Laser, Native.LaserTethers.Count), ((BossComponent)Tower, Native.TowerTethers.Count) })
            {
                var list = (System.Collections.ICollection)source.GetType().GetField("_tethers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
                Check(list.Count == count, "Compound independent tether remaining length");
            }
        }

        private static void CompareList(GenericAOEs.AOEInstance[] expected, IReadOnlyList<CompoundTransferAoe> actual, string component)
        {
            Check(expected.Length == actual.Count, $"Compound {component} source visible list count");
            for (var i = 0; i < expected.Length; ++i)
            {
                var e = expected[i]; var a = actual[i];
                Check(e.Origin.ToVec3() == a.Origin && e.Rotation.Rad == a.Rotation && e.Activation == a.Activation
                    && e.Risky && e.Color == 0, $"Compound {component} source position rotation clock order {i}: "
                    + $"expected={e.Origin}/{e.Rotation.Rad}/{e.Activation:O}/{e.Risky}/{e.Color:X}, actual={a.Origin}/{a.Rotation}/{a.Activation:O}/true/0");
                var view = new BozjaCast(i, new(component, [], BozjaRuleKind.Aoe, a.Shape), null!, a.Origin, a.Rotation, a.Activation);
                foreach (var delta in new[] { Vector3.Zero, new Vector3(8, 0, 0), new Vector3(20, 0, 0),
                    new Vector3(43, 0, 0), new Vector3(85, 0, 0), new Vector3(7.5f, 0, 30), new Vector3(-10, 0, 30) })
                {
                    var p = a.Origin + delta;
                    Check(e.Shape.Check(new(p.X, p.Z), e.Origin, e.Rotation) == view.Contains(p), $"Compound {component} classifier {i}/{delta}");
                }
            }
        }

        public void Dispose() { Module.Dispose(); Fixture.Dispose(); }
    }

    private static void CompoundTransferOrder()
    {
        using var f = new CompoundTransferOracle();
        f.Tether(31, 116, 32); f.Tether(30, 116, 32);
        f.Fixture.Change(31, a => a with { Position = new(220.9f, 0, -720.9f) });
        f.Frame(.1);
        f.Start(20888); f.Start(20890);
        f.Frame(.2);
        Check(f.Native.Blades.Count == 2 && f.Native.Casters.Count == 0, "Compound reverse casters and reverse tethers both consumed");
        Check(f.Native.Blades[0].Shape is MasterPlayer.Spatial.SafeZone.DonutTemplate, "Compound last caster publishes first");
        Check(f.Native.LaserTethers.Count == 2 && f.Native.TowerTethers.Count == 2, "Compound Blade consumption never shares other components lists");
        f.Finish(20898);
        Check(f.Native.Blades.Count == 2 && f.Native.BladeTethers.Count == 0 && f.Native.LaserTethers.Count == 0 && f.Native.TowerTethers.Count == 0, "Compound forced transfer Finish clears only tether queues");
    }

    private static void CompoundPendingCaster()
    {
        using var f = new CompoundTransferOracle();
        f.Fixture.Change(31, a => a with { Position = new(220.9f, 0, -720.9f) }); f.Frame(.1);
        f.Start(20888);
        f.Fixture.Change(32, a => a with { Position = new(220.00002f, 0, -720) }); f.Frame(.2);
        f.Tether(30, 116, 32); f.Frame(.3);
        Check(f.Native.Casters.Count == 1 && f.Native.Blades.Count == 0, "Compound caster exact integer match not AlmostEqual");
        f.Finish(20888); f.Finish(21562);
        Check(f.Native.Casters.Count == 1, "Compound caster survives both ordinary and forced transfer Finish");
        f.Fixture.Change(32, a => a with { Position = new(220, 0, -720) }); f.Frame(.4);
        f.Tether(30, 116, 32); f.Frame(.5);
        Check(f.Native.Casters.Count == 0 && f.Native.Blades.Count == 1, "Compound unmatched caster can publish after its Finish");
        f.Finish(20890);
    }

    private static void CompoundRectOrientation()
    {
        using var f = new CompoundTransferOracle();
        f.Fixture.Change(31, a => a with { Position = new(220.1f, 0, -720.1f) }); f.Frame(.1);
        f.Tether(30, 116, 32); f.Start(20889);
        f.Fixture.Change(30, a => a with { Position = new(210.138f, 0, -710.272f), Rotation = -.713f }); f.Frame(.2);
        Check(f.Native.Blades.Count == 1 && f.Native.Blades[0].Rotation == -.713f, "Compound rectangle uses current original boss facing with saved tether source");
        f.Finish(20889);
        f.Fixture.Change(31, a => a with { Position = new(240.1f, 0, -730.1f) }); f.Frame(.3);
        f.Tether(31, 116, 32);
        f.Fixture.Change(31, a => a with { Position = new(220.1f, 0, -720.1f) }); f.Frame(.4);
        f.Start(20889); f.Frame(.5);
        Check(f.Native.Casters.Count == 1, "Compound unknown teleport facing remains pending");
        f.Fixture.Actors.Add(Cll1Fixture.Actor(33, 0x2EC7, new(240.1f, 0, -730.1f)) with { Rotation = 1.117f });
        f.Fixture.Frame(.6, compare: false);
        f.Puppets.Add(f.Fixture.Native.Actors[33]);
        f.Frame(.7);
        Check(f.Native.Blades.Single().Rotation == 1.117f, "Compound first Puppet matching current location supplies facing");
    }

    private static void CompoundLaserVisibility()
    {
        using var f = new CompoundTransferOracle();
        f.Start(20901, location: new(220, 0, -720));
        f.Start(20901, location: new(250, 0, -750));
        Check(f.Native.Lasers.Count == 2 && f.Native.MovedLasers == 0, "Compound R011 starts hidden");
        f.Tether(31, 116, 32); f.Frame(.1);
        Check(f.Native.MovedLasers == 1 && f.Native.Lasers.Count == 2, "Compound one moved R011 reveals all including unmoved");
        f.Finish(20898); f.Finish(20901);
        Check(f.Native.Lasers.Count == 2 && f.Native.MovedLasers == 1, "Compound visual Finish and transfer Finish retain R011 display");
        f.Finish(21531);
        Check(f.Native.Lasers.Count == 0 && f.Native.MovedLasers == 0, "Compound actual R011 Finish clears");
    }

    private static void CompoundTowerLifetimes()
    {
        using var f = new CompoundTransferOracle();
        for (ulong i = 40; i < 48; ++i)
            f.Fixture.Actors.Add(Cll1Fixture.Actor(i, i == 47 ? 0x1EB06Eu : 0x1EB06Du, new(220.137f + (i - 40) * 7, 0, -720.271f)));
        f.Frame(.1);
        for (ulong i = 40; i < 48; ++i) f.Created(i);
        Check(f.Native.Towers.Count == 6, "Compound exact six cap ignores seventh and other tower OID");
        f.Tether(31, 116, 32); f.Frame(.2);
        Check(f.Native.MovedTowers == 1 && f.Native.Towers[0].Origin == f.Fixture.Native.Actors[31].Actor.Position, "Compound tower moved source stays unquantized");
        f.Tether(31, 116, 32);
        f.Effect();
        Check(f.Native.TowerTethers.Count == 1, "Compound Explosion preserves stale tower tether");
        f.Created(40); f.Frame(.3);
        Check(f.Native.Towers.Count == 1 && f.Native.MovedTowers == 1, "Compound tower can respawn and stale tether can move it");
        f.Finish(20903);
        Check(f.Native.Towers.Count == 1, "Compound ordinary Finish never consumes tower");
        f.Native.Clear();
        Check(f.Native.Casters.Count == 0 && f.Native.Towers.Count == 0 && f.Native.TowerTethers.Count == 0, "Compound complete owner clear");
    }

    private static void CompoundTransferIdentity()
    {
        using var f = new CompoundTransferOracle();
        f.Tether(31, 116, 32);
        var old = f.Fixture.Native.Actors[32];
        f.Fixture.Actors.RemoveAll(a => a.Id == 32); f.Frame(.1);
        f.Fixture.Actors.Add(Cll1Fixture.Actor(32, 0x233C, new(230, 0, -730))); f.Frame(.2);
        f.Start(20901, location: new(220, 0, -720)); f.Frame(.3);
        Check(old.Destroyed && f.Native.MovedLasers == 1, "Compound destroyed original target remains the tether coordinate source");
        Check(!ReferenceEquals(old, f.Fixture.Native.Actors[32]), "Compound same ID new generation distinct");
    }

    private static void CompoundSpiralLifetime()
    {
        using var f = new CompoundTransferOracle();
        f.Tether(31, 117, 999999);
        f.Frame(20);
        Check(f.Native.Spirals.Count == 1, "Compound unresolved tether target still generates Spiral without timeout");
        f.Finish(20898); f.Finish(20890);
        Check(f.Native.Spirals.Count == 1, "Compound unrelated Finishes preserve Spiral");
        f.Finish(20939);
    }
}
