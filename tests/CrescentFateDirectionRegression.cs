using System.Numerics;
using BossMod;
using MasterPlayer.Mechanics.Fates;

internal static partial class CrescentFateVariantRegression
{
    private static void RunDirectionCombos(Action<string, Action> run)
    {
        run("Crescent DirectionCombos twelve source components standard cold hot and activation order", DirectionStandard);
        run("Crescent DirectionCombos Chimera three rotating pairs source identity sequence clocks pruning and lifecycle", DirectionBreaths);
        run("Crescent DirectionCombos Chimera ice orbs dynamic dead destroy and retained Ram strict hold", DirectionOrbs);
        run("Crescent DirectionCombos Machetaur eight telegraphs FIFO sticky promotion cap fallback duplicate and TTL", DirectionSwipes);
        run("Crescent DirectionCombos Machetaur sorted tremor source actor transforms stable view unstable effect sort", DirectionTremors);
    }

    private static void DirectionStandard()
    {
        foreach (var name in new[] { "RegnantChimera", "Machetaur" })
            foreach (var rule in CrescentFateCatalog.Definitions.Single(d => d.Name == name).Rules
                .Where(r => r.Kind is CrescentFateRuleKind.Aoe or CrescentFateRuleKind.Raidwide))
                foreach (var action in rule.Actions)
                    foreach (var cold in new[] { false, true })
                    {
                        using var f = new Fixture(name, !cold);
                        f.Cast(action); if (cold) f.Activate();
                        f.Compare("ordinary first");
                        Check(f.Model.Definition.Rules.Select(r => r.Component).SequenceEqual(
                            f.Module.Components.Select(c => c.GetType().Name)), "Direction source complete activation order");
                        f.Cast(action, 3, 4); f.Compare("ordinary second");
                        f.Effect(action, 2); f.Compare("ordinary Effect");
                        f.End(); f.Compare("ordinary first Finish");
                        f.Advance(30); f.Compare("ordinary no TTL");
                        f.End(3); f.Compare("ordinary last Finish");
                    }
    }

    private static void DirectionBreaths()
    {
        foreach (var first in new uint[] { 48629,48631,50111,50112 })
            foreach (var cold in new[] { false,true })
            {
                using var f = new Fixture("RegnantChimera", !cold);
                var rule=f.Model.Definition.Rules.Single(r=>r.Kind==CrescentFateRuleKind.OrderedBreath && r.Actions.Contains(first));
                f.Cast(first);
                if(cold) f.Activate();
                f.Compare("first sequence");
                f.End(); f.Compare("Finish retains predictions");
                f.Cast(first,3,5); f.Compare("second caster replacement scope");
                var group=f.Model.Casts.Where(c=>ReferenceEquals(c.Rule,rule)).ToArray();
                Check(group.Length==(rule.Component=="Duobreath"?4:3),"Chimera replacement per source vs whole component");
                f.Effect(rule.Actions.Last(),2,22); f.Compare("wrong original ID reserves sequence");
                f.Effect(first,3,22); f.Compare("component duplicate ignored");
                f.Effect(first,3,0); f.Compare("zero effect exact action actor");
                f.Effect(rule.Actions.Last(),3,23); f.Compare("out of order action removes matching only");
                var firstRemaining=f.Model.Casts.First(c=>ReferenceEquals(c.Rule,rule)).Activation;
                f.Advance((firstRemaining.AddSeconds(.75d)-f.Now).TotalSeconds);
                f.Compare("exact expiry inclusive retains");
                f.Advance(.0000001); f.Compare("one tick expiry");
                f.End(3); f.Cast(first,2); f.Compare("Start does not reset sequence dedup");
                f.Effect(first,2,22); f.Compare("old sequence still ignored");
                f.Set(2,a=>a with {Dead=true}); f.World.Execute(new ActorState.OpDead(2,true));
                f.Sync(); f.Compare("death removes ID");
                f.Set(2,a=>a with {Dead=false}); f.World.Execute(new ActorState.OpDead(2,false));
                f.End(); f.Cast(first,2); f.Compare("revived next Start");
                f.World.Execute(new ActorState.OpDestroy(2)); f.Actors.RemoveAll(a=>a.Id==2);
                f.Sync(); f.Compare("destroy removes actor ID");
            }
        foreach(var action in new uint[]{48629,48631,50111,50112})
        {
            using var f=new Fixture("RegnantChimera",false);
            f.Cast(action,happened:true); f.Activate(); f.Compare("cold already happened skipped");
            Check(!f.Model.Casts.Any(c=>c.Rule.Kind==CrescentFateRuleKind.OrderedBreath),"Chimera cold EffectSeen produces no sequence");
        }
        foreach (var action in new uint[] { 48629,48631,50111,50112 })
        {
            using var f = new Fixture("RegnantChimera", false);
            f.Cast(action);
            f.Set(2, a => a with { Dead = true });
            f.World.Execute(new ActorState.OpDead(2, true));
            f.Sync();
            f.Activate();
            f.Compare("cold dead nonprimary casts before death broadcast");
            Check(!f.Model.Casts.Any(c => c.Rule.Kind == CrescentFateRuleKind.OrderedBreath),
                "Chimera cold death must remove original helper predictions");
        }
    }

