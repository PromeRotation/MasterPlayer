using MasterPlayer.Replay;
using MasterPlayer.Scripting;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaDelubrumTimeline
{
    private void BuildFtb1DemonTablet()
    {
        encounter.ActivateForkedBloodRule("ArenaChanges");

        DemonicDarkII(0x00000u, 10f);
        RayOfDangersNearExpulsionAfar(0x10000u, 15.8f);
        RayOfDangersNearExpulsionAfar(0x20000u, 13.2f);
        OccultChisel(0x30000u, 14.1f);
        DemonographOfDangersNearExpulsionAfar(0x40000u, 16.7f);
        Rotation(0x50000u, 14.1f);
        CometeorOfDangersNearExpulsionAfar(0x60000u, 5.1f);
        Rotation(0x70000u, 14.4f);
        Summon(0x80000u, 15.1f);
        GravityOfDangersNearExpulsionAfar(0x90000u, 45f);
        Rotation(0xA0000u, 15f);
        CometeorOfDangersNearExpulsionAfar(0xB0000u, 5.1f);
        RayOfDangersNearExpulsionAfar(0xC0000u, 16f);
        OccultChisel(0xD0000u, 14.2f);
        DemonicDarkII(0xE0000u, 11.9f);
        Add(0xF0000u, 22.3f, "Enrage", () => false);

        void DemonicDarkII(uint id, float delay) =>
            FbCond(id, delay, "Raidwide", () => encounter.ftb1Dark2Casts != 0,
                enter: () => encounter.ActivateForkedBloodRule("DemonicDarkII"),
                exit: () => encounter.DeactivateForkedBloodRule("DemonicDarkII"),
                hints: ScriptTimelineHint.Raidwide);

        void RayOfDangersNearExpulsionAfar(uint id, float delay) =>
            FbCond(id, delay, "Rect AOEs + maybe Knockback", () => encounter.FbCount("RayOfIgnorance") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("RayOfIgnorance");
                    encounter.ActivateForkedBloodRule("LandingKnockback");
                    encounter.ActivateForkedBloodRule("LandingMedium");
                    encounter.ActivateForkedBloodRule("LandingSmall");
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("LandingKnockback");
                    encounter.DeactivateForkedBloodRule("LandingMedium");
                    encounter.DeactivateForkedBloodRule("LandingSmall");
                    encounter.DeactivateForkedBloodRule("RayOfIgnorance");
                });

        void OccultChisel(uint id, float delay) =>
            FbCond(id, delay, "Tankbusters", () => encounter.FbCount("OccultChisel") != 0,
                enter: () => encounter.ActivateForkedBloodRule("OccultChisel"),
                exit: () => encounter.DeactivateForkedBloodRule("OccultChisel"),
                hints: ScriptTimelineHint.Tankbuster);

        void DemonographOfDangersNearExpulsionAfar(uint id, float delay)
        {
            FbCond(id, delay, "Rect AOEs + maybe Knockback", () => encounter.FbCount("LandingSmall") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("RayOfIgnorance");
                    encounter.ActivateForkedBloodRule("DemonographTowers");
                    encounter.ActivateForkedBloodRule("LandingKnockback");
                    encounter.ActivateForkedBloodRule("LandingMedium");
                    encounter.ActivateForkedBloodRule("LandingSmall");
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("LandingKnockback");
                    encounter.DeactivateForkedBloodRule("LandingMedium");
                    encounter.DeactivateForkedBloodRule("LandingSmall");
                    encounter.DeactivateForkedBloodRule("RayOfIgnorance");
                });
            FbCond(id + 0x10u, 4.5f, "Towers resolve", () => encounter.FbCount("DemonographTowers") != 0,
                exit: () => encounter.DeactivateForkedBloodRule("DemonographTowers"),
                hints: ScriptTimelineHint.Tankbuster);
        }

        void Rotation(uint id, float delay)
        {
            FbCond(id, delay, "Boss rotates 1", () => encounter.FbCount("RotationBig") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("LacunateStream");
                    encounter.ActivateForkedBloodRule("RotationBig");
                    encounter.ActivateForkedBloodRule("RotationSmall");
                });
            FbCond(id + 0x10u, 12.1f, "Boss rotates 2", () => encounter.FbCount("RotationBig") == 4,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("RotationBig");
                    encounter.DeactivateForkedBloodRule("RotationSmall");
                });
            FbCond(id + 0x20u, 4.2f, "Half-room cleave start", () => encounter.FbCount("LacunateStream") == 1);
            FbCond(id + 0x30u, 4.2f, "Half-room cleave end", () => encounter.FbCount("LacunateStream") == 5,
                exit: () => encounter.DeactivateForkedBloodRule("LacunateStream"));
        }

        void CometeorOfDangersNearExpulsionAfar(uint id, float delay)
        {
            FbCond(id, delay, "Baited meteors appear", () => encounter.ftb1CometeorBaits.Count != 0,
                enter: () => encounter.ActivateForkedBloodRule("PortentousCometeorBait"));
            FbCond(id + 0x10u, 10.5f, "Rect AOEs + maybe Knockback", () => encounter.FbCount("LandingSmall") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("PortentousComet");
                    encounter.ActivateForkedBloodRule("RayOfIgnorance");
                    encounter.ActivateForkedBloodRule("LandingKnockback");
                    encounter.ActivateForkedBloodRule("PortentousCometKnockback");
                    encounter.ActivateForkedBloodRule("LandingMedium");
                    encounter.ActivateForkedBloodRule("LandingSmall");
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("LandingKnockback");
                    encounter.DeactivateForkedBloodRule("RayOfIgnorance");
                    encounter.DeactivateForkedBloodRule("LandingMedium");
                    encounter.DeactivateForkedBloodRule("LandingSmall");
                });
            FbCond(id + 0x20u, 1.7f, "Baits resolve", () => encounter.ftb1CometeorBaits.Count == 0,
                enter: () => encounter.ActivateForkedBloodRule("PortentousCometeor"),
                exit: () => encounter.DeactivateForkedBloodRule("PortentousCometeorBait"));
            FbCond(id + 0x30u, 5f, "Knockback stacks resolve", () => encounter.ftb1CometFinishedStacks == 4,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("PortentousComet");
                    encounter.DeactivateForkedBloodRule("PortentousCometKnockback");
                });
            FbCond(id + 0x40u, 7f, "Comet AOEs resolve", () => encounter.FbCount("PortentousCometeor") != 0,
                exit: () => encounter.DeactivateForkedBloodRule("PortentousCometeor"));
        }

        void Summon(uint id, float delay)
        {
            FbCond(id, delay, "Rect AOE and add phase starts", () => encounter.FbCount("Summon") != 0,
                enter: () => encounter.ActivateForkedBloodRule("Summon"),
                exit: () => encounter.DeactivateForkedBloodRule("Summon"));
            FbCond(id + 0x10u, 1f, "Adds targetable", () => Ftb1DemonsActive(),
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("DarkDefenses");
                    encounter.ActivateForkedBloodRule("SummonedDemons");
                });
            FbCond(id + 0x20u, 45f, "Add phase end", () => !Ftb1DemonsActive(),
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("DarkDefenses");
                    encounter.DeactivateForkedBloodRule("SummonedDemons");
                });
        }

        bool Ftb1DemonsActive()
            => encounter.Actors.Values.Any(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid is 0x470Bu or 0x470Cu);

        void GravityOfDangersNearExpulsionAfar(uint id, float delay)
        {
            FbCond(id, delay, "Towers appear", () => encounter.ftb1GravityGround.Count != 0,
                enter: () => encounter.ActivateForkedBloodRule("GravityTowers"));
            FbCond(id + 0x10u, 11.7f, "Rect AOEs + maybe Knockback", () => encounter.FbCount("LandingSmall") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("RayOfIgnorance");
                    encounter.ActivateForkedBloodRule("LandingKnockback");
                    encounter.ActivateForkedBloodRule("EraseGravity");
                    encounter.ActivateForkedBloodRule("LandingMedium");
                    encounter.ActivateForkedBloodRule("LandingSmall");
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("LandingKnockback");
                    encounter.DeactivateForkedBloodRule("LandingMedium");
                    encounter.DeactivateForkedBloodRule("RayOfIgnorance");
                    encounter.DeactivateForkedBloodRule("LandingSmall");
                });
            FbCond(id + 0x20u, 3.5f, "Levitation buffs", () => encounter.FbCount("EraseGravity") != 0,
                exit: () => encounter.DeactivateForkedBloodRule("EraseGravity"));
            FbCond(id + 0x30u, 5.7f, "Towers resolve", () => encounter.FbCount("GravityTowers") != 0,
                exit: () => encounter.DeactivateForkedBloodRule("GravityTowers"));
            FbCond(id + 0x40u, 6.4f, "Circle AOEs", () => encounter.FbCount("LandingCircle") != 0,
                enter: () => encounter.ActivateForkedBloodRule("LandingCircle"),
                exit: () => encounter.DeactivateForkedBloodRule("LandingCircle"));
        }
    }

    private void BuildFtb2DeadStars()
    {
        if (encounter.ForkedBloodPhase == 0)
        {
            DecisiveBattle(0x00000u, 16.6f);
            SliceNDice(0x10000u, 9.4f);
            ThreeBodyProblem1(0x20000u, 14.8f);
            Vengeful(0x30000u, 14.4f);
            DeltaAttack(0x40000u, 13.1f);
            FireStrike1(0x50000u, 4.7f);
            ThreeBodyProblem2(0x60000u, 14.4f);
            Vengeful(0x70000u, 14.3f);
            DeltaAttack(0x80000u, 13.2f);
            FireStrike2(0x90000u, 4.7f);
            ThreeBodyProblem3(0xA0000u, 15.5f);
        }
        else if (encounter.ForkedBloodPhase == 1)
        {
            Vengeful(0x00000u, 12f, last: true);
            SixHandedFistfight(0x10000u, 24.9f);
            Add(0x20000u, 15f, "Enrage", () => false);
        }
        else
        {
            Add(0x00000u, 15f, "Wait for deathwall to disappear!", () => false);
        }

        void DecisiveBattle(uint id, float delay)
        {
            FbCond(id, delay, "Raidwide", () => encounter.ftb2DecisiveCasts != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("ArenaChange");
                    encounter.ActivateForkedBloodRule("DecisiveBattleAOEs");
                    encounter.ActivateForkedBloodRule("DecisiveBattleStatus");
                },
                exit: () => encounter.DeactivateForkedBloodRule("DecisiveBattleAOEs"),
                hints: ScriptTimelineHint.Raidwide);
            FbCond(id + 0x10u, 0.9f, "Assign targets", () => encounter.ftb2AssignedActive);
        }

        void SliceNDice(uint id, float delay) =>
            FbCond(id, delay, "Tankbusters", () => encounter.FbCount("SliceNDice") != 0,
                enter: () => encounter.ActivateForkedBloodRule("SliceNDice"),
                exit: () => encounter.DeactivateForkedBloodRule("SliceNDice"),
                hints: ScriptTimelineHint.Tankbuster);

        void ThreeBodyProblem1(uint id, float delay)
        {
            FbCond(id, delay, "Circle AOEs", () => encounter.FbCount("NoisomeNuisanceIceboundBuffoonBlazingBelligerent") != 0,
                enter: () => encounter.ActivateForkedBloodRule("NoisomeNuisanceIceboundBuffoonBlazingBelligerent"),
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("NoisomeNuisanceIceboundBuffoonBlazingBelligerent");
                    encounter.DeactivateForkedBloodRule("DecisiveBattleStatus");
                });
            FbCond(id + 0x10u, 13.5f, "Raidwide", () => encounter.ftb2ChaosRwCasts != 0,
                enter: () => encounter.ActivateForkedBloodRule("PrimordialChaosRaidwide"),
                exit: () => encounter.DeactivateForkedBloodRule("PrimordialChaosRaidwide"),
                hints: ScriptTimelineHint.Raidwide);
            for (var i = 1; i <= 4; ++i)
            {
                var casts = i;
                var idx = i;
                FbCond(id + 0x20u + (uint)((i - 1) * 0x10u), i == 1 ? 4f : 2.5f, $"Color AOE telegraphs {i}",
                    () => encounter.ftb2ChaosTelegraphs == casts,
                    enter: idx == 1 ? () => encounter.ActivateForkedBloodRule("PrimordialChaos") : null,
                    exit: idx == 1 ? () => encounter.DeactivateForkedBloodRule("ArenaChange") : null);
            }
            for (var i = 1; i <= 4; ++i)
            {
                var casts = i * 4;
                var idx = i;
                FbCond(id + 0x50u + (uint)(i * 0x10u), i == 1 ? 4f : 5.6f, $"Color AOEs {i}",
                    () => encounter.ftb2ChaosCasts == casts,
                    exit: idx == 4 ? () => encounter.DeactivateForkedBloodRule("PrimordialChaos") : null);
            }
            FbCond(id + 0xA0u, 10f, "Raidwide", () => encounter.ftb2NoxiousCasts != 0,
                enter: () => encounter.ActivateForkedBloodRule("NoxiousNova"),
                exit: () => encounter.DeactivateForkedBloodRule("NoxiousNova"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void Vengeful(uint id, float delay, bool last = false)
        {
            FbCond(id, delay, "Cone AOEs", () => encounter.FbCount("VengefulBioIIIBlizzardIIIFireIII") != 0,
                enter: () => encounter.ActivateForkedBloodRule("VengefulBioIIIBlizzardIIIFireIII"),
                exit: () => encounter.DeactivateForkedBloodRule("VengefulBioIIIBlizzardIIIFireIII"),
                hints: ScriptTimelineHint.Raidwide);
            if (!last)
                FbCond(id + 0x10u, 4.6f, "Assign targets", () => encounter.ftb2AssignedActive,
                    enter: () => encounter.ActivateForkedBloodRule("DecisiveBattleStatus"));
        }

        void DeltaAttack(uint id, float delay)
        {
            for (var i = 1; i <= 3; ++i)
            {
                var casts = i * 2;
                var idx = i;
                FbCond(id + (uint)((i - 1) * 0x10u), i == 1 ? delay : 1.1f, $"Raidwide {i}",
                    () => encounter.ftb2DeltaCounter == casts,
                    enter: idx == 1 ? () =>
                    {
                        encounter.ActivateForkedBloodRule("DeltaAttackRaidwide");
                        encounter.ActivateForkedBloodRule("DeltaAttack");
                    } : null,
                    exit: idx == 3 ? () =>
                    {
                        encounter.DeactivateForkedBloodRule("DeltaAttackRaidwide");
                        encounter.DeactivateForkedBloodRule("DeltaAttack");
                    } : null,
                    hints: ScriptTimelineHint.Raidwide);
            }
        }

        void FireStrike1(uint id, float delay)
        {
            FbCond(id, delay, "Line stacks appear", () => encounter.ftb2Firestrike1.Baits.Count == 3,
                enter: () => encounter.ActivateForkedBloodRule("Firestrike1"));
            FbCond(id + 0x10u, 5.2f, "Line stacks resolve", () => encounter.ftb2Firestrike1.NumCasts == 3,
                exit: () => encounter.DeactivateForkedBloodRule("Firestrike1"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void FireStrike2(uint id, float delay)
        {
            FbCond(id, delay, "Line stacks appear", () => encounter.ftb2Firestrike2.Baits.Count == 3,
                enter: () => encounter.ActivateForkedBloodRule("Firestrike2"));
            FbCond(id + 0x10u, 5f, "Tankbusters", () => encounter.FbCount("SliceNDice") != 0,
                enter: () => encounter.ActivateForkedBloodRule("SliceNDice"),
                exit: () => encounter.DeactivateForkedBloodRule("SliceNDice"),
                hints: ScriptTimelineHint.Tankbuster);
            FbCond(id + 0x20u, 1.2f, "Line stacks resolve", () => encounter.ftb2Firestrike2.NumCasts == 3,
                exit: () => encounter.DeactivateForkedBloodRule("Firestrike2"),
                hints: ScriptTimelineHint.Raidwide);
        }

        void ThreeBodyProblem2(uint id, float delay)
        {
            FbCond(id, delay, "Circle AOEs", () => encounter.FbCount("NoisomeNuisanceIceboundBuffoonBlazingBelligerent") != 0,
                enter: () => encounter.ActivateForkedBloodRule("NoisomeNuisanceIceboundBuffoonBlazingBelligerent"),
                exit: () =>
                {
                    encounter.ActivateForkedBloodRule("IceboundBuffoonery");
                    encounter.DeactivateForkedBloodRule("NoisomeNuisanceIceboundBuffoonBlazingBelligerent");
                    encounter.DeactivateForkedBloodRule("DecisiveBattleStatus");
                });
            for (var i = 1; i <= 3; ++i)
            {
                var casts = i * 2;
                var idx = i;
                FbCond(id + 0x10u + (uint)((i - 1) * 0x10u), i == 1 ? 14.5f : 2.6f, $"Wild charges {i}",
                    () => encounter.ftb2SnowCasts == casts,
                    enter: idx == 1 ? () =>
                    {
                        encounter.ActivateForkedBloodRule("Snowboulder");
                        encounter.ActivateForkedBloodRule("SnowBoulderKnockback");
                    } : idx == 3 ? () =>
                    {
                        encounter.ActivateForkedBloodRule("Avalaunch");
                        encounter.ActivateForkedBloodRule("AvalaunchTether");
                    } : null,
                    exit: idx == 3 ? () =>
                    {
                        encounter.DeactivateForkedBloodRule("SnowBoulderKnockback");
                        encounter.DeactivateForkedBloodRule("Snowboulder");
                    } : null);
            }
            FbCond(id + 0x40u, 6.1f, "Knockback", () => encounter.ftb2ChillingCasts != 0,
                enter: () => encounter.ActivateForkedBloodRule("ChillingCollision"),
                exit: () => encounter.DeactivateForkedBloodRule("ChillingCollision"),
                hints: ScriptTimelineHint.Knockback);
            FbCond(id + 0x50u, 1.6f, "Stacks resolve", () => encounter.ftb2AvalaunchFinished != 0,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("IceboundBuffoonery");
                    encounter.DeactivateForkedBloodRule("AvalaunchTether");
                    encounter.DeactivateForkedBloodRule("Avalaunch");
                },
                hints: ScriptTimelineHint.Raidwide);
            Add(id + 0x60u, 5.5f, "Snowball enrage start", () => encounter.ftb2Nereid?.Cast?.ActionId == 42453u,
                enter: () => encounter.ActivateForkedBloodRule("SelfDestruct"));
            Add(id + 0x70u, 13f, "Snowball enrage end", () => encounter.ftb2Nereid?.Cast == null,
                exit: () => encounter.DeactivateForkedBloodRule("SelfDestruct"));
        }

        void ThreeBodyProblem3(uint id, float delay)
        {
            FbCond(id, delay, "Circle AOEs", () => encounter.FbCount("NoisomeNuisanceIceboundBuffoonBlazingBelligerent") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("NoisomeNuisanceIceboundBuffoonBlazingBelligerent");
                    encounter.ActivateForkedBloodRule("PhaseChange");
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("NoisomeNuisanceIceboundBuffoonBlazingBelligerent");
                    encounter.DeactivateForkedBloodRule("DecisiveBattleStatus");
                });
            ElementalImpact(id + 0x10u, 2, 14.1f, 1);
            FireSpread(id + 0x20u, 4, 0.5f, 1);
            ElementalImpact(id + 0x30u, 4, 3.6f, 2);
            FireSpread(id + 0x40u, 8, 0.5f, 2);
            ElementalImpact(id + 0x50u, 6, 3.6f, 3);
            FireSpread(id + 0x60u, 12, 0.5f, 3);
            for (var i = 1; i <= 3; ++i)
            {
                var casts = 8 * i;
                var idx = i;
                FbCond(id + 0x70u + (uint)((i - 1) * 0x10), i == 1 ? 7.7f : 2f, $"Baited circles {i}",
                    () => encounter.FbCount("GeothermalRupture") == casts,
                    enter: idx == 1 ? () =>
                    {
                        encounter.ActivateForkedBloodRule("FlameThrower");
                        encounter.ActivateForkedBloodRule("GeothermalRupture");
                    } : null,
                    exit: idx == 3 ? () => encounter.DeactivateForkedBloodRule("GeothermalRupture") : null);
            }
            FbCond(id + 0xA0u, 0.1f, "Line stacks", () => encounter.ftb2FlameThrower.NumCasts != 0,
                exit: () => encounter.DeactivateForkedBloodRule("FlameThrower"),
                hints: ScriptTimelineHint.Raidwide);
            ElementalImpact(id + 0xB0u, 8, 5f, 4);
            FireSpread(id + 0xC0u, 16, 0.5f, 4);
            ElementalImpact(id + 0xD0u, 10, 3.6f, 5);
            FireSpread(id + 0xE0u, 20, 0.5f, 5);
            ElementalImpact(id + 0xF0u, 12, 3.6f, 6);
            FireSpread(id + 0x100u, 24, 0.5f, 6);
            Start(id + 0x110u, 4.8f, [42437u], () => encounter.ActivateForkedBloodRule("SelfDestruct"));
            Add(id + 0x120u, 7f, "Fireball enrage end", () => encounter.Primary?.Actor.Cast == null,
                exit: () => encounter.DeactivateForkedBloodRule("SelfDestruct"),
                hints: ScriptTimelineHint.BossCastEnd);

            void ElementalImpact(uint sid, int castCount, float d, int idx) =>
                FbCond(sid, d, $"Towers {idx}", () => encounter.ftb2TowerCasts == castCount,
                    enter: idx == 1 ? () =>
                    {
                        encounter.ActivateForkedBloodRule("FireSpread");
                        encounter.ActivateForkedBloodRule("ElementalImpact");
                    } : null,
                    exit: idx == 6 ? () => encounter.DeactivateForkedBloodRule("ElementalImpact") : null);

            void FireSpread(uint sid, int castCount, float d, int idx) =>
                FbCond(sid, d, $"Baited cones {idx}", () => encounter.ftb2FireSpreadCasts == castCount,
                    exit: idx == 6 ? () => encounter.DeactivateForkedBloodRule("FireSpread") : null);
        }

        void SixHandedFistfight(uint id, float delay)
        {
            FbCond(id, delay, "Raidwide", () => encounter.FbCount("SixHandedFistfightRaidwide") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("SixHandedFistfightRaidwide");
                    encounter.ActivateForkedBloodRule("SixHandedFistfightArenaChange");
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("SixHandedFistfightArenaChange");
                    encounter.DeactivateForkedBloodRule("SixHandedFistfightRaidwide");
                },
                hints: ScriptTimelineHint.Raidwide);
            CollateralDamage(id + 0x10u, true);
            CollateralDamage(id + 0x90u, false);

            void CollateralDamage(uint cid, bool first)
            {
                for (var i = 1; i <= 2; ++i)
                {
                    var casts = i * 3;
                    var idx = i;
                    FbCond(cid + (uint)((i - 1) * 0x10u), i == 1 ? (first ? 11.6f : 10f) : 2f, $"Cone AOEs {i + (first ? 0 : 2)}",
                        () => encounter.FbCount("CollateralColdGasHeatJet") == casts,
                        enter: idx == 1 ? () =>
                        {
                            encounter.ActivateForkedBloodRule("CollateralDamage");
                            encounter.ActivateForkedBloodRule("CollateralColdGasHeatJet");
                        } : null,
                        exit: idx == 2 ? () => encounter.DeactivateForkedBloodRule("CollateralColdGasHeatJet") : null);
                }
                for (var i = 1; i <= 6; ++i)
                {
                    var casts = i <= 5 ? i * 8 : 41;
                    var idx = i;
                    FbCond(cid + 0x20u + (uint)((i - 1) * 0x10u), i == 1 ? 5.2f : 1f, $"Spreads {i + (first ? 0 : 6)}",
                        () => encounter.ftb2CollateralCasts >= casts,
                        exit: idx == 6 ? () => encounter.DeactivateForkedBloodRule("CollateralDamage") : null);
                }
            }
        }
    }

    private void BuildFtb3MarbleDragon()
    {
        encounter.ActivateForkedBloodRule("ArenaChange");

        ImitationStar(0x00000u, 13f);
        DraconiformMotion(0x10000u, 13.5f);
        ImitationRain1(0x20000u, 5f);
        DreadDeluge(0x30000u, 13.1f);
        ImitationRain2(0x40000u, 5.8f);
        DreadDeluge(0x50000u, 8.6f, unloadIceWind: true);
        IceGolems(0x60000u, 16.5f);
        ImitationRain3(0x70000u, 0.6f, first: true);
        ImitationRain3(0x80000u, 4.6f, first: false);
        LifelessLegacy(0x90000u, 6.9f);
        ImitationRain4(0xA0000u, 13.4f);
        ImitationStar(0xB0000u, 17.9f);
        ImitationRain5(0xC0000u, 12f, first: true);
        ImitationRain5(0xD0000u, 2.2f, first: false);
        ImitationStar(0xE0000u, 14.6f, unloadIceWind: true);
        DreadDeluge(0xF0000u, 11.3f);
        Add(0x100000u, 34f, "Enrage", () => false);

        void ImitationStar(uint id, float delay, bool unloadIceWind = false) =>
            FbCond(id, delay, "Raidwide + bleed", () => encounter.ftb3StarCasts != 0,
                enter: () => encounter.ActivateForkedBloodRule("ImitationStar"),
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("ImitationStar");
                    if (unloadIceWind) encounter.DeactivateForkedBloodRule("FrigidTwister");
                },
                hints: ScriptTimelineHint.Raidwide);

        void DraconiformMotion(uint id, float delay) =>
            FbCond(id, delay, "Front/back cone AOEs", () => encounter.ftb3MotionCasts == 2,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("DraconiformMotion");
                    encounter.ActivateForkedBloodRule("DraconiformMotionBait");
                    encounter.ftb3MotionBaitAct = encounter.Now.AddSeconds(8.6d);
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("ArenaChange");
                    encounter.ActivateForkedBloodRule("ImitationRain");
                    encounter.DeactivateForkedBloodRule("DraconiformMotionBait");
                    encounter.DeactivateForkedBloodRule("DraconiformMotion");
                });

        void ImitationRain1(uint id, float delay)
        {
            FbCond(id, delay, "Raidwide", () => encounter.ftb3RainCasts != 0,
                enter: () => encounter.ftb3RainAct = encounter.Now.AddSeconds(4.9d),
                exit: () =>
                {
                    encounter.ActivateForkedBloodRule("BallOfIce");
                    encounter.ActivateForkedBloodRule("DraconiformMotionBait");
                    encounter.ftb3MotionBaitAct = encounter.Now.AddSeconds(11.2d);
                    encounter.DeactivateForkedBloodRule("ImitationRain");
                },
                hints: ScriptTimelineHint.Raidwide);
            FbCond(id + 0x10u, 15.6f, "Circle AOEs", () => encounter.FbCount("ImitationIcicle") == 2,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("ImitationBlizzard");
                    encounter.ActivateForkedBloodRule("DraconiformMotion");
                    encounter.ftb3MotionDanger = true;
                    encounter.ActivateForkedBloodRule("ImitationIcicle");
                },
                exit: () => encounter.DeactivateForkedBloodRule("ImitationIcicle"));
            FbCond(id + 0x20u, 0.4f, "Front/back cone AOEs", () => encounter.ftb3MotionCasts == 2,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("DraconiformMotionBait");
                    encounter.DeactivateForkedBloodRule("DraconiformMotion");
                });
            ImitationBlizzard(id + 0x30u);
        }

        void DreadDeluge(uint id, float delay, bool unloadIceWind = false) =>
            FbCond(id, delay, "Tankbusters", () => encounter.FbCount("DreadDeluge") != 0,
                enter: () => encounter.ActivateForkedBloodRule("DreadDeluge"),
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("DreadDeluge");
                    if (unloadIceWind) encounter.DeactivateForkedBloodRule("FrigidTwister");
                },
                hints: ScriptTimelineHint.Tankbuster);

        void ImitationRain2(uint id, float delay)
        {
            FbCond(id, delay, "Raidwide", () => encounter.ftb3RainCasts != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("ImitationRain");
                    encounter.ftb3RainAct = encounter.Now.AddSeconds(5.8d);
                },
                exit: () =>
                {
                    encounter.ActivateForkedBloodRule("DraconiformMotionBait");
                    encounter.ftb3MotionBaitAct = encounter.Now.AddSeconds(9.8d);
                    encounter.ActivateForkedBloodRule("BallOfIce");
                    encounter.DeactivateForkedBloodRule("ImitationRain");
                },
                hints: ScriptTimelineHint.Raidwide);
            FbCond(id + 0x10u, 7.3f, "Icewinds appear", () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3976u),
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("FrigidTwister");
                    encounter.ActivateForkedBloodRule("ImitationBlizzard");
                });
            FbCond(id + 0x20u, 7.4f, "Front/back cone AOEs", () => encounter.ftb3MotionCasts == 2,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("DraconiformMotion");
                    encounter.ftb3MotionDanger = true;
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("DraconiformMotionBait");
                    encounter.DeactivateForkedBloodRule("DraconiformMotion");
                });
            for (var i = 1; i <= 3; ++i)
            {
                var casts = i switch { 1 => 2, 2 => 3, _ => 7 };
                var idx = i;
                FbCond(id + 0x30u + (uint)((i - 1) * 0x10u), i == 1 ? 3.7f : 4f, $"Ice puddle AOEs {i}",
                    () => encounter.ftb3BlizzCasts >= casts,
                    exit: idx == 3 ? () =>
                    {
                        encounter.DeactivateForkedBloodRule("BallOfIce");
                        encounter.DeactivateForkedBloodRule("ImitationBlizzard");
                    } : null);
            }
        }

        void IceGolems(uint id, float delay) =>
            FbCond(id, delay, "Adds targetable (Ice Golems)",
                () => encounter.Actors.Values.Any(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x398Au),
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("VulnerabilityDown");
                    encounter.ActivateForkedBloodRule("WitheringEternity");
                    encounter.ActivateForkedBloodRule("IceGolems");
                });

        void ImitationRain3(uint id, float delay, bool first)
        {
            if (!first)
                FbCond(id, delay, "Raidwide", () => encounter.ftb3RainCasts != 0,
                    enter: () =>
                    {
                        encounter.ActivateForkedBloodRule("ImitationRain");
                        encounter.ftb3RainAct = encounter.Now.AddSeconds(4.6d);
                    },
                    exit: () =>
                    {
                        encounter.ActivateForkedBloodRule("BallOfIce");
                        encounter.DeactivateForkedBloodRule("ImitationRain");
                    },
                    hints: ScriptTimelineHint.Raidwide);
            else
                FbCond(id, delay, "Raidwide", () => encounter.ftb3WitherCasts != 0,
                    exit: () =>
                    {
                        encounter.ActivateForkedBloodRule("BallOfIce");
                        encounter.DeactivateForkedBloodRule("WitheringEternity");
                    },
                    hints: ScriptTimelineHint.Raidwide);

            FbCond(id + 0x10u, first ? 12.2f : 11.4f, "Rect AOE", () => encounter.FbCount("FrigidDive") != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("FrigidDive");
                    encounter.ActivateForkedBloodRule("ImitationBlizzard");
                    encounter.ActivateForkedBloodRule("ImitationBlizzardTowers");
                },
                exit: () => encounter.DeactivateForkedBloodRule("FrigidDive"));
            FbCond(id + 0x20u, 4.1f, "Towers 1 + cross AOE", () => encounter.ftb3TowerCasts != 0);
            FbCond(id + 0x30u, 4f, "Towers 2", () => encounter.ftb3TowerCasts == 6,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("ImitationBlizzard");
                    encounter.DeactivateForkedBloodRule("BallOfIce");
                    encounter.DeactivateForkedBloodRule("ImitationBlizzardTowers");
                });
        }

        void LifelessLegacy(uint id, float delay)
        {
            FbCond(id, delay, "Adds targetable (Ice Sprites)",
                () => encounter.Actors.Values.Any(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable && a.Actor.Oid == 0x39C2u),
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("LifelessLegacy");
                    encounter.ActivateForkedBloodRule("DamageUp");
                    encounter.ActivateForkedBloodRule("IceSprite");
                });
            FbCond(id + 0x10u, 36.8f, "Raidwide or enrage", () => encounter.ftb3LegacyCasts != 0,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("LifelessLegacy");
                    encounter.DeactivateForkedBloodRule("IceSprite");
                    encounter.DeactivateForkedBloodRule("DamageUp");
                    encounter.DeactivateForkedBloodRule("IceGolems");
                    encounter.DeactivateForkedBloodRule("VulnerabilityDown");
                },
                hints: ScriptTimelineHint.Raidwide);
        }

        void ImitationRain4(uint id, float delay)
        {
            FbCond(id, delay, "Water debuffs appear", () => encounter.ftb3WickedWaterActive,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("BallOfIce");
                    encounter.ActivateForkedBloodRule("ImitationBlizzard");
                    encounter.ActivateForkedBloodRule("WickedWater");
                });
            FbCond(id + 0x10u, 1.8f, "Raidwide", () => encounter.ftb3WaterRwCasts != 0,
                exit: () =>
                {
                    encounter.ActivateForkedBloodRule("DraconiformMotionBait");
                    encounter.ftb3MotionBaitAct = encounter.Now.AddSeconds(11d);
                    encounter.DeactivateForkedBloodRule("WickedWater");
                },
                hints: ScriptTimelineHint.Raidwide);
            FbCond(id + 0x20u, 15.4f, "Circle AOEs", () => encounter.FbCount("ImitationIcicle") == 2,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("DraconiformMotion");
                    encounter.ftb3MotionDanger = true;
                    encounter.ActivateForkedBloodRule("ImitationIcicle");
                },
                exit: () => encounter.DeactivateForkedBloodRule("ImitationIcicle"));
            FbCond(id + 0x30u, 0.4f, "Front/back cone AOEs", () => encounter.ftb3MotionCasts == 2,
                exit: () =>
                {
                    encounter.ActivateForkedBloodRule("GelidGaol");
                    encounter.DeactivateForkedBloodRule("DraconiformMotionBait");
                    encounter.DeactivateForkedBloodRule("DraconiformMotion");
                });
            ImitationBlizzard(id + 0x40u);
        }

        void ImitationRain5(uint id, float delay, bool first)
        {
            FbCond(id, delay, "Raidwide", () => encounter.ftb3RainCasts != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("ImitationRain");
                    encounter.ftb3RainAct = encounter.Now.AddSeconds(first ? 12d : 2.1d);
                    if (!first)
                    {
                        encounter.ActivateForkedBloodRule("DraconiformMotionBait");
                        encounter.ftb3MotionBaitAct = encounter.Now.AddSeconds(3.8d);
                    }
                },
                exit: () =>
                {
                    encounter.ActivateForkedBloodRule("BallOfIce");
                    encounter.ActivateForkedBloodRule("ImitationBlizzard");
                    encounter.ftb3BlizzIsRain4 = true;
                    encounter.DeactivateForkedBloodRule("ImitationRain");
                    if (first)
                    {
                        encounter.ActivateForkedBloodRule("DraconiformMotionBait");
                        encounter.ftb3MotionBaitAct = encounter.Now.AddSeconds(9.7d);
                    }
                },
                hints: ScriptTimelineHint.Raidwide);
            if (first)
                FbCond(id + 0x10u, 7.4f, "Icewinds appear",
                    () => encounter.Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3976u),
                    enter: () => encounter.ActivateForkedBloodRule("FrigidTwister"));
            FbCond(id + (first ? 0x20u : 0x10u), first ? 7.2f : 6.4f, "Front/back cone AOEs", () => encounter.ftb3MotionCasts == 2,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("DraconiformMotion");
                    encounter.ActivateForkedBloodRule("ImitationBlizzardTowers");
                    encounter.ftb3MotionDanger = true;
                },
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("DraconiformMotionBait");
                    encounter.DeactivateForkedBloodRule("DraconiformMotion");
                });
            FbCond(id + (first ? 0x30u : 0x20u), first ? 3.7f : 1.7f, "Ice puddle AOEs 1", () => encounter.ftb3BlizzCasts == 2,
                exit: () => encounter.ftb3BlizzShow = false);
            FbCond(id + (first ? 0x40u : 0x30u), 4f, "Towers", () => encounter.ftb3TowerCasts == 6,
                exit: () =>
                {
                    encounter.ftb3BlizzShow = true;
                    encounter.DeactivateForkedBloodRule("ImitationBlizzardTowers");
                });
            FbCond(id + (first ? 0x50u : 0x40u), 6f, "Ice puddle AOEs 2", () => encounter.ftb3BlizzCasts == 4,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("BallOfIce");
                    encounter.DeactivateForkedBloodRule("ImitationBlizzard");
                });
        }

        void ImitationBlizzard(uint id)
        {
            for (var i = 1; i <= 4; ++i)
            {
                var casts = i switch { 1 => 2, 2 => 5, 3 => 7, _ => 8 };
                var idx = i;
                FbCond(id + (uint)((i - 1) * 0x10u), i == 1 ? 4.2f : 1f, $"Ice puddle AOEs {i}",
                    () => encounter.ftb3BlizzCasts == casts,
                    exit: idx == 4 ? () =>
                    {
                        encounter.DeactivateForkedBloodRule("BallOfIce");
                        encounter.DeactivateForkedBloodRule("ImitationBlizzard");
                    } : null);
            }
        }
    }

    private void BuildFtb4Magitaur()
    {
        UnsealedAura(0u, 15.2f);
        Unseal(0x10000u, 23.3f);
        AssassinsDagger(0x20000u, 6.6f);
        ForkedFury(0x30000u, 10.1f);
        AuraBurstHoly(0x40000u, 1.5f);
        SagesStaff(0x50000u, 23.1f);
        UnsealedAura(0x60000u, 4.8f);
        Unseal(0x70000u, 19.3f);
        RuneAxe(0x80000u, 7.9f);
        ForkedFury(0x90000u, 12.5f);
        AuraBurstHoly(0xA0000u, 1.8f);
        AssassinsDagger(0xB0000u, 9.2f);
        Unseal(0xC0000u, 15.3f);
        HolyLance(0xD0000u, 17.2f);
        UnsealedAura(0xE0000u, 9f);
        ForkedFury(0xF0000u, 9.2f);
        AuraBurstHoly(0x100000u, 1.4f);
        AssassinsDagger(0x110000u, 9.1f);
        Add(0x120000u, 27f, "Enrage", () => false);

        void UnsealedAura(uint id, float delay)
            => FbCond(id, delay, "Raidwide", () => encounter.ftb4UnsealedAuraCasts != 0,
                enter: () => encounter.ActivateForkedBloodRule("UnsealedAura"),
                exit: () => encounter.DeactivateForkedBloodRule("UnsealedAura"),
                hints: ScriptTimelineHint.Raidwide);

        void Unseal(uint id, float delay)
        {
            for (var i = 1; i <= 3; ++i)
            {
                var casts = i * 6;
                var idx = i;
                FbCond(id + (uint)((i - 1) * 0x10u), i == 1 ? delay : 3.2f, $"Baited tankbusters {i}",
                    () => encounter.ftb4UnsealCasts >= casts,
                    enter: idx == 1 ? () => encounter.ActivateForkedBloodRule("Unseal") : null,
                    exit: idx == 3 ? () => encounter.DeactivateForkedBloodRule("Unseal") : null,
                    hints: ScriptTimelineHint.Tankbuster);
            }
        }

        void AssassinsDagger(uint id, float delay)
        {
            for (var i = 1; i <= 7; ++i)
            {
                var casts = i * 3;
                var idx = i;
                FbCond(id + (uint)((i - 1) * 0x10u), i == 1 ? delay : 2f, $"Line AOEs {i}",
                    () => encounter.ftb4DaggerCasts == casts,
                    enter: idx == 1 ? () => encounter.ActivateForkedBloodRule("AssassinsDagger") : null,
                    exit: idx == 4 ? () => encounter.ActivateForkedBloodRule("CriticalAxeLanceBlow") : null);
            }
            FbCond(id + 0x70u, 1.9f, "In OR Out AOEs + Line AOEs 8",
                () => encounter.ftb4CritCasts > 1,
                exit: () => encounter.DeactivateForkedBloodRule("CriticalAxeLanceBlow"));
            for (var i = 9; i <= 12; ++i)
            {
                var casts = i * 3;
                var idx = i;
                FbCond(id + (uint)((i - 1) * 0x10u), 2f, $"Line AOEs {i}",
                    () => encounter.ftb4DaggerCasts == casts,
                    exit: idx == 9
                        ? () => encounter.ActivateForkedBloodRule("CriticalAxeLanceBlow")
                        : idx == 12
                            ? () => encounter.DeactivateForkedBloodRule("AssassinsDagger")
                            : null);
            }
            FbCond(id + 0xD0u, 2.4f, "In OR Out AOEs",
                () => encounter.ftb4CritCasts > 1,
                exit: () => encounter.DeactivateForkedBloodRule("CriticalAxeLanceBlow"));
        }

        void ForkedFury(uint id, float delay)
        {
            FbCond(id, delay, "Baited tankbusters 1",
                () => encounter.ftb4FuryCasts > 1,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("ForkedFury");
                    encounter.ActivateForkedBloodRule("Unseal");
                },
                exit: () => encounter.DeactivateForkedBloodRule("ForkedFury"),
                hints: ScriptTimelineHint.Tankbuster);
            for (var i = 2; i <= 3; ++i)
            {
                var casts = i * 6 - 6;
                var idx = i;
                FbCond(id + (uint)((i - 1) * 0x10u), i == 2 ? 6.2f : 3.2f, $"Baited tankbusters {i}",
                    () => encounter.ftb4UnsealCasts >= casts,
                    exit: idx == 3 ? () => encounter.DeactivateForkedBloodRule("Unseal") : null,
                    hints: ScriptTimelineHint.Tankbuster);
            }
        }

        void AuraBurstHoly(uint id, float delay)
        {
            FbCond(id, delay, "Conduit phase start",
                () => encounter.ftb4ConduitRaidwideAct != default,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("AuraBurstHoly");
                    encounter.ActivateForkedBloodRule("AuraBurstHolyRaidwide");
                    encounter.ActivateForkedBloodRule("ArcaneRecoil");
                    encounter.ActivateForkedBloodRule("ArcaneReaction");
                });
            FbCond(id + 0x10u, 20f, "Conduit phase end",
                () => encounter.ftb4ConduitRaidwideCasts != 0,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("AuraBurstHoly");
                    encounter.DeactivateForkedBloodRule("AuraBurstHolyRaidwide");
                    encounter.DeactivateForkedBloodRule("ArcaneRecoil");
                    encounter.DeactivateForkedBloodRule("ArcaneReaction");
                });
        }

        void SagesStaff(uint id, float delay)
        {
            FbCond(id, delay, "Line stacks 1 appear",
                () => encounter.ftb4StaffState.Baits.Count != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("SagesStaff");
                    encounter.ActivateForkedBloodRule("CriticalAxeLanceBlow");
                });
            FbCond(id + 0x10u, 6.5f, "In OR Out AOEs 1",
                () => encounter.ftb4CritCasts > 1,
                exit: () => encounter.DeactivateForkedBloodRule("CriticalAxeLanceBlow"));
            FbCond(id + 0x20u, 4.8f, "Line stacks 1 resolve",
                () => encounter.ftb4StaffCasts == 3,
                exit: () =>
                {
                    encounter.ActivateForkedBloodRule("SagesStaff");
                    encounter.ActivateForkedBloodRule("CriticalAxeLanceBlow");
                });
            FbCond(id + 0x30u, 6.1f, "Line stacks 2 appear",
                () => encounter.ftb4StaffState.Baits.Count != 0);
            FbCond(id + 0x40u, 6.3f, "In OR Out AOEs 2",
                () => encounter.ftb4CritCasts > 1,
                exit: () => encounter.DeactivateForkedBloodRule("CriticalAxeLanceBlow"));
            FbCond(id + 0x50u, 5.2f, "Line stacks 2 resolve",
                () => encounter.ftb4StaffCasts == 3,
                exit: () => encounter.DeactivateForkedBloodRule("SagesStaff"));
        }

        void RuneAxe(uint id, float delay)
        {
            FbCond(id, delay, "Apply spread statuses",
                () => encounter.ftb4RuneSmall.Count != 0,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("RuneAxeStatus");
                    encounter.ActivateForkedBloodRule("RuneAxeSmallSpreadAOEs");
                    encounter.ActivateForkedBloodRule("RuneAxeAOEs");
                });
            FbCond(id + 0x10u, 9.1f, "Big spread 1", () => encounter.ftb4RuneCasts != 0);
            FbCond(id + 0x20u, 3.9f, "Small spreads 1",
                () => encounter.ftb4RuneCasts > 2,
                exit: () =>
                {
                    encounter.ftb4RuneSmallShow = false;
                    encounter.ftb4RuneShow = false;
                });
            FbCond(id + 0x30u, 2.6f, "Donut and square AOEs",
                () => encounter.ftb4CritCasts == 4,
                enter: () => encounter.ActivateForkedBloodRule("CriticalAxeLanceBlow"),
                exit: () =>
                {
                    encounter.ftb4RuneSmallShow = true;
                    encounter.ftb4RuneShow = true;
                    encounter.DeactivateForkedBloodRule("CriticalAxeLanceBlow");
                });
            FbCond(id + 0x40u, 5.4f, "Remaining spreads",
                () => encounter.ftb4RuneBig.Count == 0 && encounter.ftb4RuneSmall.Count == 0,
                exit: () =>
                {
                    encounter.DeactivateForkedBloodRule("RuneAxeAOEs");
                    encounter.DeactivateForkedBloodRule("RuneAxeSmallSpreadAOEs");
                    encounter.DeactivateForkedBloodRule("RuneAxeStatus");
                });
        }

        void HolyLance(uint id, float delay)
        {
            FbCond(id, delay, "In OR Out AOEs",
                () => encounter.ftb4CritCasts > 1,
                enter: () =>
                {
                    encounter.ActivateForkedBloodRule("CriticalAxeLanceBlow");
                    encounter.ActivateForkedBloodRule("HolyLance");
                    encounter.ActivateForkedBloodRule("HolyIV");
                    encounter.ActivateForkedBloodRule("HolyIVHints");
                },
                exit: () =>
                {
                    encounter.ftb4HolyLanceShow = true;
                    encounter.DeactivateForkedBloodRule("CriticalAxeLanceBlow");
                });
            for (var i = 1; i <= 12; ++i)
            {
                var casts = i;
                var name = i switch
                {
                    1 => "Outside AOE 1",
                    3 => "Stack 1 + square AOE 2",
                    5 => "Outside AOE 2",
                    7 => "Stack 2 + square AOE 5",
                    9 => "Outside AOE 3",
                    11 => "Stack 3 + square AOE 8",
                    _ => $"Square AOE {i switch { 2 => "1", 4 => "3", 6 => "4", 8 => "6", 10 => "7", _ => "9" }}"
                };
                FbCond(id + (uint)(i * 0x10u), i == 1 ? 3.5f : 2f, name,
                    () => encounter.ftb4HolyIvNumCasts == casts,
                    exit: i == 12 ? () =>
                    {
                        encounter.DeactivateForkedBloodRule("HolyIVHints");
                        encounter.DeactivateForkedBloodRule("HolyIV");
                        encounter.DeactivateForkedBloodRule("HolyLance");
                    } : null,
                    hints: i is 3 or 7 or 11 ? ScriptTimelineHint.Raidwide : ScriptTimelineHint.None);
            }
            FbCond(id + 0xD0u, 2.6f, "In OR Out AOEs",
                () => encounter.ftb4CritCasts > 1,
                enter: () => encounter.ActivateForkedBloodRule("CriticalAxeLanceBlow"),
                exit: () => encounter.DeactivateForkedBloodRule("CriticalAxeLanceBlow"));
        }
    }

    private void BuildBa4ProtoOzma()
    {
        Add(0xFF0000u, 10000f, "???", () => false, enter: () =>
        {
            encounter.ActivateForkedBloodRule("TransitionAttacks");
            encounter.ActivateForkedBloodRule("AutoAttacksCube");
            encounter.ActivateForkedBloodRule("AutoAttacksPyramid");
            encounter.ActivateForkedBloodRule("AutoAttacksStar");
            encounter.ActivateForkedBloodRule("BlackHole");
            encounter.ActivateForkedBloodRule("Tornado");
            encounter.ActivateForkedBloodRule("ShootingStar");
            encounter.ActivateForkedBloodRule("MeteorStack");
            encounter.ActivateForkedBloodRule("MeteorBait");
            encounter.ActivateForkedBloodRule("MeteorImpact");
            encounter.ActivateForkedBloodRule("Ozmaspheres");
            encounter.ActivateForkedBloodRule("AccelerationBomb");
            encounter.ActivateForkedBloodRule("Holy");
        });
    }
    private void FbCond(uint id, float expected, string name, Func<bool> ready, Action? enter = null, Action? exit = null, ScriptTimelineHint hints = ScriptTimelineHint.None)
        => Add(id, expected, name, ready, overdue: true, enter: enter, exit: exit, hints: hints, maxOverdue: 1f);

}
