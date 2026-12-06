using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunSuperiorFlightBait(Action<string, Action> run)
    {
        run("SuperiorFlight bombing bait source Icon actor duplicate original primary ignore others raw first clock inset", SuperiorFlightBaitOracle);
    }

    private static void SuperiorFlightBaitOracle()
    {
        using var f = SuperiorFlightShieldFixture();
        var (module, _) = SuperiorFlightShieldSource(f);
        using (module)
        {
            var source = (GenericBaitAway)Activator.CreateInstance(typeof(BossModule).Assembly.GetType(module.GetType().Namespace + ".IncendiaryBombingBait", true)!,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [module], null)!;
            var rule = new BozjaRule("IncendiaryBombingBait", [20409], BozjaRuleKind.SuperiorFlight, new CircleTemplate(8));
            var native = new SuperiorFlightBombingBait(rule);
            var primary = f.Native.Actors[30];
            void Icon(ulong id, double at)
            {
                f.Frame(at, compare: false);
                source.OnEventIcon(f.Session.World.Actors.Find(id)!, 23, 999);
                native.Icon(23, primary, f.Native.Actors[id], START.AddSeconds(at));
                Compare();
            }
            void Compare()
            {
                Check(source.CurrentBaits.Count == native.Baits.Count, "SuperiorFlight bombing duplicate Icon list");
                var hints = new BossComponent.TextHints(); source.AddHints(0, f.Viewer, hints);
                var members = f.Party.Select(p => f.Native.Actors.GetValueOrDefault(p.EntityId)).OfType<BozjaActor>().Where(a => !a.Actor.Dead);
                Check(hints.Select(h => (h.Item1, h.Item2)).SequenceEqual(native.Hints(f.NativeViewer, members).Select(h => (h.Text, h.Risky))), "SuperiorFlight bombing hints ignores other baits");
                var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
                var zone = native.Navigation(f.NativeViewer);
                Check(ai.ForbiddenZones.Count == (zone == null ? 0 : 1) && ai.PredictedDamage.Count == 0, "SuperiorFlight bombing overridden AI has no generic circles or damage");
                if (zone == null) return;
                Check(ai.ForbiddenZones[0].Item2 == zone.Activation, "SuperiorFlight bombing uses raw first bait clock");
                for (var x = -275f; x < -185; x += .717f)
                    for (var z = -220f; z < -135; z += .983f)
                        Check(ai.ForbiddenZones[0].Item1.Distance(new(x, z)) == SuperiorFlightBaitTemplate.Distance(x, z),
                            "SuperiorFlight bombing exact source inset polygon contains");
            }
            Icon(101, 0); Icon(100, 1); Icon(100, 2);
            Check(native.Baits.Count == 3 && ReferenceEquals(native.Baits[1].Target, f.NativeViewer), "SuperiorFlight bombing Icon ignores targetID and keeps duplicate original actors");
            source.OnCastStarted(f.Session.World.Actors.Find(20)!, new ActorCastInfo { Action = new(ActionType.Spell, 20409) });
            native.Start(20409); Compare();
            Check(native.Baits.Count == 0, "SuperiorFlight bombing any matching Start clears all");
            native.Clear();
        }
    }
}
