using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

// Delubrum's actual cast/condition chains. Expected durations describe the
// timeline; only Timeout and overdue component conditions advance by time.
internal sealed partial class BozjaDelubrumTimeline
{
    private readonly BozjaEncounter encounter;
    private readonly List<(uint Id, float Expected, string Name, Func<bool> Ready,
        bool Overdue, uint[] Actions, Action? Enter, Action? Exit, ScriptTimelineHint Hints, float MaxOverdue)> steps = [];
    private int index;
    private DateTime entered;
    internal bool Running { get; private set; }
    internal uint? StateId => Running ? steps[index].Id : null;
    internal List<string> Diagnostics { get; } = [];

    internal BozjaDelubrumTimeline(BozjaEncounter encounter)
    {
        this.encounter = encounter;
        if (encounter.IsAlthyk) BuildAlthyk();
        else if (encounter.IsMagitekVanguard) BuildVanguard();
        else if (encounter.IsLions) Add(0, 600, "???", () => false);
        else if (encounter.IsRhalgr) BuildRhalgr();
        else if (encounter.IsByregot) BuildByregot();
        else if (encounter.IsAzeyma) BuildAzeyma();
        else if (encounter.IsNaldthal) BuildNaldthal();
        else if (encounter.IsMenphina) BuildMenphina();
        else if (encounter.IsHalone) BuildHalone();
        else if (encounter.IsThaliak) BuildThaliak();
        else if (encounter.IsNophica) BuildNophica();
        else if (encounter.IsRhalgrDestroyer) BuildRhalgrDestroyer();
        else if (encounter.IsArt) BuildArt();
        else if (encounter.IsOwain) BuildOwain();
        else if (encounter.IsRaiden) BuildRaiden();
        else if (encounter.IsVirtue) BuildVirtue();
        else if (encounter.IsSavagePhantom) BuildPhantom();
        else if (encounter.IsCriterionRokkonFirst) BuildCriterionRokkonFirst();
        else if (encounter.IsCriterionAloaloFront) BuildCriterionAloaloFront();
        else if (encounter.IsCriterionAloalo) BuildCriterionAloalo();
        else if (encounter.IsC01AssSilkie) BuildC011Silkie();
        else if (encounter.IsC01AssGladiator) BuildC012Gladiator();
        else if (encounter.IsC01AssShadowcaster) BuildC013Shadowcaster();
        else if (encounter.IsC02AmrShishio) BuildC021Shishio();
        else if (encounter.IsC02AmrGorai) BuildC022Gorai();
        else if (encounter.IsC02AmrMoko) BuildC023Moko();
        else if (encounter.IsC03AaiKetuduke) BuildC031Ketuduke();
        else if (encounter.IsC03AaiLala) BuildC032Lala();
        else if (encounter.IsC03AaiStatice) BuildC033Statice();
        else if (encounter.IsC01AmtDarya) BuildC011Darya();
        else if (encounter.IsC01AmtPari) BuildC013Pari();
        else if (encounter.IsDuel1Gabriel) BuildDuel1Gabriel();
        else if (encounter.IsDuel4Dabog) BuildDuel4Dabog();
        else if (encounter.IsDuel5Menenius) BuildDuel5Menenius();
        else if (encounter.IsLlymlaen) BuildLlymlaen();
        else if (encounter.IsOschon) BuildOschon();
        else if (encounter.IsEulogia) BuildEulogia();
        else if (encounter.IsRedGirl) BuildRedGirl();
        else if (encounter.IsDrs1) BuildDrs1();
        else if (encounter.IsDrs2) BuildDrs2();
        else if (encounter.IsDrs7) BuildDrs7();
        else if (encounter.IsDrs4) BuildDrs4();
        else if (encounter.IsDrs6) BuildDrs6();
        else if (encounter.IsDrs8) BuildDrs8();
        else if (encounter.IsEx6Byakko) BuildEx6Byakko();
        else if (encounter.IsEx7Suzaku) BuildEx7Suzaku();
        else if (encounter.IsEx8Seiryu) BuildEx8Seiryu();
        else if (encounter.IsEx1Zodiark) BuildEx1Zodiark();
        else if (encounter.IsEx2Hydaelyn) BuildEx2Hydaelyn();
        else if (encounter.IsEx3Endsinger) BuildEx3Endsinger();
        else if (encounter.IsEx4Barbariccia) BuildEx4Barbariccia();
        else if (encounter.IsEx5Rubicante) BuildEx5Rubicante();
        else if (encounter.IsEx6Golbez) BuildEx6Golbez();
        else if (encounter.IsEx7Zeromus) BuildEx7Zeromus();
        else if (encounter.IsUn1Ultima) BuildUn1Ultima();
        else if (encounter.IsUn2Sephirot) BuildUn2Sephirot();
        else if (encounter.IsUn3Sophia) BuildUn3Sophia();
        else if (encounter.IsUn4Zurvan) BuildUn4Zurvan();
        else if (encounter.IsEx1Valigarmanda) BuildEx1Valigarmanda();
        else if (encounter.IsEx2ZoraalJa) BuildEx2ZoraalJa();
        else if (encounter.IsEx3QueenEternal) BuildEx3QueenEternal();
        else if (encounter.IsEx4Zelenia) BuildEx4Zelenia();
        else if (encounter.IsEx5Necron) BuildEx5Necron();
        else if (encounter.IsEx6GuardianArkveld) BuildEx6GuardianArkveld();
        else if (encounter.IsEx7Doomtrain) BuildEx7Doomtrain();
        else if (encounter.IsEx8Enuo) BuildEx8Enuo();
        else if (encounter.IsFtb1DemonTablet) BuildFtb1DemonTablet();
        else if (encounter.IsFtb2DeadStars) BuildFtb2DeadStars();
        else if (encounter.IsFtb3MarbleDragon) BuildFtb3MarbleDragon();
        else if (encounter.IsFtb4Magitaur) BuildFtb4Magitaur();
        else if (encounter.IsBa4ProtoOzma) BuildBa4ProtoOzma();
        else if (encounter.IsM01SBlackCat) BuildM01SBlackCat();
        else if (encounter.IsM02SHoneyBLovely) BuildM02SHoneyBLovely();
        else if (encounter.IsM03SBruteBomber) BuildM03SBruteBomber();
        else if (encounter.IsM04SWickedThunder) BuildM04SWickedThunder();
        else if (encounter.IsM05SDancingGreen) BuildM05SDancingGreen();
        else if (encounter.IsM06SSugarRiot) BuildM06SSugarRiot();
        else if (encounter.IsM07SBruteAbombinator) BuildM07SBruteAbombinator();
        else if (encounter.IsM08SHowlingBlade) BuildM08SHowlingBlade();
        else if (encounter.IsM09SVampFatale) BuildM09SVampFatale();
        else if (encounter.IsM10STheXtremes) BuildM10STheXtremes();
        else if (encounter.IsM11STheTyrant) BuildM11STheTyrant();
        else if (encounter.IsM12SLindwurm) BuildM12SLindwurm();
        else if (encounter.IsM12S2TheLindwurm) BuildM12S2TheLindwurm();
        else if (encounter.IsCh01CloudOfDarkness) BuildCh01CloudOfDarkness();
        else if (encounter.IsUWU) BuildUWU();
        else if (encounter.IsUCOB) BuildUCOB();
        else if (encounter.IsTEA) BuildTEA();
        else if (encounter.IsTOP) BuildTOP();
        else if (encounter.IsDSW1) BuildDSW1();
        else if (encounter.IsDSW2) BuildDSW2();
        else if (encounter.IsFRU) BuildFRU();
        else if (encounter.IsDMU) BuildDMU();
        else if (encounter.IsP1SErichthonios) BuildP1SErichthonios();
        else if (encounter.IsP2SHippokampos) BuildP2SHippokampos();
        else if (encounter.IsP3SPhoinix) BuildP3SPhoinix();
        else if (encounter.IsP4S1Hesperos) BuildP4S1Hesperos();
        else if (encounter.IsP4S2Hesperos) BuildP4S2Hesperos();
        else if (encounter.IsP5SProtoCarbuncle) BuildP5SProtoCarbuncle();
        else if (encounter.IsP6SHegemone) BuildP6SHegemone();
        else if (encounter.IsP7SAgdistis) BuildP7SAgdistis();
        else if (encounter.IsP8S1Hephaistos) BuildP8S1Hephaistos();
        else if (encounter.IsP8S2Hephaistos) BuildP8S2Hephaistos();
        else if (encounter.IsP9SKokytos) BuildP9SKokytos();
        else if (encounter.IsP10SPandaemonium) BuildP10SPandaemonium();
        else if (encounter.IsP11SThemis) BuildP11SThemis();
        else if (encounter.IsP12S1Athena) BuildP12S1Athena();
        else if (encounter.IsP12S2PallasAthena) BuildP12S2PallasAthena();
        else BuildDahu();
    }

