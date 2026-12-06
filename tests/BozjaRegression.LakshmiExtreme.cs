using System.Numerics;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunLakshmiExtreme(Action<string, Action> run)
    {
        run("LakshmiExtreme source four actual components standard parameters cold and finish", LakshmiExtremeStandard);
        run("LakshmiExtreme source gaze aoe overlap strict eight stack and original enemy cache", LakshmiExtremeOverlap);
    }

    private static CastrumFixture LakshmiExtremeFixture(bool combat = true)
        => new(combat, alliance: LakshmiExtremeCatalog.Definition) { ContentFinderOverride = 264 };

    private static void LakshmiExtremeStandard()
    {
        foreach (var action in new uint[] { 9613, 8540, 8521 })
            foreach (var cold in new[] { false, true })
            {
                using var f = LakshmiExtremeFixture(!cold);
                BomberStart(f, 0, action, point: new(4, 0, -3));
                if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                f.Change(20, a => a with { Position = new(-5, 0, 7), Rotation = -1 });
                f.Change(100, a => a with { Position = new(2, 0, 4), Rotation = 1 }); f.Frame(2);
                f.Effect(3, action);
                f.Frame(20);
                BomberFinish(f, 21);
            }
    }

    private static void LakshmiExtremeOverlap()
    {
        using var f = LakshmiExtremeFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1C90, Vector3.UnitX * 3));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1C90, -Vector3.UnitX * 3));
        f.Frame(1);
        void CompareEnemies()
        {
            var expected = f.Source!.Enemies(0x1C90).Select(a => a.InstanceID).ToArray();
            var actual = f.Native.LakshmiExtremeEnemies().Skip(1).Select(a => a.Actor.Id).ToArray();
            Check(expected.SequenceEqual(actual), "Lakshmi source shared enemy cache original insertion order");
        }
        CompareEnemies();
        BomberStart(f, 2, 9613, 30);
        BomberStart(f, 3, 9613, 31);
        BomberStart(f, 4, 8540);
        f.Actors.RemoveAll(a => a.Id == 30);
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1C90, Vector3.UnitZ * 3)); f.Frame(5);
        CompareEnemies();
        BomberFinish(f, 6, 31); BomberFinish(f, 7);
        f.Change(1, a => a with { Dead = true, Hp = 0 }); f.Frame(8);
        Check(!f.Native.Active, "Lakshmi primary completion releases four components");
    }
}