    private static void DirectionOrbs()
    {
        using var f=new Fixture("RegnantChimera");
        f.Add(f.Value(2) with{Id=10,Oid=0x4C80}); f.Sync(); f.Compare("orb live without cast");
        f.Set(10,a=>a with {Position=new(108.25f,0,104.125f),Rotation=1});
        f.Actor(10).PosRot=new(f.Value(10).Position,1); f.Sync(); f.Compare("orb follows position zero orientation");
        f.Set(10,a=>a with {Dead=true}); f.World.Execute(new ActorState.OpDead(10,true)); f.Sync(); f.Compare("orb dead hidden");
        f.Set(10,a=>a with {Dead=false}); f.World.Execute(new ActorState.OpDead(10,false)); f.Sync(); f.Compare("orb revived visible");
        f.World.Execute(new ActorState.OpDestroy(10)); f.Actors.RemoveAll(a=>a.Id==10); f.Sync(); f.Compare("orb destroyed hidden");
        f.Cast(48633); var activation=f.Native("RamsVoice").Single().Activation;
        f.End(); f.Compare("Ram real Finish retained");
        f.Advance((activation.AddSeconds(2.25d)-f.Now).TotalSeconds); f.Compare("Ram strict hold exact");
        Check(f.Native("RamsVoice").Length==1,"Ram equal hold deadline retained");
        f.Advance(.0000001,false); f.Compare("Ram query does not prune before Update");
        f.Update(); f.Compare("Ram next Update clears");
        Check(f.Native("RamsVoice").Length==0,"Ram strict after hold removed");
    }

    private static void DirectionSwipes()
    {
        foreach(var cold in new[]{false,true})
            foreach(var visual in new[]{false,true})
            {
                using var f=new Fixture("Machetaur",!cold);
                if(visual) f.Cast(47600,1,10);
                for(ulong id=10;id<19;++id)
                {
                    f.Add(f.Value(2) with {Id=id,Position=new(100+(int)id,0,90+(int)id)});
                    f.Cast(47601,id,1);
                }
                if(cold) f.Activate();
                f.Compare("eight cap and visual or fallback clock");
                TwinRawQueue(f,"OctupleSwipe");
                Check(f.Model.Casts.Count(c=>c.Rule.Kind==CrescentFateRuleKind.OctupleSwipe)==8,"Octuple exactly eight");
                f.Effect(47604,3,41); f.Compare("first effect promotes"); TwinRawQueue(f,"OctupleSwipe");
                f.Effect(47605,3,41); f.Compare("cross action duplicate ignored"); TwinRawQueue(f,"OctupleSwipe");
                f.Effect(47602); f.Compare("zero FIFO"); TwinRawQueue(f,"OctupleSwipe");
                var head=f.Native("OctupleSwipe")[0].Activation;
                f.Advance((head.AddSeconds(1d)-f.Now).TotalSeconds,false);
                f.Compare("query exact TTL retained"); TwinRawQueue(f,"OctupleSwipe");
                f.Advance(.0000001,false); f.Compare("query strict TTL mutates and promotes"); TwinRawQueue(f,"OctupleSwipe");
                f.Cast(47600,1,20); f.Compare("visual resets queue");
                f.End(10); f.Cast(47601,10); f.Compare("telegraph after reset");
                f.Effect(47604,3,41); f.Compare("visual did not reset seen sequences");
                f.Advance(100); f.Compare("all expired");
            }
        using var skipped=new Fixture("Machetaur",false);
        skipped.Cast(47600,1,happened:true); skipped.Cast(47601,2,happened:true);
        skipped.Activate(); skipped.Compare("cold happened visual and telegraph");
        Check(skipped.Native("OctupleSwipe").Length==0,"Octuple ignores cold happened");
    }

    private static void DirectionTremors()
    {
        foreach(var cold in new[]{false,true})
        {
            using var f=new Fixture("Machetaur",!cold);
            var actions=new uint[]{47609,47607,47608};
            for(var i=0;i<9;++i)
            {
                var id=(ulong)(10+i); f.Add(f.Value(2) with {Id=id});
                f.Cast(actions[i%3],id,(i%3)+2);
            }
            if(cold) f.Activate();
            f.Compare("stable sorted visible copies");
            var source=f.Model.Casts.Where(c=>c.Rule.Kind==CrescentFateRuleKind.SortedTremor).ToArray();
            Check(source.Length==9 && source.All(c=>c.Risky && !c.Danger && !c.AoeColor),
                "Tremor query must not mutate raw hidden fields");
            Check(source.All(c=>c.Origin==f.Value(c.Source.Actor.Id).Position
                && c.Rotation==f.Value(c.Source.Actor.Id).Rotation),"Tremor uses actor transforms not spell");
            f.Advance(100); f.Compare("no TTL");
            for(var i=0;i<9;++i)
            {
                f.Effect(actions[i%3],3,9); f.Compare("same sequence still sorts and removes head "+i);
            }
            Check(f.Native("FocusedTremorCircle").Length==0,"Tremor does not deduplicate sequence");
        }
    }
}