    private void BuildPhantom()
    {
        Cast(0, 7.1f, 4, [22461]);
        Add(2, .7f, "Raidwide", () => encounter.PhantomAgonyCount > 0, true,
            enter: () => encounter.ActivatePhantom("MaledictionOfAgony"),
            exit: () => encounter.DeactivatePhantom("MaledictionOfAgony"));
        Miasma(0x10000, 4.5f);
        Miasma(0x20000, 3);
        Cast(0x30000, .4f, 3, [22464]);
        Add(0x30010, 1, "Boss disappears", () => encounter.Primary?.Actor.Targetable == false,
            hints: ScriptTimelineHint.DowntimeStart);
        Add(0x30020, 3, "Adds appear", () => encounter.PhantomActiveBloody.Any(), true,
            enter: () =>
            {
                encounter.ActivatePhantom("BloodyWraith");
                encounter.ActivatePhantom("MistyWraith");
            });
        Start(0x30030, 2.1f, [22465]);
        Add(0x30040, 43, "Adds resolve", () => Elapsed >= 43);
        Add(0xFF0000, 100, "???", () => false);
    }

    internal float CurrentExpected => index >= 0 && index < steps.Count ? steps[index].Expected : 0f;
    internal uint CurrentId => Running && index >= 0 && index < steps.Count ? steps[index].Id : 0u;

    internal DateTime NextTransitionWithFlag(ScriptTimelineHint flag)
    {
        if (!Running) return DateTime.MaxValue;
        var time = entered;
        for (var i = index; i < steps.Count; ++i)
        {
            time = time.AddSeconds(steps[i].Expected);
            if ((steps[i].Hints & flag) == flag)
                return time;
        }
        return DateTime.MaxValue;
    }

    private float Elapsed => (float)(encounter.Now - entered).TotalSeconds;

    internal void Begin()
    {
        index = 0;
        entered = encounter.Now;
        Running = true;
        if (encounter.IsSavagePhantom) encounter.ActivatePhantom("ArenaChange");
        if (encounter.IsM01SBlackCat) encounter.ActivateDawntrailSavageRule("ArenaChanges");
        if (encounter.IsM06SSugarRiot) encounter.ActivateDawntrailSavageRule("ColorRiot");
        if (encounter.IsM09SVampFatale) encounter.ActivateDawntrailSavageRule("ArenaChanges");
        if (encounter.IsCh01CloudOfDarkness) encounter.ActivateDawntrailChaoticRule("ArenaChanges");
        if (encounter.IsUWU)
        {
            switch (encounter.StormbloodUltimatePhase)
            {
                case 0:
                    encounter.ActivateStormbloodUltimateRule("P1Plumes");
                    encounter.ActivateStormbloodUltimateRule("P1PlumeShield");
                    encounter.ActivateStormbloodUltimateRule("P1Gigastorm");
                    encounter.ActivateStormbloodUltimateRule("P1GreatWhirlwind");
                    break;
                case 1:
                    encounter.ActivateStormbloodUltimateRule("P2Nails");
                    encounter.ActivateStormbloodUltimateRule("P2InfernalFetters");
                    encounter.ActivateStormbloodUltimateRule("P2SearingWind");
                    break;
                case 2:
                    encounter.ActivateStormbloodUltimateRule("P3Geocrush2");
                    break;
            }
        }
        if (encounter.IsUCOB)
        {
            switch (encounter.StormbloodUltimatePhase)
            {
                case 0:
                    encounter.ActivateStormbloodUltimateRule("Hatch");
                    encounter.ActivateStormbloodUltimateRule("P1Twister");
                    break;
                case 1:
                    encounter.ActivateStormbloodUltimateRule("P1LiquidHell");
                    break;
                case 5:
                    encounter.ActivateStormbloodUltimateRule("P5Exaflare");
                    break;
            }
        }
        if (encounter.IsDSW2 && encounter.StormbloodUltimatePhase == 4)
            encounter.ActivateStormbloodUltimateRule("P5Surrender");
        if (encounter.IsTEA && encounter.StormbloodUltimatePhase == 0)
            encounter.ActivateStormbloodUltimateRule("P1HandOfPain");
        if (encounter.IsP2SHippokampos) encounter.ActivateEndwalkerSavageRule("SewageDeluge");
        if (encounter.IsP9SKokytos) encounter.ActivateEndwalkerSavageRule("ArenaChanges");
        if (encounter.IsP10SPandaemonium) encounter.ActivateEndwalkerSavageRule("Border");
        if (encounter.IsEx4Barbariccia) encounter.ActivateEwExRule("StiffBreeze");
        if (encounter.IsUn2Sephirot && encounter.EndwalkerExtremePhase == 1)
        {
            encounter.ActivateEwExRule("P2GenesisCochma");
            encounter.ActivateEwExRule("P2GenesisBinah");
        }
        else if (encounter.IsUn2Sephirot && encounter.EndwalkerExtremePhase == 2)
            encounter.ActivateEwExRule("P3Yesod");
        else if (encounter.IsUn4Zurvan && encounter.EndwalkerExtremePhase == 0)
            encounter.ActivateEwExRule("P2Eidos");
        if (encounter.IsDuel1Gabriel)
        {
            encounter.ActivateDuelRule("MagitekCannonVoidzone");
            encounter.ActivateDuelRule("MagitekMissile");
        }
        else if (encounter.IsDuel5Menenius)
        {
            encounter.ActivateDuelRule("ReactiveMunition");
            encounter.ActivateDuelRule("GunberdShot");
            encounter.ActivateDuelRule("LargeGigaTempest");
            encounter.ActivateDuelRule("SmallGigaTempest");
            encounter.ActivateDuelRule("RuinationExaflare");
            encounter.ActivateDuelRule("ProactiveMunition");
            encounter.ActivateDuelRule("MagitekImpetus");
            encounter.ActivateDuelRule("BlueHiddenMines");
            encounter.ActivateDuelRule("RedHiddenMines");
        }
        steps[0].Enter?.Invoke();
    }

    internal void Stop()
    {
        if (Running) steps[index].Exit?.Invoke();
        Running = false;
        if (encounter.IsSavagePhantom) encounter.ClearPhantomComponents();
        else if (encounter.IsSavageDahu) encounter.ClearDahuComponents();
        else if (encounter.IsBozjaDuelP2) encounter.ClearDuelTimelineComponents();
        else if (encounter.IsOwain) encounter.SetOwainImbas(false);
    }

    internal void Update()
    {
        if (!Running) return;
        if (!encounter.IsAlthyk && !encounter.IsCriterionRokkonFirst && !encounter.IsOschon && !encounter.IsRedGirl && !encounter.IsDrsPart1 && !encounter.IsDrsPart2 && !encounter.IsStormbloodExtreme && !encounter.IsEndwalkerExtreme && !encounter.IsForkedBlood && !encounter.IsDawntrailSavage && !encounter.IsDawntrailChaotic && !encounter.IsStormbloodUltimate && !encounter.IsEndwalkerSavage && (encounter.Primary is not { Destroyed: false, Actor.Dead: false }
            || encounter.Primary.Actor.Hp == 0 && !(encounter.IsRaiden && encounter.RaidenPhase == 0)))
        {
            Stop();
            return;
        }
        while (index + 1 < steps.Count)
        {
            var step = steps[index];
            var ready = step.Ready();
            if (!ready && (!step.Overdue || Elapsed < step.Expected + step.MaxOverdue)) break;
            if (!ready) Diagnostics.Add($"State {step.Id:X}: transition triggered because of overdue");
            if (step.Actions.Length > 0 && encounter.Primary?.Actor.Cast is { } cast
                && !step.Actions.Contains(cast.ActionId))
                Diagnostics.Add($"State {step.Id:X}: unexpected cast start: got {cast.ActionId}");
            step.Exit?.Invoke();
            ++index;
            entered = encounter.Now;
            steps[index].Enter?.Invoke();
        }
    }

    internal ScriptTimeline? Capture()
    {
        if (!Running) return null;
        var end = encounter.Now.AddSeconds(-Math.Min(Elapsed, steps[index].Expected));
        var entries = new List<ScriptTimelineEntry>();
        for (var i = index; i < Math.Min(steps.Count, index + 16); ++i)
        {
            var step = steps[i];
            end = end.AddSeconds(step.Expected);
            var hints = step.Hints;
            if (encounter.IsSavagePhantom && step.Id == 2) hints |= ScriptTimelineHint.Raidwide;
            if (encounter.IsSavagePhantom && step.Id == 0x30020) hints |= ScriptTimelineHint.DowntimeEnd;
            if (i + 1 < steps.Count && (step.Id & 0xFFFF0000) == (steps[i + 1].Id & 0xFFFF0000))
                hints |= ScriptTimelineHint.GroupWithNext;
            var comment = encounter.IsMagitekVanguard ? VanguardComment(step.Id) : "";
            entries.Add(new(step.Id, step.Name, comment, end, hints));
            if (encounter.IsAlthyk && step.Id == 0x10) break;
        }
        var phase = encounter.IsHalone ? encounter.HalonePhase : encounter.IsRaiden ? encounter.RaidenPhase : encounter.IsOschon || encounter.IsRedGirl ? encounter.AllianceFinishPhase : encounter.IsDrsPart1 ? encounter.DrsPart1Phase : encounter.IsDrsPart2 ? encounter.DrsPart2Phase : encounter.IsStormbloodExtreme ? encounter.StormbloodExtremePhase : encounter.IsEndwalkerExtreme ? encounter.EndwalkerExtremePhase : encounter.IsForkedBlood ? encounter.ForkedBloodPhase : encounter.IsDawntrailSavage ? encounter.DawntrailSavagePhase : 0;
        var phaseName = (encounter.IsCriterionAloaloFront || encounter.IsCriterionAloalo || encounter.IsC01Ass || encounter.IsC02Amr || encounter.IsC03Aai || encounter.IsC01Amt || encounter.IsNophica || encounter.IsThaliak || encounter.IsBaldesion || encounter.IsRhalgr || encounter.IsByregot || encounter.IsAzeyma || encounter.IsNaldthal || encounter.IsMenphina || encounter.IsRhalgrDestroyer || encounter.IsBozjaDuelP2 || encounter.IsLlymlaen || encounter.IsEulogia) ? "Boss death" : encounter.Definition.Name;
        if (encounter.IsHalone) phaseName = phase == 0 ? "Before adds" : "Boss death";
        if (encounter.IsOschon || encounter.IsM08SHowlingBlade) phaseName = phase == 0 ? "P1" : "P2";
        if (encounter.IsRedGirl) phaseName = "";
        if (encounter.IsCriterionRokkonFirst)
        {
            phase = encounter.CriterionRokkonPhase;
            phaseName = phase == 0 ? "" : "Boss death";
        }
        if (encounter.IsLions || encounter.IsAlthyk) phaseName = "Single phase";
        if (encounter.IsMagitekVanguard) phaseName = "Boss death";
        if (encounter.IsRaiden && phase == 0) phaseName = "P1";
        if (encounter.IsFtb2DeadStars) phaseName = "";
        else if (encounter.IsFtb1DemonTablet || encounter.IsFtb3MarbleDragon) phaseName = "Boss death";
        return new(phase, phaseName, Elapsed, encounter.Now, entries);
    }

    private void Add(uint id, float expected, string name, Func<bool> ready, bool overdue = false,
        uint[]? actions = null, Action? enter = null, Action? exit = null, ScriptTimelineHint hints = default,
        float maxOverdue = 1)
        => steps.Add((id, expected, name, ready, overdue, actions ?? [], enter, exit, hints, maxOverdue));

    private void Start(uint id, float expected, uint[] actions, Action? enter = null)
        => Add(id, expected, "", () => encounter.Primary?.Actor.Cast != null, actions: actions, enter: enter,
            hints: ScriptTimelineHint.BossCastStart);

    private void RawCast(uint id, float delay, float duration, uint[] actions, string name,
        ScriptTimelineHint hints = default, Action? enter = null)
    {
        Start(id, delay, actions);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null,
            enter: enter, hints: hints | ScriptTimelineHint.BossCastEnd);
    }

    private void Cast(uint id, float delay, float duration, uint[] actions, Action? enter = null, string name = "", Action? exit = null)
    {
        Start(id, delay, actions);
        Add(id + 1, duration, name, () => encounter.Primary?.Actor.Cast == null, enter: enter, exit: exit,
            hints: ScriptTimelineHint.BossCastEnd);
    }

    private void Miasma(uint id, float delay)
    {
        Cast(id, delay, 3, [22450], () =>
        {
            encounter.ActivatePhantom("CreepingMiasma");
            encounter.ActivatePhantom("LingeringMiasma");
            encounter.ActivatePhantom("SwirlingMiasma");
            encounter.ActivatePhantom("MiasmaCounter");
        });
        Cast(id + 0x10, 7.1f, 9, [22451, 23022], name: "Miasma start");
        Add(id + 0x20, 22.2f, "Miasma resolve", () => encounter.PhantomMiasmaCount >= 8, true,
            exit: () =>
            {
                encounter.DeactivatePhantom("CreepingMiasma");
                encounter.DeactivatePhantom("LingeringMiasma");
                encounter.DeactivatePhantom("SwirlingMiasma");
                encounter.DeactivatePhantom("MiasmaCounter");
            });
    }

    private Action EnterDahu(params string[] names) => () =>
    {
        foreach (var name in names) encounter.ActivateDahu(name);
    };

    private Action ExitDahu(params string[] names) => () =>
    {
        foreach (var name in names) encounter.DeactivateDahu(name);
    };

    private void DahuCondition(uint id, float expected, string component, Func<bool> condition, string name = "",
        Action? enter = null, Action? exit = null, float maxOverdue = 1)
        => Add(id, expected, name, () => !encounter.DahuHas(component) || condition(), true,
            enter: enter, exit: exit, maxOverdue: maxOverdue);

    private void BuildDahu()
    {
        DahuCondition(0, 10.3f, "FallingRock", () => encounter.DahuCasters("FallingRock") > 0,
            "Rocks 1 bait", EnterDahu("FallingRock"));
        Cast(0x10, 9.5f, 3, [22387], EnterDahu("HotCharge"), "Charge 1", ExitDahu("HotCharge"));
        Cast(0x20, 1.8f, 3, [22387], EnterDahu("HotCharge"), "Charge 2", ExitDahu("HotCharge", "FallingRock"));
        Cast(0x30, 1.8f, 5, [22388], EnterDahu("Firebreathe"), "Cone", ExitDahu("Firebreathe"));
        DahuCondition(0x10000, 14.5f, "HeadDown", () => encounter.DahuCasters("HeadDown") > 0,
            "Add charges begin", EnterDahu("HeadDown"));
        DahuSpit(0x10100, 4.8f);
        DahuShockwave(0x10200, 3.2f);
        DahuCondition(0x10300, 1, "HeadDown", () => encounter.DahuCasters("HeadDown") == 0,
            "Add charges resolve", exit: ExitDahu("HeadDown"), maxOverdue: 5);
        Cast(0x10400, 1.6f, 5, [22375], EnterDahu("HuntersClaw", "FeralHowl"));
        DahuCondition(0x10410, 2.1f, "FeralHowl", () => encounter.DahuCount("FeralHowl") > 0,
            "Knockback", exit: ExitDahu("FeralHowl"));
        DahuCondition(0x10420, 1.4f, "HuntersClaw", () => encounter.DahuCount("HuntersClaw") > 0,
            "Add aoes", exit: ExitDahu("HuntersClaw"));
        DahuRotation(0x20000, 1.6f);
        Add(0x30000, 7.4f, "Adds appear", () => encounter.DahuCrowned.Any(a => a.Actor.Targetable), true);
        DahuCondition(0x40000, 37, "FallingRock", () => encounter.DahuCasters("FallingRock") > 0,
            "Rocks 1 bait", EnterDahu("FallingRock"));
        DahuCondition(0x40001, .2f, "HeadDown", () => encounter.DahuCasters("HeadDown") > 0,
            "Add charges begin", EnterDahu("HeadDown"));
        DahuShockwave(0x40100, 3.9f);
        DahuSpit(0x40200, 2.5f, ["FallingRock", "HeadDown"]);
        DahuCondition(0x40300, 1, "Burn", () => encounter.DahuBurns.Count > 0, enter: EnterDahu("Burn"));
        Cast(0x40400, .1f, 5, [22392], EnterDahu("HuntersClaw", "HystericAssault"));
        DahuCondition(0x40310, .9f, "HystericAssault", () => encounter.DahuCount("HystericAssault") > 0,
            "Knockback", exit: ExitDahu("HystericAssault"));
        DahuCondition(0x40320, 2.2f, "Burn", () => encounter.DahuCount("Burn") > 0,
            "Flares", exit: ExitDahu("Burn"));
        DahuCondition(0x40330, .4f, "HuntersClaw", () => encounter.DahuCount("HuntersClaw") > 0,
            "Add aoes", exit: ExitDahu("HuntersClaw"));
        DahuRotation(0x50000, 6.1f, true);
        Add(0xFF0000, 100, "???", () => false);
    }

    private void DahuSpit(uint id, float delay, string[]? extraExit = null)
    {
        Start(id, delay, [22390], EnterDahu("SpitFlame"));
        Add(id + 1, 8, "", () => encounter.Primary?.Actor.Cast == null, hints: ScriptTimelineHint.BossCastEnd);
        DahuCondition(id + 0x10, 3.7f, "SpitFlame", () => encounter.DahuCasters("SpitFlame") == 0,
            "Spits resolve", exit: ExitDahu(["SpitFlame", .. (extraExit ?? [])]));
    }

    private void DahuShockwave(uint id, float delay)
    {
        Cast(id, delay, 3, [22383, 22384], EnterDahu("Shockwave"), "Shockwave 1");
        Cast(id + 0x10, 1.6f, 1, [22385, 22386], name: "Shockwave 2", exit: ExitDahu("Shockwave"));
    }

    private void DahuRotation(uint id, float delay, bool withHeadDown = false)
    {
        Start(id, delay, [22379], EnterDahu("FirebreatheRotating"));
        Add(id + 1, 5, "", () => encounter.Primary?.Actor.Cast == null,
            enter: withHeadDown ? EnterDahu("HeadDown") : null, hints: ScriptTimelineHint.BossCastEnd);
        for (var count = 1; count <= 5; ++count)
        {
            var wanted = count;
            var name = "";
            if (count == 1) name = "Cone 1";
            if (count == 5) name = "Cone 5";
            DahuCondition(id + 0xFu + (uint)count, count == 1 ? .7f : 2,
                "FirebreatheRotating", () => encounter.NumDahuRotations >= wanted,
                name,
                exit: count == 5 ? ExitDahu(withHeadDown ? ["FirebreatheRotating", "HeadDown"] : ["FirebreatheRotating"]) : null);
        }
    }
}
