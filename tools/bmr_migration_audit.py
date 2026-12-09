"""Build the migration worklist from checked-in BMR inventory and MP ownership.

Signals are a conservative source review aid, never proof of mechanic coverage.
Run from any directory: python tools/bmr_migration_audit.py [--check].
"""

import argparse
import csv
import io
import json
import re
from collections import Counter, defaultdict
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
REFERENCE = ROOT / "docs/reference"
UPSTREAM = ROOT / "MechanicRuntime/Upstream"
SIGNALS = {
    "sequence": r"OnEventCast|NumCasts|CastCounter|Exaflare|RotatingAOE|ConcentricAOE|AddSequence|AdvanceSequence",
    "facing_gaze": r"Gaze|ForbiddenDirections|LookAway|LookTowards",
    "line_of_sight": r"LineOfSight|CastLineOfSight",
    "action_hold": r"Pyretic|HoldActions|BlockCasts|Invincib|Reflect|Spikes|SpecialMode",
    "movement": r"NoMovement|Misdirection|ForcedMarch|Knockback|MustMove|Freezing|StayMove|Pyretic|Teleporters",
    "custom_drawing": r"DrawArena|DrawEnemies|Arena\.(?:Zone|Add|Line|Circle|Cone|Path|Actor)|MiniArena",
}
SYMBOL = re.compile(r"\b(?:class|struct|enum|record(?:\s+class|\s+struct)?)\s+(\w+)")


def load_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def csv_text(rows, fields):
    stream = io.StringIO(newline="")
    writer = csv.DictWriter(stream, fields, lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
    return stream.getvalue()


ALLIANCE_TRASH_VERIFIED = {'BossMod.Dawntrail.Alliance.A10Aquarius.A10Aquarius': ('BossMod/Modules/Dawntrail/Alliance/A10Trash/A10Aquarius.cs', 'Presets/Alliance/Entries/JeunoAquarius.cs'), 'BossMod.Dawntrail.Alliance.A10Despot.A10Despot': ('BossMod/Modules/Dawntrail/Alliance/A10Trash/A10Despot.cs', 'Presets/Alliance/Entries/JeunoDespot.cs'), 'BossMod.Dawntrail.Alliance.A10Groundskeeper.A10Groundskeeper': ('BossMod/Modules/Dawntrail/Alliance/A10Trash/A10Groundskeeper.cs', 'Presets/Alliance/Entries/JeunoGroundskeeper.cs'), 'BossMod.Dawntrail.Alliance.A10Trash.VanguardPathfinder.A10VanguardPathfinder': ('BossMod/Modules/Dawntrail/Alliance/A10Trash/A10VanguardPathfinder.cs', 'Presets/Alliance/Entries/JeunoVanguard.cs'), 'BossMod.Endwalker.Alliance.A30Trash2.A30Trash2Pack1': ('BossMod/Modules/Endwalker/Alliance/A30Trash/A30Trash2.cs', 'Presets/Alliance/Entries/ThaleiaAngelosFirst.cs'), 'BossMod.Endwalker.Alliance.A30Trash2.A30Trash2Pack2': ('BossMod/Modules/Endwalker/Alliance/A30Trash/A30Trash2.cs', 'Presets/Alliance/Entries/ThaleiaAngelosSecond.cs'), 'BossMod.Endwalker.Alliance.A30Trash1.A30Trash1': ('BossMod/Modules/Endwalker/Alliance/A30Trash/A30Trash1.cs', 'Presets/Alliance/Entries/ThaleiaSerpent.cs')}


ALLIANCE_SANDORIA_VERIFIED = {'BossMod.Dawntrail.Alliance.A20Detector.A20Detector': ('BossMod/Modules/Dawntrail/Alliance/A20Trash/A20Detector.cs', 'Presets/Alliance/Entries/SanDoriaDetector.cs'), 'BossMod.Dawntrail.Alliance.A20JaggedyEaredJack.A20JaggedyEaredJack': ('BossMod/Modules/Dawntrail/Alliance/A20Trash/A20JaggedyEaredJack.cs', 'Presets/Alliance/Entries/SanDoriaJack.cs'), 'BossMod.Dawntrail.Alliance.A20Kraken.A20Kraken': ('BossMod/Modules/Dawntrail/Alliance/A20Trash/A20Kraken.cs', 'Presets/Alliance/Entries/SanDoriaKraken.cs')}


def mp_ownership(row):
    source = row["source"]
    module = row["module"].rsplit(".", 1)[-1]
    if row['module'] == 'BossMod.Dawntrail.Raid.M01NBlackCat.M01NBlackCat':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/BlackCatNormal.cs', '普通M1（轻量级1·黑猫）14实际组件，CFC985/T1225/Name12686/Primary429C客户端核表；37661/37692 ExtraCastTime100ms=10补偿、16块地板砖ClipperPolygon 1e-5边缘容差对齐PolygonBoundaryIndex2D、Mouser/PredaceousPounce粘性Danger着色、ElevateAndEviscerate含0.3s缓冲与Tether击退投影、OneTwoPaw、BlackCatCrossing(2056/2193)、BiscuitMaker/Clawful/GrimalkinGale/Overshadow及Shockwave后置MapEffect源差分通过，实际DLL验证入口/接管/碎砖边界/Mouser压制/击退投影/死亡/逆Seek/owner。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Modules.Dawntrail.Raid.M11NTheTyrant.M11NTheTyrant':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/TyrantNormal.cs', '普通M11（重量级3·霸王）37实际组件，CFC1072/T1324/Name14305/Primary4AE8客户端核表；46016/46033/46043/46053/46056/46065/46069/46079 ExtraCastTime100ms客户端补偿、共用UniformStackSpread(ExtraAISpreadThreshold=1与StackSpread无禁分摊发伤quirk)、VoidStardust计数>=16开关外清除、RawSteelTankBuster/GreatWallOfFire非零mask发伤、ForegoneFatality仅存他人连线提示、彗星视线遮蔽、64槽Tower与FlatlinerKnockUp(ignoreImmunes=true,stopAtWall=false)/ExplosionKnockUp(免疫门控不自动防击退)源差分通过，实际DLL验证入口/接管/TB/连线/Flatliner扩缩场/击退投影/压制/死亡/逆Seek/owner。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A30Shantoto.A30Shantoto':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Shantoto.cs', '风之第三巡行Shantoto 19实际组件，CFC1117/T1368/Name14778/Primary4D9F客户端核表；安全墙击退投影、标准/线形全宽AOE、InfernalDeliverance塔人数及连线与全局提示源差分通过（model-shantoto 3场景exit0），实际DLL replay-windurst与476入口scripts-only通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A32Alexander.A32Alexander':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/AlexanderA32.cs', '风之第三巡行AlexanderA32 18实际组件，CFC1117/T1368/Name14529/Primary4D5C客户端核表；扩展ThaliakTriConeTemplate复用SDTri半角、DivineArrowCone .67时刻、DivineArrowLines/ImpartialRuling分组ExpectedNumCasters、DivineBolt BaitAway个人扇区及RadiantSacrament地图切换源差分通过（model-alexander 3场景/model-thaliak 11场景exit0），实际DLL replay-windurst通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A34Promathia.A34Promathia':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Promathia.cs', '风之第三巡行Promathia 20实际组件，CFC1117/T1368/Name14779/Primary4DEE客户端核表；FalseGenesis/ArenaChanges三平台孔洞切换与复位、Wheel/Bastion开关、WindsOfPromyvion Icon689/690两跳显示与RenderFlags 16384清除、EmptySeed反向安全锥与8墙击退投影源差分通过（model-promathia 3场景exit0），实际DLL经补发50323 Effect后replay-windurst通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Modules.Dawntrail.Advanced.Ad01TheMerchantsTale.Ad011PariofPlenty.PariOfPlenty':
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/Ad01Pari.cs', '深读商客奇谭火仙女佩莉Ad01Pari 19实际组件，CFC1084/T1316/Name14274/Primary4A6D客户端核表；50AID无ExtraCastTime，对齐FireFlight/DoubleFableFlight/FactOrFiction/Wheel/CharmedChains/FellSpark(Voidzone障碍隔离)/CurseOfCompanionshipSolitude/FireOfVictory(零预测伤)/FireWell/SparkPuddle/FalseFlame，模型差分model-pari exit0，实际DLL replay-ad01与484入口scripts-only通过。build04 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Advanced.Ad01TheMerchantsTale.Ad012DaryaTheSeamaid.DaryaTheSeaMaid':
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/Ad01Darya.cs', '深读商客奇谭人鱼达莉娅Ad01Darya 16实际组件，CFC1084/T1316/Name14291/Primary4A94客户端核表；39AID含12项ExtraCastTime(5/10)，对齐EchoedSerenade TargetVfx/CeaselessCurrent Exaflare/Hydrofall/NearFarTide/SunkenTreasure/Hydrocannon/Hydrobullet(零预测伤)/SeaShackles连线/AquaSpear/TidalWave/HydrobulletSpread/TidalSpout/AlluringOrder，模型差分model-darya exit0，实际DLL replay-ad01与484入口scripts-only通过。build04 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Advanced.Ad01MerchantsTale.Ad013LoneSwordmaster.LoneSwordmaster':
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/Ad01Sword.cs', '深读商客奇谭剑术大师Ad01Sword 19实际组件，CFC1084/T1316/Name14323/Primary4B17客户端核表；49AID含46672=10/46679=16与4773..4787凶兆状态，对齐DebuffTracker/MaleficPortent连线/UnyieldingWill+GoalZones/HeavensConfluence/NearFarFromHeaven/EchoingHushPuddle/MaleficAlignment/WillOfTheUnderworld/SilentEight/SteelsbreathReleaseArena四矩形/ChainTether，模型差分model-sword exit0，实际DLL replay-ad01与484入口scripts-only通过。build04 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A11Prishe.A11Prishe':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Prishe.cs', '朱诺第一巡行A11Prishe 12实际组件，CFC1015/T1248/Name13351/Primary4673客户端核表；30AID含10项ExtraCastTime(5/10/15/16)与SID3517，对齐ArenaChanges/CrystallineThornsHint(5码SpatialIndex反向SDF)、BanishStorm按版本号缓存发布、Explosion 1s切分、KnuckleSandwich延迟外扩、AsuranFists EAnim更新Origin而保留初始NavOrigin解析圆、AuroralUppercut多边形击退与ProjectedActor、NullifyingDropkick，模型差分model-prishe(2场景)exit0，实际DLL replay-jeuno-p1与486入口scripts-only通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A12Fafnir.A12Fafnir':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Fafnir.cs', '朱诺第一巡行A12Fafnir 21常驻组件(+状态期HurricaneWingRaidwide过渡计数器)，CFC1015/T1248/Name13662/Primary41E5客户端核表；57AID含7项ExtraCastTime(10/11/12/14/25)，对齐34.5f→30f→16f与30度/秒旋转并集场地、Touchdown保留CastRotation及DragonBreath压制、BalefulBreath、SharpSpike、HurricaneWingRW GlobalHints Raidwide x9、HurricaneWingAOE、Whirlwinds圆弧/胶囊与障碍分离及Darter，模型差分model-fafnir(2场景)exit0，实际DLL replay-jeuno-p1与486入口scripts-only通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.CriticalEngagement.CE115CursedConcern.CE115CursedConcern':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE115CursedConcern.cs', '新月岛南征CE115CursedConcern 7常驻组件，CFC1018/T1252 DE45/Primary46E7客户端核表(17AID extra=0)；对齐Quantized R25与Pull30、Earthquake(+0.9s全局/伤害预测与41529清)、Waterspout(MaxCasts=8与count>1 Danger)、HoardWealth(MaxCasts=3)、CostOfLiving(30码+WindImmune+CrescentKnockbackTemplate)、BuyersRemorseECFreeze(SID4342/4343高度检测与SpecialMode)、BuyersRemorseForcedMarch(R15禁区+ForbiddenDirections+35码前向忽略免疫)、WhatreYouBuying(R7三塔+Tether328..333+Transporting4376反转+金币绘制/R2+Hitbox GoalZones/关闭GTFO与零自动交互)，模型差分model-ce115(3场景)exit0，实际DLL replay与491入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.ForkedTowerBlood.FTB0SanguineRecluse.FTB0SanguineRecluse':
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedBloodSanguineRecluse.cs', '新月岛血之魔之塔FTB0SanguineRecluse 4常驻组件，CFC1018/T1252 Name13868/Primary482E客户端核表(5AID extra=0)；对齐SimpleBossModule玩家R30圆场与!InCombat重置、TartareanFlame、TartareanThunder、Cryptcall(43264触发+3s扇形与43265清除)及Doom(SID3364按ClassJob严格仅文本提示不自动驱散)，模型差分model-ftb0(1场景)exit0，实际DLL replay与491入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.ForkedTowerBlood.FTB1DemonTablet.FTB1DemonTablet':
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedBloodDemonTablet.cs', '新月岛血之魔之塔FTB1DemonTablet(恶魔板) 21规则，CFC1018/T1252 Name13760/Primary470A客户端核表；对齐ArenaChanges旋转带洞多边形、OccultChisel、LacunateStream、RayOfIgnorance+Landing击退投影、DemonographTowers/GravityTowers+EraseGravity、PortentousCometeorBait/Comet与Summon/DarkDefenses(SID4355仅文本提示+诊断零自动驱散)，模型差分ForkedBloodP1(4/4)exit0，实际DLL replay与536入口scripts-only通过。build(task-23243) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.ForkedTowerBlood.FTB2DeadStars.FTB2DeadStars':
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedBloodDeadStars.cs', '新月岛血之魔之塔FTB2DeadStars(星头三兄弟) 29规则，CFC1018/T1252 Name13737/Primary4786客户端核表；对齐三阶段转场与Deathwall留存清场、DecisiveBattle连线目标优先级、PrimordialChaos快照、Firestrike1/2/FlameThrower线分摊、Snowboulder+SnowBoulderKnockback/ChillingCollision、Avalaunch/FireSpread/SixHandedArena/CollateralDamage，模型差分ForkedBloodP1(4/4)exit0，实际DLL replay与536入口scripts-only通过。build(task-23243) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.ForkedTowerBlood.FTB3MarbleDragon.FTB3MarbleDragon':
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedBloodMarbleDragon.cs', '新月岛血之魔之塔FTB3MarbleDragon(大理石龙) 20规则，CFC1018/T1252 Name13838/Primary3974客户端核表；对齐ArenaChange未量化中心、ImitationStar/WitheringEternity/WickedWater精确延迟、DraconiformMotion/Bait、BallOfIce/ImitationBlizzard/Towers、FrigidTwister障碍、DreadDeluge全局提示与VulnerabilityDown(SID2198仅文本提示+诊断零自动驱散)，模型差分ForkedBloodP1(4/4)exit0，实际DLL replay与536入口scripts-only通过。build(task-23243) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.ForkedTowerBlood.FTB4Magitaur.FTB4Magitaur':
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedBloodMagitaur.cs', '新月岛血之魔之塔FTB4Magitaur(魔陶洛斯) 16规则，CFC1018/T1252 Name13947/Primary46E3客户端核表(8AID ExtraCastTime100ms 3..14)；对齐RelRotatedSquareContour/BuildFromRelative高精度Clipper方台减形场、UnsealedAura/Unseal、AssassinsDagger(Ftb4QuickSortDaggers Lomuto排序+sticky)、CriticalAxeLanceBlow、ForkedFury、AuraBurstHoly/Raidwide/ArcaneRecoil/ArcaneReaction共用导体、SagesStaff(.ResetComp清理)、RuneAxe三规则与HolyLance/HolyIV/Hints，模型差分ForayTowersFinal(3/3)与ForkedBloodP1(4/4)exit0，实际DLL replay与538入口scripts-only通过。build(task-24030) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M01SBlackCat.M01SBlackCat':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/BlackCatSavage.cs', '阿卡狄亚零式轻量级1 M01SBlackCat 33规则，CFC986/T1226 Name12686/Primary4329客户端核表(7AID ExtraCastTime100ms=10)；对齐ArenaChanges 16格动态破损修复场、双NineLives2分支、Mouser高危格就地标红持久化、GrimalkinGaleShockwave spell.Location原点、CastStackSpread无PredictedDamage及RainingCats连线与断线清理，模型差分DawntrailSavageP1(4/4)exit0，实际DLL replay(task-25378)与541入口scripts-only通过。build(task-25206) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M02SHoneyBLovely.M02SHoneyBLovely':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HoneySavage.cs', '阿卡狄亚零式轻量级2 M02SHoneyBLovely 25规则，CFC988/T1228 Name12685/Primary422D客户端核表(17AID ExtraCastTime100ms 7..63)；对齐DropSplashOfVenom、OnEventCast计数、StageCombo精确角、Fracture1..3 spell.Location原点、BlindingLoveBait(MaxDangerColor=2)、Beat1/2/3与AlarmPheromones、PoisonStingVoidzone临时障碍标记及RottenHeart，模型差分DawntrailSavageP1(4/4)exit0，实际DLL replay(task-25378)与541入口scripts-only通过。build(task-25206) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M03SBruteBomber.M03SBruteBomber':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/BomberSavage.cs', '阿卡狄亚零式轻量级3 M03SBruteBomber 27规则，CFC990/T1230 Name13356/Primary42C6客户端核表(18AID ExtraCastTime100ms 5..12)；对齐M03SLariatResolve/M03SDiveboom精确激活顺序、BozjaRuleKind.Aoe基类Casts通道、OnEventCast计数、Diveboom/BombarianSpecialKnockback spell.Location原点、TagTeamLariatCombo正向导航及JeunoInvertedDistance、Fusefield 0x13切场、BombarianSpecial、FusesOfFury与FuseOrFoe，模型差分DawntrailSavageP1(4/4)exit0，共享消费者ForayTowersFinal(3/3)exit0，实际DLL replay(task-25378)与541入口scripts-only通过。build(task-25206) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M04SWickedThunder.M04SWickedThunder':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/WickedThunderSavage.cs', '阿卡狄亚零式轻量级4 M04SWickedThunder 49规则，CFC992/T1232 Name13057/Primary43AA客户端核表(19AID ExtraCastTime100ms 10..13)；对齐P2过渡查找与0x43AC Electray追踪/导航/38379u清理、m04sEwHuntBaitsMask清理、浮点时钟、角度乘结合律、零预测伤与maxStackSize、Sabertail序与RayAABB/量化、ForkedFissures WildCharge导航与AddHints及RainingSwords 38423u计数，模型差分DawntrailSavageP3(3/3 task-30833)与EndwalkerExtreme(16/16 task-30838)exit0，实际DLL replay(task-30859)与557入口scripts-only(task-30863)通过。build(task-30843) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M05SDancingGreen.M05SDancingGreen':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/DancingSavage.cs', '阿卡狄亚零式重量级1 M05SDancingGreen 19规则，CFC1020/T1257 Name13778/Primary47B9客户端核表(2AID ExtraCastTime100ms)；对齐DeepCut 5.7f与Tankbuster cleave全局提示、GetDownCone(Danger=true)/DoTheHustle显式FanTemplate Artillery与导航、Spotlights1/2无伤导航、FlipAB/SnapTwist/Disco12/LetsDanceRemix/Waves/Beats及移除ObservedModelState过时回放，模型差分DawntrailSavageP2(3/3)与DawntrailSavageP1(4/4)exit0，实际DLL replay(task-29797)与555入口scripts-only(task-29802)通过。build(task-29788) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M06SSugarRiot.M06SSugarRiot':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/SugarRiotSavage.cs', '阿卡狄亚零式重量级2 M06SSugarRiot 32规则，CFC1022/T1259 Name13822/Primary479F客户端核表(25AID ExtraCastTime100ms 6..70)；对齐浮点时钟与WaterIIIBait Tankbuster、ArenaChanges/LightningStormHint默认Risky=true、DtSavClipperSdfTemplate(M06SRiverAoePoly)与世界float32差值桥梁/Math.SinCos风雷多边形、实时0x1EBD91/0x1EBD92 Voidzone定量清理及TasteOfThunderFire清理(保持0x00800040u非反转河流安全语义)，模型差分DawntrailSavageP3(3/3 task-30833)与SugarNormal(3/3 task-30838)exit0，实际DLL replay(task-30859)与557入口scripts-only(task-30863)通过。build(task-30843) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M07SBruteAbombinator.M07SBruteAbombinator':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/BruteSavage.cs', '阿卡狄亚零式重量级3 M07SBruteAbombinator 32规则，CFC1024/T1261 Name13756/Primary4783客户端核表(25AID ExtraCastTime100ms)；对齐CastStackSpread/GenericStackSpread零RaidwideOnResolve、NeoBombarianSpecialKB危险击退提示与FinishM07S清理、AbominableBlink centerAtTarget、DtSavInvertedConeSdfTemplate/DtSavKnockbackInPolygonSdfTemplate、Swing/Smash/AddPhase/QuarrySwamp/Seeds/Tendrils/Impact/Glower/Lariat/Slaminator，模型差分DawntrailSavageP2(3/3)与DawntrailSavageP1(4/4)exit0，实际DLL replay(task-29797)与555入口scripts-only(task-29802)通过。build(task-29788) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M08SHowlingBlade.M08SHowlingBlade':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HowlingSavage.cs', '阿卡狄亚零式重量级/中量级4 M08SHowlingBlade 56规则，CFC1026/T1263 Name13837/Primary4727(P2 472C)客户端核表；对齐GenericBaitAway/GenericBaitStack(DtSavBaitStack*)、UpdateM08S()帧尾P2解析、WindsOfDecayTether、OnEventCast推进与Gust/SuspendedStone/SovereignScar/ReignsEnd/Twinbite/UltraviolentRay/Teleporters(10条)/ArenaChanges GTFO/M08SGlobalHints，模型差分DawntrailSavageP4(3/3 task-32228)与消费者DawntrailSavageP3(3/3)/DawntrailExtremeP3(7/7)(task-32233)exit0，实际DLL replay(task-32301)与559入口scripts-only(task-32310)通过。build(task-32254) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M09SVampFatale.M09SVampFatale':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/VampFataleSavage.cs', '阿卡狄亚零式重量级1 M09SVampFatale 35规则，CFC1069/T1321 Name14300/Primary4ADF客户端核表；对齐KillerVoice/SadisticScreech实时CastFinish、Hardcore/Ultrasonic/AetherlettingPuddle零预伤与CurseOfTheBombpyre预伤、BrutalRain checkDelay=1f、ArenaChanges(10x40)、DeadWake前向矩形、Gravegrazer活跃创建追踪、Plummet默认激活时钟与DtSavTower.ActorId单塔清理、AetherlettingCross跨段计数、SanguineScratch默认ScreenError扇形、BreakdownWing与M09SGlobalHints，模型差分DawntrailSavageP4(3/3 task-32228)与消费者DawntrailSavageP3(3/3)/DawntrailExtremeP3(7/7)(task-32233)exit0，实际DLL replay(task-32301)与559入口scripts-only(task-32310)通过。build(task-32254) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M10STheXtremes.M10STheXtremes':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/XtremesSavage.cs', '阿卡狄亚零式重量级2 M10STheXtremes 41规则，CFC1071/T1323 Name14370/Primary4B57客户端核表(11AID ExtraCastTime100ms 7..15)；对齐全角FanTemplate(330/45/30/15/120度)与动态玩家目标Bait默认CustomRotation=null、AlleyOopInferno/AwesomeSplashSlab零预伤、DiversDare/Snaking/ScathingSteam/Xtreme实时CastFinish、去重M10SHints、M10SEffect rotationInt对齐AlleyOopWaterAfter及Red/BlueTether图标目标，模型差分DawntrailSavageP5(3/3 task-33158)与消费者DawntrailSavageP4(3/3)/EndwalkerExtreme(16/16)(task-33163)exit0，实际DLL replay与561入口scripts-only(task-33178)通过。build(task-33178) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M11STheTyrant.M11STheTyrant':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/TyrantSavage.cs', '阿卡狄亚零式重量级3 M11STheTyrant 56规则，CFC1073/T1325 Name14305/Primary4AEC客户端核表(17AID ExtraCastTime100ms 10..95)；对齐EnterDtSav尾插复现ActivateComponent序、FearsomeLine栈列、RawSteel/Comet/Hurricane零预伤与Crown/OneAndOnly实时钟、ExplosionTowers/HeartBreakerTower预伤、全角FanTemplate(20/30/90度)与非夹紧Math.Asin诱导导航(M11SBaitRectNavigation)、AtomicImpactVoidZones Obstacle=true及CometTethers DistanceSquared，模型差分DawntrailSavageP5(3/3 task-33158)与消费者DawntrailSavageP4(3/3)/EndwalkerExtreme(16/16)(task-33163)exit0，实际DLL replay与561入口scripts-only(task-33178)通过。build(task-33178) 0错误14既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M12SLindwurm.M12SLindwurm':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/LindwurmSavage.cs', '阿卡狄亚零式重量级4 M12SLindwurm(P1) 56规则，T1327 Primary4AFB；与P2同入DawntrailSavageP6(3/3 task-34261)与消费者DawntrailSavageP5(3/3)/EndwalkerSavageP6(3/3)(task-34266)exit0，实际DLL replay(M12SLindwurm,M12S2TheLindwurm,M11STheTyrant)与562入口scripts-only(task-34305)通过。build(task-34305) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Savage.M12S2Lindwurm.M12S2TheLindwurm':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/LindwurmSavage.cs', '阿卡狄亚零式重量级4 M12S2TheLindwurm(P2) 45规则，T1327 Primary4B02；对齐EsotericFinisher DamageType.None、Replication2ReenactmentTowers/IdyllicDreamHeavySlamPlayer塔伤与提示、Replication2TimelessSpite maxStackSize=2与DtSavCastFinish单次刻度舍入、Replication2ReenactmentScaldingWaves目标快照、未显式覆写Risky=true、MapEffect分裂平台M12SP2SplitRadius=24f动态采样、(0,0)相对构造消除ClipperPolygon.Difference float32 ULP漂移及LindwurmsPortent自裁剪守卫(m12s2DoomCleanseMask只读诊断无自动Esuna)，模型差分DawntrailSavageP6(3/3 task-34261)与消费者DawntrailSavageP5(3/3)/EndwalkerSavageP6(3/3)(task-34266)exit0，实际DLL replay与562入口scripts-only(task-34305)通过。build(task-34305) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Unreal.Un1Ultima.Un1Ultima':
        return 'mp_native_offline_verified', 'Presets/Trials/Entries/UltimaUnreal.cs', '幻巧究极神兵Un1Ultima 4规则，RemovedUnreal(CFC825 7.xCN已回收T1208)/Name2137/Primary385B客户端核表，空区域默认禁用(手动启用)；与上游0 AddAIHints一致保持0禁区与背景/前景/文本/移动提示对齐，EndwalkerUnreal(9/9 task-34810)与EndwalkerExtreme(16/16)exit0，实际DLL --native-replay(task-34991)与566入口scripts-only(task-35007)通过。build(task-34913) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Unreal.Un2Sephirot.Un2Sephirot':
        return 'mp_native_offline_verified', 'Presets/Trials/Entries/SephirotUnreal.cs', '幻巧萨菲洛特Un2Sephirot 18规则，RemovedUnreal(CFC875 T0)/Name4776/Primary39DA(P3 39DB)客户端核表，空区域默认禁用；对齐三阶段、三连/Ein/EinSof/Ratzon/GevurahChesed/FiendishWail/Daat/Earthshaker/PillarOfMercy/Malkuth及EwUnMoveAwayFromOrigin精度，EndwalkerUnreal(9/9 task-34810)与EndwalkerExtreme(16/16)exit0，实际DLL --native-replay(task-34991)与566入口scripts-only(task-35007)通过。build(task-34913) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Unreal.Un3Sophia.Un3Sophia':
        return 'mp_native_offline_verified', 'Presets/Trials/Entries/SophiaUnreal.cs', '幻巧索菲娅Un3Sophia 22规则，RemovedUnreal(CFC926 T0)/Name5199/Primary3E14客户端核表，空区域默认禁用；对齐40x30矩形场、4阶段Execute、Demiurges方向招架、RingOfPain量化黑水、Pairs、ScalesOfWisdom与Quasar倾斜击退，EndwalkerUnreal(9/9 task-34810)与EndwalkerExtreme(16/16)exit0，实际DLL --native-replay(task-34991)与566入口scripts-only(task-35007)通过。build(task-34913) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Unreal.Un4Zurvan.Un4Zurvan':
        return 'mp_native_offline_verified', 'Presets/Trials/Entries/ZurvanUnreal.cs', '幻巧祖尔宛Un4Zurvan 19规则，RemovedUnreal(CFC951 T0)/Name5567/Primary3F66(P2 3F67)客户端核表，空区域默认禁用；对齐Eidos转场、三平台、Soar、Voidzone Obstacle=true、P2DemonsClawWaveCannon野生分摊与P2WaveCannon Raidwide预伤、BrokenSeal，EndwalkerUnreal(9/9 task-34810)与EndwalkerExtreme(16/16)exit0，实际DLL --native-replay(task-34991)与566入口scripts-only(task-35007)通过。build(task-34913) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.FATE.InconstantGardener.InconstantGardener':
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/InconstantGardener.cs', '新月岛FATE2079自怨自艾的歌手伊阿姆柏(CFC1093/T1346/Primary4C41/Seed4C43/Helper4C42)，修复StartGardenerBurst施法者位置预测与IambicMarch强制移动对齐，DawntrailExtremeForayFinish(6/6 task-36106)与WavedAway(4/4 task-36112)exit0，实际DLL --native-replay(task-36237)与569入口scripts-only(task-36242)通过。build(task-36214) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Extreme.Ex6GuardianArkveld.Ex6GuardianArkveld':
        return 'mp_native_offline_verified', 'Presets/Trials/Entries/GuardianArkveldExtreme.cs', '护锁刃龙上位狩猎战Ex6GuardianArkveld 24组件，CFC1044/T1306/Name14237/Primary48E5客户端核表(冲突旧入口arkveld-ex已归档至archive/ArkveldEx)，对齐40边形场、OnEventCast计数、ForgedFury每施法者预伤/WyvernsWeal零预伤、Exa2对角与rotationInt ClamorousChase及Artillery防重，DawntrailExtremeForayFinish(6/6 task-36106)与DawntrailExtremeP3(7/7 task-36112)exit0，实际DLL --native-replay(task-36237)与569入口scripts-only(task-36242)通过。build(task-36214) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.ForkedTowerMagic.Normal.FTMN4Index.Index':
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedNormalIndex.cs', '魔之塔·目录FTMN4Index 6阶段15组件，CFC1093/T1346/Name14717/Primary4B5F客户端核表(含48384/48386/48394/48401 ExtraCastTime)；对齐相对多边形Arena/ExtraPoly、ForkedIndexFloorDir(+PI)、ObserveStatuses(2552u)、FlyingDecreeGuide、击退预警顺序与跨阶段Npc组件/冷死亡重置，DawntrailExtremeForayFinish(6/6 task-36106)与ForkedNormalSword(11/11 task-36112)exit0，实际DLL --native-replay(task-36237)与569入口scripts-only(task-36242)通过。build(task-36214) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Quest.MSQ.Endwalker.Endwalker':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/EndwalkerQuest.cs', '晓月之终途70000主线单人战Endwalker 2阶段23组件(CFC798/T1013/Name10393/Primary3364/P2 3365)客户端核表，45唯一AID均存在且消费AID ExtraCastTime100ms=0；对齐Square(19.5f)边界、Puddles反转Voidzone SDF、TidalWave/2 StopAtWall防撞预测与Surecast免疫、AkhMorn 6/8段计数、Exaflare 0度旋转、SilveredEdge 1.4d追踪/锁角、P2 !Targetable && Hp<=1收尾，EndwalkerMsqSoloDuels(5/5 task-36857)与QuestControl/QuestZenos/DawntrailExtremeForayFinish(15+4+6)exit0，实际DLL --native-replay(task-36897)与571入口scripts-only(task-36902)通过。build(task-36897) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Quest.MSQ.WorthyOfHisBack.WorthyOfHisBack':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/WorthyOfHisBack.cs', '上一任阿谢姆的教导69968维涅斯单人战WorthyOfHisBack 18组件(CFC795/T1014/Name10586/Primary342C)客户端核表，33唯一AID存在且消费AID ExtraCastTime100ms=0；对齐24.5->20f 20边形切场、CrepuscularRay抑制CircumzenithalArc、EpeaPteroenta、ParhelionCone 167/168图标序列排序、ParhelionDonut同心圆、Enomotos Exaflare提示、AfflatusAzem 2.1f追击及TrueHoly 20y击退预警（不自动插防击退），EndwalkerMsqSoloDuels(5/5 task-36857)与消费者exit0，实际DLL --native-replay(task-36897)与571入口scripts-only(task-36902)通过。build(task-36897) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Heavensward.Quest.MSQ.OneLifeForOneWorld.WarriorOfDarkness':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/WarriorOfDarkness.cs', '纠缠不清的宿命67885暗之战士11组件(CFC194/T592/Name5240/Primary17CD/36边形R19.5)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐Skydrive Icon23 5.1d与6686清理、SkydrivePuddle 0x1EA19C毒圈障碍、Knight->Covered连线与BladeOfLight 0x1EA19E优先级切换(省略自动交互/强制移动)，QuestBossWave1(9/9 reg.log exit0)、EndwalkerMsqSoloDuels/QuestControl/RoleDefense(5+15+8 exit0)、build(build.log SHA256 ECDDAC1A...)及实际DLL --native-replay(smoke-replay.log exit0)/586入口scripts-only(1044 PASS至无关RunFaded)通过，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Stormblood.Quest.Job.Dragoon.DragonSound.Faunehm':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/Faunehm.cs', '红血之龙骑士68450法乌涅姆4组件(CFC273/T714/Name6347/Primary1CDD/R25)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐AbyssicBuster/Heavensfall/DarkStar全屏预伤与Enervation SID1401 0x1CDF OrnKhai R3 Goal权重100(省略ElusiveJump自动执行)，QuestBossWave1(9/9 exit0)与消费者/实际DLL --native-replay(exit0)/586入口scripts-only通过，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Stormblood.Quest.MSQ.Naadam.Ovoo':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/Ovoo.cs', '那达慕68051无垢的大地3阶段10组件(CFC246/T688/EObj 1EA4E1/R20)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐15y接近拉怪(PullWhileUntargetable)、DrawOvoo KeepOnPhaseChange、0x1B38/0x1B3A换相与CFC!=246退出、ActivateOvoo/ProtectOvoo/ProtectSadu优先级(省略上马卸除/自动交互)，QuestBossWave1(9/9 exit0)与消费者/实际DLL --native-replay(exit0)/586入口scripts-only通过，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Stormblood.Quest.MSQ.ReturnOfTheBull.Lakshmi':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/Lakshmi.cs', '英雄归来68508吉祥天女6组件(CFC282/T403/Name6385/Primary1FD2/Square23)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐Deflect PrimaryDutyActionId R2/R18 Goal、FordolaShield R4安全圈与+5s反向圆、BlissfulHammer Icon109 12.1f与9874清理、BlissfulSpear十字、ThePallOfLight MinStack1与Boss/Aether优先级(省略Deflect自动释放)，QuestBossWave1(9/9 exit0)与消费者/实际DLL --native-replay(exit0)/586入口scripts-only通过，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Stormblood.Quest.MSQ.TheResonant.FordolaRemLupis':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/FordolaRemLupis.cs', '于里昂热的秘策68086芙朵拉5组件(CFC269/T684/Name6104/Primary1B7D/Square19.5)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐Siphon SID780禁攻-3(省略特殊动作)、TerminusEst 9106 +0.8d非中点0x1BCA与9108清理及Skullbreaker R12，QuestBossWave1(9/9 exit0)与消费者/实际DLL --native-replay(exit0)/586入口scripts-only通过，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Quest.Job.Dancer.SaveTheLastDanceForMe.AethericShadow':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/AethericShadow.cs', '最精彩的演出68790染污意6组件(CFC671/T868/Name8493/Primary2AC7/R20)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐ForebodingAura 0x2ACB黑水障碍、WhelmingLoss 7步BozjaExaflare施法者坐标推进、Anguish 2人分摊与ShadowySpume Adds(省略舞伴自动闭锁)，QuestBossWave1(9/9 exit0)与消费者/实际DLL --native-replay(exit0)/586入口scripts-only通过，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Quest.MSQ.TheGreatShipVylbrand.SecondOrderRocksplitter':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/SecondOrderRocksplitter.cs', '威尔布兰德扬帆起航69551碎岩9组件(CFC764/T954/Primary3187/24边形R26.5)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐viewer.InCombat拉怪、Breakthrough SDUnion(SDInvertedRect)并集、Bulldoze 22957队列与Danger着色、Uplift 3段同心圆、BombTether 97与Alphinaud 0x30FE精确拦截方向、Grenade2 -1与0x3107 HP==1/CFC!=764退出(省略以太通道交互)，QuestBossWave1(9/9 exit0)与消费者/实际DLL --native-replay(exit0)/586入口scripts-only通过，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Quest.Role.TheSoulOfTemperance.Sophrosyne':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/Sophrosyne.cs', '光荣的被驱逐者68808节德2阶段10组件(CFC673/T870/Name8777/Primary29CE/R20)CN核表、AID零ExtraCastTime与默认启用(ScriptManager:480)；对齐P0 HolyBlur/Focus BaitAwayChargeCast动态长度与仅预测伤(省略Repose自动催眠)、0x29D0选中切P1及全灭或CFC!=673退出，QuestBossWave1(9/9 exit0)与消费者/实际DLL --native-replay(exit0)/586入口scripts-only通过，实机未验，全目录0次。'
    for mod_name, entry_name, note in [
        ('BossMod.Global.Quest.FF15Collab.Garuda.Garuda', 'FF15Garuda',
         '风之使者68696迦楼罗9组件(CFC646/T834/Name7893/Primary257A/R22)CN核表、DefaultEnabled=true；对齐MistralShriek/GustFront/MistralSong/GravitationalForce/MiniSupercellKB击退与MistralGaol(省略Warpstrike自动执行)，QuestBossWave2A差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Heavensward.Quest.MSQ.FlyFreeMyPretty.Grynewaht', 'Grynewaht',
         '启动欧米茄67894格林瓦特11组件(CFC222/T633/Name5576/Primary195E/Hex10.675->Circle19.5)CN核表、DefaultEnabled=true；对齐DirectorUpdate 0x10000002切场、Firebomb P2、ReaperAI选敌优先级与BossP2死亡退出(省略自动循环，并记录上游PolygonBoundaryIndex2D.Build越界)，QuestBossWave2A差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Stormblood.Quest.MSQ.EmissaryOfTheDawn.HostileSkyArmor', 'HostileSkyArmor',
         '拂晓的少年68612魔导浮空装甲(CFC582/T769/Name7257/Primary234B/R20)CN核表、DefaultEnabled=true；对齐!IsAlly敌方标记与CFC!=582退出(省略AlphinaudAI/LB)，QuestBossWave2A差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Stormblood.Quest.MSQ.TheWillOfTheMoon.SaduHeavensflame', 'SaduHeavensflame',
         '楔石洞68683天火纱都13组件(CFC609/T797/Name6152/Primary24A0/R20切场)CN核表、DefaultEnabled=true；对齐P0->P1 Magnai切场、FlatlandFury 9读条ForcedTarget选最近天秤、P0无敌/KhunShavar(-3/-1)与P1 Magnai(1)优先级(省略YshtolaAI，并记录上游AutoYshtola两参构造bug)，QuestBossWave2A差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Endwalker.Quest.MSQ.AnUnforeseenBargain.P1Furcas.Furcas', 'Furcas',
         '一块面包的交易70209佛尔卡斯10组件(CFC910/T1120/Name12066/Primary3D71/20边形R19.5)CN核表、DefaultEnabled=true；对齐Explosion塔/JongleursX/Blackout1/Blackout2倒计时及Voidskipper优先级5(省略AutoZero)，QuestBossWave2A差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Dawntrail.Quest.MSQ.TakingAStand.TakingAStand', 'TakingAStand',
         '为守护笑容而战70438巴库加加13组件(CFC983/T1211/Name12677/Primary4211/20边形R24.5->20)CN核表(含37104 ExtraCastTime=1)、DefaultEnabled=true；对齐RoarArenaChange/MagickedStandard/Kickdown混合SDF击退/GreatLeap/SelfSacrifice与HP==1退出(省略WukLamatAI自动循环保留分身-3优先级)，QuestBossWave2A差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Endwalker.Quest.MSQ.AsTheHeavensBurn.P1TerminusIdolizer.TerminusIdolizer', 'TerminusIdolizer',
         '扩散的末日69975终末的爱慕7组件(CFC804/T1012/Name10932/Primary35E9/R20)CN核表、DefaultEnabled=true；对齐DeadlyCharge宽度10/TentacleWhip/SelfDestruct/Petrifaction凝视与Whack(省略AutoAlphinaud)，QuestBossWave2B差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Endwalker.Quest.MSQ.AsTheHeavensBurn.P2TerminusLacerator.TerminusLacerator', 'TerminusLacerator',
         '扩散的末日69975终末的撕裂8组件(CFC804/T1012/Name10933/Primary35EC/R20)CN核表、DefaultEnabled=true；对齐TheBlackDeath/Burst塔/DeadlyImpact1(R8)/DeadlyImpact2(R10)/Meteor LOS(省略AutoAlisaie)，QuestBossWave2B差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.MSQ.DeathUntoDawn.P1.TelotekGamma', 'TelotekGamma',
         '死斗至黎明69602终末伽马2组件(CFC780/T977/Name10189/Primary3376/R20)CN核表、DefaultEnabled=true；对齐AntiPersonnelMissile分散(无多余预伤)与MRVMissile(省略AlisaieAI)，QuestBossWave2B差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.MSQ.DeathUntoDawn.P2.LunarOdin', 'LunarOdin',
         '死斗至黎明69602真月奥丁8组件(CFC780/T977/Name10034/Primary3200/R20)CN核表、DefaultEnabled=true；对齐Fetters/Gungnir/Gagnrath/GungnirSpread/GunmetalSoul/LunarGungnir1&2/Zantetsuken与viewer.InCombat拉怪(省略AutoUrianger)，QuestBossWave2B差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.MSQ.DeathUntoDawn.P3.LunarRavana', 'LunarRavana',
         '死斗至黎明69602真月罗波那2组件(CFC780/T977/Name10037/Primary3201/R20)CN核表、DefaultEnabled=true；对齐DirectionalParry弧线与SID325无敌-3/Explosion十字(省略AutoGraha，并记录上游GrahaAI两参构造bug)，QuestBossWave2B原生验证(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.SorrowOfWerlyt.SleepNowInSapphire.P1GuidanceSystem.GuidanceSystem', 'GuidanceSystem',
         '飞翔吧前往维尔利特69431目标系统2组件(CFC740/T925/Name9461/Primary2DFF/方20)CN核表、DefaultEnabled=true；对齐AerialBombardment与T925独立入口(省略GWarrior自动技能)，QuestBossWave2B差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.SorrowOfWerlyt.SleepNowInSapphire.P2SapphireWeapon.TheSapphireWeapon', 'TheSapphireWeapon',
         '飞翔吧前往维尔利特69431蓝宝石神兵15组件(CFC741/T926/Name9458/Primary2DFA/方20)CN核表、DefaultEnabled=true；对齐TailSwing/OptimizedJudgment/Siderays/SapphireRay/FloodRay/TimedCastHints与T926独立入口(省略GWarrior自动技能)，QuestBossWave2B差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.MSQ.ComingClean.Ranjit', 'Ranjit',
         '废都拿巴示艾兰69155兰吉特将军7组件(CFC680/T860/Name8374/Primary295C/20边形R19.5)CN核表、DefaultEnabled=true；对齐0x295D SID783或CFC!=680结束门控与全机制(省略ThancredAI)，QuestBossWave2C差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.MSQ.VowsOfVirtueDeedsOfCruelty.ArchUltima', 'ArchUltima',
         '纯白誓约漆黑密约69218至高究极神兵10组件(CFC702/T893/Name9189/Primary2C85/方19.5)CN核表、DefaultEnabled=true；对齐MagitekRay/TerminusEst/GarleanFire/AtomicRay/SelfDetonate及保留AutoEstinien选敌优先级(0x2C9C=2/0x2C99=1)(省略自动循环)，QuestBossWave2C差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.Role.NyelbertsLament.Bovian', 'Bovian',
         '奈贝尔特的后悔69162牛头人4组件(CFC686/T876/Name8363/Primary2977/R20)CN核表、DefaultEnabled=true；对齐TwoThousandMinaSlash LOS(复用BozjaMeteorTemplate)/FallingRock/ZoomIn/PassageOfArms(省略NyelbertAI)，QuestBossWave2C差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.Role.TheHardenedHeart.TadricTheVainglorious', 'TadricTheVainglorious',
         '摇摆的天平68783塔德里克5组件(CFC678/T873/Name8339/Primary2919/方20)CN核表、DefaultEnabled=true；对齐SanctifiedFireIII/TwistedTalent/AbyssalCharge/TankbusterTether/RustingClaw与保留BrandenAI选敌优先级(省略自动循环/拉怪)，QuestBossWave2C差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.Role.TheHuntersLegacy.BalamQuitz', 'BalamQuitz',
         '勇敢的猎人68812微笑妖豹9组件(CFC691/T875/Name8397/Primary29EE/R19.5)CN核表、DefaultEnabled=true；对齐BalamBlaster/StreakLightning/AlternatingCurrent/RumblingThunder/RonkanAura(省略RendaRaeAI)，QuestBossWave2C差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.Shadowbringers.Quest.Role.TheLostAndTheFound.Yxtlilton.Yxtlilton', 'Yxtlilton',
         '古代大再生魔法68806伊斯特里尔顿2组件(CFC679/T874/Name8393/Primary29B0/R20)CN核表、DefaultEnabled=true；对齐CodexOfDarknessII与CodexOfGravity分摊/反圆(省略AutoLamitt自动奶/Esuna)，QuestBossWave2C差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
    ]:
        if row['module'] == mod_name:
            return 'mp_native_offline_verified', f'Presets/Quests/Entries/{entry_name}.cs', note
    for mod_name, entry_name, note in [
        ('BossMod.QuestBattle.ARealmReborn.ClassJobQuests.ACN.PincerManeuver', 'PincerManeuver',
         '本机CN CFC347/T287/Q65995核表、DefaultEnabled=true；无状态Full(PrioritizeAll默认0)接入QuestTargetPriority，省略WithConnection/WithInteract；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.ARealmReborn.ClassJobQuests.ARC.ViolatorsWillBeShot', 'ViolatorsWillBeShot',
         '本机CN CFC302/T228/Q65604核表、DefaultEnabled=true；无状态Partial(0x5AB=>1)接入QuestTargetPriority，省略WithConnection/WithInteract；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.ARealmReborn.ClassJobQuests.LNC.ADangerousProposition', 'ADangerousProposition',
         '本机CN CFC307/T237/Q65591核表、DefaultEnabled=true；无状态Full(PrioritizeAll默认0)接入QuestTargetPriority，省略WithConnection/WithInteract；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.ARealmReborn.ClassJobQuests.PLD.TheRematch', 'TheRematch',
         '本机CN CFC318/T257/Q65801核表、DefaultEnabled=true；无状态Partial(0x52C=>-4 Forbidden)接入QuestTargetPriority，省略WithConnection/WithInteract；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.ARealmReborn.ClassJobQuests.SCH.TheBeastWithin', 'TheBeastWithin',
         '本机CN CFC378/T329/Q66638核表、DefaultEnabled=true；无状态Partial(0x5F3=>-1 Pointless)接入QuestTargetPriority，省略WithConnection与Obj4 Physick自动治疗；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.ARealmReborn.ClassJobQuests.THM.TheThreatOfSuperiority', 'TheThreatOfSuperiority',
         '本机CN CFC324/T266/Q65886核表、DefaultEnabled=true；无状态Full(PrioritizeAll默认0)接入QuestTargetPriority，省略WithConnection/WithInteract；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.ARealmReborn.MSQ.InTheEyesOfGodsAndMen', 'InTheEyesOfGodsAndMen',
         '本机CN CFC343/T301/Q66448核表、DefaultEnabled=true；无状态Full(0x6C9=>-1,0x6C4=>1,_=>0)接入QuestTargetPriority，省略WithInteract；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.ARealmReborn.MSQ.UnderneathTheSultantree', 'UnderneathTheSultantree',
         '本机CN CFC335/T270/Q66086核表、DefaultEnabled=true；无状态Partial(0x3A5=>1,0x375=>2)接入QuestTargetPriority，省略WithConnection；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.Heavensward.ClassJobQuests.AST.FortuneFavorsTheBole', 'FortuneFavorsTheBole',
         '本机CN CFC411/T473/Q67549核表、DefaultEnabled=true；无状态Partial(actor.InCombat ? (0x10D0?1:0) : null)接入QuestTargetPriority，省略WithConnection；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.Heavensward.ClassJobQuests.SMN.ICouldHaveTrancedAllNight', 'ICouldHaveTrancedAllNight',
         '本机CN CFC439/T502/Q67640核表、DefaultEnabled=true；无状态Full(0x1321?0:1)接入QuestTargetPriority，省略WithInteract；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.Shadowbringers.MSQ.WhenItRains', 'WhenItRains',
         '本机CN CFC663/T862/Q69142核表、DefaultEnabled=true；无状态Full(_=>0)接入QuestTargetPriority，省略WithConnection；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.Stormblood.MSQ.InCrimsonItBegan', 'InCrimsonItBegan',
         '本机CN CFC464/T659/Q67999核表、DefaultEnabled=true；无状态Full(PrioritizeAll默认0)接入QuestTargetPriority，省略WithConnection；QuestZoneTargetWave2源oracle差分(exit0)与实际DLL --native-replay/616入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.Heavensward.MSQ.ASpectacleForTheAges', 'ASpectacleForTheAges',
         '本机CN CFC167/T533(四国联合军演)核表、DefaultEnabled=true；保留Aldynn(0x154E)/Tizona(0x1552=>5)并在DungeonHeavenswardIntro补充status350=>1/_=>0与PendingDead(-1)，QuestZoneWave3源oracle差分(4/4 exit0)及实际DLL --native-replay/618入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.Heavensward.ClassJobQuests.MCH.RiseOfTheMachinists', 'RiseOfTheMachinists',
         '本机CN CFC426/T489核表、DefaultEnabled=true；RiseOfTheMachinistsScript首见锁存Tedal(0x1158)并赋予TargetId==Tedal优先级5(PartialOverride=true，支持逆Seek复位)，QuestZoneWave3源oracle差分(4/4 exit0)及实际DLL --native-replay/618入口scripts-only通过，实机未验。'),
        ('BossMod.QuestBattle.Endwalker.MSQ.AnUnforeseenBargain', 'AnUnforeseenBargainZone',
         '本机CN CFC910/T1120(一块面包的交易)与AID33042(心魔,Cast100ms=60,Extra=0)核表、DefaultEnabled=true；AnUnforeseenBargainZoneScript输出33042 45度背对凝视(0.75s提前窗)、眼睛预览与提示并省略ZeroAI自动循环/脱战ForcedMovement，与T1120首领脚本共存；QuestZoneWave3源oracle差分(4/4 exit0)及实际DLL --native-replay/618入口scripts-only通过，实机未验。'),
    ]:
        if row['module'] == mod_name:
            return 'mp_native_offline_verified', f'Presets/Quests/Entries/{entry_name}.cs', note
    if row['module'] == 'BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness.Ch01CloudOfDarkness':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/CloudOfDarknessChaotic.cs', '灭暗黑之云歼灭战Ch01CloudOfDarkness 36组件/24槽(CFC1010/T1241/Name13624/Primary461E)客户端核表与默认启用(ScriptManager:478)；对齐BozjaDelubrumTimeline overdue与0x31001u/0x700000u尾哨兵、DawntrailChaoticCatalog读条AID、Flare/UnholyDarkness非空计数与死亡清理、0..23槽SortedByRange、CastCounter OnEventCast、Phase2InnerCells/EvilSeedVoidzone/FloodOfDarknessAdd与internal桥接，ChaoticCloudOfDarkness(4/4 exit 0)与实际DLL --native-replay(exit 0 task-37866)及572入口scripts-only(1030 PASS至无关RunFaded task-37896)通过。build(task-37866) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Stormblood.Ultimate.UWU.UWU':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/UltimaWeaponUltimate.cs', '究极神兵绝境战UWU 5阶段26文件(CFC539/T777/Name1644,1185,1801,2143,2137/Primary2212)客户端核表与默认启用(ScriptManager:478)；对齐BozjaEncounter.Output BozjaRuleKind.Aoe去重与P2Eruption形状、ThaleiaBackRectTemplate对齐P2CrimsonCyclone(49/5与44.5/0.5)及P3Landslide(44.55/4.55与40+R)、P1Mesohigh ObservedTether、P2SearingWind includeDeadTargets、P3Geocrush2(16/12切场与11110计数)、P4UltimatePredation UwUArcList两步解算、P4HomingLasers零预伤与GenericKnockback零禁区/About to be knocked into danger!提示，StormbloodUltimateUWU(4/4)与ChaoticCloudOfDarkness(4/4)exit0(task-38584)，实际DLL --native-replay(UwU/Ch01 exit 0 task-38606)与573入口scripts-only(1031 PASS至无关RunFaded task-38606)通过。build(task-38545) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Stormblood.Ultimate.UCOB.UCOB':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/BahamutUltimate.cs', '巴哈姆特绝境战UCOB 6阶段24文件(CFC280/T733/Primary1FDF)客户端核表与默认启用(ScriptManager:478)；对齐P1FireballResolve checkDelay/maxOverdue、P3FellruinTrio 0x50进入激活P3AethericProfusion、Hatch(0x94/IconID.Generate重置)、Quote五子组件、P2BahamutsFavor/Cauterize/Hypernova、P3五重奏与GrandOctet Move CW/CCW、P5Exaflare/AhkMorn/Enrage及GenericKnockback与GTFO抑制，StormbloodUltimateUCOB(4/4 task-39217)与StormbloodUltimateUWU(4/4)exit0，实际DLL --native-replay(UcOb/UwU exit 0 task-39314)与574入口scripts-only(1032 PASS至无关RunFaded task-39318)通过。build(build07.log) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Ultimate.TOP.TOP':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/OmegaProtocolUltimate.cs', '欧米茄绝境验证战TOP 6阶段24文件(CFC908/T1122/Name12256/Primary3D5C)客户端核表与默认启用(ScriptManager:478)；对齐UpdateTOP时间轴先于组件更新、移除BozjaEncounter.Total重复TOP ExtraCastTime、P1/P2/P3/P4/P5一二三运/P6全阶段机制与TopBaitDamage、P3HelloWorld default激活与P3OversampledWaveCannon Boss Source(isMon&&pOrder==0)、P5SolarRay/P5SigmaWaveCannon default激活、P5SigmaRearLasers maxShown=9迭代叠加与31638/31639符号及lenBack=0f，EndwalkerUltimateTOP(4/4 reg27.log)与StormbloodUltimateUCOB(4/4 reg-ucob.log)exit0，实际DLL --native-replay=Top,UcOb(exit 0 replay02.log)与575入口scripts-only(1033 PASS至无关RunFaded scripts01.log)通过。build(build03.log) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Ultimate.DSW1.DSW1':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/DragonsongsRepriseUltimate.cs', '幻想龙诗绝境战门神DSW1 2阶段9文件15组件(CFC788/T968/Name11319/Primary3139/Square22)客户端核表、ExtraCastTime(25302=1.0f,25310=0.5f)与默认启用(ScriptManager:478)；对齐HoliestOfHoly/Heavensblaze SbUltCast Enter序、CastStackSpread zero RaidwideOnResolve、HolyShieldBash/HolyBladedance/HyperdimensionalSlash(Square22夹紧与SbExConeCheck参数序)/ShiningBlade(0x1E43+11爆破与Execution)/HoliestHallowing(4s自定义等待)/Heavensflame(SimpleKnockbacks位移+防击退诊断)/PureOfHeart(Brightwing/Skyblind)及双Boss退场与Enrage，EndwalkerUltimateDSW1(4/4 reg07.log; 后随DSW2同步复验4/4 exit 0)与TOP/UCOB/UWU通过。build(build01.log) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Ultimate.TEA.TEA':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/EpicOfAlexanderUltimate.cs', '亚历山大绝境战TEA 4阶段37文件(CFC694/T887/Name9042/Primary2C47/R20 48边形)客户端核表、163项AID零ExtraCastTime、Optional ReplayActorState.LayoutId回放管线及默认启用(ScriptManager:478)；对齐P1FluidSwing/Cascade/Embolus/Protean/Tornado/Drainage/Throttle，P2 Intermission LimitCut零禁区与防击退省略、Nisi/WaterLightning、EarthMissileBaited/Ice VoidzoneAtCastTarget三态、PropellerWind indexed SDF、SuperJump实时BruteJustice诱饵，P3 TemporalStasis/Inception1..4/Wormhole，P4 FinalWord&Alpha TeaSpecialMode Freezing/Pyretic与1000d前瞻、SharedTankbuster非坦散开、AlmightyJudgment持久Danger与TemporalPrison LayoutId塔，ShadowbringersUltimateTEA(4/4 reg32.log exit 0)与DSW2/DSW1/TOP/StormbloodUltimate(4+4+4+8 exit 0)、实际DLL --native-replay=Tea,Dsw2(exit 0 smoke01.log)及577入口scripts-only(1035 PASS至无关RunFaded scripts01.log)通过。build(build01.log) 0错误14既有警告，DLL SHA256 A359792682BC6C91E7FAA0B8C62172866B0196C8EB74908378AF6BA7413DEB50，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Ultimate.FRU.FRU':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/FuturesRewrittenUltimate.cs', '光暗未来绝境战FRU 4阶段30文件(CFC1006/T1238/Name9707/Primary459B/R20 64边形与Intermission圆孔)客户端核表、ExtraCastTime对齐及默认启用；透传ActionEffect rotationInt(40145u/40235u/40292u)、对齐P1CyclonicBreakAIDodgeSpreadStack/P1UtopianSky时钟与BlastingZone清理/P1FallOfFaith/P2QuadrupleSlap/P2DiamondDustHouseOfLight(40202u/40203u+4轮选择排序)/ObserveFruTether(onlyRule)/CachePhaseActors/P3UltimateRelativity(FruRelInitAssignments+FruPrecisePositionSdf+40235u)/P3BlackHalo(60m扇形提示+40290u Effect计数)/P5FulgentBlade(MaxShown=1+Colors.AOE+Quantized+WDir精度)及FruDamage精简与KeepOnPhaseChange，DawntrailUltimateFRU(4/4 reg55.log exit 0)与TEA/DSW2/StormbloodUltimate(4+4+8 exit 0)、实际DLL --native-replay=Fru,Tea(exit 0 smoke-fru7.log)及578入口scripts-only(1036 PASS至无关RunFaded smoke-scripts.log)通过。build(build55.log) 0错误14既有警告，DLL SHA256 34766DB852FFDB5CF923B44D507CA51293FE4BB37088DDA38C52796939FFF878，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Ultimate.DMU.DMU':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/DancingMadUltimate.cs', '妖星乱舞绝境战DMU 5阶段(CFC1094/T1363/Name7131/Primary4C30/R20圆场)客户端核表、183项AID ExtraCastTime对齐及默认启用；对齐P1-P5时间轴与Output AOE去重、P1 WaveCannonTowers/HyperDrive/Blizzard/Lightning、P2 Forsaken八套塔/AllThingsEnding/Trine/UltimateEmbrace、P3 GenericKnockback(AeroIIIAssault/HeadTailWind)无禁区与碰壁提示/GenericBaitProximity(Water/FireCrystal/UmbraSmash)无禁区与AOE提示/Crystals元素延续/BlackHoleActors Voidzone、P4 GrandCross/TsunamiInferno/AntiLight/CursedShriek/AccelerationBomb/P4LightningSafeSpots与P5 FellForces/ChaoticFlareTB GenericBaitStack/ChaoticFlood Colors.Enemy/Celestriad/StrayApocalypse；DawntrailUltimateDMU(7/7 exit 0)与DawntrailUltimateFRU(4/4 exit 0)、实际DLL --native-replay=Dmu,Fru(exit 0)及619入口--scripts-only(exit 0)通过。build 0错误4既有警告，DLL SHA256 CC2DA0EDD728059CA59A2102F34B8A2D60044C780069EF1B9932BD0D565723C8，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Ultimate.DSW2.DSW2':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/DragonsongsRepriseUltimate.cs', '幻想龙诗绝境战本体DSW2 7阶段31文件(CFC788/T968/Name11319/Primary313C/R21 48边形与Square22切换)客户端核表、220项AID零缺失与34项ExtraCastTime100ms及默认启用(ScriptManager:478)；对齐P2至P7时间轴与Output Aoe去重、P3Geirskogul/P5EmptyDimension Artillery ShapeOverride、P2StrengthOfTheWard2Voidzones顺序、P4i倒带检测、P5Wrath SpiralPierce/AscalonsMercyRevealed/Twister/CauterizeBait、P6 HallowedPlume Actions/AkhAfah default及P7塔default激活，EndwalkerUltimateDSW2(4/4 reg19.log exit 0)与DSW1/TOP/StormbloodUltimate(4+4+8 exit 0)、实际DLL --native-replay=Dsw2,Dsw1,Top(exit 0 smoke01.log)及576入口scripts-only(1034 PASS至无关RunFaded scripts01.log)通过。build(build01.log) 0错误14既有警告，DLL SHA256 2D4D94B5F48E0D7962A945F25E1BD2215473E2553C99ECE50306A197DCA48194，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P1SErichthonios.P1S':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/ErichthoniosSavage.cs', '万魔殿边境之狱零式1 P1SErichthonios 5组件，CFC809/T1003 Name10576/Primary3522，ExtraCastTime 26102..26107/26114..26119=0.5f；对齐0x310000 CastStartFork双分支、ShiningCells/SlamShut切场与P1SCellsBorderLines、AetherExplosion、Flails、Intemperance、Knockback及Shackles，模型差分EndwalkerSavageP1(4/4)exit0，实际DLL replay(task-26151)与544入口scripts-only通过。build(task-26121) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P2SHippokampos.P2S':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HippokamposSavage.cs', '万魔殿边境之狱零式2 P2SHippokampos 11组件，CFC811/T1005 Name10348/Primary359B；对齐SewageDeluge双事件Clipper边界与ewSavSampleRadius、DoubledImpact、SewageEruption(26673)、Cataract无DirectionOffset检查与带MathF.PI绘制、P2SCoherence extraExit挂EwSavCond、ChannelingFlow、Dissociation、KampeosHarma、OminousBubbling/PredatoryAvarice/TaintedFlood，模型差分EndwalkerSavageP1(4/4)exit0，实际DLL replay(task-26151)与544入口scripts-only通过。build(task-26121) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P3SPhoinix.P3S':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/PhoinixSavage.cs', '万魔殿边境之狱零式3 P3SPhoinix 24组件，CFC807/T1007 Name10720/Primary353F；对齐SunBirdLarge.FinishedTethers 1帧锁存(p3sSunBirdFinishedTethers)、P3STrailOfCondemnation extraExit挂EwSavCond、P3SInCone零距离返回false、DarkTwister ignoreImmunes=true与stopAtWall=false、BurningTwister(26362)计数及Heat/Brand/Fireplume/Fledgling/Flames/Storms/Sunshadow，模型差分EndwalkerSavageP1(4/4)exit0，实际DLL replay(task-26151)与544入口scripts-only通过。build(task-26121) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P4S1Hesperos.P4S1':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HesperosSavage.cs', '万魔殿边境之狱零式4 P4S1Hesperos 10组件，CFC801/T1009 Name10744/Primary35FD；对齐不可选中退出、SettingTheScene(5..20及回退)、PinaxUptime、Pinax四元素+32x32+13码击退、Shift(actor.Actor.Rotation)、ElementalBelone、VengefulBelone、BeloneCoils、InversiveChlamys与DirectorsBelone，模型差分EndwalkerSavageP2(4/4)exit0，实际DLL replay(task-26744)与546入口scripts-only通过。build(task-26702) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P4S2Hesperos.P4S2':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HesperosSavage.cs', '万魔殿边境之狱零式4 P4S2Hesperos 10组件，CFC801/T1009 Name10744/Primary3600；对齐DemigodDouble、HeartStake、NearFarSight、HellsSting(actor.Actor.Rotation+22.5°)、WreathOfThorns1..5及CurtainCall(默认T/H先破与Act6再激活)，模型差分EndwalkerSavageP2(4/4)exit0，实际DLL replay(task-26744)与546入口scripts-only通过。build(task-26702) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P5SProtoCarbuncle.P5S':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/ProtoCarbuncleSavage.cs', '万魔殿炼净之狱零式1 P5SProtoCarbuncle 16组件+VenomDrops，CFC873/T1082 Name11440/Primary39EA，30482 ExtraCastTime=0.5f；对齐RubyGlow1..6 EAnim/网格线/Danger=false/P5SNavigation/SbExQuantized/Hint顺序、DoubleRush、SquallSurge、VenomTowers(3..10)、ClawTail与StarvingStampede，模型差分EndwalkerSavageP2(4/4)exit0，实际DLL replay(task-26744)与546入口scripts-only通过。build(task-26702) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P6SHegemone.P6S':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HegemoneSavage.cs', '万魔殿炼净之狱零式2 P6SHegemone 13组件+DarkDome，CFC881/T1084 Name11381/Primary3A37，30855 ExtraCastTime=0.7f与30849/30851=0.5f；对齐Synergy、Polyominoid(1..16+Tether207交换)、UnholyDarkness/DarkAshes/DarkSphere/PteraIxouSpreadStack(CastStackSpread零预测伤)、Exocleaver/ChorosIxou(actor.Actor.Rotation)、PathogenicCells、Transmission(208/209+2s预警)、Agonies、AetheronecrosisPredation与PteraIxou，模型差分EndwalkerSavageP3(3/3)exit0，实际DLL replay(task-27098)与548入口scripts-only通过。build(task-27093) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P7SAgdistis.P7S':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/AgdistisSavage.cs', '万魔殿炼净之狱零式3 P7SAgdistis 23组件，CFC877/T1086 Name11374/Primary3A2D，30744=0.5f/30753=1.2f/30758=0.8f；对齐Border多平台桥面Clipper边界与BuildFromRelative/RelPolygonContour精度、DispersedCondensedAero、BladesOfAttis(RebuildP7SBladesCache)、HemitheosHoly/Spread、BoughOfAttisBack/Front/Side、WindsHoly四波与30748推进、HemitheosAeroKnockback1/2及ForbiddenFruit1..10(0x11D1/FF4中场圈/FF5塔/FF8/FF10仅绘连线)，模型差分EndwalkerSavageP3(3/3)exit0，实际DLL replay(task-27098)与548入口scripts-only通过。build(task-27093) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P8S1Hephaistos.P8S1':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HephaistosSavage.cs', '万魔殿炼净之狱零式4 P8S1Hephaistos 28组件(同域双阶段加载)，CFC884/T1088 Name11399/Primary3AC9，ExtraCastTime 30992/30993=1.0f/31032=0.6f/31236/31237=0.8f；对齐Primary.Destroyed退场、0x30000 CastStartFork双分支、RayRectangleTemplate全宽与SunforgeHint全局提示/ActionId过滤、TetraOctaFlare、ManifoldFlames/Nest、CthonicVent(30f/42.426407f)、Flameviper、Footprint、UpliftStompDead、SnakingKick、Snake1/2(+1.1f Gaze ForbiddenDirections)、Gorgospit、QuadrupedalImpact/Crush(+0.9f)与BlazingFootfalls，模型差分EndwalkerSavageP4(3/3)exit0，实际DLL replay(task-27491)与549入口scripts-only通过。build(task-27466) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P8S2.P8S2':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HephaistosSavage.cs', '万魔殿炼净之狱零式4 P8S2Hephaistos 12组件(同域双阶段加载)，CFC884/T1088 Name11399/Primary3AE5，ExtraCastTime 31148=4.3f；对齐AshingBlaze(±10)、TyrantsUnholyDarkness、NaturalAlignment(修复EwExUniformStackSpreadNavigation NumInside排除ForbiddenMask)、EndOfDays(0x11D3前3)、HighConcept1/2状态与MapEffect塔、EndOfDaysTethered、LimitlessDesolation(零预测伤+0x4C..0x55/0x0A..0x0C塔)、EgoDeath(SID2999)与Dominion，模型差分EndwalkerSavageP4(3/3)exit0，受影响消费者EndwalkerSavageP3(3/3)与EndwalkerExtreme(16/16)通过，实际DLL replay(task-27491)与549入口scripts-only通过。build(task-27466) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P9SKokytos.P9SKokytos':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/KokytosSavage.cs', '万魔殿天狱之狱零式1 P9SKokytos 28组件，CFC937/T1148 Name12369/Primary3ED7，ExtraCastTime 33133/33136/33138/33145/33421=1.0f/33141=2.0f；对齐Clipper 0/45度多边形与SafeWall击退、ArchaicRockbreakerPairs MaxSize=int.MaxValue与Line旋转/序、Combination安全点、LevinstrikeShock四塔、Charibdys/BeastlyBile/Thunderbolt与EclipticMeteor视线遮挡(BozjaMeteorTemplate)，模型差分EndwalkerSavageP5(4/4)exit0，受影响消费者EndwalkerSavageP4(3/3)exit0，实际DLL replay(EXIT=0)与552入口scripts-only(1010 PASS)通过。build(task-28204) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P10SPandaemonium.P10SPandaemonium':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/PandaemoniumSavage.cs', '万魔殿天狱之狱零式2 P10SPandaemonium 24组件，CFC939/T1150 Name12354/Primary3F1D，ExtraCastTime 33400/33437/33439=0.6f/33408=1.2f/33417/33419/34768/34769/34771/34772=0.2f/33423=0.8f/33433=1.1f；对齐Border L/R/LR桥面Clipper、DividingWings连线源原点与首次钟/预伤、SteelWeb/DaemoniacBonds、PandaemoniacPillars Effect计次+EwSavTowerDamage、Turrets射线截断、Meltdown安全色与PartedPlumes(MaxDangerColor=2)，模型差分EndwalkerSavageP5(4/4)exit0，受影响消费者EndwalkerSavageP4(3/3)exit0，实际DLL replay(EXIT=0)与552入口scripts-only通过。build(task-28204) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P11SThemis.P11SThemis':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/ThemisSavage.cs', '万魔殿天狱之狱零式3 P11SThemis 21组件，CFC941/T1152 Name12388/Primary3EF2，ExtraCastTime 33254/33255=2.8f/33260/33261/34739/34740=1.9f/33306/33307/34692/34693=0.5f；对齐Dike/Styx/JuryOverrulingProtean(BaitAway队列序与Raidwide预伤)/InevitableLawSentence/UpheldOverruling/DivisiveOverruling/ArcaneRevelation/DismissalOverruling/Lightstream/DarkAndLight/DarkCurrent前3Danger/BlindingLight/HeartOfJudgment+EwSavTowerDamage，模型差分EndwalkerSavageP5(4/4)exit0，受影响消费者EndwalkerSavageP4(3/3)exit0，实际DLL replay(EXIT=0)与552入口scripts-only通过。build(task-28204) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P12S1Athena.P12S1Athena':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/AthenaSavage.cs', '万魔殿天狱之狱零式4 P12S1Athena 28组件(同域双阶段加载)，CFC943/T1154 Name12377/Primary3F2B；对齐HP<=1且!Targetable退出、Glaukopis、WhiteFlame(GenericBaitAway保留全部引导仅提示用Forbidden)、TrinityOfSouls(+2.6f与Trinity提示)、Engravement1/2/3(Engramevent2Spread raidwideOnResolve=true/Shock默认时钟)、Superchain1/2A/2B(loop j与无条件提示)、Dialogos、TheosCrossSaltire(Casts计数)、Palladion(Activation时钟/Avoid baiting提示/MainTargetID预测Voidzone)、DestroyPlatforms与Parthenos，模型差分EndwalkerSavageP6(3/3)exit0，受影响消费者EndwalkerSavageP5(4/4)exit0，实际DLL replay(EXIT=0)与553入口scripts-only(1011 PASS)通过。build(task-28986) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Endwalker.Savage.P12S2PallasAthena.P12S2PallasAthena':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/AthenaSavage.cs', '万魔殿天狱之狱零式4 P12S2PallasAthena 27组件(同域双阶段加载)，CFC943/T1154 Name12382/Primary3F35，ExtraCastTime 33571=2.6f；对齐PalladianGrasp、CrushHelm、Gaiaochos大/小场地切换与MapEffect9恢复、MissingLink、UltimaRay/DemiParhelion/Geocentrism(Activation+Asin/Atan2)、DivineExcoriation、UltimaBlow、ClassicalConcepts1/2、Implode(Casts计数)、PalladianRayBait/AOE、Caloric1/2(2Part1假分摊1/1)、Ekpyrosis、Pangenesis(默认塔时钟+Activation 4d)与FactorIn，模型差分EndwalkerSavageP6(3/3)exit0，受影响消费者EndwalkerSavageP5(4/4)exit0，实际DLL replay(EXIT=0)与553入口scripts-only通过。build(task-28986) 0错误14既有警告，SDK10.0.303，实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Foray.FATE.FatalAllure.FatalAllure':
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/FatalAllure.cs', '新月岛南征FATE1971 FatalAllure 4常驻组件，CFC1018/T1252 Primary47DF客户端核表(10AID extra=0)；对齐Mini/ArmOfPurgatory/VoidFireIII、DarkMistVoidFireIII(43048转R25+43049锁存+HuntAglaopePendingStatuses跟踪SID991魅惑确认清除)与VodorigaServant(0x47E0=2)>Boss(0x47DF=1)目标优先级，模型差分model-fatalallure(1场景)exit0，实际DLL replay与491入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Foray.Duel.Duel2Lyon.Duel2Lyon':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/BozjaSouth.cs', '博兹雅单挑Duel2Lyon 16常驻组件，CFC735/T920 DE8/Name9409/Primary2E8D客户端核表(23AID extra=0)；对齐R24.5→0x1EB02F缩20f、Enaero(SID206仅提示不自动驱散)、HeartOfNature同心、TasteOfBlood、RavenousGale(0x1E8910)、WindsPeakKB(15码+免疫)、SplittingRage Misdirection、TheKingsNotice、TwinAgonies、NaturesBlood(Circle4f旋转0f七跳)、SpitefulFlame(0x2E8F/12x20808)、DynasticFlame(Tether5+Circle18f+4球)及SkyrendingStrike，模型差分model-duel2(2场景)exit0，实际DLL replay-duels-p1与488入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Foray.Duel.Duel3Sartauvoir.Duel3Sartauvoir':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/BozjaSouth.cs', '博兹雅单挑Duel3Sartauvoir 12常驻组件，CFC735/T920 DE12/Name9384/Primary2E6E客户端核表(30AID extra=0)；对齐Square36x36、Flashover/FlamingRain/TimeEruption分组/ThermalGust/Pyrolatry/PillarOfFlame、Backdraft(16f无视免疫+四反向安全扇交集SDF对齐MathF.SinCos)、Flamedive(0x2E70)、Meltdown(20653/8x20654)、SearingWind(0x2E6F实时Actors.Values仅Obstacle隔离)、ThermalWave(20652/20651)及BioIV(SID18仅提示不自动康复)，模型差分model-duel3(2场景)exit0，实际DLL replay-duels-p1与488入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Foray.Duel.Duel6Lyon.Duel6Lyon':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/Zadnor.cs', '扎杜诺尔单挑Duel6Lyon(WIP) 13常驻组件，CFC778/T975 DE31/Name9409/Primary31C1客户端核表(27AID extra=0)；对齐OnFire(SID2547仅提示不自动驱散)、WildfiresFury、HeavenAndEarth(1.2f步进与duelHeavenCasts)、CagedHeartOfNature(R6)、HeartOfNatureConcentric、TasteOfBloodAndDuelOrDie(23836与WildfireCrucible同ID共存+180度)、FlamesMeet十字、WindsPeak+KB(免疫)、SplittingRage Misdirection、NaturesBlood(Circle4f)及MoveMountains，模型差分model-duel6(2场景)exit0，实际DLL replay-duels-p1与488入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    c01ass_entries = {
        'BossMod.Endwalker.VariantCriterion.C01ASS.C011Silkie.C011NSilkie': ('Presets/Criterion/Entries/C011NSilkie.cs', '异闻希拉狄哈水道C011NSilkie(普通羽衣精) 15组件，CFC878/T1075/Name11369/Primary39F2客户端核表(ExtraCastTime 30554=10/30545..6=15)；对齐SilkieBorderTemplate、PuffTracker(3305..3307)、PuffTethers1/2、NDustBluster(16码+WindImmune)、SlipperySoapCharge/AOE、SoapsudStatic与EasternEwers，模型差分--filter=C01ASS(12场景)exit0，实际DLL replay与497入口scripts-only通过。build03 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'),
        'BossMod.Endwalker.VariantCriterion.C01ASS.C011Silkie.C011SSilkie': ('Presets/Criterion/Entries/C011SSilkie.cs', '零式异闻希拉狄哈水道C011SSilkie(零式羽衣精) 15组件，CFC879/T1076/Name11369/Primary39F5客户端核表(ExtraCastTime 30589=10/30580..1=15)；对齐SilkieBorderTemplate、PuffTracker(3305..3307)、PuffTethers1/2、SDustBluster(16码+WindImmune)、SlipperySoapCharge/AOE、SoapsudStatic与EasternEwers，模型差分--filter=C01ASS(12场景)exit0，实际DLL replay与497入口scripts-only通过。build03 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'),
        'BossMod.Endwalker.VariantCriterion.C01ASS.C012Gladiator.C012NGladiator': ('Presets/Criterion/Entries/C012NGladiator.cs', '异闻希拉狄哈水道C012NGladiator(普通剑斗士) 15组件，CFC878/T1075/Name11387/Primary39A5客户端核表；对齐NRushOfMightFront/Back、NSculptorsPassion(26708分摊队列+伤害预测)、CurseOfTheFallen(3290/3293/3292+ForbiddenPlayers Shared伤害门控)、NRingOfMight1Out..3In、GoldenSilverFlame(3295/3296)、NRackAndRuin、NNothingBesideRemains、NSunderedRemains与ScreamOfTheFallen(3004/3005/30314)，模型差分--filter=C01ASS(12场景)exit0，实际DLL replay与497入口scripts-only通过。build03 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'),
        'BossMod.Endwalker.VariantCriterion.C01ASS.C012Gladiator.C012SGladiator': ('Presets/Criterion/Entries/C012SGladiator.cs', '零式异闻希拉狄哈水道C012SGladiator(零式剑斗士) 15组件，CFC879/T1076/Name11387/Primary3A10客户端核表；对齐SRushOfMightFront/Back、SSculptorsPassion(26708分摊队列+伤害预测)、CurseOfTheFallen(3290/3293/3292+ForbiddenPlayers Shared伤害门控)、SRingOfMight1Out..3In、GoldenSilverFlame(3295/3296)、SRackAndRuin、SNothingBesideRemains、SSunderedRemains与ScreamOfTheFallen(3004/3005/30636)，模型差分--filter=C01ASS(12场景)exit0，实际DLL replay与497入口scripts-only通过。build03 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'),
        'BossMod.Endwalker.VariantCriterion.C01ASS.C013Shadowcaster.C013NShadowcaster': ('Presets/Criterion/Entries/C013NShadowcaster.cs', '异闻希拉狄哈水道C013NShadowcaster(普通泽雷斯·夏) 12组件，CFC878/T1075/Name11393/Primary39AA客户端核表(ExtraCastTime 29850=7)；对齐ZelessBorderTemplate、NFiresteelFracture描边、NPortalsBurn/Mirror(EObjAnimation)、FiresteelStrike仅读targets[0]、NBlazingBenifice、CrypticFlames、CastShadow(12扇形)、NInfernWave1/2原文提示与PortalsWave/NPureFire，模型差分--filter=C01ASS(12场景)exit0，实际DLL replay与497入口scripts-only通过。build03 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'),
        'BossMod.Endwalker.VariantCriterion.C01ASS.C013Shadowcaster.C013SShadowcaster': ('Presets/Criterion/Entries/C013SShadowcaster.cs', '零式异闻希拉狄哈水道C013SShadowcaster(零式泽雷斯·夏) 12组件，CFC879/T1076/Name11393/Primary39E1客户端核表(ExtraCastTime 29850=7)；对齐ZelessBorderTemplate、SFiresteelFracture描边、SPortalsBurn/Mirror(EObjAnimation)、FiresteelStrike仅读targets[0]、SBlazingBenifice、CrypticFlames、CastShadow(12扇形)、SInfernWave1/2原文提示与PortalsWave/SPureFire，模型差分--filter=C01ASS(12场景)exit0，实际DLL replay与497入口scripts-only通过。build03 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'),
    }
    if row['module'] in c01ass_entries:
        entry, note = c01ass_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    c02amr_entries = {
        'BossMod.Endwalker.VariantCriterion.C02AMR.C021Shishio.C021NShishio': ('Presets/Criterion/Entries/C021NShishio.cs', 'C021NShishio native BozjaScript entry; offline C02AMR diff (12/12) + ScriptSmoke C021NShishio replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C02AMR.C021Shishio.C021SShishio': ('Presets/Criterion/Entries/C021SShishio.cs', 'C021SShishio native BozjaScript entry; offline C02AMR diff (12/12) + ScriptSmoke C021SShishio replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C02AMR.C022Gorai.C022NGorai': ('Presets/Criterion/Entries/C022NGorai.cs', 'C022NGorai native BozjaScript entry; offline C02AMR diff (12/12) + ScriptSmoke C022NGorai replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C02AMR.C022Gorai.C022SGorai': ('Presets/Criterion/Entries/C022SGorai.cs', 'C022SGorai native BozjaScript entry; offline C02AMR diff (12/12) + ScriptSmoke C022SGorai replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C02AMR.C023Moko.C023NMoko': ('Presets/Criterion/Entries/C023NMoko.cs', 'C023NMoko native BozjaScript entry; offline C02AMR diff (12/12) + ScriptSmoke C023NMoko replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C02AMR.C023Moko.C023SMoko': ('Presets/Criterion/Entries/C023SMoko.cs', 'C023SMoko native BozjaScript entry; offline C02AMR diff (12/12) + ScriptSmoke C023SMoko replay PASS'),
    }
    if row['module'] in c02amr_entries:
        entry, note = c02amr_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    c03aai_entries = {
        'BossMod.Endwalker.VariantCriterion.C03AAI.C031Ketuduke.C031NKetuduke': ('Presets/Criterion/Entries/C031NKetuduke.cs', 'C031NKetuduke native BozjaScript entry; offline C03AAI diff (12/12) + ScriptSmoke C031NKetuduke replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C03AAI.C031Ketuduke.C031SKetuduke': ('Presets/Criterion/Entries/C031SKetuduke.cs', 'C031SKetuduke native BozjaScript entry; offline C03AAI diff (12/12) + ScriptSmoke C031SKetuduke replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C03AAI.C032Lala.C032NLala': ('Presets/Criterion/Entries/C032NLala.cs', 'C032NLala native BozjaScript entry; offline C03AAI diff (12/12) + ScriptSmoke C032NLala replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C03AAI.C032Lala.C032SLala': ('Presets/Criterion/Entries/C032SLala.cs', 'C032SLala native BozjaScript entry; offline C03AAI diff (12/12) + ScriptSmoke C032SLala replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C03AAI.C033Statice.C033NStatice': ('Presets/Criterion/Entries/C033NStatice.cs', 'C033NStatice native BozjaScript entry; offline C03AAI diff (12/12) + ScriptSmoke C033NStatice replay PASS'),
        'BossMod.Endwalker.VariantCriterion.C03AAI.C033Statice.C033SStatice': ('Presets/Criterion/Entries/C033SStatice.cs', 'C033SStatice native BozjaScript entry; offline C03AAI diff (12/12) + ScriptSmoke C033SStatice replay PASS'),
    }
    if row['module'] in c03aai_entries:
        entry, note = c03aai_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    variant_criterion_finish_entries = {
        'BossMod.Endwalker.VariantCriterion.V2MountRokkon.V20ShishuChochin.V20ShishuChochin': ('Presets/Variant/Entries/V20ShishuChochin.cs', 'V20ShishuChochin native BozjaScript entry; offline VariantCriterionFinish diff (7/7) + ScriptSmoke V20ShishuChochin replay PASS'),
        'BossMod.Dawntrail.Criterion.C01AMT.C011DaryaTheSeaMaid.DaryaTheSeaMaid': ('Presets/Criterion/Entries/C011DaryaTheSeaMaid.cs', 'C011DaryaTheSeaMaid native BozjaScript entry; offline VariantCriterionFinish diff (7/7) + Ad01 (3/3) + ScriptSmoke C011DaryaTheSeaMaid replay PASS'),
        'BossMod.Dawntrail.Criterion.C01AMT.C013PariOfPlenty.PariOfPlenty': ('Presets/Criterion/Entries/C013PariOfPlenty.cs', 'C013PariOfPlenty native BozjaScript entry; offline VariantCriterionFinish diff (7/7) + ScriptSmoke C013PariOfPlenty replay PASS'),
    }
    if row['module'] in variant_criterion_finish_entries:
        entry, note = variant_criterion_finish_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    alliance_finish_entries = {
        'BossMod.Endwalker.Alliance.A32Llymlaen.A32Llymlaen': ('Presets/Alliance/Entries/Llymlaen.cs', 'A32Llymlaen native BozjaScript entry; offline AllianceFinish diff (8/8) + ScriptSmoke Llymlaen replay PASS'),
        'BossMod.Endwalker.Alliance.A33Oschon.A33Oschon': ('Presets/Alliance/Entries/Oschon.cs', 'A33Oschon native BozjaScript entry; offline AllianceFinish diff (8/8) + ScriptSmoke Oschon replay PASS'),
        'BossMod.Endwalker.Alliance.A34Eulogia.A34Eulogia': ('Presets/Alliance/Entries/Eulogia.cs', 'A34Eulogia native BozjaScript entry; offline AllianceFinish diff (8/8) + ScriptSmoke Eulogia replay PASS'),
        'BossMod.Shadowbringers.Alliance.A33RedGirl.A33RedGirl': ('Presets/Alliance/Entries/RedGirl.cs', 'A33RedGirl native BozjaScript entry; offline AllianceFinish diff (8/8) + Jeuno (6/6) + ScriptSmoke RedGirl replay PASS'),
    }
    if row['module'] in alliance_finish_entries:
        entry, note = alliance_finish_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    drs_part1_entries = {
        'BossMod.Shadowbringers.Foray.DelubrumReginae.DRS1TrinitySeeker.DRS1TrinitySeeker': ('Presets/Foray/Entries/DelubrumSavage.cs', 'DRS1TrinitySeeker native DelubrumSavage entry; offline DrsPart1 diff (6/6) + DRN1 (16/16) + ScriptSmoke Drs1 replay PASS'),
        'BossMod.Shadowbringers.Foray.DelubrumReginae.DRS2StygimolochWarrior.DRS2StygimolochWarrior': ('Presets/Foray/Entries/DelubrumSavage.cs', 'DRS2StygimolochWarrior native DelubrumSavage entry; offline DrsPart1 diff (6/6) + ScriptSmoke Drs2 replay PASS'),
        'BossMod.Shadowbringers.Foray.DelubrumReginae.DRS7StygimolochLord.DRS7StygimolochLord': ('Presets/Foray/Entries/DelubrumSavage.cs', 'DRS7StygimolochLord native DelubrumSavage entry; offline DrsPart1 diff (6/6) + ScriptSmoke Drs7 replay PASS'),
    }
    if row['module'] in drs_part1_entries:
        entry, note = drs_part1_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    drs_part2_entries = {
        'BossMod.Shadowbringers.Foray.DelubrumReginae.DRS4QueensGuard.DRS4QueensGuard': ('Presets/Foray/Entries/DelubrumSavage.cs', 'DRS4QueensGuard native DelubrumSavage entry; offline DrsPart2 diff (7/7) + DRN3 (13/13) + ScriptSmoke Drs4 replay PASS'),
        'BossMod.Shadowbringers.Foray.DelubrumReginae.DRS6TrinityAvowed.DRS6TrinityAvowed': ('Presets/Foray/Entries/DelubrumSavage.cs', 'DRS6TrinityAvowed native DelubrumSavage entry; offline DrsPart2 diff (7/7) + ScriptSmoke Drs6 replay PASS'),
        'BossMod.Shadowbringers.Foray.DelubrumReginae.DRS8Queen.DRS8Queen': ('Presets/Foray/Entries/DelubrumSavage.cs', 'DRS8Queen native DelubrumSavage entry; offline DrsPart2 diff (7/7) + DRN6 (8/8) + ScriptSmoke Drs8 replay PASS'),
    }
    if row['module'] in drs_part2_entries:
        entry, note = drs_part2_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    stormblood_extreme_entries = {
        'BossMod.Stormblood.Extreme.Ex6Byakko.Ex6Byakko': ('Presets/Trials/Entries/ByakkoExtreme.cs', 'Ex6Byakko native StormbloodExtreme entry (CFC 291/T758/Primary 0x20F3/NameID 7092); offline StormbloodExtreme diff (7/7) + ScriptSmoke Ex6Byakko replay + 519 scripts-only PASS'),
        'BossMod.Stormblood.Extreme.Ex7Suzaku.Ex7Suzaku': ('Presets/Trials/Entries/SuzakuExtreme.cs', 'Ex7Suzaku native StormbloodExtreme entry (CFC 597/T811/Primary 0x2464/NameID 7702); ScarletPlumeTailFeather ForbiddenTargets diagnostic-only, omit auto-Provoke; offline StormbloodExtreme diff (7/7) + ScriptSmoke Ex7Suzaku replay + 519 scripts-only PASS'),
        'BossMod.Stormblood.Extreme.Ex8Seiryu.Ex8Seiryu': ('Presets/Trials/Entries/SeiryuExtreme.cs', 'Ex8Seiryu native StormbloodExtreme entry (CFC 638/T825/Primary 0x25EC/NameID 7922); offline StormbloodExtreme diff (7/7) + ScriptSmoke Ex8Seiryu replay + 519 scripts-only PASS'),
    }
    if row['module'] in stormblood_extreme_entries:
        entry, note = stormblood_extreme_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    endwalker_extreme_p1_entries = {
        'BossMod.Endwalker.Extreme.Ex1Zodiark.Ex1Zodiark': ('Presets/Trials/Entries/ZodiarkExtreme.cs', 'Ex1Zodiark native EndwalkerExtreme entry (CFC 803/T993/Primary 0x324D/NameID 10456); AlgedonTL/TR ExtraCastTime100ms=10 verified; offline EndwalkerExtreme diff (7/7) + ScriptSmoke Ex1Zodiark replay + 522 scripts-only PASS'),
        'BossMod.Endwalker.Extreme.Ex2Hydaelyn.Ex2Hydaelyn': ('Presets/Trials/Entries/HydaelynExtreme.cs', 'Ex2Hydaelyn native EndwalkerExtreme entry (CFC 791/T996/Primary 0x34ED/NameID 10453); dual phase + weapon fork timeline, SinCos parity; offline EndwalkerExtreme diff (7/7) + ScriptSmoke Ex2Hydaelyn replay + 522 scripts-only PASS'),
        'BossMod.Endwalker.Extreme.Ex3Endsigner.Ex3Endsinger': ('Presets/Trials/Entries/EndsingerExtreme.cs', 'Ex3Endsinger native EndwalkerExtreme entry (CFC 846/T998/Primary 0x38BF/NameID 10448); Planets/Elenchos/Twinsong/Despair/Endsong parity; offline EndwalkerExtreme diff (7/7) + ScriptSmoke Ex3Endsinger replay + 522 scripts-only PASS'),
    }
    if row['module'] in endwalker_extreme_p1_entries:
        entry, note = endwalker_extreme_p1_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    endwalker_extreme_p2_entries = {
        'BossMod.Endwalker.Extreme.Ex4Barbariccia.Ex4Barbariccia': ('Presets/Trials/Entries/BarbaricciaExtreme.cs', 'Ex4Barbariccia native EndwalkerExtreme entry (CFC 871/T1072/Primary 0x39CE/NameID 11398); StiffBreeze/SavageBarbery/HairRaid/WindingGale/BrutalRush/ImpactKnockback parity; offline EndwalkerExtremeP2 diff (9/9) + EndwalkerExtreme (16/16) + ScriptSmoke Ex4Barbariccia replay + 526 scripts-only PASS'),
        'BossMod.Endwalker.Extreme.Ex5Rubicante.Ex5Rubicante': ('Presets/Trials/Entries/RubicanteExtreme.cs', 'Ex5Rubicante native EndwalkerExtreme entry (CFC 924/T1096/Primary 0x3D8C/NameID 12057); dual-phase BlazingRapture, OrdealOfPurgation/ArchInferno/Flamesent/Welts/Flamerake/PartialTotalImmolation parity; offline EndwalkerExtremeP2 diff (9/9) + EndwalkerExtreme (16/16) + ScriptSmoke Ex5Rubicante replay + 526 scripts-only PASS'),
        'BossMod.Endwalker.Extreme.Ex6Golbez.Ex6Golbez': ('Presets/Trials/Entries/GolbezExtreme.cs', 'Ex6Golbez native EndwalkerExtreme entry (CFC 950/T1141/Primary 0x3F57/NameID 12365); GaleSphere/AzdajasShadow/DragonsDescent/DoubleMeteor/Explosion/VoidStardust parity; offline EndwalkerExtremeP2 diff (9/9) + EndwalkerExtreme (16/16) + ScriptSmoke Ex6Golbez replay + 526 scripts-only PASS'),
        'BossMod.Endwalker.Extreme.Ex7Zeromus.Ex7Zeromus': ('Presets/Trials/Entries/ZeromusExtreme.cs', 'Ex7Zeromus native EndwalkerExtreme entry (CFC 965/T1169/Primary 0x40AD/NameID 12586); 3-phase timeline, AbyssalEchoes/SableThread/VoidBio/Nox/MeteorImpactCharge/FracturedEventide parity; offline EndwalkerExtremeP2 diff (9/9) + EndwalkerExtreme (16/16) + ScriptSmoke Ex7Zeromus replay + 526 scripts-only PASS'),
    }
    if row['module'] in endwalker_extreme_p2_entries:
        entry, note = endwalker_extreme_p2_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    dawntrail_extreme_p1_entries = {
        'BossMod.Dawntrail.Extreme.Ex1Valigarmanda.Ex1Valigarmanda': ('Presets/Trials/Entries/ValigarmandaExtreme.cs', 'verified 20261204-DawntrailExtremeP1 CFC 833 T1196 native model/timeline diff, EndwalkerExtreme consumers and actual DLL replay; full-dir 0 per AGENTS §4.3'),
        'BossMod.Dawntrail.Extreme.Ex2ZoraalJa.Ex2ZoraalJa': ('Presets/Trials/Entries/ZoraalJaExtreme.cs', 'verified 20261204-DawntrailExtremeP1 CFC 996 T1201 native model/timeline diff, EndwalkerExtreme consumers and actual DLL replay; full-dir 0 per AGENTS §4.3'),
    }
    if row['module'] in dawntrail_extreme_p1_entries:
        entry, note = dawntrail_extreme_p1_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    dawntrail_extreme_p2_entries = {
        'BossMod.Dawntrail.Extreme.Ex3QueenEternal.Ex3QueenEternal': ('Presets/Trials/Entries/QueenEternalExtreme.cs', 'verified 20261204-DawntrailExtremeP2 CFC 1017 T1243 native model/timeline diff, DawntrailExtremeP1/EndwalkerExtreme consumers and actual DLL replay; full-dir 0 per AGENTS §4.3'),
        'BossMod.Dawntrail.Extreme.Ex4Zelenia.Ex4Zelenia': ('Presets/Trials/Entries/ZeleniaExtreme.cs', 'verified 20261204-DawntrailExtremeP2 CFC 1031 T1271 native model/timeline diff, DawntrailExtremeP1/EndwalkerExtreme consumers and actual DLL replay; full-dir 0 per AGENTS §4.3'),
    }
    if row['module'] in dawntrail_extreme_p2_entries:
        entry, note = dawntrail_extreme_p2_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    dawntrail_extreme_p3_entries = {
        'BossMod.Dawntrail.Extreme.Ex5Necron.Ex5Necron': ('Presets/Trials/Entries/NecronExtreme.cs', 'verified 20261204-DawntrailExtremeP3 CFC 1062 T1296 native model/timeline diff, DawntrailExtremeP1/P2 & EndwalkerExtreme consumers and actual DLL replay (Slow SID 3464 hints-only); full-dir 0 per AGENTS §4.3'),
        'BossMod.Dawntrail.Extreme.Ex7Doomtrain.Ex7Doomtrain': ('Presets/Trials/Entries/DoomtrainExtreme.cs', 'verified 20261204-DawntrailExtremeP3 CFC 1077 T1308 native model/timeline diff (upstream WIP scope Car1/Car2/Car3p1/Intermission), DawntrailExtremeP1/P2 & EndwalkerExtreme consumers and actual DLL replay; full-dir 0 per AGENTS §4.3'),
        'BossMod.Modules.Dawntrail.Extreme.Ex8Enuo.Ex8Enuo': ('Presets/Trials/Entries/EnuoExtreme.cs', 'verified 20261204-DawntrailExtremeP3 CFC 1116 T1362 native model/timeline diff, DawntrailExtremeP1/P2 & EndwalkerExtreme consumers and actual DLL replay (CurseoftheFlesh SID 3943 hints-only); full-dir 0 per AGENTS §4.3'),
    }
    if row['module'] in dawntrail_extreme_p3_entries:
        entry, note = dawntrail_extreme_p3_entries[row['module']]
        return 'mp_native_offline_verified', entry, note
    if row['module'] == 'BossMod.Shadowbringers.Foray.Duel.Duel1Gabriel.Gabriel':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/BozjaSouth.cs', '博兹雅单挑Duel1Gabriel(Gabriel) 11实际激活组件，CFC735/T920 DE4/Primary2DB7客户端核表(19AID extra=0)；对齐MagitekCannonVoidzone(0.9f+0x1EB054)、MagitekMissile(0x2DB8胶囊障碍)、MagitekCannonChase(Icon197+Move30+R13.5禁区)、DynamicSensoryJammer(SID1269 Pyretic仅诊断)、MissileLauncher、EnhancedMobility(20111击退+免疫+JeunoInvertedRectTemplate)、Burst(R4塔)、EnhancedMobilityWeakpoint(SID1707..1709眼球)、EnhancedMobilityFullyAnalyzedHint与InfraredHomingMissileBait/Circle15，模型差分model-duels-all(12场景)exit0，实际DLL replay与491入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Foray.Duel.Duel4Dabog.Duel4Dabog':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/Zadnor.cs', '扎杜诺尔单挑Duel4Dabog 10实际激活组件，CFC778/T975 DE19/Name9958/Primary3261客户端核表(29AID extra=0)；对齐完整多阶段状态机与Boss death时间轴、LeftArmSlash、RightArmCometShort/Long(12/25码击退+R5塔)、LeftArmMetalCutterKnockbackShort/Long(5/15码击退+免疫)、LeftArmMetalCutterAOE(24253→π→24254)、RightArmRayNormal、RightArmBlasterFragment/Boss、LeftArmWave、RightArmRayVoidzone(0.9f+0x1EB1A4)及RightArmRayBuffed(源OnEventCast仅递减/NumCasts重算+安全中点圆)，模型差分model-duels-all(12场景)exit0，实际DLL replay与491入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Shadowbringers.Foray.Duel.Duel5Menenius.Duel5Menenius':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/Zadnor.cs', '扎杜诺尔单挑Duel5Menenius(Contributed) 13实际激活组件，CFC778/T975 DE23/Name9695/Primary31C4客户端核表(30AID extra=0)；对齐SpiralScourge、CallousCrossfire、RuinationCross、ReactiveMunition(SID1072 Pyretic)、SenseWeakness(caster.Actor.TargetId Freezing)、MagitekImpetus(1s强行军)、ProactiveMunition(MoveDistance=6自身扩圈)、BlueHiddenMines(R3.6 Join+SDF)、RedHiddenMines(TrapColor→R8)、GunberdShot、RuinationExaflare及Small/LargeGigaTempest(DuelExaChannel分通道缓存；严格对齐上游GigaTempest.cs Z==504f->null与X==-82f)，模型差分model-duels-all(12场景)exit0，实际DLL replay与491入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A13ArkAngels.A13ArkAngels':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/ArkAngels.cs', '朱诺第一巡行A13ArkAngels 19常驻组件(+2状态期CriticalReaverRaidwide/CriticalReaverEnrage)，CFC1015/T1248/Name13640/Primary4685客户端核表；59AID含41067/41068=5与SID4192..4194/4196，对齐DecisiveBattle/ArkShield优先级(-2)与BozjaScript.ArkAngelsTargetPriority、ArenaChange缩25f、Cloudsplitter、三连锁序列、Meteor打断提示、Utsusemi连线风筝、HavokSpiral 8跳与30度旋转、SpiralFinish多边形击退投影、Dragonfall 24人分摊/ForbiddenMask、Guillotine、DominionSlash、Rampage与ArroganceIncarnate，模型差分model-ark-angels(2场景)exit0，实际DLL replay-jeuno-p2与488入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A14ShadowLord.A14ShadowLord':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/ShadowLord.cs', '朱诺第一巡行A14ShadowLord 12常驻组件+Teleport分支(+状态期TeraSlash)，CFC1015/T1248/Name13653/Primary4657客户端核表；71AID含11项ExtraCastTime(5/10)，对齐Teleport阶段退出、UmbraSmash Exaflare、Implosion、GigaSlash三连与中圈安全孔、CthonicFury ComplexBounds 5码SpatialIndex与BurningBattlements保留CastRotation中心方孔、DarkNebula单/双施法线与一元负号方向精度、DamningStrikes 24人塔与GTFO from tower!优先提示及BozjaVirtueTowerGeometry转换、EchoesOfAgony 5击24人分摊、BindingSigil、UnbridledRage、DoomArc/DarkNova，模型差分model-shadow-lord(2场景)exit0，实际DLL replay-jeuno-p2与488入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A21FaithboundKirin.A21FaithboundKirin':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/FaithboundKirin.cs', '桑多利亚第二巡行FaithboundKirin 23实际组件，CFC1058/T1304/Name14053/Primary493C客户端核表；5项ExtraCastTime100ms、Default/Byakko/Rect/Suzaku四场地、DeadlyHold 0x52快照64槽+NPC、Bury/Shockwave、KirinCaptivator TimedCastHint、Moontide 1s窗口、Midwinter反向圆、EastwindWheel与雕臂SynchronizedStrikeSmite/Wringer/StrikingSmiting源差分通过（model-kirin 3场景exit0），实际DLL replay-a21-a24与481入口scripts-only通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A24Ealdnarche.A24Ealdnarche':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Ealdnarche.cs', '桑多利亚第二巡行Ealdnarche 23实际组件，CFC1058/T1304/Name14086/Primary460F客户端核表；7项ExtraCastTime100ms=10、缺失格2/3跳过与QuakeFreeze切格、UranosCascade、EmpyrealVortexRW、Sleep/Paralysis仅提示不自动按Esuna、GaeaStream exaflare提示、OmegaJavelinSpread(R7)/StellarBurst(Join 2.5f+R5反圆零预测伤)、Duplicate、FloodConcentric、Tornado(RenderFlags0+四档胶囊)、TornadoPull 16码聚拢投影与OrbitalLevin连线源差分通过（model-ealdnarche 3场景exit0），实际DLL replay-a21-a24通过。build01 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A35ShinryuParadox.A35ShinryuParadox':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/ShinryuParadox.cs', '风之第三巡行ShinryuParadox 25实际组件，CFC1117/T1368/Name14729/Primary4D92客户端核表；10项ExtraCastTime100ms=10补偿、AtomicTailArena 26顶点中心孔洞、FloorAOE高度分期、AtomicRay位置去重与49165清空、TwilightNebula/CelestialTrail 64槽及双怪死亡源差分通过（model-shinryu 3场景exit0），实际DLL replay-a35-a22-a23与479入口scripts-only通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A22UltimaOmega.A22UltimaOmega':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/UltimaOmega.cs', '桑多利亚第二巡行UltimaOmega 15实际组件，CFC1058/T1304/Name14231/Primary4919客户端核表；OmegaBlaster双读条偏移、EnergyRay反射查表与Effect FIFO、CitadelSiege主副双台随动及SafeGoal提示、TractorBeam DirBackward+minDistance:-5f垂直截断与SurfaceMissile/TrajectoryProjection源差分通过（model-ultima 3场景exit0），实际DLL replay-a35-a22-a23通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Alliance.A23Kamlanaut.A23Kamlanaut':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Kamlanaut.cs', '桑多利亚第二巡行Kamlanaut 17实际组件，CFC1058/T1304/Name14043/Primary48F8客户端核表；3项ExtraCastTime100ms补偿、KamlanautP1Arena 128边形与P2Bridges 1.15f半径缩放、BuildKamlanautTransitionPoly与5码SpatialIndex网格SDF、LightBlade双读条Risky保留、SublimeEstoc时间轴及ShieldBash/PrincelyBlowKB射线投影（不自动防击退）源差分通过（model-kamlanaut 3场景exit0），实际DLL replay-a35-a22-a23通过。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Raid.M12NLindwurm.M12NLindwurm':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/LindwurmNormal.cs', '普通M12（重量级4·林德布鲁姆）18实际组件，CFC1074/T1326/Name14378/Primary4AF7客户端核表；ExtraCastTime100ms非零9项客户端补偿、ArenaChanges棋盘/桥接/GrandEntrance孔洞/CruelCoil DonutSegmentContour、GrandEntrance与MindlessFlesh GroupedFinish=true无MaxDangerColor、Burst EAnim量化圆、FleshTele eps=1e-7f精确ForbiddenDirections(无头Oracle显式ScreenHalfSize=150f)及Grotesquerie四向变体源差分通过，实际DLL验证入口/接管/碎砖边界/RavenousReach压制/LindwurmProjectedMarker投影/VisceralBurst净增减危险区/死亡/逆Seek/owner。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Modules.Dawntrail.Raid.M09NVampFatale.VampFatale':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/VampNormal.cs', '普通M9（重量级1·致命美人）20实际组件，CFC1068/T1320/Name14300/Primary4ADC客户端核表；45886/45892/45917 ExtraCastTime100ms 补偿、ArenaChanges/DeadWake双分发、BrutalRain 0延迟FIFO与空队列计数、NeckBiter/CoffinMaker扩张及EventState==7安全跳过源差分通过，实际DLL验证入口/接管/缩场/虚空障碍/死亡/逆Seek/owner。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Raid.M06NSugarRiot.M06NSugarRiot':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/SugarNormal.cs', '普通M6（中量级2·狂热糖潮）13实际组件，CFC1021/T1258/Name13822/Primary4799客户端核表；实例级RiverAOE反转与SpatialIndex 5码精确SDF、RiverArena边界、SingleDoubleStyle 319/320/324连线、WarmBomb/CoolBomb、PuddingParty 5/6击、Quicksand与Highlightning(479E)源差分通过，实际DLL验证入口/接管/河流反转/JumpEdge回放隔离/死亡/逆Seek/owner。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.DawnTrail.Raid.M10NDaringDevils.M10NDaringDevils':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/DaringNormal.cs', '普通M10（重量级2·炽红与深蓝）21实际组件，CFC1070/T1322/Name14370/Primary4B53+4B54客户端核表；双Boss存活门控与敌人绘制顺序、HotImpact/DeepImpact、CutbackBlaze、Inferno/Maelstrom 30/15优先队列、HotAerial 1.5s延迟、Pyrotation、15码击退+9码落点并集补集、InsaneAirSnaps(4AE7+4974/4975)与DiversDare清场源差分通过，实际DLL验证入口/接管/TB前景/引导/KB投影/双Boss死亡/逆Seek/owner。build02 0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Raid.M07NBruteAbombinator.M07NBruteAbombinator':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/BruteNormal.cs', '普通M7的26实际组件，CFC1023/T1260/Name13756/Primary4781客户端核表；标准参数、冷热、Finish、显示上限、分离联合场地与Bounds保Center、58码锁点位移/动态Primary落点、动态图标/原引用遮挡、严格8人Stack/共享TB/Bait FIFO与空队列计数、混合ID/引用身份、全PotentialTargets及打断意图源差分通过。源Raycast浮点上界剔除与水平边倒数乘法保真；近全场禁区使用有限补集轮廓，实际DLL验证入口/接管/双平台击退导航/图标/LOS/死亡/逆Seek/owner。打断仅诊断。构建0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Stormblood.Extreme.Ex2Lakshmi.Ex2Lakshmi':
        return 'mp_native_offline_verified', 'Presets/Trials/Entries/LakshmiExtreme.cs', '源WIP四个实际组件迁移，CFC264/T720/Name6385/Primary1C8E客户端核表；9613同时背对及R7圆、8540严格8人R7分摊、8521全屏提示；原引用DreamingKshatriya共享敌人列表创建追加/销毁删除/绘制顺序；冷热/锁点锁向/Effect/过期/Finish/敌人顺序/死亡源差分及实际DLL入口/接管/绘制/逆Seek/owner通过。首轮oracle被默认成熟度过滤，显式选入WIP后通过；不扩大源已有组件范围。构建0错误11既有警告，SDK10.0.303，根SDK11及实机未验，全目录0次。'
    if row['module'] == 'BossMod.Dawntrail.Raid.M08NHowlingBlade.M08NHowlingBlade':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HowlingNormal.cs', '普通中量级4剑嚎CFC1025/T1262/Name13843/Primary4722客户端核表，19实际组件原生状态。15标准/共享TB配置与4局部自定义；全部AID冷热/Finish/锁点锁向，Moonbeams6阈值排序及2可见/1Danger、Fanged前2Risky，Ravenous原提示。40顶点R17→R12边界/18组20顶点柱洞含±89.98°，无去重恰3柱重建、第4不动、恢复Bounds身份守卫及偏心直接缩场保Center；全参数/顶点邻域/偏心源差分。Cone两Teleport Start覆盖锁向Center/加5.1d、对应Cone Finish清；Towerfall加7f/前3可见/隐藏FIFO/跨caster Finish；Tracking原Icon actor/重复追加/空队列Effect计数第五清；GreatDivide前60半宽3源目标原引用/动态矩形/角色补集/同source任意Finish/伤害及Interesting标记。七组模型及精确场地专项、新DLL默认入口/接管/洞边界/延迟AOE/FIFO/五击Stack/共享TB/死亡/逆Seek/owner通过。build01零错误11既有警告，全目录0次，SDK10.0.303，根SDK11和实机未验；既有缺口保留。'
    if row['module'] == 'BossMod.Dawntrail.Raid.M03NBruteBomber.M03NBruteBomber':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/BomberNormal.cs', '普通轻量级3野蛮爆弹CFC989/T1229/Name13356/Primary42C2客户端核表，Square15及12组件原生状态。标准AOE/严格8人分摊/全屏、sharedtank原source target引用与同source任意Finish、动态目标/角色/Interesting场内标记、同心三段逐轴匹配、Spin四Start八Finish与未来项缓存、LitFuse真实槽/冷回灌/恰8排序/Fury遇塔延后/前4 Risky、Lariat四方向两项FIFO完成源差分。Lariat保源Check无offset但显示与SDF有offset；Spin缓存与同心事件隔离。Map重复追加四塔/清全塔/前4击退连锁和免疫，防击退只诊断不执行。八组差分及实际DLL默认入口/接管/塔引线/队列/共享死刑/场外/死亡/逆Seek/owner通过。build02零错误11既有警告；全目录0次，SDK10.0.303，根SDK11和实机未验，既有缺口保留。'
    if row['module'] == 'BossMod.Global.Quest.FF16Collab.InfernalShadow.InfernalShadow':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/InfernalShadow.cs', 'FF16联动炎影伊弗利特Quest70334/CFC959/T1166/Name12564、三BNpc与全部源AID客户端核表。17组件原生持状态，标准参数/冷热/锁点锁向/Finish源差分。同心四段36247–50 Finish按order逐轴1码推进/Now+2/Update发布；Cleave两AID排序队首，源等时重排与隐藏晋升；Crimson35060保未量化方向长度/量化原点、全部Risky、首项Danger、35903不消费；Eruption2严格小于1s Risky/首尾大于1s Danger及等时排序；三FIFO各自AID限定，无关Finish与重叠序列差分补足；Hellfire35080剩余读条加0.6f、35082 Effect清，Finish和过期保留。QTE保持Enemies共享列表Created追加/Destroyed删原引用、第一Actor、第二次Shroud与Howl Finish，只提示及R1.4描边，无自动交互。敌人未入战显示、场外不画、Clive/Sword/Object顺序颜色与组件outline先提交；HP1或Dead/Destroyed结束。六组源差分及独立重叠/缓存专项通过；首轮DLL复现跨规则FIFO缺陷，修复后新DLL默认发现/接管/显示导航/延迟提示/QTE/HP1/逆Seek/owner通过。build02零错误11既有警告；全目录0次，SDK10.0.303，SDK11及实机未验，既有缺口保留。'
    if row['module'] == 'BossMod.Dawntrail.Raid.M05NDancingGreen.M05NDancingGreen':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/DancingNormal.cs', '普通M5热舞绿光CFC1019/T1256/Name13778、三OID与全部源动作客户端核表。11组件原生持状态；标准分组AOE/严格8分摊/分散/全屏/DeepCut按参数及事件差分。Spotlight保精确位置四表/反序、Icon601与Now+8、包含Dead全Party4460及六项前三，圈外交集精确导航覆盖方形角落。FunkyFloor保未知Map先追加64、false完整tail96、首五后六、翻模式与缺Map源越界。LetsDance消费真实ModelState非Pet、冷启动不补播、89.999/-90.004角、18.2首钟与FIFO晋升偏移。Waves保十Map alias、started/count10/16/3/7、七或十四项推进、safe时钟；安全背景后绘，矩形外禁区精确转换不被采样丢弃。Twist十六Start与四Finish、锁点锁向、两项队列及晋升后退5。六组源差分及补集点/段/轮廓两组通过；实际DLL默认发现/区域/接管与不接管/43AOE42危险/背景顺序/死亡/逆Seek/owner通过。build01零错误11既有警告；全目录0次，SDK10.0.303，SDK11与实机未验，既有缺口保留。'
    if row['module'] == 'BossMod.Dawntrail.Raid.M02NHoneyBLovely.M02NHoneyBLovely':
        return 'mp_native_offline_verified', 'Presets/Raids/Entries/HoneyNormal.cs', '普通M2蜂蜂小甜心CFC987/T1227/Name12685、四OID与24动作客户端核表。20组件原生持状态，标准合同按参数/冷热读条/锁点锁向/结束批量差分；分组AOE保源Finish语义，BlindingLove1仅前二危险色，HeartStruck3前八及隐藏晋升。Sweethearts保11D3重复原Actor、Destroyed/Effect删首、活位置朝向、无Death/TTL；胶囊R1长3与中心Primary动态hitbox双union，钟Now+1.5/default。显示独立条目ID避免覆盖。Splinter37229 TargetPosition锁R8/Now+5，37230任意Finish清全，Effect不清。HoneyBLive保NPC剩余读条加8.3f，不叠加Action额外5秒，Finish不清/39550 Effect清，仅提示伤害。Fracture保真实60状态槽、存活主队紧凑下标禁踩，原Party槽消费及联盟/NPC人数，单塔初始空mask至Update才覆盖，事件间源差分通过。HoneyedBreeze保Icon230、原Primary及target回退、5秒、锥40半角15、任意Effect FIFO/Finish不清/Dead清理/无TTL、Tankbuster。五组模型定向差分通过；实际DLL默认发现启用、区域接管/不接管、重复显示/union导航/碎裂/塔/点名/死亡/逆Seek/owner专项通过。build02零错误11既有警告；全目录0次，SDK10.0.303，SDK11/实机未验，不新增自动动作，既有缺口不关闭。'
    if row['module'] == 'BossMod.Dawntrail.Variant.V01MerchantsTale.V07StonePuppet.V07StonePuppet':
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantStonePuppet.cs', 'CFC1066/T1315、Name14353硬岩人偶/14402大哈欠兽、三OID及45719/45721经本机客户端表核验，消费动作extra0。两模块各三实际组件，原生持状态，经MasterPlayerScript门面输出，不包装运行库。Puppet实际resolved八顶点凹场地Center150.655/-635.8、Radius30.345001导出并网格对照；Maw Circle15。模块共享Enemies可变列表按Created追加、Destroyed删原引用；地图按轴向两码首匹配删一项，不销毁Actor，不由每帧快照补回。全部七地图坐标与charge29定向对照。Puppet仅charge置永久解除，不因石头空解除；Maw随Gem列表空解除。最近物体按原始距离减双方hitbox选取；Puppet一二三石对应三档SDRect，保原点/前后长度及float运算。Magnetic Icon315回调actor作为RockHints个人目标，bait另解析targetID、保原Source/Target、FIFO与Now+5.1；任意45721 Effect删首并清个人目标，Finish不清；Update只清Dead Target，不按Destroyed或TTL清。显示与文本按观看者ID分类，导航及Interesting点按原引用；目标销毁后同ID观看者保持源outline与导航差异。伤害mask与原队首钟、普通/自身bait填充轮廓、原石头Object点及全部Safe四码圈分层输出。Maw Start/Finish切吸入状态，冷热读条均接入，Effect不结束；吸入压制最近宝石导航但保显示。GenericInvincible保源PriorityInvincible=-2及攻击无敌目标提示，不转换为更强禁攻或全停手，允许AOE顺带命中。实际目标经现有模块选择器，1315保留被动/高度/FATE/仇恨默认基线；无候选时只用真实目标ID请求clearTarget。model06列表/strip/priority，model07 Magnetic与Maw，model10全部Map映射与基线专项通过；独立审查修正Outline引用与ID分类、未覆盖目标误提为0两项，基线先复现后修。build02零错误11既有警告；replay03同DLL两入口默认启用/消费接管/地图列表/不同图标target/吸入显示与导航/真实清目标计划/被动敌人不误选/charge解除/死亡/逆Seek/owner释放均通过。回放只规划绘制，无新增原生动作或禁攻执行；全目录0次，SDK10.0.303，SDK11及实机未验。DD190等既有独立缺口不由本批关闭。'
    if row['module'] == 'BossMod.Dawntrail.Variant.V01NMerchantsTale.V08NYawningMaw.V08YawningMaw':
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantYawningMaw.cs', 'CFC1066/T1315、Name14353硬岩人偶/14402大哈欠兽、三OID及45719/45721经本机客户端表核验，消费动作extra0。两模块各三实际组件，原生持状态，经MasterPlayerScript门面输出，不包装运行库。Puppet实际resolved八顶点凹场地Center150.655/-635.8、Radius30.345001导出并网格对照；Maw Circle15。模块共享Enemies可变列表按Created追加、Destroyed删原引用；地图按轴向两码首匹配删一项，不销毁Actor，不由每帧快照补回。全部七地图坐标与charge29定向对照。Puppet仅charge置永久解除，不因石头空解除；Maw随Gem列表空解除。最近物体按原始距离减双方hitbox选取；Puppet一二三石对应三档SDRect，保原点/前后长度及float运算。Magnetic Icon315回调actor作为RockHints个人目标，bait另解析targetID、保原Source/Target、FIFO与Now+5.1；任意45721 Effect删首并清个人目标，Finish不清；Update只清Dead Target，不按Destroyed或TTL清。显示与文本按观看者ID分类，导航及Interesting点按原引用；目标销毁后同ID观看者保持源outline与导航差异。伤害mask与原队首钟、普通/自身bait填充轮廓、原石头Object点及全部Safe四码圈分层输出。Maw Start/Finish切吸入状态，冷热读条均接入，Effect不结束；吸入压制最近宝石导航但保显示。GenericInvincible保源PriorityInvincible=-2及攻击无敌目标提示，不转换为更强禁攻或全停手，允许AOE顺带命中。实际目标经现有模块选择器，1315保留被动/高度/FATE/仇恨默认基线；无候选时只用真实目标ID请求clearTarget。model06列表/strip/priority，model07 Magnetic与Maw，model10全部Map映射与基线专项通过；独立审查修正Outline引用与ID分类、未覆盖目标误提为0两项，基线先复现后修。build02零错误11既有警告；replay03同DLL两入口默认启用/消费接管/地图列表/不同图标target/吸入显示与导航/真实清目标计划/被动敌人不误选/charge解除/死亡/逆Seek/owner释放均通过。回放只规划绘制，无新增原生动作或禁攻执行；全目录0次，SDK10.0.303，SDK11及实机未验。DD190等既有独立缺口不由本批关闭。'
    if row['module'] == 'BossMod.Endwalker.Alliance.A22AlthykNymeia.A22AlthykNymeia':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/AlthykNymeia.cs', '阿尔基克和妮美雅，CFC911/T1118/Name12244、四OID及21源AID经本机客户端核表；31298视觉ExtraCastTime100ms=7，其余20项0，14消费动作不继承视觉额外时间。十实际组件与两条完整状态链原生持状态，经MasterPlayerScript门面输出。ActorCast全部isBoss=false；分支选择、普通Condition一秒overdue、两原Boss死亡条件与Nymeia懒缓存按源，HP0不替代Dead。Primary遵循源管理器ActorAdded同ID重绑定，Nymeia缓存不重绑；新增管理器代际差分验证结束行为。Axioma三轮廓21/16/137点及Clipper union、普通Check与反向indexedSDF分离，Map重建共享钟、Start改钟与Finish恢复；显示仍普通裂隙轮廓，导航以精确SDF及有限外框反转，Contains/segment/contours定向核验。Hydrorythmos保spell朝向、重复Effect计数、动态center及超过九次，不增加TTL；Hydrostasis恰三可见或计数已推进、原Sort/FIFO、跨caster任意Finish推进，保原倒数乘法float位移、连续投影及严格免疫。Spinners保末Gain分支、公共凝视钟、真实64槽与invalid槽、原Nymeia引用；StayMove保源自比较/Y/负ActiveDebuffs、default钟提示及本帧提示后清死亡槽，仅既有诊断消费，不扩停手执行。Petrai保原target动态、Finish+1、Finish不清、Effect计数清源目标，坦克hint/nav/damage分离。模型五组件组、两完整timeline链、两集成组及管理器代际专项通过；实际DLL入口默认发现/区域/14接管、gaze、普通与反向rift导航、NativeEffect、双Boss死亡、逆Seek与owner释放通过。StayMove真实DLL完整分支未单独验证，完整链由模型差分覆盖；非零epsilon任意线段精确性及实机像素未验。生产build01为0错误11既有警告；全目录0次，SDK10.0.303，SDK11未验，独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Alliance/A31AlZahbi/A31AlZahbi.cs', 'A31AlZahbi'):
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/AlZahbi.cs', 'CFC1117/T1368/Content30163/Name14834本机核表，17消费AID extra0；十六实际组件原序激活，矩形中心(721,720)、半宽25半长20；普通AOE/四项隐藏TranscendentShot/双AID共用ShadowSlash普通Finish/PinningShot R13保Tankbuster cleave提示但预测类型为Raidwide，与读条凝视/三Raidwide复用既有合同；LeapingCleave径向22码仅显示和提示，无新增移动执行；DanceToDust取caster当前位置朝向、步长8/间隔2，接近0或pi的角阈值含0.1时2爆，其余3爆，ShowMax3；Effect两AID按各轴1码首匹配并校正实际位置，不做sequence去重；归零仍保线参与后续匹配，可负数；count/version缓存不随纯时间刷新，保全部future在全部imminent之前、Risky/颜色及零剩余默认tuple；主怪不可选中仍按InCombat开战；十一OID全部Dead/Destroyed才结束，HP0及单主怪死亡不结束；AddsMulti与模块两遍按OID原序绘制；模块对全部PotentialTargets写priority0，包括未知OID，保Pointless保护；model01十九组与model02-overlap首匹配专项、model03/04两种玩家标记及model05 Pinning类型差分均exit0；最终build02零错四既有警告、replay02实际DLL AlZahbi/Awaern两专项exit0；实际入口默认启用/17动作接管/预拉怪与重复显示/全目标选敌/Party0与显式63槽伤害诊断/原向地火与归零/全杂兵结束/逆Seek/owner/回放禁执行；独立复核发现Pinning提示与预测类型混淆，已修复并以源Type差分及实际DLL断言核验；本批同步补Awaern高槽Danger点与白门Interesting点，按原Actor引用/真实Party槽及死亡过滤；全目录0次，SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/ForkedTowerMagic/Normal/FTMN1TwoHeadedAevis/FTMN1TwoHeadedAevis.cs', 'TwoHeadedAevis'):
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedNormalAevis.cs', 'T1346/CFC1093本机双向核表，主怪/双头/双球OID与状态5403/5404存在；13消费AID存在且extra均0，48243名空但行存在；源Contributed、GroupID1017错误不新增该门控；四实际组件TwoHeadedAevisAOEs/OrbExplosions/StormsBreathKnockback/TimedCurseKnockback；11Validated参数复用已验合同，7项LocationTargeted，其余锁caster；ArcaneBeacon为中心60x5；双头任一targetable且combat可Pull，只画绿头再蓝头并允许Dead/Untargetable，Primary普通phase结束；球按Created时OID/原位置缓存，死亡/销毁仅删未选球；50697/50698按Loc15码内属性选取，47735选全部剩余；锁Finish+2，Start先删严格过Activation旧预告，Finish删>=Activation，Update严格>Activation+1；冷激活保逐组件逐actor Created→Start→Death→真实status槽，未预建全球；48243仅一条中心14码击退，Start替换、Finish按caster删，无Effect/TTL额外清理；47616视觉不接管；Storm按真实64队伍槽免疫，source布尔投影Square20已验合同复用，R5安全填充仅显示且不受免疫；5403/5404按actor最后真实槽锁±X20，ExpireAt>Now才采用否则Now+13，Lose按ID删，严格>Activation+1过期；源TimedCurse重写status不转发基类，原生亦不应用免疫；提示边界20、导航19.5分开；落点危险仅取Validated+Orb中activation差<=3的全部形状，不过滤Risky，原始平移后布尔判定；月环内边界线段按source严格内洞，用解析切点分类，不使用普通闭内边界DonutGeometry；落点标记沿from→to射线夹场地，真实终点用于判断，前景顺序为Storm落点/线→安全填充→Curse落点/线→双头；七组定向覆盖形状/冷热球/状态槽/免疫差异/混合落点/TTL/几何ULP线段/slot63/射线边界；model01夹具tuple类型编译失败，model02前三组PASS后第四组额外断言误用普通零时长快照；model03按显式ZeroRemainingTime连续帧验证fallback及strictTTL exit0；model05几何PASS后旧source夹具未恢复高槽失败，补既有64槽oracle恢复条件后model06 exit0；model07射线exit0；独立复核发现高槽截断、月环线段、越界标记与绘制顺序差异，均定向修复；build03零错四既有警告，实际DLL replay03专项exit0；replay01在Pull同帧读条触发冷球枚举而非热选球，夹具拆分Pull；replay02稀疏录像未移除过期状态导致重新观察Gain，补真实StatusLose后通过，strictTTL由model03连续帧覆盖；全目录0次，SDK10.0.303；SDK11、OID→NameID关联及实机像素未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/ForkedTowerMagic/Normal/FTMN2SwordDancer/FTMN2SwordDancer.cs', 'SwordDancer'):
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedNormalSword.cs', 'T1346/CFC1093、OID4D76/Name14820、31项引用AID经客户端表核对；源Contributed。MP原生持有全部实际激活组件；两构造Keep与11普通组件分离，按原Actor引用保存pending历史，Created、超距卸载重建、Load绑定及取消/死亡/销毁保留原生命周期。状态机遵循phase先于state、CastEnd进入激活及逐组件冷灌；源实际ID最高0x111，>0x260转换不可达，未按注释擅改。Thrown显示实际长度、导航24；Cyclos取ModelState快照且初始Risky为真。SwordDance保不完整markers、四标记出三刀、Finish晋升隐藏第四、fallback及首刀Goal，显示与AI Risky分开。Turn八形状保同caster替换、原actor活剑到点<=1码、严格>CastEnd+3过期，Effect匹配含重复计数，Finish不计数。Swordspear只由49596/49597 Effect TargetPosition记录顺序，49599 Finish推进；R6全角30度Guide与加权Goal，R6圆外禁区和显示互不替代；箭头独立于免疫和墙体仍保24码，marker用射线投影到Circle23.7。只绘制可选中且存活Primary，查询池不扩绘。SpinRing>=99排序及任意Finish按caster删首；Forbidden单独排序、Goal后置。修复pending重建漏构造和圆外禁区旧网格采样丢失，后者复用既有直接几何转换并补host点位核验。模型分组source差分覆盖队列、锁点、8形状/TTL/Effect计数、状态ID、冷热构造、pending/repending、SpinRing100项、加权Goal网格及投影边界；实际DLL专项覆盖入口默认发现/区域/接管、构造预览、phase保留重建、EAnim/FIFO、Effect Guide、免疫下独立显示和导航、24码线段、死亡、反向Seek及owner回放门控。全目录0次；SDK10.0.303，SDK11与实机像素未验。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Variant/V1MerchantsTale/V10Rukhkh/V10Rukhkh.cs', 'V10Rukhkh'):
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantRukhkh.cs', 'CFC1066双向T1315、3个主OID及Name行与47实际消费AID经本机表核对；消费动作extra全0，visual的额外1s不传给helper。MP原生状态与MasterPlayerScript门面，无BMR运行桥包装；三个TrivialPhase保默认Pull及HP0/Dead/Destroyed结束，双场地按构造Primary锁定，只绘Primary；普通实际34组件按源顺序冷灌，11组模型定向source差分分批通过，实际DLL三入口47动作/场地/事件通道/清理/Seek/owner回放门控专项通过；全目录0次，SDK10.0.303，SDK11与实机像素未验。沙珠Timeline允许重复、Effect MainTarget生长全部匹配项；Sonic首次Effect估计锁点、Start真实位置替换；种子Created锁点、Destroyed保留至指定Finish；BigBurst实际Circle13且仅45758Finish清；落石固定世界行、源-90.004度、累计>=12清、跨轮不reset；DryTyphoon追加中心月环。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Variant/V1MerchantsTale/V11Genie/V11Genie.cs', 'V11Genie'):
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantGenie.cs', 'CFC1066双向T1315、3个主OID及Name行与47实际消费AID经本机表核对；消费动作extra全0，visual的额外1s不传给helper。MP原生状态与MasterPlayerScript门面，无BMR运行桥包装；三个TrivialPhase保默认Pull及HP0/Dead/Destroyed结束，双场地按构造Primary锁定，只绘Primary；普通实际34组件按源顺序冷灌，11组模型定向source差分分批通过，实际DLL三入口47动作/场地/事件通道/清理/Seek/owner回放门控专项通过；全目录0次，SDK10.0.303，SDK11与实机像素未验。Voyage保四布尔组合、原caster锁点锁向、精确中央Z与交叉偏移；任意actor Lose2056清全部且不重置路线；Finish/Destroyed/TTL不清。Exaflare复用count/version缓存、原caster朝向与Effect首匹配、步8/2.3d/5爆/显示2；Fanning8/Rainbow4阈值排序及隐藏晋升。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Variant/V1MerchantsTale/V15DeadlyDandan/V15DeadlyDandan.cs', 'V15DeadlyDandan'):
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantDandan.cs', 'CFC1066双向T1315、3个主OID及Name行与47实际消费AID经本机表核对；消费动作extra全0，visual的额外1s不传给helper。MP原生状态与MasterPlayerScript门面，无BMR运行桥包装；三个TrivialPhase保默认Pull及HP0/Dead/Destroyed结束，双场地按构造Primary锁定，只绘Primary；普通实际34组件按源顺序冷灌，11组模型定向source差分分批通过，实际DLL三入口47动作/场地/事件通道/清理/Seek/owner回放门控专项通过；全目录0次，SDK10.0.303，SDK11与实机像素未验。Devour冷Start先于Status、2195精确Extra、两次R30射线与负交点分支、45600Effect逐首消费；四环实际8/16/24/32、错阶段计数与缓存时钟；泡泡flags0/EventState!=7、显示Capsule5/4、四档2/4/8/12导航和Circle5障碍分离；触手首Icon捕获原Actor、同ID新代不替换、Finish精确清。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Variant/V1MerchantsTale/V12PariOfPlenty/V12PariOfPlenty.cs', 'V12PariOfPlenty'):
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantPari.cs', 'MP原生状态及MasterPlayerScript门面；13实际激活组件，CFC1066/T1315、OID4A68/Name14274火仙女佩莉，26引用AID客户端行存在且extra全0。CarpetRide断链取目标、首段9.25秒、第三段donut、FIFO与SunCirclet结束、Destroy先Untether再Finish；Wheel四Icon仅同Icon重复转180、空队列保左右起点，扇形及中心donut独立导航；Gale复用已验四维原Actor帧差、含Y/rotation、清圈不清tracking；StrongWind四Capsule仅Rest消费；Weaves原Actor/gem/carpet、最后未匹配覆盖safe、逐轴Round、指定Finish清。6组定向源差分及实际DLL入口/26接管/Untether/Icon/Effect/Finish/死亡/反Seek/owner通过。全目录0次；SDK10.0.303；SDK11与实机像素未验。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Variant/V1MerchantsTale/V13DaryaTheSeamaid/V13DaryaTheSeamaid.cs', 'V13DaryaTheSeamaid'):
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantDarya.cs', 'MP原生状态及MasterPlayerScript门面；13实际组件，CFC1066/T1315、OID4A8F/Name14291人鱼达莉娅。19引用AID客户端行存在，45772/45773客户端extra各500ms，但源CastFinishAt只取NPCRemainingTime，未重复添加。EchoedSerenade真实VFX2741/2742接线，原Actor名单、同类Destroyed全清名单而保队列，按AOE项数计时、精确同Activation显示、Watersong单项FIFO；Hydrofall Created锁点且仅自身Finish清，AquaSpear指定OID任意Destroyed清、SunkenTreasure EAnim+7.7秒FIFO、双海潮Effect消费；CeaselessCurrent按caster整度推进、spell方向显示、5爆2显示且仅imminent导航；BigWave首KB专用固定方向AABB加球boolean SDF和轮廓、球Finish时钟、免疫仅撤实际移动、raw落点提示保留；AlluringOrder原状态槽/3秒/无8秒裁剪、冷回灌；Square20投影复用已验射线，KB标记用视角朝向，线保实际落点；SirenSphere flags/EventState/Dead筛选、独立Capsule时钟和障碍；Hydrocannon Icon锁原target及Effect单项清、死亡清。7组定向源差分及实际DLL入口/19接管/两VFX类别/隐藏晋升/KB几何/Finish/死亡/反Seek/owner通过；全目录0次，SDK10.0.303；SDK11及实机像素未验。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V1SildihnSubterrane/V14ZelessGah/V14ZelessGah.cs', 'V14ZelessGah'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/SildihnZeless.cs', 'MP原生持状态经MasterPlayerScript门面；11实际组件，CFC868/T1069/OID39A9/Name11393鬼阴火泽雷斯夏，12消费动作客户端ExtraCastTime全0。初始中心(289,-105)/Rect24.5x29.5；ShowOfStrength Start半径>20时替换25x30减15x20预告、Finish+.8；Map14/80004缩15x20并清预告，Finish不清。ArcaneFont保原FireActors与Enemies两名单、原Portal引用、首AOE方向、未匹配先改钟、Created多匹配/Update首匹配与倒序缓存，锁原点减50*Round90方向，10.1/12.8/12.5钟，严格++NumCasts==当前AOE数清除并复零。BallOfFire保门户Created前后/RawRot整数0或180抑制、Round90后负180独立传送分支，X284/294换列与Portal当前Z，Created全体改钟而Update只改命中项，原缓存倒序，15.8f不改double，Burn每四Finish清队列不复零；EAnim两种加角后SinCos新增圈并改全钟，Gale/Well视觉Start统一延迟16.5/18.7；地面AOE不因对象死亡销毁清理。2397/1CA锁量化点/Now5.6/Gale20，免疫严格>；1CB独立WellPull15/min1/Now7.6与R8/Now9.1，Well源Gain override不调base故不记录免疫，热/冷防击退仍保拉近，Effect29864只清Pull，29866 Finish只清AOE；Pyre1C1增Rect100半1/Now7.7，Lose1F3清全部；60槽及冷激活经现有合同。Gale导航复用精确Compound投影，半19方形与前38半14矩形交集等价源AABB14/19；Well导航R23不扩大场外提示。Firesteel保存原source/target、动态锁向Cone50半45，Finish保留，29868 Effect按caster数值ID删首；Update只清source dead/destroyed或target dead，原队首伤害钟/目标mask、全局Tankbuster cleave、个人避让和目标导航按源。普通R6及GroupedFinish Cone50半15/max6/expected12复用已验合同。修正本批矩形投影标记裁切及实心/轮廓：使用实际Rect宽高，与源Arena.IntersectRayBounds独立比对；Well危险性仅提示，标记Inside仅取场内判定；实际DLL明确检验场内危险实心及X15墙轮廓位置。7组源差分与实际DLL默认入口/12接管/不接管未消费/Portal动画/独立状态免疫/场地/动态bait/真NativeEffect/死亡/反Seek/owner通过。全目录0次，SDK10.0.303；CI 0错误11既有警告，SDK11/实机像素/现场录像未验，独立缺口不关闭。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V1SildihnSubterrane/V13Gladiator/V13Gladiator.cs', 'V13Gladiator'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/SildihnGladiator.cs', 'MP原生持状态经MasterPlayerScript门面；16实际激活组件，CFC868/T1069/OID399F/Name11387希拉狄哈剑斗士，22消费AID客户端ExtraCastTime全0。场地中心(-35,-271)/Square19.5；普通圆/矩形及群伤复用合同，Landing按源R20；MightySmite锁原目标槽和钟，Finish不清，Effect按MainTargetID删首。三组Ring半径8/13/18，Out锁spell点、Finish按order/位置逐轴1首匹配推进Now2，非匹配计数与无队列语义保留；count/version缓存，Risky窗口3/4/5秒，全部Sundered记录压制显示和基础导航，首stage0反圈R10/15/20额外导航不压制。Rush新项不Risky、恰2才按钟交换，仅getter更新首Risky，Rack时仅显示首项且Danger色粘性，任意Front/Back Finish删首；原队列恰2且首Risky时加Rectangle80x4反区/首钟2。Silver锁spell点/方向，CW-10/CCW10、间隔2、5次show5；原数值ActorID首匹配Effect推进，未来先当前后均Risky，count/version缓存不逐帧漂移。Updraft Finish30285重建Circle6且不重置旧activation；active时30283 Start写Finish-5，严格Now>钟才永久反色/反SDF，新钟不恢复；任意39A2销毁停用；Check/Draw始终圆，导航另取补集；只输出Prepare/Walk原提示，Now<有限钟才附反圈R12。LOS有原Enemies39A2才接Start，首AnimationState2!=1原39A3作blocker不滤dead，原caster列表按当前RawCast最短剩余刷新Origin；Start冻结safezone，拒绝过Start的Finish仍删首，原安全影显示与危险补集导航分离并实测。小风31222/3AEC/R4/.3保所有死亡和State7地面；公共Voidzone仅新增显式includeAllGrounds默认false，Silkie默认消费者复验通过。8组定向源差分及实际DLL默认入口/22接管/未消费动作不接管/冷启/LOS补集/环压制额外导航/反转/真NativeEffect/死亡/反Seek/owner通过。全目录0次，SDK10.0.303，生产CI 0错误11既有警告；SDK11与实机像素/现场录像未验，独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V1SildihnSubterrane/V12Silkie/V12Silkie.cs', 'V12Silkie'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/SildihnSilkie.cs', 'MP原生持状态经MasterPlayerScript门面；14实际激活组件，CFC868/T1069/OID39EF/Name11369羽衣精，22实际消费AID客户端ExtraCastTime全0。初始中心(-335,-155)/Square29.5；TotalWash Start且半宽!=20时替换固定Square30减20单预告/Now1.8，Map04/20001缩20清预告，Finish不清。Dust Away16与Wash DirForward35保Loc/Rotation/Finish钟、按caster ID删首、逐全部原KB连续移动/只查场外提示。二者AI只首KB且非免疫，构造时原Enemies水缓存，不筛Dead/EventState7；Dust按水当前raw位置Cone100/Asin(5/d)含NaN子项忽略，再Square19投影补集，统一首钟；Wash Square19投影为default钟，各水Rect前后40/半5用首KB钟。径向复用Compound精确几何，固定方向局部解析点/线段及Clipper补集，不被通用65%覆盖阈值丢弃。Puff仅39F0/Timeline11D1，原Cotton缓存空则清列表否则追加原Actor，重复保留，死亡销毁不删，重生不换引用；显示当前raw Capsule3/5，导航全列表三个union依次Capsule3/50 MaxValue、Capsule3/5 Now1.1、Circle3 default。SpotRemover复用原Voidzone30531/1E9230/R5/.8，保原Caster当前Cast/动态目标、效果锁点、地面量化及State7过滤。EasternEwers BrimOver Start锁raw caster位置/+Z3.38788/Finish/.8/14次show14；Rinse Effect取caster当前点逐轴.1首匹配，推进后Next.Z夹-135，未来预测不夹。PuffAndTumble Start30540锁raw caster位置及actor原朝向步长10，Rotation0、Circle4/2.2/5次show5；30540/30656 Finish按spell.Loc逐轴1首匹配，Effect不推进。两种Exaflare仅版本变化发布，future先imminent后、发布位置量化、旧时钟缓存不逐帧刷新。四组普通AOE保GroupedFinish/Expected99任意AID Finish首caster；Donut5..60、Cross60半5、小Cone60半45和大Cone60半112.5；Charge10及单体/群体伤害复用已验合同。7组定向源差分覆盖冷启、覆盖替换、原引用/缓存、时钟、效果推进/Finish差异、免疫/连续移动、NaN/非有限输入、几何点线段；实际DLL默认入口/22接管/三层导航/两类补集/场地/连环AOE/明确事件目标水坑/死亡/反Seek/owner通过。同时修正Geryon专项夹具的旧LogSystem事件类型，真实NativeActionEffect旋转角及缓存推进补验通过；未改生产事件路由。全目录0次，SDK10.0.303；SDK11及实机像素/现场录像未验，既有独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V1SildihnSubterrane/V11Geryon/V11Geryon.cs', 'V11Geryon'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/SildihnGeryon.cs', 'MP原生持状态经MasterPlayerScript门面，14实际组件；CFC868/T1069，OID398B/Name11442征服者 革律翁，18唯一实际消费AID客户端行存在且ExtraCastTime全0，污泥OID1EB7F0为EObj2013168。构造时Primary.X选三路中心与Square24.5/19.5；29903 Finish在24.5场地追加固定第一场地25减20/Now+4。Map13缩20清预告；Map05..08/800040累计含重复Square10、Now+3；8000400从旧Center的Square19.5减累计holes并取世界外界新中心与最大半径，清列表；80004仅恢复第三场地、不清待处理洞/预告。全减空保源空Polygon/center0/radiusFloatMax回调提交，后续Map可恢复；不另抛Min空集合异常。火药桶原始AOEs独立Actor常驻，红Circle15/蓝Donut3..17量化位置，intake11.3优先boulders12.3否则14.3；两Explosion Finish清全并关闭draw/flags，新Created仍入隐藏列表，不随移动死亡销毁TTL删除。仅隐藏且非空由指定Start全列表改钟/重显；Charge以原Primary位置和caster原朝向Round90选首桶、撤量化后OrthoL移动-9/+9再量化；Launch换形。Slam仅raw桶恰好5时隐藏，重复caster Finish只删首；Raidwide、死刑和Charge复用既验原合同。Gigantomill保LocXZ/Rotation、Cross72半5、CW-22.5/CCW22.5、Finish钟/1.7/5次/show2；三Effect固定队列0、空队列计数，count/version缓存普通未来色仍Risky。RunawaySludge复用已验原生VoidzoneAtCastTarget29910/9码/.2，保原Caster当前RawCast及EventState7过滤。Intake四量化条带/25吸引/Now14.2、原cardinal-90.004/89.999；raw桶非空独立于active输出KB，Effect清槽；AI仅active、首钟非免疫、raw桶恰4，取前两Donut且缺失补默认0，首匹配条带投影进R6目标安全，不夹墙；基础移动独立夹墙及免疫，危险落点只查非Donut。Shockwave Start累加两中心Rect40半40/精确±90/15码，再取原Enemies前4当前位置、不滤EventState7；冷热缓存保移除及尾追加顺序，少于4保双方异常且已追加KB和旧快照；Finish清全；AI±X投影须在Square19且避四Circle10，基础危险查污泥/场外。Runoff18码/首Caster/首原始Donut、缺失默认0目标R7，基础危险仅非Donut/场外；源归一化倒数乘法保float落点及零/NaN输入。Boulder四Map分支原cardinal-.003/矩形10半5，origin减Z5/OrthoL横移±10、16.2/.3/4次/show4，Effect逐轴±1首匹配/版本缓存。Sewage量化象限减Z10、原cardinal-.003/矩形20半10/Now8、只前2；每偶数Effect删2且计数不重置，Count4追加中心反Circle6/首钟+2。三击退bool SDF保危险0/安全1；局部解析点和线段几何避免通用网格65%覆盖丢弃，轮廓仅显示采样。10组定向源差分通过，实际DLL默认入口/18动作接管/击退线/大补集/旋转/滚石/排污/缺口/死亡/反Seek/owner通过。只规划绘制，无执行扩展；全目录0次。SDK10.0.303，SDK11及实机像素/现场录像未验，既有独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V2MountRokkon/V22Moko/V22Moko.cs', 'V22MokoOtherPaths'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/RokkonMokoOtherPaths.cs', 'MP原生持状态经MasterPlayerScript门面；OtherPaths/Path2两OID3F81/3FB3，客户端Name12357怨灵猛虎，CFC945/T1137复用既证，30唯一实际消费AID行存在且extra全0，SID2970行存在；两入口同时激活相同19组件，路线注释不作门控。初始Square24.5；ArenaChange34221仅大场地预告25减20/Finish+2.1，Map5B/20001缩Square20并清预告。Giri34183..34190 Start与任Actor SID2970均触发追加，248/24A/249/24B完整Extra映射，仅完整队列恰好1项时第二项偏转并延3.5，>=2回原旋转/原钟；仅首可见，12个Finish FIFO删首，删空才清初始与方向。独立核验发现冷回灌顺序，双actor专项先复现错误原点/朝向/时钟，后修为逐Actor Start先于状态槽并通过。Upwell34207按caster原位置/精确Z530和550分长短线，源OrthoR=(-Z,X)，双侧7.5初始偏移/5步长，34208 Finish按原位置±3及原caster方向±1度匹配首，推进多含2.5*OrthoR；仅count/version变更重建Now+5窗口，Future先/Imminent后，时钟不自行重发。枪兵Timeline25E9/OID3F82/3F83，front/back=3/.474及2/.316、半2，方向只决定3.474/2.316 Advance而ShapeRotation仍0，7.8初钟/.6间隔/12或18次/show4或2，Effect34199/34514按位置±1推进，保无TTL/死亡销毁清理；专门矩形几何保不足半格后缘和原半平面，原Union导航按子区域直接转换，避免网格丢弃。Spiritflames仅3F87 Timeline1E46追加原Actor/允许重复、1E3C删首引用，不按Dead/Destroyed删或重绑ID；raw Capsule2.4/6显示，AI先整组CapsuleUnion/Now+1.5再CircleUnion/default；独立Spiritflame34214 Circle6。Explosion最多2，前两Rotation精确不等决定第二Risky，首始终Danger/Risky；UpwellFirst始终Danger。Yama34210原LocXZ/方向/33码/Rect40半2.5，基础免疫作用于路径和危险落点提示；AI保全部原Casters Union、前40后-7窄条、首项Activation且不查免疫，落点额外检查GhastlyGrasp及Arena。7组源差分与后缘/免疫宿主专项通过；最终实际DLL两默认入口/30动作接管/缩场/Giri/枪兵/灵火/上涌/击退线/死亡/反Seek/owner通过。不增执行策略，全目录0次；SDK10.0.303，SDK11及实机像素/现场录像未验；既有独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V2MountRokkon/V22Moko/V22Moko.cs', 'V22MokoPath2'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/RokkonMokoPath2.cs', 'MP原生持状态经MasterPlayerScript门面；OtherPaths/Path2两OID3F81/3FB3，客户端Name12357怨灵猛虎，CFC945/T1137复用既证，30唯一实际消费AID行存在且extra全0，SID2970行存在；两入口同时激活相同19组件，路线注释不作门控。初始Square24.5；ArenaChange34221仅大场地预告25减20/Finish+2.1，Map5B/20001缩Square20并清预告。Giri34183..34190 Start与任Actor SID2970均触发追加，248/24A/249/24B完整Extra映射，仅完整队列恰好1项时第二项偏转并延3.5，>=2回原旋转/原钟；仅首可见，12个Finish FIFO删首，删空才清初始与方向。独立核验发现冷回灌顺序，双actor专项先复现错误原点/朝向/时钟，后修为逐Actor Start先于状态槽并通过。Upwell34207按caster原位置/精确Z530和550分长短线，源OrthoR=(-Z,X)，双侧7.5初始偏移/5步长，34208 Finish按原位置±3及原caster方向±1度匹配首，推进多含2.5*OrthoR；仅count/version变更重建Now+5窗口，Future先/Imminent后，时钟不自行重发。枪兵Timeline25E9/OID3F82/3F83，front/back=3/.474及2/.316、半2，方向只决定3.474/2.316 Advance而ShapeRotation仍0，7.8初钟/.6间隔/12或18次/show4或2，Effect34199/34514按位置±1推进，保无TTL/死亡销毁清理；专门矩形几何保不足半格后缘和原半平面，原Union导航按子区域直接转换，避免网格丢弃。Spiritflames仅3F87 Timeline1E46追加原Actor/允许重复、1E3C删首引用，不按Dead/Destroyed删或重绑ID；raw Capsule2.4/6显示，AI先整组CapsuleUnion/Now+1.5再CircleUnion/default；独立Spiritflame34214 Circle6。Explosion最多2，前两Rotation精确不等决定第二Risky，首始终Danger/Risky；UpwellFirst始终Danger。Yama34210原LocXZ/方向/33码/Rect40半2.5，基础免疫作用于路径和危险落点提示；AI保全部原Casters Union、前40后-7窄条、首项Activation且不查免疫，落点额外检查GhastlyGrasp及Arena。7组源差分与后缘/免疫宿主专项通过；最终实际DLL两默认入口/30动作接管/缩场/Giri/枪兵/灵火/上涌/击退线/死亡/反Seek/owner通过。不增执行策略，全目录0次；SDK10.0.303，SDK11及实机像素/现场录像未验；既有独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V2MountRokkon/V24Shishio/V24Shishio.cs', 'V24Shishio'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/RokkonShishio.cs', 'MP原生持状态经MasterPlayerScript门面，18实际组件；CFC945/T1137、OID3F40/Name12428狮子王，29实际消费AID客户端行存在且extra全0。初始Square20，33751延迟.7边带，Map64/20001缩为精确40点裁切圆半径19.5并清预告，80004恢复Square20不清预告；静态轮廓由源BMR二进制精确binary32导出且逐点差分。Focus任意20001按65..68重写/未知清空，80004仅相关index清；Rect按当前观看者首SID567覆盖Activation，YokiUzu缓存恢复、Donut23..40反向导航/安全色仍Risky，环外独立提示，<=8秒疾跑仅意图诊断。实际DLL发现反环被通用网格覆盖率裁剪，限定本模块改用专门反环几何，保原SDF/有限外界/轮廓及线段交叉。Reisho2所有Ghost始终raw位置朝向Capsule6/10并提供个人提示；仅背景/AI按started且count!=20门控，21重开，33780Effect重置；四档5/10/20/30长度与Now+1.1/3/10/Max、Circle6障碍，不过滤Dead，Enemies原引用缓存保追加销毁顺序。Levinburst Created量化Rect前后5半20、Now+6.9，Effect33767清，不按销毁/Finish/TTL清。Rokujo保原Actor云列表与倒序首批，原位置范围判断/最终量化，每轮尾两AOE前沿及轮末追加，Once计旧队列数/2上取整、Twice固定3.1，34726生成R23/7.1不删Cloud，三Finish FIFO删首，最多可见6/前两Danger写回不复原/全Risky，无TTL。Icon471原Primary/target引用矩形60半7/5秒，Effect删首/目标Dead清，Finish不清；仅Boss绘制，无新增模块优先级。6组源差分、Focus宿主几何专项与实际DLL默认入口/29动作接管/场地/流沙/幽灵/雷云/图标/死亡/反Seek/owner通过。执行门控未变，全目录0次；SDK10.0.303，SDK11/实机像素及现场录像未验，既有独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V2MountRokkon/V23Gorai/V23Gorai.cs', 'V23Gorai'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/RokkonGorai.cs', 'MP原生持状态经MasterPlayerScript门面，14实际组件；CFC945/T1137复用客户端已验映射，OID3F5C/Name12373铁鼠豪雷，25唯一实际消费AID客户端行均存在且extra为0，SID2970存在。Arena初始Square20，Map3D..40严格200010增加/其他非20001删首，外八角9.698552减去再加内7.2858、保重复；Map16缩方形但保八角列表，边带23减20延迟.5；Clipper原尺度/相对轮廓与源逐点核验。火石Start34008/34009量化最终偏移与原Rotation、Finish+3.1追加，四Effect清全、不随销毁时间清；雷球最初两次Created10.8，SID2970不查Extra按原对象排自身/其余18码、10秒追加，Effect只清AOE不归零counter；冷热逐Actor回灌，按需Enemies列表保销毁移除/重建尾追加顺序，独立差分覆盖字典槽位复用。Worldly±22.5度/Cross60半10/5次/3.7/show1仍Risky普通色，Finish固定队列0且空队列计数，count/version缓存；StringSnap三阶段保位置±1/角±.05匹配、未匹配计数与Now+2。连续塔Map1F..26量化R4/9秒、初始1/1到Update首1..4后0..0，Burst删首/BurstFail不清；Impure完整caster非空且本人不在首塔时以中心反R3/default钟替代整个塔AI与预测，显示提示保原人数；否则保GenericTowers联集/回避/预测。Impure两动作达到8才排序、可见4、任意匹配Finish按caster首删。Torching Icon344/5.9/原Primary与target引用，Effect删首/目标Dead清、不按Finish/TTL删；白猿priority1及仅Boss/白猿绘制；Unenlightenment覆写Finish+.5/Effect清、Finish和TTL不清，Biwa仅34045且Raidwide x5。8组源差分及实际DLL入口默认启用/25动作接管/场地/塔/旋转/图标/选敌/死亡/反Seek/owner通过。只规划绘制，执行门控未变；全目录0次；SDK10.0.303，SDK11、实机像素与现场录像未验，独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V2MountRokkon/V21Yozakura/V21Yozakura.cs', 'V21Yozakura'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/RokkonYozakura.cs', 'MP原生状态经MasterPlayerScript门面，21实际组件；CFC945/T1137、OID3EDB/Name12325花遁之夜樱、32唯一消费AID客户端均存在且extra为0。构造时X选三路中心与22.5/19.5方形，Map35/36缩20；边带23减20保源轮廓SDF与显示洞。Glory死刑锁原target/slot/Finish钟，Finish不删，Effect按MainTarget首匹配清；CastGaze两AID独立眼及方向。Mud复用已验VoidzoneAtCastTarget原生合同，读取原caster当前RawCast（含非Spell）、Effect+.7、真实地面量化/EventState7/首个2码消耗；缺当前CastInfo保残余状态并显式诊断，不回退历史位置。Seed原始Circle4障碍、Wind原始Capsule3x20显示与10/20/40/60分时导航独立。Drifting保LocXZ/15码/ignoreImmunes、队首泥圈Cone20半20度与反R5导航、逐段实际落点/零方向跳过及三路墙投影；仅规划绘制。Lance±28度/5次/1秒/show2，队列与NumCasts变化才重建，Effect空队列仍计数；Whirl Start不重置Finish五次计数。Seal按元素顺序、原cardinal/intercardinal值、5个可见与倒序递归16.3秒第二波；Seasons返回整个列表且前四危险色不回退。Root复用Icon197/4码/1秒/4次/重置目标，中心端点X±19宽40原SDF独立保留；Gaol模块priority1及实际DLL选敌计划已验。9组定向源差分、raw SDF/非有限输入/异常原引用与实际DLL入口默认启用/32动作接管/边带/旋转/泥圈/瞪眼/目标/死亡/反Seek/owner通过。全目录0次；SDK10.0.303，SDK11与实机最终像素未验；既有独立缺口保留。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Variant/V1MerchantsTale/V14LoneSwordmaster/V14LoneSwordmaster.cs', 'V14LoneSwordmaster'):
        return 'mp_native_offline_verified', 'Presets/Variant/MerchantsTale/Entries/MerchantSword.cs', 'MP原生状态经MasterPlayerScript门面；23实际激活组件，CFC1066/T1315，OID4B12/Name14323剑术大师。Malefic/Magnet真实8槽、Floating位图、源不规则cardinal值；个人AOE按unsafe方向筛选；Confluence两段FIFO与Icon原引用；磁力地板按Start时Party0电性锁定，视角切换不重算；浮空距离36/5，仅首KB；岩石推拉20与后续17逐项保留，重叠Start导航用首几何/最后时钟；岩石列表保重复原Actor，销毁清状态但保引用，同lane/缺状态早退/指定Finish清；Unyielding仅顺序链配对，Untether/Destroyed不删，Effect46630清、46631保留；自定义提示不执行自动面向；源Safe分支反Rect和近身Goal、Unsafe双Rect分别保留；死亡队员按Raid默认过滤，原bait目标引用仍保留；背景/描边独立可同时输出。8组定向源差分（含原源DrawArena捕获、raw SDF、重叠KB实际落点）及实际DLL默认入口/接管/FIFO/磁力地板几何/Finish/死亡/反Seek/owner通过。全目录0次；SDK10.0.303，SDK11及实机最终像素未验。'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/ForkedTowerMagic/Normal/FTMN3Necrophobia/FTMN3Necrophobia.cs', 'Necrophobia'):
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedNormalNecrophobia.cs', 'T1346/CFC1093沿本机同塔核表，源Contributed；源GroupID1017对应另一内容，不增加错误CFC门控；三实际组件NecrophobiaAOEs/DarkCurrentTreadPreview/ElectricBoundary；10个Validated参数复用已验CrescentValidatedAoes，12消费AID存在且extra均0；中心100/800、Circle23.9；主怪允许Dead/Untargetable显示，普通Pull及TrivialPhase结束；47477锁Primary原位置与spell旋转，忽略helper位置/LocXZ，中心及正负10/20共五条中心对称60x10矩形；按CastFinishAt及+2.1/+4.2排序，严格Now>Activation+1过期，Prune后队首+.5内Risky且Danger色，后波普通AOE色；47477/47478 Effect删除Activation<=Now+1.25整波，不核caster/位置/sequence，Effect不先Prune；Finish/取消/死亡/销毁不额外清custom，新Start替换全部；Validated按公共合同清理；ElectricBoundary仅Active时红色3px圆描边，没有危险区；model01第一组通过后显式AOE色oracle映射失败，精确补该组件后model02后两组PASS（交接未保留退出码）；build02零错四既有警告；replay07实际DLL专项exit0，发现并修复未Active描边提前显示；replay03/04夹具误用LogSystem而非NativeActionEffectEvent，replay05/06过期断言早于末波Activation+1，修正事件及时间帧后通过；默认入口/12动作接管及visual不接管/开战前显示/五条预览一条导航/整波晋升/Finish/TTL/逆Seek/owner/回放禁执行；全目录0次，SDK10.0.303；SDK11、OID→NameID关联及实机像素未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/ForkedTowerMagic/Extreme/FTME1TwoHeadedAevis/FTME1TwoHeadedAevis.cs', 'TwoHeadedAevis'):
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedMagicAevis.cs', 'T1346、CFC1114核表沿同塔合同，源WIP且无CFC门控，12枚举OID与16实际消费AID存在，16项extra均0；三实际组件TwoHeadedAevisAOEs/IceFlameCross/MahjongMechanics；16组Validated参数及9个LocationTargeted按源，复用CrescentValidatedAoes，余7项锁caster原位置；中心-900/700、Square20；Primary默认Pull或任一绿蓝头targetable且InCombat即可激活，无额外Dead判断；只显示绿头列表再蓝头列表，保原Actor缓存与创建/销毁顺序，允许Dead/Untargetable，不画Primary；仍由Primary普通TrivialPhase结束，不以头部存活延长；47685保Validated一条加custom四条重复方向，锁caster原位置/spell旋转/原Finish时钟，任意caster Finish清全部custom，无TTL；Mahjong Tether19B按大绿/大蓝头给目标ID缓存雷/冰bool，冷热回灌，不因Untether/死亡/换代清色；Icon2D2-2D5消费事件actor，忽略targetID，不去重，复制原位置及当时同色15码内存活球位置/朝向；Mark全部Danger色，激活分别Now+0/12.5/12/11.5，仅1号Risky；球扇普通色且始终Risky，立即显示、严格Now>Activation+1删除，不采注释17秒；颜色Count>32清空且不清已发布AOE；model01三组源差分exit0，build01零错四既有警告，replay01实际DLL专项exit0；真实默认入口/16动作接管与未消费枚举不接管/双头显示和Pull/五冰焰/冷热连线与Icon actor/独立颜色风险/Finish/逆Seek/owner/回放禁执行；共享FTME2-4路径语义不变，独立静态复核无确定差异；全目录0次，SDK10.0.303，SDK11、OID→NameID关联及实机像素未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/ForkedTowerMagic/Extreme/FTME2SwordDancer/FTME2SwordDancer.cs', 'SwordDancer'):
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedMagicSwordDancer.cs', 'T1346/o6b2本机核表；CFC1114/Content47为超魔之塔入口，CFC1093/Content46同区域，源码无CFC门控，生产亦不加；源WIP，按实际五组件迁移，注释中的其他进阶机制不列已实现；三个ReplayValidatedCastAOEs仅override参数，复用已验CrescentValidatedAoes公共合同；18实际消费AID，Start锁原caster位置/施法朝向，原NPCRemainingTime时钟，保extra非零47492/48384/48386的raw合同而不额外叠加；SwordDancer主AOE保96宽48长中心矩形，Index保Donut0-15；DancingSwordTelegraph五OID/Timeline9710、pose0/4/5月环10/15/20-40，pose6/7/31圈10/15/20；未知pose保旧项，已知pose按ActorID删旧再追加原位置与Now+9，严格Now>Activation+1过期，无Death/Destroyed/Finish额外清理；DarkSurgeTreads从Start/cold组件激活的Now+4/+6生成+10/-10/+20/-20四条，前两Risky，后两永不晋升，无TTL，任意caster47500 Finish清全部，新Start替换全部；三源主怪允许Dead/Untargetable显示，普通Pull与TrivialPhase结束，中心与Square25按源；model01初始化前查表夹具失败，修正后model02三组源差分exit0；build01零错四既有警告，replay01实际DLL三入口专项exit0；真实默认发现/18动作接管及未激活枚举不接管/untargetable主怪显示/Timeline与Risky导航/Finish与完成/逆Seek/owner/回放禁执行；独立静态复核无确定差异，全目录0次，SDK10.0.303；不声称OID→NameID关联已核，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/ForkedTowerMagic/Extreme/FTME3Necrophobia/FTME3Necrophobia.cs', 'Necrophobia'):
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedMagicNecrophobia.cs', 'T1346/o6b2本机核表；CFC1114/Content47为超魔之塔入口，CFC1093/Content46同区域，源码无CFC门控，生产亦不加；源WIP，按实际五组件迁移，注释中的其他进阶机制不列已实现；三个ReplayValidatedCastAOEs仅override参数，复用已验CrescentValidatedAoes公共合同；18实际消费AID，Start锁原caster位置/施法朝向，原NPCRemainingTime时钟，保extra非零47492/48384/48386的raw合同而不额外叠加；SwordDancer主AOE保96宽48长中心矩形，Index保Donut0-15；DancingSwordTelegraph五OID/Timeline9710、pose0/4/5月环10/15/20-40，pose6/7/31圈10/15/20；未知pose保旧项，已知pose按ActorID删旧再追加原位置与Now+9，严格Now>Activation+1过期，无Death/Destroyed/Finish额外清理；DarkSurgeTreads从Start/cold组件激活的Now+4/+6生成+10/-10/+20/-20四条，前两Risky，后两永不晋升，无TTL，任意caster47500 Finish清全部，新Start替换全部；三源主怪允许Dead/Untargetable显示，普通Pull与TrivialPhase结束，中心与Square25按源；model01初始化前查表夹具失败，修正后model02三组源差分exit0；build01零错四既有警告，replay01实际DLL三入口专项exit0；真实默认发现/18动作接管及未激活枚举不接管/untargetable主怪显示/Timeline与Risky导航/Finish与完成/逆Seek/owner/回放禁执行；独立静态复核无确定差异，全目录0次，SDK10.0.303；不声称OID→NameID关联已核，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/ForkedTowerMagic/Extreme/FTME4Index/FTME4Index.cs', 'Index'):
        return 'mp_native_offline_verified', 'Presets/Foray/Crescent/Entries/ForkedMagicIndex.cs', 'T1346/o6b2本机核表；CFC1114/Content47为超魔之塔入口，CFC1093/Content46同区域，源码无CFC门控，生产亦不加；源WIP，按实际五组件迁移，注释中的其他进阶机制不列已实现；三个ReplayValidatedCastAOEs仅override参数，复用已验CrescentValidatedAoes公共合同；18实际消费AID，Start锁原caster位置/施法朝向，原NPCRemainingTime时钟，保extra非零47492/48384/48386的raw合同而不额外叠加；SwordDancer主AOE保96宽48长中心矩形，Index保Donut0-15；DancingSwordTelegraph五OID/Timeline9710、pose0/4/5月环10/15/20-40，pose6/7/31圈10/15/20；未知pose保旧项，已知pose按ActorID删旧再追加原位置与Now+9，严格Now>Activation+1过期，无Death/Destroyed/Finish额外清理；DarkSurgeTreads从Start/cold组件激活的Now+4/+6生成+10/-10/+20/-20四条，前两Risky，后两永不晋升，无TTL，任意caster47500 Finish清全部，新Start替换全部；三源主怪允许Dead/Untargetable显示，普通Pull与TrivialPhase结束，中心与Square25按源；model01初始化前查表夹具失败，修正后model02三组源差分exit0；build01零错四既有警告，replay01实际DLL三入口专项exit0；真实默认发现/18动作接管及未激活枚举不接管/untargetable主怪显示/Timeline与Risky导航/Finish与完成/逆Seek/owner/回放禁执行；独立静态复核无确定差异，全目录0次，SDK10.0.303；不声称OID→NameID关联已核，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Global/GoldSaucer/TheSliceIsRight/TheSliceIsRight.cs', 'TheSliceIsRight'):
        return 'mp_native_offline_verified', 'Presets/GoldSaucer/Entries/SliceIsRight.cs', 'T144/w1eb/金碟游乐场，GoldSaucerTextData181=必中一闪快刀斩魔，Name9066=保镖，本机核表；181不是区域ID；两实际组件BambooSplits/DaigoroGilJump，无选杯捡钱交互或主动动作；源resolved28边形原精度顶点，中心70.5/-36、Radius15.094921，与源全场逐点比较；仅Party0在场内激活，无需战斗或Primary可选中；Primary Dead/Destroyed或离场结束，HP0/玩家死亡不单独结束；退出后退休原实例，同Actor重入不激活，新Actor可重建；竹子三EventObj热/冷Created圈3于Now+2.7，EAnim10002圈11或Rect28半宽2.5、Actor朝向±90于Now+7；Effect按量化位置及形状分类删除首项，不按Actor，双矩形逐事件消费，无TTL/Finish/死亡/销毁消费；冲锋18335/18336锁Start量化原点、未量化位移方向和长度+5、半宽3.5，恰99排序，100追加不排序，GroupedFinish按caster删首项；model01三源差分exit0，build01零错四既有警告，replay02实际DLL专项exit0；replay01夹具Actor不存在kind参数编译失败，改Json Kind7输入后通过；真实默认发现/T144入口/五消费动作接管及BadCup不接管/EventObj/离场重入/逆Seek/owner释放/回放禁执行；独立静态复核无确定差异，全目录0次，SDK10.0.303，SDK11及实机像素未验'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V2MountRokkon/V25Enenra/V25Enenra.cs', 'V25Enenra'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/Enenra.cs', 'CFC945/T1137/Content36002/Name12393本机核表，中文烟烟罗，12核表AID extra0、11施法消费AID；十实际组件按源顺序，中心900/-900、初始半径20.5；Flagrant Start仅半径大于20时预告Donut20-21于Finish+2.9，Map28/20001收缩至20并清预告，Finish不删预告；PipeCleaner Tether17双向识别Player/Buddy与enemy，Rect60半宽5，缓存原Actor与首次共享时钟，空队列后重新连线仍保旧时钟，Untether仅删首个ID配对；Snuff R6显式Tankbuster预测与Tankbuster cleave提示，PipeCleaner同为Tankbuster预测；IntoTheFire三Smoke OID按原Actor.Rotation偏移15.556349/22、Round后Quantized、Now+16.6，Finish仅FIFO首项，无TTL；StringRock Circle6/Donut6-12/12-18/18-24，按位置及order首匹配，recognized未匹配Finish仍先计数，负order no-op，下段Now+2，count/version缓存仅发布当前段；ClearingSmoke保stopAfterWall落点+intersectionError及越界提示，仅与Smoldering同时有caster时加中心4反圆导航，未扩展源仅显示的吹飞执行；主怪与动态clone显示、Interesting玩家点与本人轮廓/连线按源前景顺序并交错发布；model02前四组通过后在零hitbox夹具及stopAfterWall差异处失败，已修真实玩家hitbox夹具与本实例位移/提示分支；model05-knockback定向exit0；build02零错四既有警告，replay03实际DLL专项exit0；replay01/02误以AOE集合查线失败，改真实GetLines及跨类型Order断言后通过；实际默认入口/动作接管/高63槽两个Tankbuster诊断/动画同心与地图/原向连线/前景顺序/逆Seek/owner/回放禁执行；独立复核的绘制顺序差异已修；全目录0次，SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V1SildihnSubterrane/V15ThroneKnight/V15ThorneKnight.cs', 'V15ThorneKnight'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/ThorneKnight.cs', 'CFC868/T1069/Content36001/Name11419本机核表，中文索恩自走人偶，12消费AID extra0；八实际组件按源顺序，中心289/-230、半边17.5旋转45度方形与源全范围比较；SpringToLife四组地图坐标与量化小数角按源，事件钟+3.7；Puppet取当前caster量化位置与包RotationInt，事件钟+2.9；缺包朝向诊断不猜方向；混合队列用0/1标签，两Effect共用计数，Cannon恰3删首标签0起连续三项不重置，Artillery恰6删首标签1起连续三项后归零；保跨标签连带删除、重复事件不去重、无TTL/Finish/死亡消费；未知map索引NullReferenceException与短批次ArgumentException及异常后计数按源；BlisteringBlow沿DelayedTankbuster保Start时原目标与slot/clock，Finish取消不删，实际Effect按目标首项消费；两组AOE共享Finish，SignalFlare前六显示且总数大于3时前三Danger、隐藏第七晋升，其余普通AOE/Cross/Raidwide复用现有合同；model04普通组件/场地子项通过后因测试事件字段错误在炮台项失败，该测试输入已修；model05三项及model07异常专项exit0，build02零错四既有警告、replay01实际DLL专项exit0；入口默认启用/12动作接管与fake不接管/地图及Effect六矩形/Delayable Finish保留/共享计数/逆Seek/owner/回放禁执行；独立静态复核未发现确定生产差异；全目录0次，SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Alliance/A33Awaern/A33Awaern.cs', 'A33Awaern'):
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Awaern.cs', 'CFC1117/T1368/Content30163/Name14838本机核表，五消费AID extra0；六实际组件原序激活，矩形中心(-720,720)、半宽30半长24；三普通AOE、分散R6、Raidwide复用已证冷热/重复Start/普通Finish/锁点及原引用合同；Adds默认priority0只覆盖4DB7、其余保原默认分数，forbidDots=false不增执行；预拉怪仅DrawEnemies两OID，激活后Adds foreground先、module enemies后重复显示杂兵；列表销毁移除及同ID新Actor代际、dead/targetable过滤与矩形clamp；Primary默认TrivialPhase结束，不要求杂兵全灭；model01七组源差分及model02-adds绘制顺序专项exit0，build03与replay05实际DLLexit0；补显式Party槽63：model03先复现8槽遗漏，接入本实例64槽分支；model04/05定位源测试Feed也仅回灌8槽，按现有fixture合同恢复显式高槽后model06-high-final exit0，源与MP同为mask800000000000007F；build04及replay06最终实际DLL exit0，录像Party0本人/Party63队友，分散导航及全屏伤害mask8000000000000001通过；实际入口默认启用/五动作接管/三视觉动作不接管/对其他玩家分散导航/诊断伤害/Adds真实选敌/预拉怪与重复显示/逆Seek/owner/回放禁执行；replay01复现预拉怪Render门控漏接后补HasAwaernDrawing；replay02/03夹具仅本人却误计本人分散危险，改为明确队友101目标验证真实避让；独立复核修正绘制顺序，无其他确定差异；全目录0次，SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Shadowbringers/Quest/MSQ/FadedMemories/Ardbert.cs', 'Ardbert'):
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/Ardbert.cs', '褪色的记忆Quest69311/CFC743/T932/Name8258本机核验，全部36枚举AID客户端extra0；T918事件区域及T818大世界不作本入口；十五组件按源激活，十三普通读条/击退实例复用已证合同，Overcome显示上限2；SkyHighDrive任意actor Icon167/168和两Start按就绪次序共用触发者量化原点，Count严格2、末Start时钟，十发及float0.6间隔；每线最多三future加imminent，全部Risky且按源颜色/顺序，count/version缓存不随纯时间刷新；Effect按原始包朝向及当前caster位置首匹配推进，不按caster ID或sequence去重；旧录像缺朝向只诊断不猜方向；OvercomeAllOdds隐藏caster保留，21130 Effect独立计数，之后任意Finish晋升上限2，覆盖两种事件顺序；EtesianAxe按spell.Rotation前向15码，仅显示/提示不扩执行；地火R6、8爆、ShowMax3、间隔1，首匹配且按实际命中位置纠正，所有future在所有imminent前，含future均Risky，无TTL/Finish清线；model01五组源差分、model02-odds反向事件顺序、build01及replay01实际DLL专项exit0，独立复核无确定差异；入口默认启用/17消费AID接管/双旋转8预告/隐藏晋升/重叠地火/逆Seek/owner/回放禁执行；全目录0次，SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Endwalker/Variant/V1SildihnSubterrane/V10Drakes.cs', 'V10Drakes'):
        return 'mp_native_offline_verified', 'Presets/Variant/Entries/VariantDrakes.cs', 'CFC868/T1069/Name11463本机双向核验，30678客户端extra0；唯一BurningCyclone普通AOE及持续全局提示按源；真实源场地导出Center272.09/55.15、Radius17.429993和97顶点并全范围比较；四个原Actor缓存按首项懒取，包含dead/untargetable，一旦缓存不重绑销毁或同ID新代际；状态先判全部原角色Dead/Destroyed再发现家属，缺缓存视为满足，HP0不替代Dead；原引用1/-3优先级仅依赖直接前驱，未知对象保留基础优先级，不扩大禁攻/全停手；五原角色显示按源过滤dead/untargetable/destroyed，替身不替换显示；model04四组源差分、model05-target默认分数专项、build02及replay03-target-after实际DLL专项exit0；1069仅在实例提供优先级委托时接入原生选敌，未知对象保留默认分数；生产PlannedTargetId按父亲→母亲→哥哥晋升，入口默认启用/接管/全局提示/HP0/原代际/逆Seek/owner/回放禁执行；独立静态复核已闭合本区域选敌接线缺口；全目录0次，SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Stormblood/Quest/MSQ/BestServedWithColdSteel.cs', 'MagitekVanguardIPrototype'):
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/MagitekVanguard.cs', '击破新型魔导兵器Quest67989/CFC463/T670/Name5650，七消费AID客户端核表extra0；实际源六顶点凹场地/Center/Radius精确导出并全范围差分；七状态按HP严格阈值.9/.75/.65/.55/.4与逐状态301秒overdue，Turret在等待.65进入时激活，SelfCounter在等待.4进入时激活；18秒计数条件19秒overdue，Start与继承Effect均加9169计数，末态无Next保留至DeathPhase死亡/Destroyed/HP0；七组件实际激活及原Cast冷热回灌、完整时间轴ID/钟/名称/注释/hints源差分；Mine tether54逐事件追加原source/target/时钟，12秒激活，clamp剩余路程与近距.9投影动态输出仅本人，重复保留，Untether/death无清理，Effect8122和source Destroyed各删首项，无TTL；只画首条个人危险线，源!IsAlly敌方显示及当前视角1/2/0目标评分；model03六场景/build01/replay01实际DLL专项exit0，五普通动作接管/血量激活/重复地雷/Finish末态保留/逆Seek/owner/回放禁执行；独立静态复核无确定差异；全目录0次，SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Shadowbringers/Quest/Role/ATearfulReunion.cs', 'Phronesis'):
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/Phronesis.cs', '终于又能见到你了Quest69164/CFC675/T872/Name8931，六消费AID客户端核表extra0；九组件按源激活；普通AOE/分散复用已验合同，SanctifiedFlare在base导航后追加首Cerigg动态R6反圆及首stack钟；Hollow含dead/EventState7原位置朝向R4仅障碍；Lightning球tether6每事件追加原引用含重复，Untether/Destroyed不删，仅Update删dead，以实际Party0的hitbox距离稳定选最近并逐Update重建100码阴影；LOS不减hitbox且保sourceIndexedDistance，缺球/缺Hollow不造安全区，自定义解析锥提示独立；Chains tether1保64真实槽原partner及Now+10动态距离加1导航，原引用Danger标记/线及球重复危险线；model03四组源差分、seeker01两组既有链条、build01及replay04实际DLL专项exit0；补cold ID6/target0回灌差异，coldzero-before01真实失败后coldzero-after01五组/build02/replay05实际DLL冷快照专项exit0，热路径保持源零目标过滤；默认启用/发现/六接管/障碍与显示分离/高槽/逆Seek/owner/回放禁执行；全目录0次，SDK10.0.303，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Shadowbringers/Quest/Role/CourageBornOfFear.cs', 'ImmaculateWarrior'):
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/ImmaculateWarrior.cs', '不朽的搭档Quest68814/CFC674/T871/Name8782，11消费AID客户端核表extra0；12实际组件完整激活；普通AOE锁点锁向、min1分摊/分散及止墙击退复用源合同；icon23按targetID优先/缺失回actor保原引用，5.1d激活/严格10d超时，死亡目标保留，第三个OID29E5 Created全清并计数归零（含cold/dead/EventState7），17188不清bait；FireVoidzone复用已验三路预测，原caster当前CastInfo/动态目标、Effect冻结now+.25、每ground每Update只消费首个2码内预测，无TTL，ground只按EventState7过滤并量化；Andreia全部DeadOrDestroyed或空列表结束，Primary死/HP0不结束；Interesting原引用标记、Pet来源icon及当前视角target评分已补差分；model04五组源差分/build03/replay04实际DLL专项exit0，入口/接管/显示导航分离/逆Seek/owner/回放禁执行通过；全目录0次；SDK10.0.303，SDK11及实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/FATE/WavedAway.cs', 'WavedAway'):
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/WavedAway.cs', '北岛FATE2077历战水马/Primary4B1F、CFC1093/T1346客户端双向核表，5消费AID ExtraCastTime均0；五组件完整激活；配对Exaflare锁原Actor位置及旋转、左右步5/起点7.5/每线4爆/最多2显示，Effect以actorPos+Advance/2逐轴1码匹配首线，不按caster或sequence去重，下一段now+2；真实Finish仅标记首个同caster WaveSet，Future只显示、imminent按Started参与导航，输出按Update count/version缓存，不随时间刷新，death/destroy不清预测；StormStart Goal100原始评分逐点与旧host采样多边形差分，0.5秒缓存/65%正分格过滤/2组件保留；model01四组源差分、rotation01三Actor朝向冷热边界、build01/replay01实际DLL入口exit0，重复ID首set/隐藏风险/八次同sequence坐标推进/强Goal与显示分离/Seek/owner/回放执行门控；旧21生成声明逐字节不变，generator --check通过，独立复核无剩余确定差异；全目录0次，SDK10.0.303，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/FATE/NH111RegnantChimera.cs', 'RegnantChimera'):
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/RegnantChimera.cs', '七组件完整；Dragon锁Actor位置/Spell朝向负120°、2.709/5.446；Ice正120°、2.72/5.49；Duo反向3.175且只替同ID；Effect按action+actorID、非零sequence每组件持久去重、death/destroy按ID删、严格0.75秒过期；动态IceOrb R12/死活过滤，Ram Finish不删且严格2.25秒Update持有；北岛CFC1093/T1346/FATE2076及2074客户端双向核表，26消费AID ExtraCastTime均0；十二组件按源激活顺序原生持有；model01五组源差分exit0，独立复核发现cold dead非Primary缺死亡回灌，新增四动作案例先复现源0/native2，补每rule先Start再Death清理后cold-death-fix01单专项exit0；build02及replay02实际DLL双入口exit0，四种cold dead、显示Risky、去重/TTL/Seek/owner/回放执行门控；旧19生成声明逐字节不变，generator --check通过；全目录0次，SDK10.0.303，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/FATE/RagingThrall.cs', 'Machetaur'):
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/Machetaur.cs', '五组件完整；Octuple视觉finish+0.55，缺未来视觉则预告finish+7.6，后段按原队首+count*2.1、最多8、显示2；三种跨caster Effect FIFO、非零sequence跨重开保留，严格1秒TTL及Risky/色晋升；Tremor锁Actor位置朝向，稳定OrderBy显示副本前2、Effect用原List.Sort后删首且不去重，三种形状与无TTL；北岛CFC1093/T1346/FATE2076及2074客户端双向核表，26消费AID ExtraCastTime均0；十二组件按源激活顺序原生持有；model01五组源差分exit0，独立复核发现cold dead非Primary缺死亡回灌，新增四动作案例先复现源0/native2，补每rule先Start再Death清理后cold-death-fix01单专项exit0；build02及replay02实际DLL双入口exit0，四种cold dead、显示Risky、去重/TTL/Seek/owner/回放执行门控；旧19生成声明逐字节不变，generator --check通过；全目录0次，SDK10.0.303，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/FATE/GoldenGuardian.cs', 'GoldenGuardian'):
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/GoldenGuardian.cs', '七组件完整激活；FlamingEpigraph显示4/危险色2；ErosiveEye四AID只显示FIFO首眼，反凝视半角135并反向，Finish跨caster删首、Effect/超时不删；客户端CFC1018/T1252/FATE1963及1962核表，24消费AID ExtraCastTime均0；四种TwoConcentric保Spell位置、零旋转、Finish按order/每轴1码/旋转0.05匹配首序列、下一段now+2、Update显示缓存；model02五项源码差分含冷热/重叠/无TTL/隐藏字段，既有11模块44标准组件及旧三段同心专项均exit0；build02及replay02实际DLL双入口exit0，显示/规划/Seek/接管/owner与回放执行门控；旧17生成声明逐字节不变，generator --check通过；全目录0次，SDK10.0.303，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/FATE/RoughWaters.cs', 'RoughWaters'):
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/RoughWaters.cs', '六组件完整激活；TwinTentacle双半场锁Spell位置朝向/第二段+2.1d，Effect跨caster删FIFO、Risky晋升；仅count2按动态Primary发80x4导航目标，保host补集转换priority1且不作AOE显示；Tideline九段固定双排坐标、延迟2/4/6/8、Finish删首、3/4显示窗口及Danger/Risky粘性；客户端CFC1018/T1252/FATE1963及1962核表，24消费AID ExtraCastTime均0；四种TwoConcentric保Spell位置、零旋转、Finish按order/每轴1码/旋转0.05匹配首序列、下一段now+2、Update显示缓存；model02五项源码差分含冷热/重叠/无TTL/隐藏字段，既有11模块44标准组件及旧三段同心专项均exit0；build02及replay02实际DLL双入口exit0，显示/规划/Seek/接管/owner与回放执行门控；旧17生成声明逐字节不变，generator --check通过；全目录0次，SDK10.0.303，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Dawntrail/Foray/FATE/BrainDrain.cs', 'BrainDrain'):
        return 'mp_native_offline_verified', 'Presets/Fates/Crescent/Entries/BrainDrain.cs', '南岛FATE1967 BrainDrain六实际组件，CFC1018/T1252客户端正反核表、源22唯一AID/11消费AID核表；ZombieScales两AID组队列保隐藏项，最多显示/规划6、总数大于2时前2 Danger；AeroII R4、ZombieBreath R40半角90、QuarryLake42003 Gaze40、BreathWing诊断；TripleFlight 42012/42009两种起序，固定Spell位置朝向，Donut10-20/Circle10/前后40宽10Rect；两个后段均finish+2.1f，最多显示2、只晋升队首Risky、Danger粘性写回，五种跨caster Effect只删除FIFO首项，Finish/时间不清、重叠队列隐藏状态逐项源差分；model02三场景、build01、replay01实际DLL入口exit0；八读条隐藏晋升、6/2显示、冷队列/Seek/owner/回放禁执行；generator --check通过，旧16声明逐字节不变；全目录0次，SDK10.0.303，SDK11与实机未验'
    if (source, module) == ('BossMod/Modules/Stormblood/Quest/MSQ/ARequiemForHeroes/P2.cs', 'ZenosP2'):
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/ZenosP2.cs', '英雄挽歌ZenosP2独立源类型，Quest68721→CFC648/T830/Content5028/Name6039，13唯一AID客户端核表；14实际组件顺序、十普通AOE参数与冷热/Finish及Circle20逐点源差分；StormUnbound按原caster位置/朝向而非spell落点朝向起线，步5/4次/显示2/间隔1，两Effect按caster当前位置方形1码容差仅推进首线，未匹配静默，Finish/时间不清；DarkAether移动胶囊R1.5/长3，仅!Dead，四档胶囊预测与圆障碍、原OID缓存删除/同ID新代；Swell击退8保原移动预测/slot59免疫，AI独立覆盖为场中8码反圆/默认时钟且免疫仍保留；AddsMulti三OID显示，源priority0不改目标；model01四源码差分、build01、replay01及补接管断言的replay02实际DLL入口exit0，默认启用/区域发现/接管/Seek/owner/回放禁执行；全目录0次，SDK10.0.303；SDK11与实机未验'
    quest_actor_cache = {('BossMod/Modules/Shadowbringers/Quest/Role/TheLostAndTheFound/Sophrosyne.cs', 'Sophrosyne'): 'Presets/Quests/Entries/LostSophrosyne.cs', ('BossMod/Modules/Stormblood/Quest/TheFourLords/TortoiseInTime.cs', 'Soroban'): 'Presets/Quests/Entries/Soroban.cs'}
    if (source, module) in quest_actor_cache:
        return 'mp_native_offline_verified', quest_actor_cache[source, module], 'Quest原Actor缓存两源类型：68806→CFC679/T874/Name8395；68552→CFC551/T781/Name7240，7唯一AID客户端核表；Sophrosyne全宽4锁定Charge、Circle20、!IsAlly敌方显示及边界裁切；Soroban七组件顺序、五普通技能参数、重复Tether追加/首引用Start删除/空列表清Tataru、原Actor销毁同ID重建不替换、热创建Tether先于Start/热更新及冷激活Start先于Tether；Shield仅typed EState2/OID1EA9C7、动态原位置R7/原Primary任意RawCast时钟及null default、GreatFlood Effect独立清理；冷激活不伪造EState；塔塔露R6危险轮廓与护盾R7安全填充、显示/规划独立；model01五场景、model02热创建专项、build03与replay04双入口exit0；默认启用/发现/区域/普通Finish/Seek重建/owner释放/回放不执行；全目录0次，SDK10.0.303，SDK11与实机未验'
    criterion_rokkon_first = {('BossMod/Modules/Endwalker/Criterion/C02AMR/C020Trash/C020Trash1.cs', 'C020NTrash1'): 'Presets/Criterion/Entries/C020NTrash1.cs', ('BossMod/Modules/Endwalker/Criterion/C02AMR/C020Trash/C020Trash1.cs', 'C020STrash1'): 'Presets/Criterion/Entries/C020STrash1.cs'}
    if (source, module) in criterion_rokkon_first:
        return 'mp_native_offline_verified', criterion_rokkon_first[source, module], '六根山第一组杂兵普通/零式两源类型；CFC946/947、T1155/1156、Name12425及23唯一AID客户端核表；五类整包拉怪/全DeadOrDestroyed结束/HP0不足结束/死亡玩家不拉怪；11组件参数、事件、原始几何、提示和预测源差分；真实resolved凹场地全范围及每顶点相邻float/显示marker clamp核验；首次null Raiko缓存直接phase1、两阶段完整状态ID/时钟/16项metadata、phase1 Crosswind异常Raiko accessor/错误AID诊断均保源；显式种入源保留字段覆盖phase0链及KeepOnPhaseChange原Rush实例；原Raiko/Fuko引用含销毁同ID重建不换代；Crosswind固定Spell位置/25码/冷热slot59免疫，仅显示和越界提示无AI导航；BarrelingSmash全宽7/动态原引用与长度/目标预测复用已验Rush合同；model02十二场景、build01及replay02双入口exit0；全目录0次；SDK10.0.303，SDK11及实机未验'
    criterion_aloalo_monk = {('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Monk.cs', 'C030NMonk'): 'Presets/Criterion/Entries/C030NMonk.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Monk.cs', 'C030SMonk'): 'Presets/Criterion/Entries/C030SMonk.cs'}
    if (source, module) in criterion_aloalo_monk:
        return 'mp_native_offline_verified', criterion_aloalo_monk[source, module], 'Aloalo鬼鱼普通零式两源类型；CFC979/980、T1179/1180及客户端Name12631；三次Hydroshot和CrossAttack完整时间链/实际状态/HP0差分；Hydroshot仅显示提示，原Actor最新Start覆盖、动态位置/目标/结束钟、任意同原Actor合法Spell Finish清除，其他caster Finish不清、Effect不清、死亡不清、销毁先Finish、超期无TTL、同点无位移、Spell-to-Ability真实Feed替换、冷激活多caster顺序和slot59免疫、热Gain/Lose恢复、精确端点；三类状态槽和严格相等基础合同复用，真实Frame集成按float时间精度用结算前后1ms；实际DLL双入口默认启用/接管/目标投影/免疫/HP0/逆Seek/owner通过，无导航危险区、伤害预测或新增执行；Twister合同复用，全目录0次，SDK10.0.303，SDK11及实机未验'
    criterion_aloalo_front = {('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Kiwakin.cs', 'C030NKiwakin'): 'Presets/Criterion/Entries/C030NKiwakin.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Ray.cs', 'C030NRay'): 'Presets/Criterion/Entries/C030NRay.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Snipper.cs', 'C030NSnipper'): 'Presets/Criterion/Entries/C030NSnipper.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Kiwakin.cs', 'C030SKiwakin'): 'Presets/Criterion/Entries/C030SKiwakin.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Ray.cs', 'C030SRay'): 'Presets/Criterion/Entries/C030SRay.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Snipper.cs', 'C030SSnipper'): 'Presets/Criterion/Entries/C030SSnipper.cs'}
    if (source, module) in criterion_aloalo_front:
        return 'mp_native_offline_verified', criterion_aloalo_front[source, module], 'Aloalo前半Kiwakin/Snipper/Ray普通零式六源类型；CFC979/980、T1179/1180和30唯一AID客户端核表；完整原生时间链/实际状态槽/phaseHP0/跨包标准组件与分摊源逐帧差分；Bubble重置双队列、仅首项Risky可见和导航、四AID任意NPC Finish消费、Effect不消费、Destroy先Finish后保留尾项、无TTL；LeadHook六AID跨caster重复sequence逐次计数及默认overdue、重复激活归零；Ray保留重复Expulsion期望的源诊断；Twister原Actor缓存含死亡不可选，只有背景R6圆，无危险导航；真实AIHintsBuilder候选oracle确认Adds0覆盖、Pointless保护、其他候选保留默认、创建索引及实际销毁重建；实际DLL六入口默认启用/发现/接管/队首晋升/导航/HP0/owner/逆Seek通过；全目录0次，SDK10.0.303，SDK11及实机未验'
    criterion_aloalo = {('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Islekeeper.cs', 'C030NIslekeeper'): 'Presets/Criterion/Entries/C030NIslekeeper.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030WoodGolem.cs', 'C030NWoodGolem'): 'Presets/Criterion/Entries/C030NWoodGolem.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030Islekeeper.cs', 'C030SIslekeeper'): 'Presets/Criterion/Entries/C030SIslekeeper.cs', ('BossMod/Modules/Endwalker/Criterion/C03AAI/C030Trash/C030WoodGolem.cs', 'C030SWoodGolem'): 'Presets/Criterion/Entries/C030SWoodGolem.cs'}
    if (source, module) in criterion_aloalo:
        return 'mp_native_offline_verified', criterion_aloalo[source, module], 'Aloalo C030 Islekeeper/WoodGolem普通零式四完整源类型；CFC979/980、T1179/1180、15唯一AID核表；复用原生顺序时间线，Quaga仅timeline raidwide hint/不增预测，Aero进入状态后至少5s且实际cast消失才推进；GravityForceR6严格4–4/IsleDropR6、TornadoR4/Ovation12x4按CastEnd启停并回放当前cast；八场景源差分核全部timeline元数据/冷热异常AID/实际状态钟/锁点与目标/导航SDF/预测/phaseHP0；实际DLL四入口发现默认启用/接管含timeline action/显示导航/逆Seek/HP0与owner回放隔离通过；全目录0次，SDK10.0.303，SDK11及实机未验'
    criterion_trash = {('BossMod/Modules/Endwalker/Criterion/C01ASS/C010Trash/C010Trash1.cs', 'C010NTrash1'): 'Presets/Criterion/Entries/C010NTrash1.cs', ('BossMod/Modules/Endwalker/Criterion/C01ASS/C010Trash/C010Trash1.cs', 'C010STrash1'): 'Presets/Criterion/Entries/C010STrash1.cs', ('BossMod/Modules/Endwalker/Criterion/C01ASS/C010Trash/C010Trash2.cs', 'C010NTrash2'): 'Presets/Criterion/Entries/C010NTrash2.cs', ('BossMod/Modules/Endwalker/Criterion/C01ASS/C010Trash/C010Trash2.cs', 'C010STrash2'): 'Presets/Criterion/Entries/C010STrash2.cs', ('BossMod/Modules/Endwalker/Criterion/C02AMR/C020Trash/C020Trash2.cs', 'C020NTrash2'): 'Presets/Criterion/Entries/C020NTrash2.cs', ('BossMod/Modules/Endwalker/Criterion/C02AMR/C020Trash/C020Trash2.cs', 'C020STrash2'): 'Presets/Criterion/Entries/C020STrash2.cs'}
    if (source, module) in criterion_trash:
        return 'mp_native_offline_verified', criterion_trash[source, module], 'Criterion杂兵六源类型完整14/6/8组件，65唯一AID与CFC878/879/946/947、T1075/1076/1155/1156客户端核表；逐事件源差分覆盖形状原始SDF/锁点/提示/伤害、真实包pull与AllDeadOrDestroyed、零式异常包排除主怪；复杂场地grid及顶点相邻float与敌人边界夹取、Blade冷激活/混难度六visual/Finish死亡销毁保队列/无TTL/跨caster重复sequence FIFO；实际DLL六入口默认启用/发现/接管、显示导航/拉怪前仅显示、CastHint与Huton预测、逆Seek-owner回放隔离通过；全目录0次，SDK10.0.303；源Blade45度仍TODO实机确认，SDK11及实机未验'
    if module == 'TinyMage' and source == 'BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE202TinyTerror.cs':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE202TinyTerror.cs', 'CE202完整11组件，T1346/CFC1093/DE60客户端核表；Quake2/1、Dualcast7/2.5d全预览目标与Fire即时禁区、Meteor.8d复用Validated合同；grow双向累计/原Actor/direct回退/0.9d残留、Comet无向连线/原索引候选/最近强制目标；混合pair批次按长度排序/跨更新保已发布序列、Holy四项freshness与4s门控/后续Flare投影/连续真实评分；冷Created-Cast-Death-Tether与热Created-Tether-Death-Cast源差分、投影圆精确membership与安全端点间危险段；实际DLL显示导航/holy真实solver/混合两帧边界/Comet选敌/Seek-owner-执行隔离通过；全目录0次，SDK10.0.303；SDK11及实机未验'
    if module == 'AppallingBehavior' and source == 'BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE203AppallingBehavior.cs':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE203AppallingBehavior.cs', 'CE203完整6组件，T1346/CFC1093/DE59客户端核表；Schedule重复E/CF换位、Appalling锁代际跟随/四次指令/原始AI、Guide双候选择与读条kick、Roulette朝向baseline/freshness/五sequence、逐组件冷cast+tether重放源差分；实际DLL显示/导航分离、prep前景/guide真实solver、轮盘真实solver、Seek-owner-执行隔离通过；定向验证，全目录0次，SDK10.0.303；SDK11及实机未验'
    if module == 'ForbiddenFolios' and source == 'BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE214ForbiddenFolios.cs':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE214ForbiddenFolios.cs', 'CE214完整8组件，T1346/CFC1093/DE52客户端核表；Basic显示2.25d风险与原始pending自定义AI分离、三行Blot恢复/第二行提前，Thunder竞争首时钟；Cover早Finish锁向接续/严格过期，Horizontal批次替换/永久sequence；18知见AID、真实等级/60槽加算/未知全危险/别名caster聚合源差分；五书一选随机塔、全书safe轮廓/选塔AI独立；逐角色GetForayInfo.Level采集/nullable增量录制与读取、实际DLL显示导航/真实solver/Seek-owner-执行隔离通过；定向验证，全目录0次，SDK10.0.303；SDK11、实机与ARR等级有效性未验'
    if module == 'WebOfTerror' and source == 'BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE213WebOfTerror.cs':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE213WebOfTerror.cs', 'CE213完整8组件，T1346/CFC1093/DE55客户端核表；Conformity及六显示Bedrock0.25d风险窗、永久19.5-30边界/独立R25围栏、两团伤和女儿priority1源差分；原Actor连线/反向替换/任意Untether/死亡隐藏销毁删除；真实MainTarget效果链、fallback排序、离散吸附/停稳/实际接管、跨轮保留阈值、三段滚窗/重复事件/零长占位/无TTL源差分；实际DLL五AID与三矩形/连线/目标/真实solver/Seek-owner-执行隔离通过；定向验证，全目录0次，SDK10.0.303，SDK11与实机未验'
    if module == 'CursedResurgence' and source == 'BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE212CursedResurgence.cs':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE212CursedResurgence.cs', 'CE212完整8组件，T1346/CFC1093/DE53客户端核表；6Validated AID/四边界/两团伤、Cauterize锁lane与live气体/重复计数、ZombieGas障碍、Moving0.9d严格寿命/永久sequence源差分；屏障1125/680真实60槽、同钟/正扩展伤害/AtSource与免疫/三面推余/四类来源/死亡销毁源差分；实际DLL完整玩家效果路由/未知不封场/已知三cone+R4权20目标/真实solver/Seek-owner-执行隔离及限定屏障录制读回通过；生产构建1次零错4既有警告，全目录0次，SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md'
    if module == 'DoubledTrouble' and source == 'BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE211DoubledTrouble.cs':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE211DoubledTrouble.cs', 'CE211完整7组件，T1346/CFC1093/DE50客户端核表；6Validated/2双斩AID、首刀Risky与.75精确软目标、Dashing动态长度/2标记预测/真实短读条晋升/墓碑/严格超时独立源差分通过；真实Targets.Count（非MainTarget）急攻列表、吸引重复/任意Finish/免疫缓存/Death与Destroyed/Effect方向差分通过；实际DLL全普通AID、真实双斩solver预站位/目标数/动态预测晋升/缺方向诊断/Seek/owner/回放执行隔离通过；补齐两类pull源NumCasts：Weave重复效果计数、Shears永久sequence去重及未匹配效果计数；生产构建2次零错4既有警告/全目录0次；SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md'
    if module == 'ManyMouthsToFeed' and source == 'BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE215ManyMouthsToFeed.cs':
        return 'mp_native_offline_verified', 'Presets/Foray/Entries/CE215ManyMouthsToFeed.cs', 'CE215完整6组件，T1346/CFC1093/DE49客户端核表；8Validated AID/无限风险窗/前后26矩形、SideLashes施法者实时向锁点/替换/Finish死亡保留/严格超时、Venom无sequence去重/冷Pulse1/首float延迟/未来最终R22.5、实时池R30筛选与TemporaryObstacle源差分通过；实际DLL入口/显示/导航/最终毒圈真实solver/脉冲事件/池移动/Seek/owner/执行隔离通过；build01零错4既有警告，生产构建1次/全目录0次；SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md'
    crescent_hydra_mage = {'AwakenedHydra': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE208AwakenedHydra.cs', 'Presets/Foray/Entries/CE208AwakenedHydra.cs'), 'AcceptNoImitators': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE210AcceptNoImitators.cs', 'Presets/Foray/Entries/CE210AcceptNoImitators.cs')}
    if module in crescent_hydra_mage and source == crescent_hydra_mage[module][0]:
        return 'mp_native_offline_verified', crescent_hydra_mage[module][1], 'CE208/210两完整模块11组件，T1346-CFC1093/DynamicEvent62/63客户端核表；Hydra六步演示/真实修正/重复visual、永久sequence池/严格expiry、Gaze提前钟，Mage60槽成长圈/共享hold/冷恢复、原Primary低16位路线/命中FIFO/连续中心评分逐事件源差分通过；连续评分逐格真实源float/小于1分/max仲裁/危险余量及既有普通目标合同通过；实际DLL两专项含全部31Validated AID、成长最终R17.5真实solver/连续目标真实落点、入口发现/区域接管/反向Seek/owner/回放执行隔离；build01零错4既有警告，生产构建1次/全目录0次；SDK10.0.303，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md'
    crescent_displacements = {'GluttonousCursefiend': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE205GluttonousCursefiend.cs', 'Presets/Foray/Entries/CE205GluttonousCursefiend.cs'), 'RebelliousFamiliar': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE206RebelliousFamiliar.cs', 'Presets/Foray/Entries/CE206RebelliousFamiliar.cs'), 'IslandKidnapper': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE207IslandKidnapper.cs', 'Presets/Foray/Entries/CE207IslandKidnapper.cs')}
    if module in crescent_displacements and source == crescent_displacements[module][0]:
        return 'mp_native_offline_verified', crescent_displacements[module][1], 'CE205–207三完整模块19组件；74唯一源AID核表/T1346-CFC1093；model10五事件/历史/免疫场景通过，model11高字节回调及投影几何独立源谓词对照通过；build02为0错4既有警告，实际DLL三项专项与入口发现/区域接管/Seek/owner/执行隔离通过；Effect原方向、Ruby双回扫/8batch/严格15s、两段侧推与首圆显示、live emitter原引用及ID时钟已验；默认.5余量Gust真实solver；源显示位移仅画线，缺Effect方向撤销预测并诊断；生产构建2次/全目录0次；SDK10.0.303已验，SDK11与实机未验；见NativeCrescentCriticalEngagements.spec.md'
    crescent_ce_next = {'CE113ScourgeOfMind': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE113ScourgeOfMind.cs', 'Presets/Foray/Entries/CE113ScourgeOfMind.cs'), 'CE114OnTheHunt': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE114OnTheHunt.cs', 'Presets/Foray/Entries/CE114OnTheHunt.cs'), 'FamiliarTactics': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE201FamiliarTactics.cs', 'Presets/Foray/Entries/CE201FamiliarTactics.cs'), 'AlabasterGuardian': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE204AlabasterGuardian.cs', 'Presets/Foray/Entries/CE204AlabasterGuardian.cs'), 'WhatGoesAround': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE209WhatGoesAround.cs', 'Presets/Foray/Entries/CE209WhatGoesAround.cs')}
    if module in crescent_ce_next and source == crescent_ce_next[module][0]:
        return 'mp_native_offline_verified', crescent_ce_next[module][1], 'Crescent五完整CE/25实际组件；85唯一源AID核表，T1252/CFC1018及T1346/CFC1093分开；model06联合58场景；build01为0错4既有警告；同DLL replay04十七CE/75普通实例，consumers01三反射消费者125行首PASS；catalog02无筛选2939行首PASS含汇总/384入口含Ttur未完成候选；生产构建1次/全目录2次；复活双向清理/跨模块Effect过滤，火冰个人列表、状态59槽、真实帧移动向量、永久sequence与2s tuple独立去重，Opposite晋升与源Goal加权组合及默认.5余量solver已验；SDK10.0.303离线已验，SDK11/实机未验，见NativeCrescentCriticalEngagements.spec.md'
    crescent_ce_projections = {'CE109CompanyOfStone': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE109CompanyOfStone.cs', 'Presets/Foray/Entries/CE109CompanyOfStone.cs'), 'CE110FlameOfDusk': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE110FlameOfDusk.cs', 'Presets/Foray/Entries/CE110FlameOfDusk.cs'), 'CE111SharkAttack': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE111SharkAttack.cs', 'Presets/Foray/Entries/CE111SharkAttack.cs'), 'CE112EternalWatch': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE112EternalWatch.cs', 'Presets/Foray/Entries/CE112EternalWatch.cs')}
    if module in crescent_ce_projections and source == crescent_ce_projections[module][0]:
        return 'mp_native_offline_verified', crescent_ce_projections[module][1], 'Crescent投影批四完整CE/24组件；86唯一源AID核表；model06联合34PASS；build01为0错4既有警告；同DLL replay03十二CE/58普通实例与custom流，catalog01无筛选2920行首PASS/379入口含Ttur候选；生产构建1次/全目录1次；冷免疫/球体Created→Start→Status、原引用、双轨OpenWater、Company队列/自定义完成与精确KB solver已验；Molt源空形状保队列+诊断不造形状；SDK10.0.303离线已验，SDK11/实机未验，见NativeCrescentCriticalEngagements.spec.md'
    crescent_ce_overrides = {'CE104NoiseComplaint': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE104NoiseComplaint.cs', 'Presets/Foray/Entries/CE104NoiseComplaint.cs'), 'CE105CrawlingDeath': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE105CrawlingDeath.cs', 'Presets/Foray/Entries/CE105CrawlingDeath.cs'), 'CE107Unbridled': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE107Unbridled.cs', 'Presets/Foray/Entries/CE107Unbridled.cs')}
    if module in crescent_ce_overrides and source == crescent_ce_overrides[module][0]:
        return 'mp_native_offline_verified', crescent_ce_overrides[module][1], 'Crescent第二批三完整CE/16实际组件；63唯一源AID客户端核表；model03联合21PASS含真实源量化反例；build02为0错4既有警告；同DLL replay03八CE/46普通实例，catalog01无筛选2912行首PASS含汇总/375入口含Ttur候选，exit0；生产构建2次/全目录1次；Noise原鸟/状态59槽/严格队列/弱目标意图，Clawmarks波次与Crosshatch隐藏补集，Hopping shape引用插队/Created切场；SDK10.0.303离线已验，SDK11/实机未验，见NativeCrescentCriticalEngagements.spec.md'
    crescent_ce_batch = {'CE101BlackRegiment': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE101BlackRegiment.cs', 'Presets/Foray/Entries/CE101BlackRegiment.cs'), 'CE102FromTimesBygone': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE102FromTimesBygone.cs', 'Presets/Foray/Entries/CE102FromTimesBygone.cs'), 'CE103WithExtremePrejudice': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE103WithExtremePrejudice.cs', 'Presets/Foray/Entries/CE103WithExtremePrejudice.cs'), 'CE106TrialByClaw': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE106TrialByClaw.cs', 'Presets/Foray/Entries/CE106TrialByClaw.cs'), 'CE108CalamityBound': ('BossMod/Modules/Dawntrail/Foray/CriticalEngagement/CE108CalamityBound.cs', 'Presets/Foray/Entries/CE108CalamityBound.cs')}
    if module in crescent_ce_batch and source == crescent_ce_batch[module][0]:
        return 'mp_native_offline_verified', crescent_ce_batch[module][1], 'Crescent首批五完整CE/32实际组件；96唯一源AID客户端核表，36普通消费AID实例共享差分/实际DLL事件流；model08/09各34联合场景含11本批、8RoleDefense与15QuestControl；同DLL replay02联合16PASS，catalog01无筛选2906行首PASS含汇总/372入口含Ttur未完成候选，exit0；生产构建1次/全目录1次；strict prefix、锁定Timeline、Effect exaflare缓存、原目标重绑、动态风险、延迟钟与OpenWorld塔独立合同；含RoleDefense float切触修复与真实生产反射验证；SDK10.0.303离线已验，SDK11/实机未验，见NativeCrescentCriticalEngagements.spec.md'
    role_defense_batch = {'DreamsOfANewDayP1': ('BossMod/Modules/Dawntrail/Quest/Role/DreamsOfANewDay.cs', 'Presets/Quests/Entries/DreamsOfANewDayP1.cs'), 'DreamsOfANewDayP2': ('BossMod/Modules/Dawntrail/Quest/Role/DreamsOfANewDay.cs', 'Presets/Quests/Entries/DreamsOfANewDayP2.cs'), 'TheMightiestShield': ('BossMod/Modules/Dawntrail/Quest/Role/TheMightiestShield.cs', 'Presets/Quests/Entries/TheMightiestShield.cs')}
    if module in role_defense_batch and source == role_defense_batch[module][0]:
        return 'mp_native_offline_verified', role_defense_batch[module][1], 'RoleDefense三源类型32实际组件，逐消费AID共享源差分及同DLL联合50PASS；model05共72相关场景，model06/07各7本批场景，补slot63/短反向Goal/退休引用/精确补集与内孔线段；全目录2904行首PASS含汇总/367入口含Ttur未完成候选，exit0；两次生产构建/一次全目录；两次专项失败保留并修正65%采样丢补集及线段夹具；动态零人塔/真实Effect盾/原tuple拦截/Needle粘性队列/Fractures/四段导弹与独立障碍；不新增治疗或Homing伤害预测，窄线Goal及线段前景为明确MP适配；SDK10.0.303离线已验，SDK11及实机未验，另20261202同DLL复验float圆切触反例，CE批catalog01/2906PASS，hash见原规格；见NativeRoleDefenseQuests.spec.md'
    quest_control_batch = {'AHunterTrue': ('BossMod/Modules/Dawntrail/Quest/Role/AHunterTrue.cs', 'Presets/Quests/Entries/AHunterTrue.cs'), 'Andromalius': ('BossMod/Modules/Endwalker/Quest/MSQ/AnUnforeseenBargain/P2Andromalius.cs', 'Presets/Quests/Entries/Andromalius.cs'), 'TerminusVanquisher': ('BossMod/Modules/Endwalker/Quest/MSQ/AsTheHeavensBurn/P3TerminusVanquisher.cs', 'Presets/Quests/Entries/TerminusVanquisher.cs'), 'ScarmiglioneP2': ('BossMod/Modules/Endwalker/Quest/MSQ/WhereEverythingBegins/P2.cs', 'Presets/Quests/Entries/ScarmiglioneP2.cs')}
    if module in quest_control_batch and source == quest_control_batch[module][0]:
        return 'mp_native_offline_verified', quest_control_batch[module][1], 'QuestControl四模块52实际组件，参数化逐消费AID/phase与自定义源差分；model03共45相关场景、model04补优先级源对照15本批场景；同DLL联合75PASS、全目录2898行首PASS含汇总/364独立入口(含Ttur未完成候选)/本批4模块汇总，exit0；盾Finish/Effect/EState分流、raw队列、双phase新免疫表、动态Party64塔、真实solver默认.5余量；优先级点与敌人显示为MP适配，不新增自动治疗/动作；SDK10.0.303离线已验、SDK11及实机未验；见NativeQuestControl.spec.md'
    dtquest_batch = {'TheFeatOfBrotherhood': ('BossMod/Modules/Dawntrail/Quest/MSQ/TheFeatOfBrotherhood.cs', 'Presets/Quests/Entries/TheFeatOfBrotherhood.cs'), 'Gwyddrud': ('BossMod/Modules/Dawntrail/Quest/MSQ/TheProtectorAndTheDestroyer/E2Gwyddrud.cs', 'Presets/Quests/Entries/Gwyddrud.cs'), 'VengeanceOfTheViper': ('BossMod/Modules/Dawntrail/Quest/Job/Viper/VengeanceOfTheViper.cs', 'Presets/Quests/Entries/VengeanceOfTheViper.cs')}
    if module in dtquest_batch and source == dtquest_batch[module][0]:
        return 'mp_native_offline_verified', dtquest_batch[module][1], '本批四模块48组件，三项38组件已验；参数化源差分59相关场景，联合DLL71PASS；同DLL全目录2890行首PASS/360入口(含1未完成候选)/本批43PASS，exit0；逐AID参数/来源目标/普通Finish与Effect分流、自定义队列缓存、真实solver默认.5余量；公共owner/状态槽/执行隔离复用Father未变合同；红灰R.5为显示适配、Heart/他人无上限Stack沿既有Goal适配；SDK10.0.303离线已验，SDK11/实机未验；详见NativeDawntrailQuests.spec.md'
    if module == 'Tturuhhetso' and source == 'BossMod/Modules/Dawntrail/Quest/MSQ/TheWarmthOfTheFamily/Tturuhhetso.cs':
        return 'bmr_pending', 'Presets/Quests/Entries/Tturuhhetso.cs', '10组件原生候选、默认关闭/桥保留；非收球源差分及DLL已验，但Orb原1x1安全孔/MaxValue窗/默认.5余量严格solver返回NoReachableSafeCell；DawntrailQuestOrbBlockedReplay仍失败，不能登记完成；不降margin不改断言，解锁合同见NativeDawntrailQuests.spec.md'
    if module == 'AFatherFirst' and source == 'BossMod/Modules/Dawntrail/Quest/MSQ/AFatherFirst.cs':
        return 'mp_native_offline_verified', 'Presets/Quests/Entries/AFatherFirst.cs', '10实际组件/Quest70419/T1210/CFC828/NameID12675，47源AID均存在，实际消费extra0；OID4176仅据源；Dual第二cone恰2排序/跨caster普通FinishFIFO/查询原地sticky风险颜色，BurningSun全部12圈前9染红/真实Effect删首；Raidwide全局提示、SimpleAOEs匹配Finish与MorningStars不匹配Finish语义分离；Coiled先算75度半角保ULP；Fire lazy原Actor/current旋转/EventState仅7排除/独立HardObstacle列表不混排序；双CastTowers当前Party64含NPC/死者入退队与代际/匹配Finish，真实solver默认.5余量入圈；Brawl当前位置方向/精确stopwall/60真实状态槽免疫/只36397 Effect清钟/仅提示绘图不造导航；源ProjectedActor位置方向填充与先marker后line；60相关模型PASS含13本批，同DLL无筛选2834行首PASS/356独立入口/13本批实际PASS/exit0；预战Primary/冷激活/Director退休与新代际/逆Seek/双owner两向释放/live到ARR与总移动开关撤执行；红R.5与固定尺寸方向三角为MP显示适配；实时Party0..23，高槽仅离线合同；5068仅Quest参数/CFC.Content不称QuestBattle表；SDK10.0.303已验，SDK11与实机未验；详见NativeDawntrailQuests.spec.md'
    if module == 'A21Nophica' and source == 'BossMod/Modules/Endwalker/Alliance/A21Nophica/A21Nophica.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Nophica.cs', '10实际组件/T1118/CFC911/NameID12065/28全部源AID核表extra0，OID3D81仅据源；完整13组metadata/正常事件链/overdue和永久FF0000尾；冷热真实60状态槽含cold Pet/hot排Pet；Arena Map39两半径恢复留warning；Matrons完整lazy safe原列表跨窗与冷Created/FIFO锁点/空Effect计数不造塔；Sowing rawXZ当前Actor方向/普通Finish逐轴首匹配跨caster/Effect不推进/缓存钟；Floral ID状态不去重/八秒含端点/2秒6.6f/原始Forced计数/当前Arena落点，仅显示提示；源ActorProjected场内终点实心与场外逐段射线边界轮廓/方向及发布顺序，退窗释放旧机制Actor引用；Furrow无上限Stack/Heavens原Actor默认Raidwide与普通Finish/本人outline厚1；45相关模型PASS含19本批；同DLL38本批实际PASS，无筛选2820行首PASS/355独立入口/exit0；默认.5余量solver内外圈/Matrons/Furrow；预战Primary/Director退休/逆Seek/双owner两向释放/live到ARR与总开关撤执行；红灰R.5优先级与固定尺寸三角为MP显示适配，其他人无上限Stack沿既有Goal适配；实时Party0..23，高槽仅离线合同；SDK10.0.303已验，SDK11及实机未验，详见NativeAllianceTrash.spec.md'
    if module == 'A31Thaliak' and source == 'BossMod/Modules/Endwalker/Alliance/A31Thaliak/A31Thaliak.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Thaliak.cs', '12实际组件/T1178/CFC962/NameID11298/16机制AID与7视觉AID；27全部源AID核表extra0，OID404C仅据源；完整19组metadata/正常事件链/overdue与永久FF0000尾；Counter跨轮、Cold新组件当前NPC Spell与60状态槽、不补历史Map/Icon；Tetraktys首删空表计数/Kosmos30组合与8角导出且缺Counter走rest/Glyph十四格重复追加及-0.003度/Bind59；Border真实布尔场地与恢复不清warning/Crash逐轴首匹配未命中计数和缓存钟/KB锁点锁向普通Finish免疫仅显示；Rhyton原Actor代际/FIFO/默认Raidwide/Hydroptosis仅普通Finish退窗；49相关模型PASS含11本批，另27相关PASS含16DRN1；同DLL48本批实际PASS，无筛选2781行首PASS/354独立入口/exit0；默认.5余量solver分摊/半场/三角/两格，精确SDTri导航与顶点切线；预战Boss/Director退休/逆Seek/双owner双向释放/live→ARR/总开关撤执行；红灰R.5为MP显示适配，无上限分摊他人沿既有Goal适配且真实solver已验；实时Party0..23，高槽仅离线合同；SDK10.0.303已验，SDK11及实机未验，详见NativeAllianceTrash.spec.md'
    if module == 'A23Halone' and source == 'BossMod/Modules/Endwalker/Alliance/A23Halone/A23Halone.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Halone.cs', '17实际组件/T1118/CFC911/NameID12064/34机制消费AID的extra0与13时间线视觉AID逐项extra已核共47唯一；完整双阶段metadata/正常事件/overdue/不可选转P2保会话/永久尾01FF0000；Tet256组合/Lochos双延时/Thrust普通Finish和五Effect不清/Will逐轴错点计数与Update缓存/Octagon八布尔场地固定孔；Doom三AID普通Finish跨技能按caster首删/空表计数/动态Raid64含NPC与非Party视角/首塔导航伤害钟；124相关模型含13本批PASS，同DLL33本批实际PASS，无筛选2732行首PASS/353独立入口/exit0；默认0.5余量solver/两阶段真实选敌与前景顺序/预战Primary/Director退休/双owner双向释放/逆Seek/live到ARR和总开关禁执行；红灰R.5为MP特殊优先级显示适配，Normal沿MP基础队员显示；实时Party0..23，高槽仅离线合同；SDK11与实机待验，Cheimon源TODO不补造，详见NativeAllianceTrash.spec.md'
    if module == 'A24Menphina' and source == 'BossMod/Modules/Endwalker/Alliance/A24Menphina/A24Menphina.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Menphina.cs', '15实际组件/T1118/CFC911/NameID12063/68源引用AID存在且extra0（含未激活引用，不等于消费数）；完整源条件时间线/永久尾FF0000/重建追加与当前NPC冷回补；Frost十AID追加首Finish全清与Halo三AID覆盖，普通AOE Finish与Effect计数独立；Lunar Icon原Actor含Pet/忽略TargetID/默认零钟/一次Effect全清，原代际与死亡源隐藏；Pillar模块lazy原列表/组件顺序前景与零优先级保PendingDead；StackSpread高槽与第三caster TargetID消费；140相关模型含11本批PASS，同DLL41本批实际PASS，无筛选2698行首PASS/352独立入口/exit0；默认0.5余量solver/预战Primary/Director退休/双owner双向释放/逆Seek/live到ARR禁执行；红灰R.5为MP优先级显示适配，不造CastCounter或Lunar伤害，实时Party0..23、高槽仅离线合同，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A14Naldthal' and source == 'BossMod/Modules/Endwalker/Alliance/A14Naldthal/A14Naldthal.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Naldthal.cs', '17实际组件/T1054/CFC866/NameID11286/58引用AID已核表，29604/29631/29723 extra1000ms；真实180边场地/完整源时间线含永久尾0xFF0000/Reset追加与原Order消费者/冷热Cast-Tether顺序/60物理状态槽；有限8与24分摊独立计数/原Actor与Effect主目标/Pit死目标R6前景/地火双向队列/charge ExactlyOne与零轴raw判定/Flux顺序位移及首免疫AI/Scales重复权重与独立安全半场/SoulVessel零优先级保被动与PendingDead；328相关模型含31本批PASS，同DLL19本批实际PASS，无筛选2665行首PASS（2656测试+9汇总）/351独立入口/exit0；默认余量solver进入charge/R5孔/偏移半场，双owner/逆Seek/ARR禁执行；零轴不提交退化填充轮廓、原判定和伤害保留；红灰R.5为MP优先级显示适配，实时Party0..23、高槽仅离线合同，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A13Azeyma' and source == 'BossMod/Modules/Endwalker/Alliance/A13Azeyma/A13Azeyma.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Azeyma.cs', '14实际组件/T1054/CFC866/NameID11277/28消费AID存在，28808含1400ms extra；完整21段时间线/永久尾0x0FF0000F/Reset追加与60物理槽冷热回补；Flair原球表与Teleport/Rhythm先追加后索引/Dancing格状态/Warmth原引用TB高槽mask/Wildfire首成功movement与raw首AI/精确窄矩形；共享多边形世界起点加局部delta严格raw距离及Byregot回归；源空表第9Teleport诊断返回和Interesting灰R.5为明确MP适配；190相关模型含18本批PASS，同DLL16本批实际PASS，无筛选2644行首PASS/350独立入口/exit0；solver/公开timeline/双owner/逆Seek/ARR禁执行，实时Party0..23、高槽仅离线合同，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A11Byregot' and source == 'BossMod/Modules/Endwalker/Alliance/A11Byregot/A11Byregot.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Byregot.cs', '十实际组件/T1054/CFC866/NameID11281/15消费AID extra0与Status2056存在已核，OID只据源；完整两锤两Reproduce时间线及ResetComp追加顺序/当前NPC Spell与60物理槽冷免疫回补/Party64离线合同；锤子union自动Center/世界ULP/Map独立钟/Spire源权重10映射宿主整数优先级10并真实solver验证；Ward原引用普通Finish与Effect分流默认Raidwide/高槽mask/主serial唯一预览，Reproduce复用共享exaflare语义；方环显式MP适配锁定捕获世界坐标与owner隔离，不复刻源静态缓存污染；150相关模型含16本批PASS，最终build04同DLL无筛选含12本批，2627行首PASS/349独立入口/exit0；双owner双向清理/逆Seek/前景混排/ARR禁执行，实时仅0..23，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A35FalseIdol' and source == 'BossMod/Modules/Shadowbringers/Alliance/A35FalseIdol/A35FalseIdol.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/FalseIdol.cs', '16实际组件/T966/CFC779/NameID9948/22AID extra0；两阶段Keep原顺序原cast/nullP2同帧完成/原Actor代际；Lighter四维运动64mask首Effect缓存与巨大有限重复圆/Interference原地晋升FIFO/Map动态孔与独立Center/凝视首眼FIFO方向/Shockwave首空墙重叠复制局部Ray精确投影与内部segment/60物理槽冷热免疫/Energy重复Timeline原Actor与三句柄映射源差分；191相关模型含36本批PASS；同DLL18本批实际PASS，无筛选2614行首PASS/348独立入口/exit0；真实solver默认危险余量/双实例独立facade/ownership原Primary OID/motion引用释放/逆Seek/回放禁执行/live到ARR门控；实时Party0..23，高槽仅离线合同，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A11Mateus' and source == 'BossMod/Modules/Stormblood/Alliance/A11Mateus/A11Mateus.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Mateus.cs', '11实际组件/T734/CFC281/NameID6929/9消费AID加Sprint3/Status1429核表；228点冰螺旋/异半径有序塔/联合补集/首钟/空mask/Froth60物理槽与Sprint仅诊断/Sphere原引用三列表/旧Party/热Created先Tether后Dead/Snowpierce宽3/不clamp Asin/前景顺序/退休释放Rush/双Cleave RawCast与Totema事件源差分；539相关模型含21本批PASS，37本批选敌与控制模型PASS；同DLL16本批实际PASS，无筛选2595行首PASS/347独立入口/exit0；真实solver/T734目标发布/双实例独立facade/逆Seek/回放禁执行/live到ARR Render门控；实时Party0..23，高槽仅离线合同；SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A23Construct7' and source == 'BossMod/Modules/Stormblood/Alliance/A23Construct7/A23Construct7.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Construct7.cs', '源WIP实际8标准组件/8AID extra0/T776/CFC550/NameID7237核表；复用灯塔标准消费与lazy敌人原列表，Compress1保104.5字面值，Destroy/Dispose/Compress独立watched Finish/原Actor/真实动态float NPC钟，Effect和TTL不消费；Accelerate原目标/死亡隐藏/换代不继承/第三caster TargetID首项消费/不造预测；Primary→711→712→713及Created组序/空查询缓存/精确方形clamp，红R.5 MP显示适配；Director/HP0/Clear/预战距离卸载后连续帧释放原引用、回归fresh Load；95相关模型含17本批PASS，同DLL17本批实际PASS，无筛选2578行首PASS/346独立入口/exit0；solver/开关/双owner/逆Seek/回放禁执行，未激活算术不补造，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module in ('A34UltimaP1', 'A35UltimaP2') and source == f'BossMod/Modules/Stormblood/Alliance/{module}/{module}.cs':
        entry = 'UltimaP1' if module == 'A34UltimaP1' else 'UltimaP2'
        return 'mp_native_offline_verified', f'Presets/Alliance/Entries/{entry}.cs', '源WIP实际13/最终11组件，21唯一消费AID extra0/T826/CFC636/NameID7909/Status1072核表；P2重复激活替换后的最终顺序、独立ExtremeEdge、TimeEruption严格1秒前缀/expected9排序/跨AID caster首项Finish、Spread原引用/高槽优先级/第三caster TargetID消费无预测、Redemption动态原NPC钟；Cataclysm复用等价Ozma模型，60物理槽/64队伍历史/冷Pet热过滤/float expiry Gain边界/文字窗与独立Pyretic诊断；Framework先AI后两Hints、双显示休眠、真实Effect路由不抢先提交死亡、卸载释放原引用且连续退休帧不再持有；102场景含38本批模型PASS，同DLL34本批实际PASS，无筛选2560行首PASS/345入口/exit0；真实solver/开关/双owner/逆Seek/回放禁执行，实时Party0..23与离线24..63区分，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A33ThunderGod' and source == 'BossMod/Modules/Stormblood/Alliance/A33ThunderGod/A33ThunderGod.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/ThunderGod.cs', '源WIP唯一HallowedBolt/两消费AID extra0，T826/CFC636/NameID7899核表；原生复用Concentric两段/原LocXZ/默认零朝向/普通Finish/逐轴1码首匹配/未匹配计数/Update版本缓存/Now+2d，Effect和TTL不消费；真实六圆Donut并集2轮廓196三角形保中央孔与显式中心，Contains网格及1000点源Actor顺序clamp精确对照；lazy Knight原引用Created顺序/Destroyed移除/Dead和Untargetable隐藏；106相关模型含6本批PASS，同DLL6本批实际PASS，无筛选2524行首PASS/343独立入口/exit0；真实solver不穿孔/开关/Director fresh Load/HP0/双owner/逆Seek/回放禁执行，Director/Clear/退役/距离卸载释放缓存和序列；红R.5点为MP显示适配，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A32Agrias' and source == 'BossMod/Modules/Stormblood/Alliance/A32Agrias/A32Agrias.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Agrias.cs', '源WIP四实际组件/四消费AID extra0，T826/CFC636/NameID7916核表；原生普通Raidwide/SimpleAOEs/Spread精确复用，锁点锁向/冷热Pet过滤/普通首项Finish/Effect和TTL不消费；Spread重复原目标/Destroyed同ID新代隔离/TargetID跨caster删首/Dead仅隐藏/无预测，圆形严格clamp1000点和默认仅Primary绘图/HP0完成；22相关模型含8本批PASS，同DLL22相关实际PASS含9本批，无筛选2517行首PASS/342独立入口/exit0；真实solver/开关/Director fresh Load/双owner/逆Seek/回放禁执行，Danger红R.5点为MP显示适配，源未实现不补造，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A31Mustadio' and source == 'BossMod/Modules/Stormblood/Alliance/A31Mustadio/A31Mustadio.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Mustadio.cs', '源WIP八实际组件/七消费AID extra0，T826/CFC636/NameID7915核表；LegShot lazy原EventObj/raw姿态/EventState!=7/真实TemporaryObstacle复用Light；旋转60x60场地四边四角世界ULP及精确clamp源差分，普通Tankbuster动态raw钟/当前Party目标、Simple全显示无TTL、Spread重复原目标/TargetID首项Finish/Dead仅隐藏且无预测；29相关模型含14本批PASS，同DLL23相关实际PASS含10本批，无筛选2507行首PASS/341独立入口/exit0；真实solver/开关/Director fresh Load/HP0完成/lazy释放/逆Seek/回放禁执行；Danger红R.5点为MP显示适配，源未实现不补造，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A34XunZiMengZi' and source == 'BossMod/Modules/Shadowbringers/Alliance/A34XunZiMengZi/A34XunZiMengZi.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/XunZiMengZi.cs', '荀子孟子四实际组件/7消费AID extra0，T966/CFC779/NameID9921核表；真实裁角场地一轮廓六三角形，Grouped99排序/任意Finish；Energy真实Timeline重复原Actor/Destroyed代际与两路union复用905P；Laser真实60槽冷热Pet/共享6.6d钟/严格风险阈值/原引用和合格跨source Effect清表；原Meng lazy缓存及双Boss无HP0/先完成后缓存已源差分；42相关模型含13本批PASS，同DLL51实际行首PASS含9本批及无筛选2496行首PASS/340独立入口/exit0；真实solver/预览ID隔离/开关/Director fresh Load/逆Seek/回放禁执行，红R.5点为MP显示适配；SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A31KnaveofHearts' and source == 'BossMod/Modules/Shadowbringers/Alliance/A31KnaveofHearts/A31KnaveofHearts.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/KnaveOfHearts.cs', '杰克十实际组件/14消费AID extra0，T966/CFC779/NameID9955核表；动态方块差集/严格动画重置、Lunge截断选边与Round偏移/冻结墙/原raw全部Impact遮挡/首墙AI与最近墙移动/布尔精确点段；Energy原Created/Destroyed/Effect引用、Beta动态伤害与Alpha无预测、高槽Party/普通与Grouped Finish隐藏晋升均源差分；717相关模型含29本批PASS，生产0错4既有警告，同DLL63相关实际PASS含18本批及无筛选2486行首PASS/339独立入口/exit0；精确RasterizedMap安全细格反例复现并修复近似轮廓假危险、真实solver/优先级/Director fresh Load/独立owner/逆Seek/回放禁执行；R.5玩家点与KB线为MP显示适配，实时0..23/高槽离线合同，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A24TheCompound2P' and source == 'BossMod/Modules/Shadowbringers/Alliance/A24TheCompound2P/A24TheCompound2P.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Compound2P.cs', '融合的人偶群23实际组件/29消费AID extra0，T917/CFC736/NameID9646核表；双阶段晚一帧原P2缓存/首次空Enemies缓存及事件追加顺序、Puppet真正lazy查询、三套独立tether原引用/反向精确匹配/普通Finish与Effect分流；隐藏R011全列表晋升、六塔移动显示与原构造AI中心、Disdain非重置计数/三钟及独立Icon FIFO均源差分；94相关模型含36本批PASS，生产0错4既有警告，同DLL61相关实际PASS含21本批及无筛选2467行首PASS/338独立入口/exit0；真实solver/几何零点ULP及交叉线段/Director fresh Load/独立owner/逆Seek/回放禁执行；灰R.5点等为MP显示适配，实时0..23/高槽离线合同，SDK11及实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A23HeavyArtilleryUnit' and source == 'BossMod/Modules/Shadowbringers/Alliance/A23HeavyArtilleryUnit/A23HeavyArtilleryUnit.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/HeavyArtillery905P.cs', '905P十一实际组件/18消费AID extra0，T917/CFC736/NameID9650核表；真实DonutV两轮廓384三角形保洞；Lower18整清/Upper九项RefSort与sticky隐藏晋升/15删三/前六显示，Impact恰三追加与独立FIFO/raw钟；Energy真实Timeline重复原Actor/销毁换代与跨source消费，ChemicalBurn真实min3/max1/Party64重复槽动态计数与精确塔补集；双Icon独立列表/首raw钟/Voltage默认Raidwide与原引用分流；424相关模型含17本批PASS，同DLL12本批实际专项与无筛选2445行首PASS/337独立入口/exit0；环扇严格Check与AI SDF边界分离/真实solver避孔路径、Director fresh Load/独立owner/逆Seek/回放禁执行；灰R.5点为MP显示适配，实时0..23/高槽离线合同，SDK11与实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A22SuperiorFlightUnits' and source == 'BossMod/Modules/Shadowbringers/Alliance/A22SuperiorFlightUnits/A22SuperiorFlightUnits.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/SuperiorFlightUnits.cs', '724P十五实际组件/29消费AID extra0，T917/CFC736/NameID9364核表；真实Ground和Inset各1轮廓53三角形；Cross成对/Sharp全清/Sliding单pop与sticky晋升/中心条count>=2；Bombing原caster实时rawCast及事件ground三层列表，Bait原Primary与目标Icon/内缩禁区；Laser原引用与目标ID分流/仅一条线安全精确补集，Shield原槽24/60真实状态/新Actor先Tether后状态/三Boss冷缓存与完成；高槽冷失败仅卸载、热失败整帧撤回保完整批次前缀重试，tracked与物理状态非空替换和删除分流；144相关模型含32本批PASS，同DLL68相关实际专项含15本批、全目录2432行首PASS/336独立入口/exit0；真实solver/Director fresh Load/独立owner/逆Seek/回放禁执行；R.5点为MP优先级显示适配，实时0..23/显式24..63仅离线输入合同，SDK11与实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A21AegisUnit' and source == 'BossMod/Modules/Shadowbringers/Alliance/A21AegisUnit/A21AegisUnit.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/AegisUnit.cs', '813P十一实际组件/17消费AID extra0，T917/CFC736/NameID9642核表；真实2轮廓218三角形场地孔洞；三炮独立原始队列/单次AddSeconds精确钟/仅匹配Effect清空，Surface重复Icon与当前锁数十倍精确计数；HighPowered8人上限/空表Effect计数毒化/错目标首项回退，Anti原Actor与targetID/FIFO/Dead Update；多分摊圈恰好一个候选安全/精确补集及双容差边界线段，预战多轮廓/原代际/slot63伤害mask；184相关模型含19本批PASS，同DLL80相关实际专项、全目录2416行首PASS/335独立入口/exit0；AVX512/AVX2-FMA/scalar精确clamp，FlightUnit计划选敌/真实solver/Director fresh Load/独立owner/逆Seek/回放禁执行；R.5点为MP优先级显示适配；实时0..23/显式24..63离线合同，SDK11与实机待验，详见NativeAllianceTrash.spec.md'
    nox = {'A34Scathach': ('BossMod/Modules/Heavensward/Alliance/A34Scathach/A34Scathach.cs', 'Presets/Alliance/Entries/Scathach.cs'), 'A36DiabolosHollow': ('BossMod/Modules/Heavensward/Alliance/A36DiabolosHollow/A36DiabolosHollow.cs', 'Presets/Alliance/Entries/DiabolosHollow.cs')}.get(module)
    if nox and source == nox[0]:
        return 'mp_native_offline_verified', nox[1], '斯卡哈/最终形态迪亚波罗斯26实际组件、27唯一AID extra0及T627/CFC220核表；原Actor追踪/旧Party64 mask/严格最近首项/5真实Effect及1.6d与提升float分流、普通AOE同时消费；塔当前Party64动态存活人数/友方NPC/空Forbidden权限/双组件顺序/精确补集，双Gaze独立列表；239相关模型含50本批专项PASS；同DLL99相关实际专项、无筛选2337日志PASS行/330独立入口/exit0；安全/危险塔线宽2、Interesting原追踪及分摊目标/灰R.5显示适配，雷达世界共用混合前景顺序与其他owner隔离；Director/双owner/逆Seek/真实solver/回放禁执行；显式24..63仅离线合同，实时0..23及SDK11/实机待验，详见NativeAllianceTrash.spec.md'
    ridorana = {'A21Famfrit': ('BossMod/Modules/Stormblood/Alliance/A21Famfrit/A21Famfrit.cs', 'Presets/Alliance/Entries/Famfrit.cs'), 'A22Belias': ('BossMod/Modules/Stormblood/Alliance/A22Belias/A22Belias.cs', 'Presets/Alliance/Entries/Belias.cs'), 'A24Yiazmat': ('BossMod/Modules/Stormblood/Alliance/A24Yiazmat/A24Yiazmat.cs', 'Presets/Alliance/Entries/Yiazmat.cs')}.get(module)
    if ridorana and source == ridorana[0]:
        return 'mp_native_offline_verified', ridorana[1], '大灯塔三首领22实际组件/23唯一AID extra0，T776/CFC550客户端核表；Famfrit15墙截断击退/60状态槽/旧Party及无附加AI；Belias严格1d连续前缀/九后每次排序/无关Finish按ID清隐藏项；Yiazmat原Spread目标引用/11599无Cast不造EffectAOE；预战敌人lazy OID列表冷枚举与热增删/显示层次/精确clamp；121相关模型含40本批PASS；同DLL124相关实际专项、无筛选2405行首PASS/334独立入口/exit0；真实solver/Director fresh Load/双owner/逆Seek/回放禁执行；R.5点与默认Enemy红/Danger黄为明确MP显示适配；实时Party0..23/显式24..63离线合同，SDK11与实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A13MarxEngels' and source == 'BossMod/Modules/Shadowbringers/Alliance/A13Engels/A13Engels.cs':
        return 'mp_native_offline_verified', 'Presets/Alliance/Entries/Engels.cs', '昂格士16实际组件/17激活含DiffuseLaser替换顺序，T882/CFC700/NameID9147和16唯一AID extra0；原Actor四次追踪/1d真实Effect与普通18230独立；default钟安全框/普通Hint/单补集导航分别保源，精确Map移动场地；91相关模型PASS含22本批；同DLL121相关实际专项及全目录2369行首PASS/331独立入口/exit0；单持续区core+escape双mask/左右旧内缝可跨/安全退出后禁重入真实solver，Director/fresh Load/其他owner/逆Seek/回放禁执行；原Spread Danger覆盖Chase Interesting，雷达消费预览线宽；实时0..23/24..63离线合同、SDK11与实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A31DeathgazeHollow' and source == 'BossMod/Modules/Heavensward/Alliance/A31DeathgazeHollow/A31DeathgazeHollow.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/DeathgazeHollow.cs", '虚空死亡凝视9实际组件，T627/CFC220/NameID5507/9AID extra0核表；固定30x15矩形/精确RayRect与世界ULP/独立五击退/左右锁向/60槽免疫/原Actor Finish；绿色slot64 mask与Hint24/绘图64/同槽换人/同帧Party提交/死亡留bit/有效NPC MainTarget Effect/无TTL无导航，24专项和354相关模型通过；同DLL2304行PASS（2295测试+9汇总）/328入口独立编译/19本批实际专项/exit0；公开提示/圈线宽2或1/灰R.5优先标记显示适配/筛选与clamp/Director/双owner/反Seek/回放禁执行；实时采样0..23，显式24..63输入仅离线源组件合同，实机待验，详见NativeAllianceTrash.spec.md'
    if module == 'A21ArachneEve' and source == 'BossMod/Modules/Heavensward/Alliance/A21ArachneEve/A21ArachneEve.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/ArachneEve.cs", '阿剌克涅10实际组件；T556/CFC168/NameID4871及11AID extra0核表；真实Ground1轮廓84三角形/Web18轮廓467三角形，24槽共享绘图历史/严格高度/固定R30/死viewer/同槽换人；首帧旧导航新KB及次帧发布，双视图休眠；修复horizontal小行下界ULP漏交，AVX512/AVX2-FMA/scalar真实分支源差分；Tremblor10.5/20.5/30.5位置推进/NumCasts/Update缓存/无TTL，raw NPC伤害钟/60槽免疫/独立KB无额外导航；345相关模型含18专项，同DLL2275行首PASS（2266测试+9汇总）/327独立入口，最终20实际专项及3公共PASS，全部exit0；真实solver路径段/三角形孔洞/Director清理与新Load冷回补/双owner/开关/逆Seek/回放禁执行；实机待验，见NativeAllianceTrash.spec.md'
    if module == 'A12IrminsulSawtooth' and source == 'BossMod/Modules/Heavensward/Alliance/A12IrminsulSawtooth/A12IrminsulSawtooth.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/IrminsulSawtooth.cs", '天柱树8实际组件；T508/CFC120/NameID4623及7唯一AID extra0核表；真实Donut场地2轮廓90三角形，原row射线含AVX512/AVX2-FMA/scalar边界及尾段浮点运算；LOS原Actor列表与独立safe FIFO、raw非Spell残留、冻结blocker，源5码SpatialIndex SDF；限定直接补集导航修复旧65%采样丢失，源场内分类/真实solver暴露逃影区，非新增位移；457相关模型18专项及补充线段余量，同DLL2263行首PASS（2254测试+9汇总）/326入口/12实际专项，全部exit0；60槽免疫/原Actor动态NPC伤害钟/Primary单体默认完成/owner/逆Seek/回放隔离；实机待验，见NativeAllianceTrash.spec.md'
    if module == 'A24Ozma' and source == 'BossMod/Modules/Heavensward/Alliance/A24Ozma/A24Ozma.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Ozma.cs", '奥兹玛六实际组件；三场地真实BuildArena/Handle导出多轮廓和三角形，relative精确索引；24槽共享场地历史、当前Primary同ID重绑、Destroyed AND Party0方形/CFC168自定义完成；真实60槽输入/冷热Pet/旧Party顺序，Bomb槽59死亡两查询与AI先采集，事件重绘不额外消费；Holy独立KB线/伤害与原Actor动态NPC钟，无KB导航；391相关模型/16专项，同DLL2250行首PASS（2241测试）/325独立入口/10奥兹玛实际专项，全部exit0；solver/三角形孔洞/双视图休眠/开关/逆Seek/同T556双owner/回放隔离；实机待验，见NativeAllianceTrash.spec.md'
    if module == 'A11Cetus' and source == 'BossMod/Modules/Heavensward/Alliance/A11Cetus/A11Cetus.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Cetus.cs", '联盟击退变体试点/A11Cetus，三模块29实际激活组件；T/CFC/NameID和27唯一AID extra核表；普通WatchedAction+casterID Finish删首、Effect仅计数、逐条位移不排序不去重无TTL；三免疫类60真实槽/严格过期/旧Party提交顺序/冷热Pet；精确圆墙ray/hitbox clamp与pull乘加；源无KB导航不扩执行，同AID独立AOE保留；55最终模型专项，生产0错4既有警告；同DLL2239行首PASS（2230测试+9汇总）/324独立入口/38本批实际专项，全部exit0；真实solver/双视图/开关/逆Seek/owner/回放禁执行，源SHA和DLL证据见NativeAllianceTrash.spec.md；实机待验'
    if module == 'A14Echidna' and source == 'BossMod/Modules/Heavensward/Alliance/A14Echidna/A14Echidna.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Echidna.cs", '联盟击退变体试点/A14Echidna，三模块29实际激活组件；T/CFC/NameID和27唯一AID extra核表；普通WatchedAction+casterID Finish删首、Effect仅计数、逐条位移不排序不去重无TTL；三免疫类60真实槽/严格过期/旧Party提交顺序/冷热Pet；精确圆墙ray/hitbox clamp与pull乘加；源无KB导航不扩执行，同AID独立AOE保留；55最终模型专项，生产0错4既有警告；同DLL2239行首PASS（2230测试+9汇总）/324独立入口/38本批实际专项，全部exit0；真实solver/双视图/开关/逆Seek/owner/回放禁执行，源SHA和DLL证据见NativeAllianceTrash.spec.md；实机待验'
    if module == 'A25Calofisteri' and source == 'BossMod/Modules/Heavensward/Alliance/A25Calofisteri/A25Calofisteri.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Calofisteri.cs", '联盟击退变体试点/A25Calofisteri，三模块29实际激活组件；T/CFC/NameID和27唯一AID extra核表；普通WatchedAction+casterID Finish删首、Effect仅计数、逐条位移不排序不去重无TTL；三免疫类60真实槽/严格过期/旧Party提交顺序/冷热Pet；精确圆墙ray/hitbox clamp与pull乘加；源无KB导航不扩执行，同AID独立AOE保留；55最终模型专项，生产0错4既有警告；同DLL2239行首PASS（2230测试+9汇总）/324独立入口/38本批实际专项，全部exit0；真实solver/双视图/开关/逆Seek/owner/回放禁执行，源SHA和DLL证据见NativeAllianceTrash.spec.md；实机待验'
    if module == 'A13Cuchulainn' and source == 'BossMod/Modules/Heavensward/Alliance/A13Cuchulainn/A13Cuchulainn.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Cuchulainn.cs", '七模块标准组件试点/A13Cuchulainn，50实际激活组件共享已审定配置，T/CFC/NameID与AID extra核表；普通WatchedAction Finish/原引用代际/真实状态槽/动态raw NPC钟/隐藏晋升源差分；Forgall/Headstone真实并差集及固定内缩，relative行hull/EPS/FMA精确输出；ownStack补集复用精确几何修正旧采样丢失，非own保持既有Goal适配；873相关模型含81专项，生产0错4既有警告，同DLL2198行首PASS（2189测试+9汇总）/321独立入口/68本批实际专项，exit0；真实solver/双视图/双owner/开关/逆Seek/回放禁执行；源、DLL哈希及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == 'A22Forgall' and source == 'BossMod/Modules/Heavensward/Alliance/A22Forgall/A22Forgall.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Forgall.cs", '七模块标准组件试点/A22Forgall，50实际激活组件共享已审定配置，T/CFC/NameID与AID extra核表；普通WatchedAction Finish/原引用代际/真实状态槽/动态raw NPC钟/隐藏晋升源差分；Forgall/Headstone真实并差集及固定内缩，relative行hull/EPS/FMA精确输出；ownStack补集复用精确几何修正旧采样丢失，非own保持既有Goal适配；873相关模型含81专项，生产0错4既有警告，同DLL2198行首PASS（2189测试+9汇总）/321独立入口/68本批实际专项，exit0；真实solver/双视图/双owner/开关/逆Seek/回放禁执行；源、DLL哈希及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == 'A23Headstone' and source == 'BossMod/Modules/Heavensward/Alliance/A23Headstone/A23Headstone.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Headstone.cs", '七模块标准组件试点/A23Headstone，50实际激活组件共享已审定配置，T/CFC/NameID与AID extra核表；普通WatchedAction Finish/原引用代际/真实状态槽/动态raw NPC钟/隐藏晋升源差分；Forgall/Headstone真实并差集及固定内缩，relative行hull/EPS/FMA精确输出；ownStack补集复用精确几何修正旧采样丢失，非own保持既有Goal适配；873相关模型含81专项，生产0错4既有警告，同DLL2198行首PASS（2189测试+9汇总）/321独立入口/68本批实际专项，exit0；真实solver/双视图/双owner/开关/逆Seek/回放禁执行；源、DLL哈希及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == 'A32FerdiadHollow' and source == 'BossMod/Modules/Heavensward/Alliance/A32FerdiadHollow/A32FerdiadHollow.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/FerdiadHollow.cs", '七模块标准组件试点/A32FerdiadHollow，50实际激活组件共享已审定配置，T/CFC/NameID与AID extra核表；普通WatchedAction Finish/原引用代际/真实状态槽/动态raw NPC钟/隐藏晋升源差分；Forgall/Headstone真实并差集及固定内缩，relative行hull/EPS/FMA精确输出；ownStack补集复用精确几何修正旧采样丢失，非own保持既有Goal适配；873相关模型含81专项，生产0错4既有警告，同DLL2198行首PASS（2189测试+9汇总）/321独立入口/68本批实际专项，exit0；真实solver/双视图/双owner/开关/逆Seek/回放禁执行；源、DLL哈希及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == 'A33ProtoUltima' and source == 'BossMod/Modules/Heavensward/Alliance/A33ProtoUltima/A33ProtoUltima.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/ProtoUltima.cs", '七模块标准组件试点/A33ProtoUltima，50实际激活组件共享已审定配置，T/CFC/NameID与AID extra核表；普通WatchedAction Finish/原引用代际/真实状态槽/动态raw NPC钟/隐藏晋升源差分；Forgall/Headstone真实并差集及固定内缩，relative行hull/EPS/FMA精确输出；ownStack补集复用精确几何修正旧采样丢失，非own保持既有Goal适配；873相关模型含81专项，生产0错4既有警告，同DLL2198行首PASS（2189测试+9汇总）/321独立入口/68本批实际专项，exit0；真实solver/双视图/双owner/开关/逆Seek/回放禁执行；源、DLL哈希及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == 'A35Diabolos' and source == 'BossMod/Modules/Heavensward/Alliance/A35Diabolos/A35Diabolos.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/Diabolos.cs", '七模块标准组件试点/A35Diabolos，50实际激活组件共享已审定配置，T/CFC/NameID与AID extra核表；普通WatchedAction Finish/原引用代际/真实状态槽/动态raw NPC钟/隐藏晋升源差分；Forgall/Headstone真实并差集及固定内缩，relative行hull/EPS/FMA精确输出；ownStack补集复用精确几何修正旧采样丢失，非own保持既有Goal适配；873相关模型含81专项，生产0错4既有警告，同DLL2198行首PASS（2189测试+9汇总）/321独立入口/68本批实际专项，exit0；真实solver/双视图/双owner/开关/逆Seek/回放禁执行；源、DLL哈希及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == 'A30Trash' and source == 'BossMod/Modules/Shadowbringers/Alliance/A30Trash/A30Trash.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/ParadigmTrash.cs", '七模块标准组件试点/A30Trash，50实际激活组件共享已审定配置，T/CFC/NameID与AID extra核表；普通WatchedAction Finish/原引用代际/真实状态槽/动态raw NPC钟/隐藏晋升源差分；Forgall/Headstone真实并差集及固定内缩，relative行hull/EPS/FMA精确输出；ownStack补集复用精确几何修正旧采样丢失，非own保持既有Goal适配；873相关模型含81专项，生产0错4既有警告，同DLL2198行首PASS（2189测试+9汇总）/321独立入口/68本批实际专项，exit0；真实solver/双视图/双owner/开关/逆Seek/回放禁执行；源、DLL哈希及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == "A20LightArtilleryUnit" and source == 'BossMod/Modules/Shadowbringers/Alliance/A20Trash/A20LightArtilleryUnit.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/PuppetsBunkerLightArtillery.cs", '轻型陆战装置七实际组件，T917/CFC736/NameID与AID核表；Fire原引用缓存顺序/EventState7临时障碍，Homing原source/target、死亡/代际/首钟、own边缘矩形、Effect仅计数，普通WatchedAction Finish；自毁恰好3与同批4次、Dead/HP0/Destroyed差分；792相关模型含15专项，生产0错4既有警告，同DLL2123行首PASS（2114测试+9汇总）/314独立入口/104联盟专项含10本模块，exit0；CircleBait提取后美德与全目录实际消费者覆盖，双视图/solver/双owner/开关/逆Seek/回放禁执行，SHA与失败历史见NativeAllianceTrash.spec.md；实机待验'
    if module == "A20HeavyArtilleryUnit" and source == 'BossMod/Modules/Shadowbringers/Alliance/A20Trash/A20HeavyArtilleryUnit.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/PuppetsBunkerHeavyArtillery.cs", '重型陆战装置三实际组件，T917/CFC736/NameID及AID extra核表；三段精确场地、Map只换Bounds保原Center、pending原Actor构造冻结/距离重构/已加载同ID重绑/队列换代、Energy原引用/冷热/双union时钟无TTL、Laser严格连续1秒窗口/98-100排序/任意Finish；777相关模型含16本模块专项，生产0错4既有警告，同DLL2112行首PASS（2103测试加9汇总）/313入口独立编译/94联盟专项，全部exit0；真实solver捕获默认立即钟下溢并在输出适配修复，双视图/开关/owner/逆Seek/回放禁执行；SHA及失败历史见NativeAllianceTrash.spec.md，实机待验'
    if module == "A10RhalgrEmissary" and source == 'BossMod/Modules/Endwalker/Alliance/A10RhalgrEmissary/A10RhalgrEmissary.cs':
        return "mp_native_offline_verified", "Presets/Alliance/Entries/AglaiaRhalgrEmissary.cs", '拉尔戈神使六组件与32状态；T1054/CFC866/NameID及AID extra核表、真实凹场；Map双锥16.1d追加/真实Effect、Boltloop首匹配/缓存/冷Reset、Strike原引用/Finish保留/Effect源ID、Blue纯Counter/组件重排及完整正常事件链无overdue均有真实Feed差分；761相关模型含12本模块专项、生产0错4既有警告、同DLL2102行首PASS（2093测试加9汇总）/312入口独立编译/85联盟专项，全部exit0；实际solver/双视图/双owner/逆Seek/回放禁执行，失败历史和SHA见NativeAllianceTrash.spec.md，实机待验'
    if module == "A10Lions" and source == 'BossMod/Modules/Endwalker/Alliance/A10Lions/A10Lions.cs':
        return "mp_native_offline_verified", 'Presets/Alliance/Entries/AglaiaLions.cs', '双狮T1054/CFC866/NameID及AID核表、真实凹场地；三个实际组件、原母狮惰性引用与完成先于缓存、Slash全局首Finish和Roar按ID隐藏首匹配、非稳定排序全列表逐项、永久600状态与raw/default伤害均有源差分；749相关模型含80联盟专项、生产0错4既有警告、同DLL2092全目录行首PASS（2083测试加9汇总）/311入口独立编译及76联盟专项，全部exit0；实际solver/开关/逆Seek/owner/回放禁执行，源SHA与证据见NativeAllianceTrash.spec.md，实机待验'
    sandoria = ALLIANCE_SANDORIA_VERIFIED.get(row["module"])
    if sandoria and source == sandoria[0]:
        return "mp_native_offline_verified", sandoria[1], '桑多利亚三项杂兵；T1304/CFC1058、NameID及AID extra核表；真实多孔场地、原Actor/pending、普通与Grouped Finish/四技能98-100排序、Flood唯一覆盖/跨source Finish/无TTL、15码pull免疫与首source R23导航、原caster当前raw非Spell/default伤害及双caster判定钟排序均有真实Feed差分；734相关模型含65联盟专项、生产0错4既有警告、同DLL2067全目录行首PASS及310入口独立编译/61联盟专项，全部exit0；实际solver/开关/逆Seek/owner/回放禁执行，失败历史与源SHA见NativeAllianceTrash.spec.md，实机待验'
    alliance = ALLIANCE_TRASH_VERIFIED.get(row["module"])
    if alliance and source == alliance[0]:
        return "mp_native_offline_verified", alliance[1], "七项联盟杂兵精确ownership；36唯一源AID/extra与T1248/CFC1015及T1178/CFC962核表；真实多轮廓孔洞场地、阶段完成/原Actor代际/同OID pending、普通与Grouped Finish、跨source FIFO、真实免疫槽与pull导航、raw非Spell动态NPC钟均有源差分；716相关模型含47专项、生产0错4既有警告、同DLL2045全目录行首PASS及307入口独立编译/42联盟专项，全部exit0；真实solver/开关/逆Seek/双owner双向释放/回放禁执行；失败历史及SHA见NativeAllianceTrash.spec.md，实机待验"
    if module == "BA4ProtoOzma" and source.endswith(
        "/Modules/Stormblood/Foray/BaldesionArsenal/BA4ProtoOzma/BA4ProtoOzma.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BaldesionProtoOzma.cs", "十三常驻规则；CFC639/T827、BNpcName7981奥兹玛原型与Primary0x25E8核表；Clipper三爪平台与环道精确场、TransitionAttacks、AutoAttacksCube/Pyramid/Star(含首tick顺序)、BlackHole(过滤Z==44)、Tornado(Raidwide预测)、ShootingStar与Holy(spell.Location)击退导航、MeteorStack(5.1f)/MeteorBait(8.9f)/MeteorImpact、Ozmaspheres(坦克Rect vs DPS Capsule)及AccelerationBomb(SID1072仅文本/Pyretic诊断)；ForayTowersFinal(3/3)与ForkedBloodP1(4/4)、build(task-24030)0错14警、实际DLL replay与538入口scripts-only通过，全目录0次，实机待验"
    if module == "BA3AbsoluteVirtue" and source.endswith(
        "/Modules/Stormblood/Foray/BaldesionArsenal/BA3AbsoluteVirtue/BA3AbsoluteVirtue.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BaldesionVirtue.cs", "十常驻及两个动态Counter；CFC639/T827、BNpcName7976绝对的美德与全部源AID/extra核表；真实resolved场地、原Actor代际与60状态槽、Wind原target/raw钟/首死caster预测、Aurora跨source Bright FIFO与Dark保留、Rays主Boss状态/任意对应Finish全清、Explosion所有tether及default空尾、两独立塔Created/raw位置/原target集合/精确EAnim/无TTL与92状态精确Counter均有真实Feed差分；669相关模型含21专项、生产0错4既有警告、同DLL2005全目录行首PASS(1996测试及9汇总)/300入口及17AV专项，全部exit0；实际solver/开关/非Party/逆Seek/莱丁同T827活跃双owner双向释放/回放禁执行；塔补集修复采样丢失及重叠假边界，源null/default异常显式适配及源SHA/失败历史见NativeBaldesionArsenal.spec.md，实机待验"
    if module == "BA2Raiden" and source.endswith(
        "/Modules/Stormblood/Foray/BaldesionArsenal/BA2Raiden/BA2Raiden.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BaldesionRaiden.cs", "十六实际组件；CFC639/T827与BNpcName7973莱丁、全部源AID/extra核表；真实双resolved场地缩Bounds保旧Center、P1不按HP0结束和Keep四原组件、P2逐组件冷Created/Spell/tether回补；Icon原引用重复/Created清空/Effect按ID删首回退与伤害mask按ID、Cloud按Loc选8/6/4而raw caster匹配首line及完整内部缓存、Chains旧Party槽原partner和Assigned锁存、Silent真实Effect计数/111状态早条件/有序Reset及Stop/永久尾均有真实Feed差分；648相关模型含23专项、生产0错4既有警告、同DLL355相关PASS和20莱丁专项、1987全目录行首PASS(1978测试及9汇总)/299入口，全部exit0；真实solver/非Party/开关/逆Seek/活跃链线owner双向释放/回放禁执行，无新增源Module选敌执行；源SHA和失败历史见NativeBaldesionArsenal.spec.md，实机待验"
    if module == "BA1Owain" and source.endswith(
        "/Modules/Stormblood/Foray/BaldesionArsenal/BA1Owain/BA1Owain.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BaldesionOwain.cs", "十常驻加临时LegendaryImbas；CFC639/T827、BNpcName7970与实际AID/extra核表、真实减形场地；真实60槽元素枪先于boss FIFO/跨来源Effect不随Finish清、Spirit原Icon重复/死亡Destroyed最近等距首项与前景改目标及旧AI新显示缓存、冷热tether ID与null目标原引用代际、default钟反向眼10000范围和raw cleave文本/量化显示导航、临时Imbas冷补重建/原始dead Spread条件/完整457状态永久尾均有真实Feed差分；625相关模型含20专项、生产0错4既有警告、同DLL125相关PASS及13欧文专项、1966全目录行首PASS(1957测试及9汇总)/298入口，全部exit0；真实solver/双视图睡眠/非Party/开关/逆Seek/owner/回放禁执行，Art Owain Ceto同T827活跃三owner双向释放；源SHA和失败历史见NativeBaldesionArsenal.spec.md，实机待验"
    if module == "BA1Art" and source.endswith(
        "/Modules/Stormblood/Foray/BaldesionArsenal/BA1Art/BA1Art.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BaldesionArt.cs", "十实际组件；CFC639/T827、BNpcName7968与17唯一AID/extra核表，真实减形场地；幻枪原列表五项sticky风险与跨来源Effect FIFO、Geas双Cross仅Defilers Start清、Stay2双Hint/双视图休眠/Framework诊断寿命、追踪原Actor及旧PartyMask/严格最近/三路Effect落点/首发与续发五击/独立Update重置、完整333状态raw Cast/条件早转overdue/永久尾均有真实Feed源差分；605相关模型含19专项、生产0错4既有警告、同DLL16专项加3公共与1952全目录行首PASS(1943测试及9汇总)/297入口全部exit0；真实solver/非Party/开关/逆Seek/owner/回放禁执行，Hydatos同T827精确OID共存；源SHA与失败历史见NativeBaldesionArsenal.spec.md，实机待验"
    if module == "CLL4Dawon" and source.endswith(
        "/Modules/Shadowbringers/Foray/CastrumLacusLitore/CLL4Dawon/CLL3Dawon.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "二十一实际组件；CFC735/T920、BNpcName9452与45唯一AID/extra核表；双场绘图副作用旧Navigation/Damage/Facing新显示gate/双墙独立预告、Hammer整组sticky风险与watched Finish、Plumes原Actor懒列表/源double三角ULP/追加和两Finish、Obey跨source Effect FIFO、Blood原caster位置7击/缓存与Pulse首位置stage计数、20847真实60槽免疫/直接Goal、凝视10000和Normalize伤害排序均有真实源对照；586相关模型含41专项、生产0错4既有警告、同DLL288相关/35专项加3公共/1935全目录行首PASS(1926测试及9汇总)/296入口，全部exit0；solver/双视图睡眠/非Party/非空Facing禁用缓存/逆Seek/owner/回放禁执行；失败及源SHA见NativeBozjaSouth.spec.md，实机待验"
    if module == "CLL3Adrammelech" and source.endswith(
        "/Modules/Shadowbringers/Foray/CastrumLacusLitore/CLL3Adrammelech/CLL3Adrammelech.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "十四实际组件；CFC735/T920、BNpcName9442与43唯一AID核表；持久Holy环与两真实中心/双水独立直接Goal及60槽严格免疫/冰火独立槽真实Player读条与前帧高度/绘图双查询睡眠不消费和Framework诊断寿命/Stone跨caster首位置匹配缓存/Warped第99排序1秒风险/Twister四钟障碍；545相关模型含26专项、生产0错4既有警告、同DLL237相关与23专项加3公共、1900全目录行首PASS/296入口，全部exit0；真实solver/开关/逆Seek/owner/回放禁执行，源SHA和失败证据见NativeBozjaSouth.spec.md，实机待验"
    if module == "CLL1Brionac4thLegionHelldiver" and source.endswith(
        "/Modules/Shadowbringers/Foray/CastrumLacusLitore/CLL1Brionac4thLegionHelldiver/CLL1Brionac4thLegionHelldiver.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "十五实际组件；CFC735/T920、BNpcName9436与46枚举AID核表；构造双场绘制副作用旧导航新显示/缓存owner失效、原HellDiver与SkyArmor完成/HP0保留、七次空间Effect/Orb历史/磁力八槽冷零Target与直接Goal/WildFIFO/红外原分边重复60槽；519相关模型含21专项、生产0错4既有警告、同DLL185相关/17专项加3公共、1877全目录行首PASS(1868测试及9汇总)/296入口，全部exit0；真实solver/开关/逆Seek/owner/回放禁执行；原优先级仅诊断、密补集真实Host采样边界及SHA见NativeBozjaSouth.spec.md，实机待验"
    if module == "PyromancerSupreme" and source.endswith(
        "/Modules/Shadowbringers/Foray/Skirmish/PyromancerSupreme.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "七实际组件；T920/CFC735、FATE1616最强的火焰法师与源AID核表；每个Pending独立构造ThermalShock R20原点原钟/无导航，原历史晋升及phase局部停用，六标准组件八动作/任意Finish99项排序；HP0保留与不可选退场/同帧重绑、wipe仅卸载Loaded保Pending且冻结场地、Destroyed远距释放；498相关模型、生产0错4既有警告、同DLL168相关/12专项加3公共、1860全目录行首PASS(1851测试及9汇总)/296入口，全部exit0；真实solver/计划选敌/开关/逆Seek/owner/回放禁执行，真实旧Zone桥与预战显示互补门控；旧ReplayFeedAdapter丢FateId/IsSpell的oracle边界与SHA见NativeBozjaSouth.spec.md，实机待验"
    if module in {"ConflictingWithTheFirstLaw", "HeavyBootsOfLead"} and source.endswith(
        f"/Modules/Shadowbringers/Foray/Skirmish/{module}.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "两遭遇战十六实际组件；T920/CFC735与FATE1605/1612名称及全部源AID extra核表；确定性指纹manifest生成、R30默认/FATE缓存逐轴阈值/创建代FateID，真实Party0门控与旧Party Created、同帧reset重建正序尾部/Selected；原目标分摊FIFO/异钟/换代/少于二人导航，普通watched Finish与Effect保留；483相关模型、生产0错4既有警告、同DLL156相关及22专项、1848全目录行首PASS(1839测试及9汇总)/296入口，全部exit0；实际solver/选敌/开关/逆Seek/owner/回放禁执行；源oracle显式补FATE输入，旧桥缺字段未改，SHA及适配见NativeBozjaSouth.spec.md，实机待验"
    if module == "CLL2AlbeleoTheMaleficent" and source.endswith(
        "/Modules/Shadowbringers/Foray/CastrumLacusLitore/CLL2AlbeleoTheMaleficient/CLL2AlbeleoTheMaleficient.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "六实际组件；CFC735/T920与BNpcName9433/全源AID extra核表；四标准AOE、有限35凝视及打断原引用/固定hint，HP恰1冷/热退场与HP0存活保留，不规则世界多边形及全部转角ULP；457相关及最终13定向真实源差分、生产0错4既有警告、同DLL271相关/10专项加3公共、1826全目录行首PASS/296入口独立编译，全部exit0；真实solver/计划选敌/濒死回退/开关/Seek/owner/回放禁执行；Actor marker未消费、Ray原始边界与旧桥浮点舍入差异及SHA见NativeBozjaSouth.spec.md，实机待验"
    if module in {"CE14VigilForLost", "CE21FinalFurlong"} and source.endswith(
        f"/Modules/Shadowbringers/Foray/CriticalEngagement/{module}.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "两CE十四实际组件；CFC735/T920及16动作extra本机核表；开放世界原Actor塔、NPC动态钟、原目标分摊、手缓存/连线及首手提示；99项源排序/隐藏Risky晋升/跨CE超距Pending新序号；真实组件与管理器差分24相关模型、生产0错4既有警告、同DLL24专项及无筛选1441PASS场景行/0FAIL、293入口独立编译，全部exit0；显式owner预览顺序兼容既有消费者，实际solver脱险及入分摊无fallback，Seek/owner/回放禁执行；SHA256、旧桥raw/转换边界和全局阶段结构限制见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE12BayingOfHounds" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE12BayingOfHounds.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "八实际组件/十三动作extra核零；R24.5/pull25真实Manager；两跳单项覆盖及Finish+3.7镜像、三段地震全局FIFO、纯CastHint、NPC动态钟；真实组件差分33相关及最终9定向模型，生产0错4既有警告，同DLL35专项/1452全目录PASS场景行与293入口独立编译，全部exit0；冷枚举双顺序、空历史、零长raw/绘图拒绝/真实导航转换、真实solver脱险、Seek/owner/回放隔离已验；指纹及失败历史见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE13KillItWithFire" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE13KillItWithFire.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "七实际组件/七动作extra核零；真实60槽旧Party冷热Pet与双色历史bit、首次输出惰性敌人缓存、移动胶囊平方Check/raw投影Distance/四钟及独立障碍；源Normalize顺序、min8提示和两人buddy真实转换、NPC动态伤害钟；41相关模型、生产0错4既有警告、同DLL42专项及1459全目录PASS场景行/0FAIL、293入口独立编译，全部exit0；Seek/owner/回放隔离已验；MaxValue绝对钟适配、稳定句柄与旧桥索引键差别及最终SHA256见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE11ShadowOfDeathHand" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE11ShadowOfDeathHand.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "十一实际组件；31源AID及extra核零；墙Created逐Actor冷顺序与当前量化中心、Wind锁点锁向/三类免疫旧Party真实60槽/四真实Effect清理，72方向实际导航转换及线逐字段；中断原目标仅诊断、胶囊四钟障碍、min8及动态伤害钟；49相关模型、生产0错4既有警告、同DLL57专项及1474全目录行首PASS场景/0FAIL、293入口独立编译，全部exit0；Seek/owner/回放隔离，SHA256及失败历史见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE24PatriotGames" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE24PatriotGames.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "七实际组件；T920/CFC735-DynamicEvent10及全AID extra本机核表；方形场地与pull、普通watched Finish、两原caster动态单体、每塔R4/R8/前8含死Forbidden与64存活人数/默认钟；真实Feed冷热连线/同值真实包/零目标/原Actor顺序及帧快照-按序事件-Update，四位置半充能/Effect仅清AOE/首塔条件导航；59相关模型、生产0错4既有警告、同DLL67专项与1484全目录行首PASS/0FAIL、293入口独立编译，全部exit0；实际转换/Seek/owner/回放禁执行，SHA256与失败见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE31MetalFoxChaos" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE31MetalFoxChaos.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "五实际组件；T920/CFC735-DynamicEvent13及全AID extra本机核表；29.5正方形/pull30、原caster动态raidwide、普通watched Finish；Bit惰性原Actor缓存/三模式严格gate/默认色仍Risky/任意NPC Effect恰14重置及全禁区RefSort；Rush原source/target、Update长度动态方向/首ID Finish/Effect保留/同ID新代显示按ID导航按引用/聚合mask与首原钟；67相关模型、生产0错4既有警告、同DLL74专项及1491全目录行首PASS/0FAIL、293入口独立编译，全部exit0；180度实际采样/NaN空转换、真实solver/跨组件绘制顺序/Seek/owner/回放禁执行，SHA256与失败见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE34TrampledUnderHoof" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE34TrampledUnderHoof.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "七实际组件；T920/CFC735-DynamicEvent11及全AID extra本机核表；Finish原NPC钟缩场环/墙Created量化冷顺序、BullHorn原target槽钟/跨source MainTarget首项消费、Glimmer锁点无限队列/逐轴首项十计数、R8分摊R4 buddy、凝视翻转全眼与任意Finish全清；Party0高度等级归一化选敌、精确32边形及全禁区RefSort；92相关模型、生产0错4既有警告、同DLL99专项及1507全目录行首PASS/0FAIL、293入口独立编译，全部exit0；面向与选敌为MP原生消费适配，回放仅规划/Seek/owner清理，SHA256及失败见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE33WhereStrodeTheBehemoth" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE33WhereStrodeTheBehemoth.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "六实际组件；T920/CFC735-DynamicEvent15及全部源AID extra本机核表；LoS原caster当前剩余最小/FIFO安全区/原corpse锁点与实际hitbox/精确Clipper及SIMD-FMA-行X范围；Juice真实nullable包点/重复包/惰性原Actor/一次Update一项，固定延迟Raidwide、原引用Horn/真实Effect及corpse首圈全矩形Finish预告；105相关模型、生产0错4既有警告、同DLL88专项和1514全目录行首PASS/0FAIL、293入口独立编译，全部exit0；实际Feed/solver/双视图/空预览拒绝/Seek/owner/回放隔离，原始距离幅值与仅消费符号采样边界、SHA256及失败见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE23FiresOfWar" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE23FiresOfWar.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "八实际组件；T920/CFC735-DynamicEvent9及全部源AID extra本机核表；NPC60槽原引用分摊/原Effect、R4开放塔、动态NPC钟、Concentric独立原始与发布缓存、R24、九圆锁Mater和重复最远部分绘制、TimedEnrage、常驻动态Cleave；特殊Trash与cached原Mater完成、每Framework生命周期/AI与切视角单次消费、源索引异常整导航撤销和恢复、弱goal不扩移动；123相关模型、生产0错4既有警告、同DLL97专项和1523全目录行首PASS/0FAIL、293入口独立编译，全部exit0，真实Feed/solver/双视图/Seek/owner/回放隔离，SHA256及失败见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE51ThereWouldBeBlood" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE51ThereWouldBeBlood.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十实际组件；T975/CFC778-DynamicEvent24及全部源AID extra本机核表；七标准AOE锁点锁向/原始watched Finish与RefSort导航，原caster动态单体/全屏诊断和全局提示，普通CastGaze按ID删首且无CE34选敌；独立区域/GUID/机制设置与精确ownership，源完整Feed冷激活/无scan下一Framework/Finish，135相关模型、生产0错4既有警告、同DLL南方和札杜诺109专项/1536全目录行首PASS/0FAIL、294入口独立编译，全部exit0；真实solver/Seek/owner/回放禁执行，面向联合求解适配与失败及SHA256见NativeZadnor.spec.md，实机待验"
    if module == "CE63WornToShadow" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE63WornToShadow.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "五实际组件；T975/CFC778-DE28及16源AID extra本机核表；Stormcall真实60状态槽、恰3 RefSort/前2/按ID首项修正与Finish、零方向与倒数乘法ULP边界，Foreshadowing原Actor引用/触发回调NPC钟+11.1f/四记录重复初始化/恰5隐藏/不同Finish清状态，三标准组件复用；独立审查、真实Feed冷顺序异钟与5→4→9和代际、150相关模型、生产0错4既有警告、同DLL119联合专项/1546全目录PASS行含1537测试行与9汇总行/294独立入口，全部exit0；真实solver R20多边形脱险/Seek/owner/回放隔离，失败与SHA256见NativeZadnor.spec.md，实机待验"
    if module == "CE52TimeToBurn" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE52TimeToBurn.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "四实际组件；T975/CFC778-DE26及13源AID extra核表；三组互斥含空Bomb/独立safe背景/原Bomb1缓存/Effect FIFO，Clock原位置/恰9 ListSort/隐藏两项/按caster轴1删首，真实动画与快照独立队列/冷丢失，OnlyLoadIfTargetable pending、空FIFO保历史撤整个Region输出恢复，原生Ray保持源精确边界并记录旧桥舍入差；160相关模型、生产0错4既有警告、同DLL130联合专项/1557全目录PASS行含1548测试与9汇总/294独立入口，全部exit0；真实solver/Seek/owner/回放禁执行；失败与SHA256见NativeZadnor.spec.md，实机待验"
    if module == "CE41WithDiremiteAndMain" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE41WithDiremiteAndMain.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十实际组件；T975/CFC778-DE21与21源AID extra核表；两独立LoS原引用/冻结R60 polygon/活typed晶体/错Finish FIFO、Earth按阶段轴1匹配与Update缓存、Shardstrike原target/raw首钟/单Union先Normalize后展开、Hailfire原source-target图标ListSort/Effect FIFO/死亡与代际及绘图ID导航引用；独立审查后乱序Party反例先失败再局部修槽顺序，真实DrawConvert证明Actor marker未消费不扩展；175相关模型、生产0错4既有警告、同DLL143联合专项/1570全目录PASS行含1561测试与9汇总/294独立入口，全部exit0；真实Feed十组件冷激活/图标、真实solver/Seek/owner/回放隔离；证据与SHA256见NativeZadnor.spec.md，实机待验"
    if module == "CE44FamiliarFace" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE44FamiliarFace.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "九实际组件；T975/CFC778-DE29和22源AID extra本机核表；标准AOE/99项分组、冻结原target槽钟的延迟单体、.8f提升double全屏、普通分散R6/R7；塔Loc去重/Actor洞/首项Finish与布尔模型洞、MiniArena固定中心和Bounds重心分离、旧Nav最多顶点外环及Draw孔洞未消费；地火原位置包方向/真实TargetPos逐轴首匹配/Update缓存future与current、Created锤队列前2全Risky；独立审查修归一化禁区与合并伤害顺序、CE34/41重复槽反例及实时每Framework采样接线；192相关模型、生产0错4既有警告、同DLL155联合专项/1582全目录PASS行含1573测试与9汇总/294独立入口，全部exit0；真实Feed九组件、实际solver/精确ownership/Seek/owner/回放隔离；证据与SHA256见NativeZadnor.spec.md，实机待验"
    if module == "CE62LooksToDieFor" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE62LooksToDieFor.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十一实际组件；T975/CFC778-DE30及24源AID extra本机核表、两个真实空名；Lightning重复原点首项原位替换donut/真实TargetPos与caster位置分别消费，Cloud步长5四爆最多2双Effect均取原caster/真实Update发布缓存；Burn完整ModelState三字段热回调仅排Pet、冷激活不补历史、严格头钟连续前缀/全局Effect FIFO空抛保整批/缺source成功恢复；标准射线半圆分组、三全屏/单体动态原NPC钟、普通分散和纯CastHint；203相关模型、生产0错4既有警告、同DLL170联合专项/1597全目录PASS行含1588测试与9汇总/294独立入口，全部exit0；真实Feed十一组件、实际solver/ownership/Seek/owner/回放隔离；独立核验修preScan正式快照先于冷激活和整批错误恢复，CE52手工JSON坐标保真补验；证据与SHA见NativeZadnor.spec.md，实机待验"
    if module == "CE53HereComesTheCavalry" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE53HereComesTheCavalry.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十四实际组件；T975/CFC778-DE22与24源AID本机核表；未选中主怪仍pull、Charge原位置再量化、两击退仅线、FireShot三列表；RawSteel旧Party/Created-Dead原引用两侧、真实Op先Untether再Tether/重复callback、原目标5秒缓存/非TTL、跨source MainTarget首消费/动态几何和合并mask原头钟；Framework统一提交世界与全局出生序/采样source gate，真实Feed多preScan异钟/晚创建target/同帧Party/跨CE选择；221相关模型、生产0错4既有警告、同DLL186联合专项/1613全目录PASS行含1604测试与9汇总/294独立入口，全部exit0；solver、ownership、Seek/owner/回放隔离；分摊buddy反向有限采样丢弃与他人R8目标分验，证据及SHA见NativeZadnor.spec.md；实机待验"
    if module == "CE54NeverCryWolf" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE54NeverCryWolf.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十一实际组件；T975/CFC778-DE25与28源AID本机核表；LunarCry私有原Actor柱/冷逐Actor Created-Start/最小Remaining/FIFO安全区，Bracing真实免疫槽/成功移动max1与全部caster AI分流；六旋转序列共同末点钟/每序列future-current缓存/普通Finish首位置角匹配，Thermal Created锁点及snapshot Finish空FIFO失败保旧cast/Destroyed-untether副作用和跨CE逐Actor Finish屏障；239相关模型及最终两种Loaded顺序2定向，生产全量0错4既有警告且增量exit0同hash，同DLL197联合专项/1624全目录PASS行含1615测试与9汇总/294独立入口，全部测试exit0；solver、精确ownership、owner/Seek/回放无执行；证据、适配边界与SHA见NativeZadnor.spec.md，实机待验"
    if module == "DRN1TrinitySeeker" and source.endswith(
        "/Modules/Shadowbringers/Foray/DelubrumReginaeNormal/DRN1TrinitySeeker/DRN1.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/DelubrumNormal.cs", "十三实际组件；T936/CFC760-NameID9834及44唯一AID客户端核表；真实场地/Blade多环导出与Map低高字、普通watched Finish、Mercy隐藏晋升及真实60槽/冷Pet/raw Primary朝向、两图标独立FIFO/原引用、Chains冷热旧Party、动态线分摊文字/AI分流与斜角精确Check、Moon锁点/实际Effect均有源对照；293相关模型、生产0错4既有警告、同DLL240联合专项/1669全目录PASS行含1660测试加9汇总/296独立入口，全部exit0；真实solver、ownership、Seek/owner/回放禁执行已验；Blade仅承诺符号及旧桥采样消费，不宣称正距离幅值等价；证据与SHA见NativeDelubrum.spec.md，实机待验"
    if module == "DAL1Sartauvoir" and source.endswith(
        "/Modules/Shadowbringers/Foray/TheDalriada/DAL1Sartauvoir/DAL1Sartauvoir.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十三实际组件；T975/CFC778及NameID9384本机核表，全40唯一AID存在且extra0；标准锁点AOE/普通与Grouped Finish、TimeEruption四阈值RefSort与隐藏二晋升、Created塔R4/current+8.7/冷延迟与热Player过滤/首caster空间Effect/原Actor惰性资格缓存、min8分摊及分散原target代际；364相关及最终13定向源差分，生产0错4既有警告，同DLL312联合专项/1732全目录行首PASS/296独立入口，全部exit0；完整Feed十三组件Normalize/实际solver/机制开关/Seek/owner/回放禁执行，失败/适配及SHA见NativeDalriada.spec.md，实机待验"
    if module == "DAL1Gauntlet" and source.endswith(
        "/Modules/Shadowbringers/Foray/TheDalriada/DAL1Gauntlet/DAL1Gauntlet.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十六实际组件三阶段；T975/CFC778、NameID10212及源全AID客户端核表/extra0；组件优先冷回补、原Boss引用/同帧连续阶段、十剑恰10少数方向与Unseen状态先后/真实60槽/原Actor动态raw钟、塔+9/独立图标FIFO与Donut原target/无共享伤害、Storm前二swap和North/Pain导航优先/免疫/真实Effect均有源差分；446相关模型及最终26定向PASS，生产0错4既有警告，同DLL387联合专项/13专项加3公共/1816全目录行首PASS/296独立入口，全部exit0；缩场23真实采样保留偏心KB/大面积原有拒绝，Arena源安全孔保留并显式修复旧桥丢孔；实际solver/绘图/面向计划/开关/Seek/owner/回放禁执行；失败/适配及SHA见NativeDalriada.spec.md，实机待验"
    if module == "DAL4DiabloArmament" and source.endswith(
        "/Modules/Shadowbringers/Foray/TheDalriada/DAL4DiabloArmament/DAL4DiabloArmament.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十六实际组件；T975/CFC778、NameID10007/51唯一AID本机核表/extra0；原门缓存/异常副作用/FIFO与Risky历史、Nox发布、Orb原Actor矩形反向交集、双矩形bait/line、KB真实墙与Bomb60槽冷Pet/raw Ability均有源对照；统一Feed committed差分及全部Finish后跨模型Cast安装，热失败/旧输入恢复/clear不重复消费CE54；420相关模型、生产0错4既有警告、同DLL374联合/最终24专项加3公共/1803全目录行首PASS/296独立入口，全部exit0；solver/开关/Seek/owner/回放禁执行；适配、失败和SHA见NativeDalriada.spec.md，实机待验"
    if module == "DAL3SaunionDawon" and source.endswith(
        "/Modules/Shadowbringers/Foray/TheDalriada/DAL3SaunionDawon/DAL3SaunionDawon.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十七实际组件双阶段；T975/CFC778、NameID10192与41唯一AID本机核表/extra0；五Keep原实例/激活顺序、惰性Dawon列表与原Actor代际、8套272点螺旋/查询染色/缺视角不查询、Obey热动画FIFO/弹首后追加、冷Pet60槽与热过滤、R5原target/真实Party槽序/死亡raw首钟、KB倒数乘/墙ULP/零线/匹配Finish、MaxValue真实绝对窗口均有源对照；402相关模型PASS、生产0错4既有警告、同DLL349联合专项/最终20个DAL3专项加3公共/1770全目录行首PASS/296独立入口，全部exit0；真实solver、双Boss完成全输出撤销、开关/Seek/owner/回放禁执行；适配、失败及SHA见NativeDalriada.spec.md，实机待验"
    if module == "DAL2Cuchulainn" and source.endswith(
        "/Modules/Shadowbringers/Foray/TheDalriada/DAL2Cuchulainn/DAL2Cuchulainn.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十实际组件；T975/CFC778、NameID10004及19唯一AID本机核表/extra0；真实48边形减双矩形场地、四个40边形常驻变形区/原始5码cell Distance、恰五Jump且Start不重置/真实TargetXZ与仅23684清、Icon40重复FIFO/原target代际/R100、60槽冷Pet与热排除/旧Party、墙行军逐段raw float及方向RefSort、重复23695动态NPC预测均有真实源对照；382相关及最终12定向PASS，墙查询AVX512/AVX2-FMA/scalar均精确源差分；生产0错4既有警告，同DLL330联合专项/1750全目录行首PASS/296独立入口，全部exit0；真实solver、反转采样拒绝不造Goal、开关/Seek/owner/回放禁执行；适配、失败及SHA见NativeDalriada.spec.md，实机待验"
    if module == "DAL04thLegionColossusRubricatus" and source.endswith(
        "/Modules/Shadowbringers/Foray/TheDalriada/DAL04thLegionColossusRubricatus.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "两实际组件；T975/CFC778、NameID9432与6唯一AID客户端核表/extra0；源三矩形union真实polygon、动态原NPC全屏诊断、两旋向六击原LocXZ锁点、跨source Effect仅消费index0/空队列计数、独立发布缓存和live R5 goal/末次Future色仍Risky/Update前后空导航边界；370相关及最终6定向真实源差分，生产0错4既有警告，同DLL316联合专项/1736全目录行首PASS/296独立入口及最终移动caster专项，全部exit0；真实Feed、solver、机制开关、Seek/owner/回放隔离；失败/适配及SHA见NativeDalriada.spec.md，实机待验"
    if module == "CE32RiseOfTheRobots" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE32RiseOfTheRobots.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/BozjaSouth.cs", "五实际组件；T920/CFC735-DE14及20唯一AID extra本机核表；Finish环与冷Created顺序、MaxHP旧Party八槽数学/20边形双规范化及顶点ULP、反转polygon原始Distance与实际旧桥采样消费、60槽冷Pet行军与独立计数、恰二Start双旋转/前Effect全序列推进/发布缓存；352相关及最终11定向真实源差分，生产0错4既有警告，同DLL294联合专项/1714全目录行首PASS/296独立入口，全部exit0；真实Feed源异常明确撤销导航且保留绘图并恢复、无Party睡眠、solver/owner/Seek/回放禁执行；适配、失败及SHA见NativeBozjaSouth.spec.md，实机待验"
    if module == "CE42FromBeyondTheGrave" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE42FromBeyondTheGrave.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "十五实际组件；T975/CFC778-DE20与32源AID extra核表；六标准AOE/安全圈、动态诊断和分散、双独立中断复用；冷死亡墙顺序、行军真实60槽/重复状态/float分段/全部圈交集仅提示和线、全类型OID原Actor球体障碍与SoulPurge双色风险FIFO；339相关及最终15定向源差分，生产0错4既有警告，同DLL285联合专项/1714全目录PASS含1705测试与9汇总/296独立入口，全部exit0；线owner显式排序及跨owner位置、solver/Seek/释放/回放禁执行，适配/失败/SHA见NativeZadnor.spec.md，实机待验"
    if module == "CE64FeelingTheBurn" and source.endswith(
        "/Modules/Shadowbringers/Foray/CriticalEngagement/CE64FeelingTheBurn.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Zadnor.cs", "八实际组件；T975/CFC778-DE18及18源AID extra核表；Icon前二FIFO/动态原Actor追踪与六击独立炮/四击Boss炮、弱点原引用残项及真实raw非Spell时钟和60槽；324相关及最终11定向源差分，生产0错4既有警告，同DLL270联合专项/1699全目录行首PASS含1690测试与9汇总/296独立入口，全部exit0；Framework唯一缓存/锁点先绘/真实solver/面向计划/owner/Seek/回放禁执行，短Total原始Feed边界及适配/失败/SHA见NativeZadnor.spec.md，实机待验"
    if module == "DRN6Queen" and source.endswith(
        "/Modules/Shadowbringers/Foray/DelubrumReginaeNormal/DRN6Queen/DRN6.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/DelubrumNormal.cs", "十四实际组件；T936/CFC760-NameID9863及47唯一AID客户端核表；真实方场/48边Map、普通与Grouped Finish、AboveBoard冷热原钟/实际Effect、Turrets半数门槛/原引用/ID首Effect、Chess真实24槽/60状态槽/唯一准备格/实体格采样拒绝、MeansEnds共享风险原地晋升/22与11.7冷顺序、KB冷免疫分离及保留三角Goal、Doom原Actor/重复Lose/冷Pet/Destroy/角色提示均有真实源对照；314相关模型及最终8Queen定向、生产0错4既有警告、同DLL260联合专项/1689全目录PASS行含1680测试与9汇总/296独立入口，全部exit0；真实solver/ownership/Seek/owner/回放执行隔离已验；raw斜矩形与公共消费者回归通过，两轮独立复核无剩余确定差异；证据和SHA见NativeDelubrum.spec.md，实机待验"
    if module == "DRN3QueensGuard" and source.endswith(
        "/Modules/Shadowbringers/Foray/DelubrumReginaeNormal/DRN3QueensGuard/DRN3.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/DelubrumNormal.cs", "十实际组件；T936/CFC760-NameID9838及47唯一AID客户端核表；真实起始凹场/缩圈Map、原Actor动态NPC钟及四动作倒计时、AboveBoard逐Actor冷热Created-Start-Untargetable、Turrets整数半数触发/窄矩形最近/ID首Effect/旧炮台代际、CoatOfArms预测实际位/真实60槽/重复Lose/冷Pet热过滤/ID继承/方向阈值/原DrawSink弧均有真实源对照；306相关模型、生产0错4既有警告、同DLL247联合专项/1676全目录PASS行含1667测试加9汇总/296独立入口，全部exit0；真实solver/ownership/Seek/owner/回放执行隔离已验；目标禁攻优先级只保源意图诊断，旧桥未执行，不新增PR控制；两轮独立复核无确定可达差异，证据与SHA见NativeDelubrum.spec.md，实机待验"
    if module == "DRN2Dahu" and source.endswith(
        "/Modules/Shadowbringers/Foray/DelubrumReginaeNormal/DRN2Dahu/DRN2.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/DelubrumNormal.cs", "十一实际组件；T936/CFC760-NameID9751大兀及全部源AID本机核表；真实44点凹场地、两Charge宽度、Shockwave全局Finish FIFO原地颜色/Risky晋升、五旋转Icon/非零角/最后回调量化原点与缓存/R5补集，HotCharge查询与Effect共计数weight5只诊断；Howl原caster链式墙距含共线0命中/真实hitbox及claws单Union直接拆或整采样/NaN忽略，Heat原source-target代际/Dead-Update边界/Effect首source及raw头钟；253相关模型、生产0错4既有警告、同DLL211联合专项/1639全目录PASS行含1630测试与9汇总/295独立入口，全部exit0；实际solver/精确ownership/owner/Seek/回放隔离；证据和SHA见NativeDelubrum.spec.md，实机待验"
    if module == "DRN4Phantom" and source.endswith(
        "/Modules/Shadowbringers/Foray/DelubrumReginaeNormal/DRN4Phantom/DRN4.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/DelubrumNormal.cs", "六实际组件；T936/CFC760-NameID9755及全部源AID本机核表；Arena双岛/缩场与静态Polygon-Distance独立惰性原点、普通Finish/动态原NPC伤害钟、八次Loc地火及发布缓存；向前30不贴墙、危险落点只读缓存Danger圈；无线raw端点/WDir reciprocal/真实桥二次归一化及有线Intersection采样拒绝分流；262相关模型、生产0错4既有警告、同DLL218联合专项/1646全目录PASS行含1637测试与9汇总/295独立入口，全部exit0；真实solver/精确ownership/owner/Seek/回放隔离；证据和SHA见NativeDelubrum.spec.md，实机待验"
    if module == "DRS5Phantom" and source.endswith(
        "/Modules/Shadowbringers/Foray/DelubrumReginaeSavage/DRS5Phantom/DRS5.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/DelubrumSavage.cs", "八实际组件阶段启停；T937/CFC761-NameID9755及全部源AID本机核表；真实raw Ability/Spell状态边界、CastEnd冷激活/两轮独立实例、Creeping精确Loc三Finish、两地火独立Count/version缓存、Miasma合计八条/overdue、Agony只Effect；Adds原引用/Dead-Targetable/销毁同ID新代及ActorMarker旧桥未消费；真实16项时间轴所有名称钟flags、43秒Timeout与永久???尾段不补TODO；269相关模型、生产0错4既有警告、同DLL223联合专项/1652全目录PASS行含1643测试与9汇总/296独立入口，全部exit0；实际solver/ownership/owner/Seek/回放无执行请求；证据与SHA见NativeDelubrum.spec.md，实机待验"
    if module == "DRS3Dahu" and source.endswith(
        "/Modules/Shadowbringers/Foray/DelubrumReginaeSavage/DRS3Dahu/DRS3.cs"
    ):
        return "mp_native_offline_verified", "Presets/Foray/Entries/DelubrumSavage.cs", "十一实际组件阶段启停；T937/CFC761-NameID9751及全部源AID本机核表；五标准AOE与Charge/普通Finish、Shockwave FIFO颜色、旋转回调量化原点与缓存复用；Spit原Actor图标/顺序槽与重复/Dead Update前后/ID全消费、Burn原Primary-target/8.2f首钟/FIFO/R30本人导航和诊断；两KB单项覆盖/锁原位置/2.1d与.9d/普通Finish保留/真实Effect独立计数/墙线无额外危险提示/当前Primary爪Union；完整源状态及16项时间轴差分、HeadDown六秒overdue、raw Ability、冷激活顺序/永久TODO尾段不补造；277相关模型、生产0错4既有警告、同DLL228联合专项/1657全目录PASS行含1648测试与9汇总/296独立入口，全部exit0；实际solver/精确ownership/owner/Seek/回放无执行请求，独立复核无新可达差异；证据与SHA见NativeDelubrum.spec.md，实机待验"
    hydatos = {name: name for name in ("Ceto", "Daphne", "Molech", "Ovni", "ProvenanceWatcher", "Tristitia")}
    hydatos["Phuabo"] = "Tristitia"
    if module in hydatos and source.endswith(f"/Modules/Stormblood/Foray/Hydatos/{hydatos[module]}.cs"):
        return "mp_native_offline_verified", "Presets/Foray/Entries/Hydatos.cs", "七源50唯一组件/51激活；T827/CFC639与51动作extra本机核表；Loaded/Pending/原Actor/60真实槽/冷Pet热过滤/旧Party免疫/单体动态NPC钟；真实RotationInt录制读回/图标主目标FIFO/DualCast隐藏晋升/凝视切视角；按七OID精确禁桥不吞BA，分摊稳定句柄/真实solver/回放禁执行/owner；32相关模型、生产0错4既有警告、同DLL21专项和无筛选全目录1356PASS/0FAIL、279入口独立编译，SHA256及FFCS来源限制见NativeHydatos.spec.md；二值goal与驱散仅诊断，拉拽仅显示，不新增治疗或位移执行，实机待验"
    crescent = {
        "TheWingedTerror": "TheWingedTerror", "CrescentGremlin": "CrescentGremlin",
        "CrescentFan": "CrescentFan", "EyeToEye": "EyeToEye", "DemiMedusa": "ScaleModel",
    }
    if module in crescent and source.endswith(
        f"/Modules/Dawntrail/Foray/FATE/{crescent[module]}.cs"
    ):
        return "mp_native_offline_verified", f"Presets/Fates/Crescent/Entries/{module}.cs", "五源十三实际组件固定manifest；T1252/1346-CFC1018/1093及五FATE本机核表；原始ActiveFate完整/增量/旧null诊断、保护罐4D8C与BigFan真实消失、原NPC/代际/raw watched Finish/99分组排序/30与50凝视/旧Party动态预测；首帧pending逆序、同ID重绑/Party0换代/500码远距退回已模型及真Manager差分；用户余量只应用一次/真实solver/默认启用/精确禁桥/Seek/owner；26相关模型加7下一批模型、生产0错4既有警告、同DLL全目录1337条PASS/0FAIL且278入口独立编译，指纹与历史失败见NativeCrescentFates.spec.md；实机待验，无新增动作/治疗/位移执行"
    crescent_variants = {name: name for name in (
        "ARottenAffair", "ADelicateBalance", "KingOfTheCrescent", "AllureOfTheOccult",
        "AnUnendingDuty", "GaleForceEncounter", "Thunderregnum", "APryingEye", "ServingDarkness",
    )}
    crescent_variants.update(MadMudarch="SwornToSoil", RelicIcewolf="NH110RelicIcewolf")
    if module in crescent_variants and source.endswith(
        f"/Modules/Dawntrail/Foray/FATE/{crescent_variants[module]}.cs"
    ):
        return "mp_native_offline_verified", f"Presets/Fates/Crescent/Entries/{module}.cs", "十一源56激活组件(44普通/12变体)；95规则动作及142源AID/两组CFC-Territory/FATE名称本机核表；2247普通事件边界/150984几何点与真实组件差分，Created/Growth真60槽冷热/Concentric跨来源Finish/Freefall非危险FIFO/Storm响应历史/时窗风险三态颜色/动态双cone/Charge原参数；事件扫描不退休晋升，同cast EffectSeen累积不重启钟；弱goal5按旧桥100门槛不扩导航；56相关模型、生产0错4既有警告、72专项及最终同DLL无筛选1396PASS/0FAIL、290入口独立编译；真实solver/稳定句柄/Seek/owner/回放禁执行，最终指纹见NativeCrescentFates.spec.md；实机待验，不新增动作治疗或位移执行"
    if source.endswith("/Modules/Stormblood/Raid/O1NAlteRoite/O1NAlteRoite.cs"):
        return "mp_native_offline_verified", "Presets/Raids/Entries/AlteRoiteNormal.cs", "十二实际组件；CFC252/T691双向本机核表；普通AOE和三独立20码击退、911冰面精确墙裁剪、火球driver优先级/实际锁钟/5秒显示/原Actor惰性缓存顺序、龙卷风raw主怪及未量化中心过滤、重复Source图标/独立计数/死亡spread Update；真实源组件逐事件差分含18冰面Convert边界和18伤害时钟身份边界，补冷激活外圈和非施法首次缓存反例；35相关模型及最终8定向、生产0错4既有警告、同DLL13专项及无筛选1428PASS/0FAIL、292入口独立编译，全部exit0；自己stack R3与ThinIce保留实际旧转换拒绝边界，未点名R6真实solver无fallback，Seek/owner/回放禁执行；指纹与失败证据见NativeAlteRoiteNormal.spec.md，实机待验"
    if source.endswith("/Modules/Stormblood/Raid/O3NHalicarnassus/O3NHalicarnassus.cs"):
        return "mp_native_offline_verified", "Presets/Raids/Entries/HalicarnassusNormal.cs", "八实际组件；CFC254/T693双向本机核表；六普通watched raw Finish与两独立绝对棋盘，真实ClassJob动态Role/前16/重复追加/Native Spell跨来源清全；原Actor代际/旧Party0/Pending逆序/500三维/缺源玩家冻结，未开场HP0与即时Dead加载、Director0005至0011屏障；85真实源事件职业边界/851550几何点精确差分，52相关模型及最终5定向，生产0错4既有警告，同DLL无筛选1408PASS/0FAIL、291入口独立编译exit0；真实即时solver/非Party撤导航/逆Seek/owner/回放禁执行，指纹及中间失败见NativeHalicarnassusNormal.spec.md；实机待验"
    if source.endswith("/Modules/Dawntrail/Raid/M04NWickedThunder/M04NWickedThunder.cs"):
        return "mp_native_offline_verified", "Presets/Raids/Entries/WickedThunderNormal.cs", "十三实际组件；T1231/CFC991双向本机核表；真实60槽/旧Party/冷热激活/原Actor引用、两独立分摊/完整Effect FIFO、Hunt14与Side三来源隐藏晋升/颜色Risky、raw watched Finish及实际BattleEnded/Director；真实源组件40边界精确尺寸/时钟/微角差分，58相关模型、生产0错4既有警告、同DLL64专项及1028全目录PASS/0FAIL且exit0，指纹见NativeWickedThunderNormal.spec.md和native-wickedthunder-deepzones-20261126-*；无新增治疗/位移执行，实机待验"
    if source.endswith("/Modules/Endwalker/DeepDungeon/EurekaOrthos/EOFloorModule.cs") and module in {f"EO{n}" for n in range(10, 101, 10)}:
        return "mp_native_offline_verified", "Presets/EurekaOrthos/Entries/EurekaFloors.cs", "仅十Zone授权战斗机制：七动态凝视/四独立donut/逃离/两位移模型与真实Finish Spikes；原Actor/60槽/旧Party/跨动作替换/完整Native及legacy双向收据；24源LOS位图331688点oracle和十组墙陷阱索引，保留MasterPlayer.EurekaLOS资源；首次默认启用/显式关闭/十区禁桥/Boss交接/联合面向/真实solver/Seek/owner；58相关模型、生产0错4既有警告、同DLL64专项与1028全目录PASS/0FAIL且exit0，指纹见NativeEurekaOrthosBosses.spec.md；旧槽复用Spikes源缺陷不复制，不新增探索/箱/机关/道具/推进或自动技能，实机待验"
    if source.endswith("/Modules/Dawntrail/DeepDungeon/PilgrimsTraverse/PTFloorModule.cs") and module in {f"PT{n}" for n in range(10, 101, 10)}:
        return "mp_native_offline_verified", "Presets/PilgrimsTraverse/Entries/PilgrimsFloors.cs", "仅十Zone授权战斗机制：精确270环扇/独立donut/持续效果与三Heel计数/Turtle末秒硬导航/拉近逃离/真实Finish Spikes及原60槽免疫；无源墙陷阱表不借死宫表；九首击保留通用Dodge，实际DLL实时订阅经Manager/Host门控与Native先行效果同时注册两路，三零序号Heel包及目标去重/功能门控/owner已验；默认启用和十区禁桥/Boss交接，58相关模型/生产0错4既有警告/64专项/1028全目录PASS且exit0，见PilgrimsTraverseBosses.spec.md及native-wickedthunder-deepzones-20261126-*；联合夹具仅替代世界采样，无流程自动化，实机待验"
    if source.endswith("/Modules/Stormblood/DeepDungeon/HeavenOnHigh/HoHFloorModule.cs") and module in {f"HoH{n}" for n in range(10, 101, 10)}:
        return "mp_native_offline_verified", "Presets/HeavenOnHigh/Entries/HeavenOnHighFloors.cs", "仅十Zone授权机制：七动态凝视/两独立donut/普通VFX25原目标引用与NPC钟/Source0 HintDisabled、真实raw结束及非空替换、packet首见nullable初始化/冷启与热Created/7248保收据；500房间4432陷阱源表与墙符号oracle、双视图同状态/联合PR面向/真实solver脱陷阱/九Boss即时交接/十区禁桥。38相关模型、生产0错4既有警告、16条专项含2公共与988全目录PASS/0FAIL且exit0，见NativeHeavenOnHighBosses.spec.md及native-hoh-zones-20261125-*。interrupt/stun只意图，不新增动作；无探索/主动清怪/箱/机关/道具/层间推进，真实宿主及像素待实机"
    if source.endswith("/Modules/Heavensward/Extreme/Ext3Thordan/Ex3Thordan.cs"):
        return "mp_native_offline_verified", "Presets/Trials/Entries/ThordanExtreme.cs", "34真实激活组件，T448/CFC91/OID1453本机核表；三phase/335state/134预期AID及有序EnterExit源oracle，凝视联合PR面向、原引用bait/盾标记不扩大禁攻、Heavy四段/隐藏预测Thrust/动态Pierce、Faith16与Holy精确导航；36相关模型、生产0错4既有警告、11实际DLL专项与974全目录PASS/0FAIL，Faith28227/双场各26244点及真实solver/Seek/owner，DLL指纹见NativeThordanExtreme.spec.md与native-thordan-20261125-*；真实宿主物理像素待验"
    if source.endswith("/Modules/Stormblood/Raid/O8NKefka/O8NKefka.cs"):
        return "mp_native_offline_verified", "Presets/Raids/Entries/KefkaNormal.cs", "14真实组件，T751/CFC289/OID2153本机核对；四共享AOE任意Finish/独立Wave、原引用R5/R6分散与exact8、F+3.1持久Ruin、径向10/固定15及R19落点硬导航、正反10000凝视联合PR面向；raw动态钟/60状态槽/旧Party/Pet冷热/缺Actor预测已验；119集中模型及Pet单跑1、生产0错4既有警告、46相关实际DLL专项与948全目录PASS/0FAIL，78732位移和169362文本源oracle/真实solver/Seek/owner；真实宿主物理像素待验，见NativeKefkaNormal.spec.md及native-kefka-20261125-*-05.log"
    if source.endswith("/Modules/Dawntrail/Quantum/Q1FinalVerse/Q1FinalVerse.cs"):
        return "bmr_pending", "Presets/Quantum/Entries/QuantumFinalVerse.cs", "九实际机制组件已原生实现；T1311-CFC1063/OID48EE本机核表，源Q15-35与Q40后半WIP不扩实现，AutoPotion禁止迁移；17模型与生产0错4既有警告及实际DLL连续地火/Map/重复Source图标/VFX/真实solver/Seek/owner已验，场地205200点及双色各23852点真实源oracle；预战与非Party视角仅显示不导航。缺前置方向历史的冷激活保留零方向线及诊断，不物化异常巨量预告，定向显示/导航仍待输入证据，故不登记已完成；详见NativeQuantumFinalVerse.spec.md"
    if "/Modules/Endwalker/DeepDungeon/EurekaOrthos/" in source:
        for prefix, entry in [("DD10", "EurekaGancanagh"), ("DD20", "EurekaCloningNode")]:
            if Path(source).stem.startswith(prefix):
                return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅Boss机制，禁止深宫道中自动化；T1099/1100-CFC897/898本机核表；五激活组件，地雷无限存储插入前六/隐藏晋升及R20实参，完整32552重复及零目标包消费钟加9点6/FIFO真实32864 Finish/严格首钟一秒前缀，原姿态及源float投影量化；首次raw权威无假Finish/迟packet不回滚/缺视角冷激活/Director卸loaded保pending/旧Actor不复活；798集中模型含三旧夹具修钟后单跑，生产0错4既有警告，实际DLL全目录902PASS和专项源场各6724点/角度72例/真实解算/Seek/owner；仅源显示与普通导航，无玩家传送或新执行，实机待验；见NativeEurekaOrthosBosses.spec.md"
        for prefix, entry in [("DD30", "EurekaTiamat"), ("DD40", "EurekaTwintania")]:
            if Path(source).stem.startswith(prefix):
                return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅Boss机制，禁止深宫道中自动化；T1101/1102-CFC899/900本机核表；13激活组件，五击原目标引用/原Cast/每完整效果包消费及四头移动窗口，双独立Twister实际Update与提前Finish/Created代际和索引交错，风池三路及单帧首匹配，Timeline锁当前姿态/真实Finish，Turbine原位移与交集导航；已知Player/Pet/Chocobo/Buddy及非Spell排除，旧录像未知保持未知；30定向模型/生产0错4既有警告/实际DLL14专项和907全目录PASS，场各6724点及5043源Distance对照/真实solver/Seek/owner；扩大模型另有失败独立处理，不据此声称全量通过；真实宿主像素待验，见NativeEurekaOrthosBosses.spec.md"
        for prefix, entry in [("DD50", "EurekaChimera"), ("DD60", "EurekaMinotaur"), ("DD70", "EurekaAeturna")]:
            if Path(source).stem.startswith(prefix):
                return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅Boss战斗机制，禁止深宫道中自动化；T1103/1104/1105与CFC901/902/903本机双向核表；21激活组件，双Voice队列与Model先于Cast、原引用冲锋/球及双Stretch、旧Party输入时序、八连FIFO/出生Shock与Groan15模型及免疫外导航、Shatter惰性创建序锁点/闩锁/全清、冷回溯顺序及SteelClaw历史主目标FIFO；59定向模型、生产0错4既有警告、同DLL21专项及914全目录PASS/0FAIL，每场6724源场点及真实solver/缺视角/Seek/owner撤销；仅源实际显示/导航，无新增自动动作，真实物理/宿主执行和像素待验；见NativeEurekaOrthosBosses.spec.md"
        for prefix, entry in [("DD80", "EurekaProtoKaliya"), ("DD90", "EurekaAdministrator"), ("DD99", "EurekaExcalibur")]:
            if Path(source).stem.startswith(prefix):
                return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅Boss战斗机制，禁止深宫道中自动化；T1106/1107/1108与CFC904/905/906核表；25激活组件，真实状态槽/旧Party/冷补播与Pet门控，Barofield真孔及源顶点边界差异如实保留、磁力10秒锁点和Distance OR导航；90Source图标恰6排序/连续前缀与颜色、隐藏线独立FIFO；99原短刀状态快照/双完整安全带补集四多边形及退化片修复、属性槽mask、Thermal双侧与Effect-only Cross FIFO；87集中模型、生产0错4既有警告、同DLL32专项及925全目录PASS/0FAIL，源Distance26244/19683/19109点及实际solver无fallback、双视图/Seek/owner已验；真实物理/宿主执行和像素待验；见NativeEurekaOrthosBosses.spec.md"
    hoh_bosses = {"DD10Mojabune": 10, "DD20Beccho": 20, "DD30Hiruko": 30, "DD40Bhima": 40, "DD50Gozu": 50,
                  "DD60Suikazura": 60, "DD70Kenko": 70, "DD80Kajigakaka": 80, "DD90Onra": 90}
    if any(source.endswith(f"/Modules/Stormblood/DeepDungeon/{name}.cs") for name in hoh_bosses):
        floor = next(floor for name, floor in hoh_bosses.items() if source.endswith(f"/{name}.cs"))
        if floor == 70:
            return "mp_native_offline_verified", "Presets/HeavenOnHigh/Entries/HeavenOnHigh70.cs", "七激活组件五读条及12207/12204真实native效果；T774-CFC546/Name7489本机核表，5772源场点；双独立池捕获Icon目标槽/default与处理钟+7点2/首实体State7/Ululation真实Finish，R3软Goal与R3分散显示R4导航；Devour与Hound独立原引用/时钟/结束，完整组件目标导航门控/首存储预测钟/R100诱导，首次raw合成Finish前捕获及已消费防复活；453集中模型893全目录PASS，生产0错4既有警告，源显示及实际导航/Seek/owner已验，池内安全提示文字与风险模型保留但脚本日志无旧桥风险着色，楼层Zone仍待迁/真实宿主像素待验"
        if floor in (60, 80, 90):
            return "mp_native_offline_verified", f"Presets/HeavenOnHigh/Entries/HeavenOnHigh{floor}.cs", "三Boss17组件16读条输入；本机T783/784/775-CFC545/547/548及中文Name独立查表；源场每场5772点/90独立半径25差集，60创建7点9环仅11930真实Finish首source消费、80创建8点5冰球仅11992 native效果、90创建3点2沙球逐轴首项三Finish/销毁先Finish后remove及缺席先于同帧新生；无限容量/冷激活/原钟/无超时/死亡销毁/同ID已验；447集中模型38天宫专项886全目录PASS，生产0错误4既有警告，显示与实际导航窗口及Raidwide仅预测；保楼层Zone未计迁移，真实宿主像素待验"
        return "mp_native_offline_verified", f"Presets/HeavenOnHigh/Entries/HeavenOnHigh{floor}.cs", "五Boss共20组件18规则；真实区域770/771/772/782/773与CFC540-544独立核表；精确双场每场5772源点，30径向KB忽略免疫/连续撞墙源ray对照仅显示，默认10000凝视PR模型，分散R6显示R7导航/目标FIFO销毁冻结，原位置R6/R8硬障碍及文字；输入钟/晚NPCcap/同代packet/旧Cancel水位/raw基线销毁/脱战保持已补；444集中模型24实际DLL专项876全目录PASS，生产0错误4既有警告；五真实Zone会话不重建仍待迁，真实宿主执行和像素待验"
    if source.endswith("/Modules/Dawntrail/Quest/Role/BarThePassage/P3Apyaahi.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/BarThePassageP2.cs", "十一激活组件/十二规则；惰性首4670战斗拉战、466A默认死亡HP0销毁完成；Power全局FIFO与sticky风险、九击地火Finish首匹配/原位置方向与缓存时钟、独立R6分摊分散和旧引用、径向13连续落点/严格免疫/首R6即时Goal，双场20及64边形7442点源oracle与精确Map环F+.5及F+2；206集中模型/生产0错4既有警告/实际DLL全目录633PASS，公共采样拒绝边界/动态float饱和钟与首raw elapsed补正/Seek/owner已验，真实宿主执行待实机"
    if source.endswith("/Modules/Dawntrail/Quest/Role/BarThePassage/P1Trash.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/BarThePassageP2.cs", "六组件/七规则；1246-CFC1016，友方465D可选战斗拉战/独立CFC与可选性完成；84及17原引用/直接清槽/首中央4664和惰性首465D目标/F+1.1钟及priority1矩形Goal；loaded-pending顺序/同OID占位/后台阶段历史与缺席Primary交接；249集中模型/生产0错4既有警告/实际DLL628PASS、显示普通导航Seek与owner已验，P3已另完成原生迁移，真实执行待实机"
    if source.endswith("/Modules/Dawntrail/Quest/Role/BarThePassage/P2Trash.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/BarThePassageP2.cs", "五组件/三普通规则；友方4660独立阶段、Native40866原pose/default安全锥priority1Goal、40907及40908共享恰第五包清除/零序号时钟收据/后建盾不重置次数；精确Map替换两矩形23664点对照、后台盾次数场地/Director只卸Loaded保Pending；249集中模型/生产0错4既有警告/实际DLL628PASS，显示导航Seek与owner已验，旧无Native录像效果及实机执行待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage07AChorusSlime/Stage07Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "三提示及显示组件；CFC617-Instance35007-T796、本机表非反向CFC识别；2703固定出生引用R7.6动态黄色轮廓/圈内提示/准备到战斗Name文字，仅显示无导航动作，2703及2702群体拉战全DeadOrDestroyed完成；共用Loaded/Pending冷倒序/旧Party0直接加载/500码3D/同OID占位/wipe保Pending与无出生复活不重建；215集中模型/生产0错4既有警告/实际DLL全目录641PASS，Seek/机制停用/owner已验，真实像素宿主待实机"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage07AChorusSlime/Stage07Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两构造组件；2705全实例原引用R7.6黄色轮廓/提示无导航、Death删除/Destroyed冻结/同ID新生分代/复活不重入；逐模块构造历史含Pending晋升前驱销毁旧圆，死Pending模块永久丢弃到新出生；Layout4Quads差集Round内缩0.5的64外顶点四24点孔及166三角形，生产48847点源oracle含边缘；215集中模型/生产0错4既有警告/实际DLL全目录641PASS，预战战斗场地/显示/Seek/owner已验，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage08BombedyOfErrors/Stage08Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "三提示及显示组件；CFC618-Instance35008-T796本机表、2708固定R10及2709/270A原引用R6黄色轮廓/Death删除Destroyed冻结无导航动作；全候选2708优先级1其他0保留Pointless不可覆盖，准备到战斗提示，下一幕打断建议不冒充本幕意图；共用Loaded/Pending及群体DeadOrDestroyed；215集中模型/生产0错4既有警告/实际DLL全目录641PASS，Seek/机制停用/owner已验，Act2继续保桥，真实宿主像素待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage04GentlemanPreferSwords/Stage04Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "五实际组件：Primary默认可选中拉战/HP0死亡销毁结束、两阶段Name提示、77.5前长全宽4及R6锁定AOE、14369完整caster引用/代际/Enemy打断意图无自动技能、甲虫1其他0保Pointless及原红色markers；共用切展示Unselect保后台取消收据/packet宽限、同代补正与raw真替换、旧Finish拒绝；218共用模型/0错4既有警告/实际DLL全目录653PASS，显示导航Seekowner已验，游戏宿主像素执行待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage08BombedyOfErrors/Stage08Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "四实际组件：Hints与270C/270D原引用R6黄色轮廓持续、Death删除Destroyed冻结同ID分代不导航；14708 R8与14680独立打断意图，群体拉战全DeadOrDestroyed、270B1其他0保Pointless；Layout2Corners四墙差集Round内缩保89.98度、64外39/33孔137三角，547组XZ位值一致/生产48851点oracle；218共用模型/0错4既有警告/实际DLL全目录653PASS，未增自动打断/引爆/移动，真实像素宿主待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage10ALittleKnightMusic/Stage10.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "十实际组件：构造Name攻略与成就提示开战整体撤、默认Primary可选中拉战/HP0死亡销毁结束、四独立R9/9.5/10/10.5总120度扇及14722 R6；14719/20/21/24四独立Interrupt组件保存原caster代际/时间及Enemy投影，既有MP无执行消费者不增自动技能，14723枚举不消费；后台切换取消收据packet宽限/同代补正raw换代/迟旧Finish/Seek关停owner；218共用模型/0错4既有警告/实际DLL全目录653PASS，宿主与实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage06EyeSociety/Stage06Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "06两幕及07第三幕共12组件8逐幕规则：SID571四独立mask及source Raid0不随PR排序，构造Pending/旧roster与开战新roster分离；默认10000真凝视及精确两90度普通锥、R6点3目标FIFO/销毁冻结/补正不复活；Voltage锁Actor起点复杂视线99秒风险与Slime R7点6仅轮廓；244集中模型24专项854全目录PASS/三场地各5694点及8源点各7569点含真实世界填充；真实宿主像素执行待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage06EyeSociety/Stage06Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "06两幕及07第三幕共12组件8逐幕规则：SID571四独立mask及source Raid0不随PR排序，构造Pending/旧roster与开战新roster分离；默认10000真凝视及精确两90度普通锥、R6点3目标FIFO/销毁冻结/补正不复活；Voltage锁Actor起点复杂视线99秒风险与Slime R7点6仅轮廓；244集中模型24专项854全目录PASS/三场地各5694点及8源点各7569点含真实世界填充；真实宿主像素执行待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage07AChorusSlime/Stage07Act3.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "06两幕及07第三幕共12组件8逐幕规则：SID571四独立mask及source Raid0不随PR排序，构造Pending/旧roster与开战新roster分离；默认10000真凝视及精确两90度普通锥、R6点3目标FIFO/销毁冻结/补正不复活；Voltage锁Actor起点复杂视线99秒风险与Slime R7点6仅轮廓；244集中模型24专项854全目录PASS/三场地各5694点及8源点各7569点含真实世界填充；真实宿主像素执行待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage02MuchAdoAboutPudding/Stage02Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "02两幕及03/09共14组件7逐幕规则：纯Interrupt/精确R14总120锥/R5普通与R4三路独立池/R6三路及float1点2和double1效果钟；群体与默认Primary分离/六橙adds无条件priority含PendingDead；晚owner补播/五动作饱和raw及未claim取消墓碑；227模型14专项832全目录PASS/每幕5772源场地点；真实宿主与像素待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage02MuchAdoAboutPudding/Stage02Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "02两幕及03/09共14组件7逐幕规则：纯Interrupt/精确R14总120锥/R5普通与R4三路独立池/R6三路及float1点2和double1效果钟；群体与默认Primary分离/六橙adds无条件priority含PendingDead；晚owner补播/五动作饱和raw及未claim取消墓碑；227模型14专项832全目录PASS/每幕5772源场地点；真实宿主与像素待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage03WaitingForGolem/Stage03.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "02两幕及03/09共14组件7逐幕规则：纯Interrupt/精确R14总120锥/R5普通与R4三路独立池/R6三路及float1点2和double1效果钟；群体与默认Primary分离/六橙adds无条件priority含PendingDead；晚owner补播/五动作饱和raw及未claim取消墓碑；227模型14专项832全目录PASS/每幕5772源场地点；真实宿主与像素待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage09ToKillAMockingslime/Stage09.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "02两幕及03/09共14组件7逐幕规则：纯Interrupt/精确R14总120锥/R5普通与R4三路独立池/R6三路及float1点2和double1效果钟；群体与默认Primary分离/六橙adds无条件priority含PendingDead；晚owner补播/五动作饱和raw及未claim取消墓碑；227模型14专项832全目录PASS/每幕5772源场地点；真实宿主与像素待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage31AnythingGogos/Stage31Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两幕22组件25逐幕规则及23127原生效果；独立双Meteor队列/Fire全局Blizzard5点1/Icestorm点9真实清理；Pyretic64逐actor先cast后status；三路Thunder/全状态原位置Maelstrom硬障碍；215模型/21专项/820全目录PASS/每幕5772源场地点，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage31AnythingGogos/Stage31Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两幕22组件25逐幕规则及23127原生效果；独立双Meteor队列/Fire全局Blizzard5点1/Icestorm点9真实清理；Pyretic64逐actor先cast后status；三路Thunder/全状态原位置Maelstrom硬障碍；215模型/21专项/820全目录PASS/每幕5772源场地点，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage32AGoldenOpportunity/Stage32Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两幕29组件29逐幕规则及两真实效果；三段Quake消费钟1点5/四路Beam交集异或并集洞与自接触填充/三独立AwayPull仅显示/双延迟全屏/Rupture首caster动态倒计时；215模型/21专项/820全目录PASS/Beam30240格点288边侧/每幕5772源场地点，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage32AGoldenOpportunity/Stage32Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两幕29组件29逐幕规则及两真实效果；三段Quake消费钟1点5/四路Beam交集异或并集洞与自接触填充/三独立AwayPull仅显示/双延迟全屏/Rupture首caster动态倒计时；215模型/21专项/820全目录PASS/Beam30240格点288边侧/每幕5772源场地点，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage29RedFraughtAndBlue/Stage29Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两幕25组件20逐幕规则；R39总30与Pillar共享队列任意Finish；Forward50独立Away25完整击退模型仅显示；Ferrofluid全局6吸斥/真实Finish仅清KB/原生效果清AOE；Pyretic64要求/任意960Lose清全/同帧逐actor先cast后status；纯提示保持旧MP消费；190模型/19专项/801全目录PASS/5772点源场地，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage29RedFraughtAndBlue/Stage29Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两幕25组件20逐幕规则；R39总30与Pillar共享队列任意Finish；Forward50独立Away25完整击退模型仅显示；Ferrofluid全局6吸斥/真实Finish仅清KB/原生效果清AOE；Pyretic64要求/任意960Lose清全/同帧逐actor先cast后status；纯提示保持旧MP消费；190模型/19专项/801全目录PASS/5772点源场地，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage30TheCatchOfTheSiegfried/Stage30Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "三幕29组件30逐幕规则；Bomb8点4与Rubber20六点3出生模型冻结代际/同帧FinishCreate原序/锁原始Primary；BoulderR10原生效果全清；HyperTorchSpark独立队列/8排序/严格1秒前缀；SwiftAway10仅显示/三路R6火池source门控；完整旧Party缺席重现免疫；190模型/19专项/801全目录PASS/5772点源场地，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage30TheCatchOfTheSiegfried/Stage30Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "三幕29组件30逐幕规则；Bomb8点4与Rubber20六点3出生模型冻结代际/同帧FinishCreate原序/锁原始Primary；BoulderR10原生效果全清；HyperTorchSpark独立队列/8排序/严格1秒前缀；SwiftAway10仅显示/三路R6火池source门控；完整旧Party缺席重现免疫；190模型/19专项/801全目录PASS/5772点源场地，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage30TheCatchOfTheSiegfried/Stage30Act3.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "三幕29组件30逐幕规则；Bomb8点4与Rubber20六点3出生模型冻结代际/同帧FinishCreate原序/锁原始Primary；BoulderR10原生效果全清；HyperTorchSpark独立队列/8排序/严格1秒前缀；SwiftAway10仅显示/三路R6火池source门控；完整旧Party缺席重现免疫；190模型/19专项/801全目录PASS/5772点源场地，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage27LockUpYourSnorters/Stage27.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "6组件2读条/3效果；Fireball R8普通导航；Snort15撞墙独立击退与取消后炸弹投影窗口，真实模型变化含活跃Create非default追加重复Actor引用/共享6d钟/原生多目标包只删首项/Destroy旧代冻结；恰8Bomb触发Fungah5d或5.3d独立标志/免疫按旧名单槽回调/仅显示，ME首引用攻略与最新Create35秒钟；166模型/12专项/784全目录PASS/5772点源场地，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage28DangerousWhenDead/Stage28.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "9组件10读条/6状态；R10与三动作共享R6队列/99排序/任意Finish/迟旧代保护，raidwide64存活槽raw钟/纯打断治疗召唤提示；量化1EA9FA池并集补集反转/原始绿显/19055单全局钟/零池不导航；真实逐槽sourceParamexpiry差分/重复Gain/首方向Lose，6.6速两秒连续强制行进仅显示/最终Bilrost或出界提示；166模型/12专项/784全目录PASS/5772点源场地，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage25DirtyRottenAzulmagia/Stage25Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "9组件7规则；保留源51.2长90宽矩形/36.2总120锥/R8/R7.2及6-30/10-20/20-30独立环，真实Finish不按效果超时；1307反伤910Doom完整原始槽仅文字/成就提示，不增动作限制；147集中模型/774全目录PASS/5772点源oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage25DirtyRottenAzulmagia/Stage25Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "6组件4规则；51.2长8宽矩形/36.2总120锥/R8/6-30环，反伤556个人910只文字；首!Dead Angon提示/橙标记，全部候选priority1 adds其余0保Pointless不禁Boss；无Burn预测/技能执行；147模型774全目录PASS/5772点源oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage25DirtyRottenAzulmagia/Stage25Act3.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "14组件10规则；9普通AOE及Web全局bool任意Finish/同代补正不重开；Meteor R15锁点与R10动态cast/1.2d处理钟effect/量化live三路独立，state7过滤逐实体原始位置首匹配无超时；2681全实体R8硬障碍，556优先1307/Doom原始槽无自动Loom；147模型774全目录/5772点oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage26PapaMia/Stage26Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "5组件3规则；R3锁点Gust/18686纯CastHint/18688独立打断意图，63/269完整原始状态槽只提示不自动驱散；默认Primary生命周期与标记，无增益禁攻；147模型/11项身份复核后定向PASS/774全目录/5772点源oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage26PapaMia/Stage26Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "8组件4规则；R4圈及纯提示/动态Raidwide和SingleTarget，原始1797/271状态提示；2C59 state!=7原始R8硬障碍含dead；icon23处理钟5d覆盖动态DirForward15同点+Z/三类别严格免疫/无超时/现存source18605清除，Primary同ID重绑保钟，KB仅显示无新增导航执行；147模型774全目录/5772点oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage23BehemothsAndBroomsticks/Stage23.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "6组件4规则；R6/R10及55.8总60锥、动态Meteor原钟预测不造R50；2733全实体原始动态R8硬障碍含Dead/state7真实Destroy，未增加拉近；晚激活及激活前取消水位/反向Seek/owner；130集中模型17实际专项755全目录PASS/5772点源oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage24AmazingTechnicolorPitFiends/Stage24Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "4组件3规则；2735/2734任意InCombat拉战全DeadOrDestroyed结束HP0不代Dead；R5圆/总90锥及独立15318打断intent，固定Primary与首Viking魔物免文字不增伤害类型禁攻；全红标记/无自动技能；130模型17专项755全目录PASS/5772点源oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage24AmazingTechnicolorPitFiends/Stage24Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "7组件6规则；R5圆/锥及R6圈，15321打断intent；15319/20共享单体当前raw目标/时钟、自目标回退、dead/缺Actor名单，双免文字源均查Magus保留不扩限制；priority1 adds其余0无Pointless保护；130模型17专项755全目录/5772点oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage24AmazingTechnicolorPitFiends/Stage24Act3.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "9组件4规则；R8圆/总90锥，活273B原始R3硬障碍死藏复活无cast依赖；15325动态旧引用半宽4诱导导航与独立Start锁向10码Forward KB链/严格免疫/活电场落点、KB仅双视图不增导航；15326动态预测，add priority1/全红标记；130模型17专项755全目录/5772点oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage22HereComesTheBoom/Stage22Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "2提示组件无AOE，Source可选26FE阻挡/玩家本帧净XZ与任意可选26FC拉战，MP按统一视角自身历史，冷创建/Y/换人/同ID/静止不造移动；全DeadOrDestroyed非Primary或HP0/全部标记；116集中模型9专项740全目录PASS/5772点源场地oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage22HereComesTheBoom/Stage22Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "6组件5规则，Sap共享R8/99排序/任意Finish，11.75总120锥与7.2圆；Ignition动态NPC剩余钟/64槽预测不造R50避让；晚激活未认领raw及原0.3f延迟、后台接替/反向Seek/owner，炸弹原序!Dead提示和橙标记无自动StickyTongue，116模型9专项740全目录/5772点源oracle，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage20MissTyphon/Stage20Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "4组件2规则，大场默认Primary，14706独立R8与14704提示/30码锁Loc径向StopAtWall；原生状态三类免疫严格expiry，击退仅显示，源顶点逐边180点oracle并明确索引漏顶点差异；109集中模型、20关12条及21关9条实际DLL专项含各2公共、733全目录PASS，Seek/owner/后台时钟已验，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage20MissTyphon/Stage20Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "6唯一组件5规则，小场默认Primary，四普通圈锥及14712仅打断；重复LightningBolt激活不双圈；109集中模型、20关12条及21关9条实际DLL专项含各2公共、733全目录PASS，Seek/owner/后台时钟已验，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage20MissTyphon/Stage20Act3.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "9组件7规则，小场Primary与橙adds/2和1和0无Pointless保护；共享14706/14747队列99排序任意Finish，Wallop矩形与20码/独立30码各自链，无截墙；具名Interrupt只Start/Finish缓存，无自动技能；109集中模型、20关12条及21关9条实际DLL专项含各2公共、733全目录PASS，Seek/owner/后台时钟已验，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage21ChimeraOnAHotTinRoof/Stage21Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "4组件2规则，大场任意imp入战全DeadOrDestroyed非HP0，全部标记/持续弱火抗冰文本，R5圆与独立打断，无额外单体预测；109集中模型、20关12条及21关9条实际DLL专项含各2公共、733全目录PASS，Seek/owner/后台时钟已验，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage21ChimeraOnAHotTinRoof/Stage21Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "8组件5规则，小场默认Primary/橙imp，R5/R9/8至30环及15081三路R9，MainTarget/零seq/空Targets/消费钟0.9d/Dead实体state非7逐实体首匹配，无超时；双独立打断和!Dead imp文本；109集中模型、20关12条及21关9条实际DLL专项含各2公共、733全目录PASS，Seek/owner/后台时钟已验，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage18MidsummerNightsExplosion/Stage18Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "7组件5规则，大场群体入战和全DeadOrDestroyed非HP0；构造桶R10仅轮廓与combat独立缓存，Destroy冻结/Death按引用删/复活不加/同ID新生；动态charge原引用几何与继承导航伤害但覆写Aim文本，无KB或自动瞄桶；持久创建序bootstrap首钟反例，5929点场地源oracle，96集中模型20实际DLL专项716全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage18MidsummerNightsExplosion/Stage18Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "7组件5规则，与Act1独立两桶缓存/动态原引用bait及共享动作后台接替；画全部本幕Boss及橙桶，1/0并Pointless保护，普通R10/R6/R8与R15总90锥保真实结束，BoneShaker仅枚举；5929点源场地oracle，96模型20专项716全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage19OnAClearDayYouCanSmellForever/Stage19Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "6组件4规则，小场默认Primary生命周期/绘制；反射任意caster Start/Finish双bool锁存，仅文字无禁攻；15076打断与三路R6，真实MainTarget消费钟加double1.6f、cast动态目标/Loc、实体state非7含dead量化2码首匹配，无超时；已激活原锁钟与晚bootstrap now加0.3f分离，5236点源oracle，96模型20专项716全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage19OnAClearDayYouCanSmellForever/Stage19Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "7组件6规则，15076精确1.6d；15077仅开InkJet提示，15078只有Finish关且覆写base使Eyes为空，Blind15原生槽差分/旧roster时序/缺席身份/销毁同ID/切人，绝不误造凝视或自动动作；新模块不收激活前Reflect Finish，后台状态/事件独立，5236点源oracle，96模型20专项716全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage16SunsetBullevard/Stage16Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "仅构造Hints，任意26F2入战/全DeadOrDestroyed结束非HP0；大场全部同OID敌人标记，原攻略不新增自动风筝或自爆；5929点源场地oracle，83集中模型/19实际DLL专项/698全目录PASS，反向Seek及owner已验，实机像素执行待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage16SunsetBullevard/Stage16Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "8组件7规则，R12圆/R44共享60锥任意Finish/10-20环，range10000凝视完整眼瞳视线与PR面向、14686原文raw伤害钟；14873动态原引用bait与独立lastStart单槽Primary动态20码击退分开，Raid64/NPC/死缺目标预测、同ID显示与引用导航、三类别免疫真实状态槽、首raw确认/时钟漂移/null后再施法/旧Finish均验；7636点冲锋和5929点场地源oracle，83模型19专项698全目录PASS，无击退导航及自动青魔，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage17TheSwordOfMusic/Stage17Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "4组件，2720/271F群体入战及全DeadOrDestroyed结束；14759前6半宽2及14760R8总120锥，反魔法Primary与反物理首右爪保持久创建顺序，仅文字不增加禁攻或注释击退；5236点小场源oracle，83模型19专项698全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage17TheSwordOfMusic/Stage17Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "7组件5规则，前77.5半宽2/前6半宽2/R8总120及15049仅打断；15048完整原生三路R6，cast跟当前目标或Loc，真实MainTarget事件消费钟加double1.1f、零序号独立包/legacy展开跳过，Dead实体state非7量化每Update按创建序只吃首个2码预测；后台起止和事件保留即时接替，爪1/0橙色及首活反伤仅文字；5236点源场地，83模型19专项698全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage14BlobsInTheWoods/Stage14Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "3组件，群体DeadOrDestroyed与独立LastSongHint bool；Layout2Corners正式场地和64/12/8原遮挡轮廓分离，14756锁Actor位置，真实Finish撤销；NonZero多part原生视域、导航与世界全填充，后台激活/同帧交接/迟raw和取消/缺视角仍消费起止；每幕60552点源与实际世界MeshBuilder oracle，64模型/14专项/681全目录PASS，实机像素移动待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage14BlobsInTheWoods/Stage14Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "3组件，群体阶段及独立bool非列表计数；LayoutBigQuad正式内缩场地与64/4原遮挡域，锁Actor原点，maxRange0不造60圆；每幕60552点源和世界填充oracle，packet SourcePosition反例/双caster真实结束/取消代际/Seek/owner通过；纯Clipper2Lib归一非BMR桥，64模型/14专项/681全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage15TheMeNobodyNodes/Stage15.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "8组件10规则，Primary默认阶段/32边小场，14893锁Loc方向首Finish加3.6三段270扇环5.5/10.5/15.5全剩余Risky共享钟，14894-6跨source逐轴1角差0.05首匹配消费钟加0.6；视觉取消持久helper取消销毁推进，当前visual代际补正不串旧同钟序列；5普通AOE/14890仅打断、Shabti2Serpent1与橙色；20619点源oracle，64模型/14专项/681全目录PASS，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage13BeautyAndABeast/Stage13Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "构造攻略开战撤、26F5/26F6任意拉战及全部DeadOrDestroyed结束HP0不替Dead、固定Primary加全Vodoriga默认敌色无改优先级；14879 R7.4总120锁定扇与真实Finish；CFC623-Instance35013-T796本机名猩红死妖姬卡蜜拉；69模型/生产0错4既有警告/实际DLL669PASS含CircleBig5929点源oracle反Seek及owner，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage13BeautyAndABeast/Stage13Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "构造攻略及8战斗组件9AID，R5/R10组/R6/前42半宽4/10至20环；14888与14884任意Finish仍保新代时间边界；14951真实默认range10000锁Cast.Loc完整眼形瞳孔弧与PR末窗面向，15045仅Interrupt、14882原文整队伤害raw结束时钟及后台作用域；默认Primary阶段不等Succubus且橙色无改优先级；69模型/44专项/生产0错4既有警告/实际DLL669PASS含5929点小场地oracle，实机PR执行像素待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage11SomeLikeItExcruciatinglyHot/Stage11Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "仅一个构造Hints；2718任意同OID拉战/全DeadOrDestroyed结束HP0不替代Dead、全部同OID箭头、开战撤攻略；14583源未激活组件不造AOE伤害打断动作，仅活跃11场精确抑制该读条通用推断并隔离玩家未知动作其他act；CFC621-Instance35011-T796本机表；227共用模型/生产0错4既有警告/实际DLL659PASS，Seek关停owner已验，真实宿主像素待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage11SomeLikeItExcruciatinglyHot/Stage11Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "仅一个构造Hints，2719群体拉战全DeadOrDestroyed、HP0不替代Dead及全同OID箭头，四炸弹攻略开战撤；源14583枚举无组件不扩AOE/打断，精确通用抑制；Layout4Quads完整四孔源几何复用，预战显示/战斗正式边界独立；227共用模型/生产0错4既有警告/实际DLL659PASS含Pending/反Seek/机制关闭owner，真实像素宿主待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage12ThePlantomOfTheOpera/Stage12Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "仅一个构造Hints，IceSpikes/BombToss及下一幕攻略开战撤；271A默认Primary可选中进战及死亡销毁HP0结束不等同OID、全部271A箭头、已出生同OID候补可下一帧交接；14750仅枚举不造战斗组件；CFC622-Instance35012-T796及Name8103本机表；227共用模型/生产0错4既有警告/实际DLL659PASS，显示导航边界/Seek/owner已验实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage12ThePlantomOfTheOpera/Stage12Act2.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "五组件：构造Name攻略开战撤，14751 R16.96总120及14754 R46.96总60锁定扇，首次packet到raw锁点确认及演员转向不改锁；14752纯召唤提示、14753仅Stun完整caster代际时钟/Enemy资格保Pointless无自动技能；默认Primary结束、Roselet源Object橙色及1其他0优先级；227共用模型/生产0错4既有警告/实际DLL659PASS，真实像素宿主执行待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage04GentlemanPreferSwords/Stage04Act1.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "两提示组件/无AOE动作组件；CFC614-Instance35004-T796按本机表核对、25C8精确接管/25D2群体拉战与全DeadOrDestroyed完成、准备战斗文字/固定Primary/完整marker；64边形5183点源oracle，249集中模型/生产0错4既有警告/实际DLL628PASS，双视图/跨场尸体与旧Pending回血新生/Seek/owner已验，Act2保桥不扩打断，实机待验"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage05TheThreepennyTurtles/Stage05.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "单构造提示组件/战斗无组件；CFC615-Instance35005-T796/全部25CC任意拉战与全DeadOrDestroyed完成、真实R16.01379正32边形5183点源oracle、全部龟marker与固定Primary/旧Pending丢弃后回血不重建；249集中模型/生产0错4既有警告/实际DLL628PASS，双视图/跨场/Seek/owner已验，不增加驱散及自动动作，实机待验"
    if source.endswith("/Modules/Dawntrail/Quest/MSQ/TheWarmthOfTheFamily/AlphaAlligator.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/TheWarmthOfTheFamily.cs", "双组件/1244-CFC1009；84及17旧Actor引用/直接清槽/raw顺序与共享40562钟、首中央蜥蜴列表及优先级1窄矩形安全目标、Primary死亡保活及缓存4637独立结束；219集中模型/生产0错误4既有警告/实际DLL全目录619PASS、6643点源凹场oracle，显示普通导航Seek与owner已验，零长源NaN导航无定义不扩执行，真实执行待实机"
    if source.endswith("/Modules/Global/MaskedCarnivale/Stage01AllsWellThatStartsWell/Stage01.cs"):
        return "mp_native_offline_verified", "Presets/MaskedCarnivale/Entries/Stage01.cs", "战前Hints及IronJustice14199原生；共享796仅25BE接管/CFC610身份、R24.5正64边形5624点源oracle、任意群怪拉战/固定Primary/全DeadOrDestroyed完成、raw取消未知动作旧包及同ID新生；219集中模型/生产0错误4既有警告/实际DLL全目录619PASS，战前纯显示及战斗双视图导航Seek与owner已验，真实执行待实机"
    if source.endswith("/Modules/Global/Quest/FF15Collab/Iseultalon.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/Iseultalon.cs", "八组件/839-CFC647；两类R3塔/default钟/占员及Forbidden异常/首塔独立AI、重复Icon129旧引用、宽线原始动态姿态与消费钟、窄线危险色、销毁Finish先于同帧新塔；235集中模型/生产0错误4既有警告/实际DLL全目录616PASS、6084点源圆oracle，显示普通导航Seek与owner已验，真实执行待实机"
    if source.endswith("/Modules/Shadowbringers/Quest/Role/ToHaveLovedAndLost.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/ToHaveLovedAndLost.cs", "十一组件/十六动作、869-CFC672；六动作共享R3塔精确Loc首删除/已消费补正不复活、min1-max无限分摊、R6-R7分散、锁Loc径向10码击退不截墙严格免疫且源仅显示；235集中模型/生产0错误4既有警告/实际DLL全目录616PASS、4096点源圆oracle，显示普通导航Seek与owner已验，真实执行待实机"
    if source.endswith("/Modules/Dawntrail/Quest/Role/HeroesAndPretenders.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/HeroesAndPretenders.cs", "六激活组件；1218/CFC1001、20边形2916点源oracle、八次Flurry首逐轴匹配/实际施法者推进/三圈Risky、Gold恰二人与独立Acid导航、Arrow旧引用/同代补正及首存储预测钟；64集中模型/生产0错误4既有警告/实际DLL全目录613PASS，双视图导航Seek与owner已验，真实执行待实机"
    if source.endswith("/Modules/Stormblood/Quest/MSQ/TheTimeBetweenTheSeconds.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/TheTimeBetweenTheSeconds.cs", "双阶段六组件/五规则；685/CFC465、八顶点凹场4422点源oracle、P1可选性与P2真实列表结束、raw身份/同ID主怪重绑、ActorID0火圈锁点量化及阶段重播、迟到旧包屏障；54集中模型/生产0错误4既有警告/实际DLL全目录611PASS，双视图普通导航Seek与owner已验，真实执行待实机"
    if source.endswith("/Modules/Global/Quest/FF15Collab/MA-x.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/MAXQuest.cs", "三激活组件/三实际读条原生实现；野外141/OID252B精确接管、战前无导航场地及多实例候选、Noctis洋红与Trooper橙色、默认完成/新Create代际/wipe、FATE资格及1409禁DoT意图不扩大PR禁攻；43集中模型/生产0错误4既有警告/实际DLL全目录608PASS，双视图导航Seek与owner已验，实机待验"
    if source.endswith("/Modules/Stormblood/Quest/MSQ/HopeOnTheWaves.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/HopeOnTheWaves.cs", "八激活组件/七规则；757/CFC472区域阶段保活、真实50边旋转椭圆4623点源oracle、六AOE真实结束与独立自爆float倒计时FIFO、首Alphinaud完整Actor空槽历史、Adds全候选setter及坦克拉位意图原生实现；旧桥无自动拉位消费者不扩执行；43集中模型/生产0错误4既有警告/实际DLL全目录608PASS，双视图普通导航Seek与owner已验，任务Zone保桥，实机待验"
    if source.endswith("/Modules/Stormblood/Quest/MSQ/HisForgottenHome.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/HisForgottenHome.cs", "4激活组件/3规则；七顶点场地4292点源oracle、区域内Primary死亡及BattleEnded保活、同ID新代及旧引用、wipe屏障、Icon26独立5.1秒与任意1087Start清理、R6毒区Native主目标及cast/event/live交接、Isse目标完整priority原生实现；46集中模型/生产0错误4既有警告/实际DLL全目录594PASS，显示导航Seek与owner已验，实机待验"
    if source.endswith("/Modules/Shadowbringers/Quest/MSQ/ASleepDisturbed.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/ASleepDisturbed.cs", "8激活组件/6规则；双独立首次钟连线、Player/Buddy双向及旧引用、真实OpTether替换、raw/typed确认和销毁绕过收据、NPC分散分摊、R19.5方场及priority0原生实现；68集中模型及真实解算、生产0错误/4既有警告、实际DLL全目录588PASS，显示导航Seek与owner已验，任务交互保桥，实机待验"
    if source.endswith("/Modules/Dawntrail/Quest/MSQ/TheProtectorAndTheDestroyer/E1OtisOathbroken.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/OtisOathbroken.cs", "9激活组件/10规则；精确20边形、玩家InCombat拉战、前6锥与共享圆组、Rush前4显示/前2导航/动态黄色、99排序及原始起点补正、NPC站位原生实现；68集中模型及真实解算、生产0错误/4既有警告、实际DLL全目录588PASS，双视图Seek与owner已验，4349和任务交互保桥，实机待验"
    if source.endswith("/Global/HallOfTheNovice/NoviceTactical.cs"):
        return "mp_native_offline_verified", "Presets/HallOfTheNovice/Entries/NoviceTactical.cs", "33激活组件/28读条规则/19完整Native效果与三区域入口原生实现；独立标记/五击追踪/环FIFO/Surge与Fan前缀/双塔/57及84连线/四独立径向击退/10000凝视PR面向；raw事件收据及旧Actor冻结；78专项模型/493集中模型分批及失败单跑通过、生产0错误/实际DLL583PASS、入口226；显示导航Seek与owner已验，交互仅保留源意图不扩大旧消费，真实宿主执行待实机"
    if source.endswith("/Endwalker/FATE/Chi.cs"):
        return "mp_native_offline_verified", "Presets/Fates/Entries/Chi.cs", "六组合两段FIFO/首段导航与轴带、创建Bunker/Bomb严格风险及显示窗口、真实Finish及完整Native消费、动态原目标死刑原生实现；同钟多代补正/创建OID代际/Reset补播已验；623集中模型/生产0错误/实际DLL573PASS，双视图导航Seek与owner已验，实机待验"
    if source.endswith("/Dawntrail/FATE/MicaTheMagicalMu.cs"):
        return "mp_native_offline_verified", "Presets/Fates/Entries/MicaTheMagicalMu.cs", "五槽Draw首Actor与空槽/缓存晋升/CardTrick风险、Flourish首对交换/前三pizza/前四hoop、四Rolling原count时钟全Risky及完整Native FIFO原生实现；真实cast引用与创建代际已验；623集中模型/生产0错误/实际DLL573PASS，双视图导航Seek与owner已验，实机待验"
    if source.endswith("/Dawntrail/FATE/TheSerpentlordSeethes/Ttokrrone.cs"):
        return "mp_native_offline_verified", "Presets/Fates/Entries/Ttokrrone.cs", "八激活组件原生实现；真实48边形/4225点源oracle及marker Clamp、四Tempest/四Sandspout、六Swallow含38643、strict4.5连续球前缀、7或4击旋转真实Finish及独立float/double时钟和同count缓存；623集中模型/生产0错误/实际DLL573PASS，双视图导航Seek与owner已验，实机待验"
    if source.endswith("/Shadowbringers/FATE/Formidable.cs"):
        return "mp_native_offline_verified", "Presets/Fates/Entries/Formidable.cs", "十二组件原生实现；源本地玩家R30显示/strict轴差5更新缓存方场分离、七击真实效果消费、Source图标独立min2分摊、创建锁点充能与强制导弹标记、SteamDome15原模型仅投影、1269原始Stay诊断不扩大控制；600集中模型/生产0错误/实际DLL562PASS，双视图及既有导航/Seek/owner已验，世界圆裁剪和真实宿主执行待验"
    if source.endswith("/Shadowbringers/FATE/Archaeotania.cs"):
        return "mp_native_offline_verified", "Presets/Fates/Entries/Archaeotania.cs", "十五组件/十普通几何原生实现；严格slot0拉战/半宽29方场、Source图标独立min8分摊与Native真实主目标清理、动态R5硬障碍、Forward48原始击退模型按开始顺序连续投影且仅显示；raw/packet/未知动作交接与代际、dead caster/viewer、严格免疫及owner已验；587集中模型/生产0错误/真实DLL全目录集中回放，双视图和当前导航离线已验，真实物理与宿主执行待实机"
    if source.endswith("/Endwalker/FATE/Daivadipa.cs"):
        return "mp_native_offline_verified", "Presets/Fates/Entries/Daivadipa.cs", "十组件/六普通几何原生实现；半宽24.5方场/strict25源slot0拉战，双球队列整体Reverse/严格前缀/前8原时钟晋升，持久Actor顺序、当前CastInfo单体与+1延迟全屏Native效果、四方向2秒6.6强制行进模型/完整隐藏Lit与首半圆危险集合；587集中模型/生产0错误/真实DLL集中回放，双视图/当前导航/Seek/owner已验，行进仅显示不扩PR执行，实机待验"
    if source.endswith("/Global/HallOfTheNovice/NoviceTank04.cs"):
        return "mp_native_offline_verified", "Presets/HallOfTheNovice/Entries/NoviceTank04.cs", "单组件原生实现；首对象绑定/不可选不跳过/完成下一轮Pending逆序晋升、targetable-only拉战、全1564合法候选禁攻/Pointless保护、恰三全对象bbox弱Goal及严格距1职业null-target动作意图；弱Goal/动作不扩大旧消费边界，592集中模型/生产0错误/实际DLL557PASS，双视图/Seek/owner清理已验，真实PR执行待实机"
    if source.endswith(tuple(f"/Global/HallOfTheNovice/{name}.cs"
                             for name in ("NoviceDPS03", "NoviceDPS05", "NoviceBasicFinal"))):
        return "mp_native_offline_verified", f"Presets/HallOfTheNovice/Entries/{module}.cs", "三个单组件原生迁移；持久首角斗士指示、全部增援/同OID partial setter、Pointless与NPC队伍基础优先级、活跃模块不套auto无敌；精确R20场地与源默认Primary双端绘制、初见HP0及同ID新代；568集中模型/生产0错误/真实DLL全目录541PASS，入口216，Seek/开关/owner清理已验；无新增禁攻/停手或特殊移动，PR真实选敌及最终像素待实机"
    if source.endswith(tuple(f"/Dawntrail/TreasureHunt/VaultOneiron/{name}.cs"
                             for name in ("VaultYan", "Hexapod"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/VaultOneiron.cs", "十五组件/十六规则原生实现；Yan袋塔坐标FIFO/创建顺序/跨OID旧帧屏障及Rush锁原点和长度补正；Hex正负Pole/矿硬障碍/状态参数与真实Lose/逐Actor首次顺序/Bomb死亡复活/强制行进模型；436集中模型、生产0错误、实际DLL536PASS及最终专项，双视图/当前导航/Seek/owner已验，特殊移动未扩执行，实机待验"
    if source.endswith(("/Dawntrail/Hunt/RankS/ArchAethereater.cs", "/Dawntrail/Hunt/RankS/Sansheya.cs", "/Dawntrail/Hunt/RankA/UrnaVariabilis.cs")):
        return "mp_native_offline_verified", "Presets/Hunts/Entries/SimpleHunts.cs", "十九组件/四十三读条及六Effect原生规则；Arch全局Finish双段FIFO/独立冷热、Sans前二引用Risky三段真实效果FIFO/动态冲锋、Urna正负磁力动态主怪与静态AOE/独立结束/专用导航；原始状态槽序和队伍帧序/packet收据/销毁代际已验；436集中模型、生产0错误、实际DLL536PASS及最终专项，双视图/导航/Seek/owner清理，StayMove诊断与磁力投影不扩执行，实机待验"
    if source.endswith(tuple(f"/Dawntrail/TreasureHunt/VaultOneiron/{name}.cs"
                             for name in ("OldBitterEye", "MobileFortress"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/VaultOneiron.cs", "二十三激活组件/三十六消费规则原生实现；Bitter全局预告/精确中心/旧读条剩余时间封顶与7.1延迟、50拉近min4.9仅显示及免疫；Fortress三套队列恰8扩展/IV复位、Quiet精确3.5与方向AND前缀、Systematic仅16排序及单向Risky/Danger/全局Finish；两动态矩形真实Native效果消费及分散6/7、奖励优先级；406集中模型/生产0错误/实际DLL全目录520PASS，双视图/当前导航/Seek/owner清理离线已验，实机待验"
    if source.endswith(tuple(f"/Dawntrail/TreasureHunt/VaultOneiron/{name}.cs"
                             for name in ("Paeonia", "SpiritOfThunder"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/VaultOneiron.cs", "十九激活组件/三十五消费规则原生实现；Paeonia独立正反双环/源锁点与消费钟2、八项前四/默认10000凝视PR面向；Spirit普通八项前四及高压四项前三独立、首黄全Risky、六创建beam原量化位置40x10/+7.7与任意Finish全清；动态目标圈6/Finish-only、两类分散及独立目标/类型/判定伤害预测、源奖励R7；398集中模型/生产0错误/实际DLL全目录511PASS，后续520集中补强预测类型目标时钟和Native效果保留，双视图/当前导航/Seek/owner清理已验，实机待验"
    if source.endswith(tuple(f"/Dawntrail/TreasureHunt/CenoteJaJaGural/{name}.cs"
                             for name in ("GoldenMolter", "Room1"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/CenoteJaJaGural.cs", "二十六激活组件/三十七消费规则原生实现；Crypsis真实Start与任意3997 Lose对账、动态9码进入约束/销毁主引用冻结、Sprint仅intent；创建池量化R17/default钟/完整ushort4全局FIFO、光线前四前二黄；Room1真实组合场地3186点oracle/12trash启动/原生state7结束、动态宽3冲锋Finish消费；390集中模型/生产0错误/实际DLL全目录505PASS，颜色后续按源默认Danger补正并包含520集中回归，双视图/当前导航/身份代际/Seek/owner清理已验；实机待验"
    if source.endswith(tuple(f"/Endwalker/TreasureHunt/TheShiftingGymnasionAgonon/{name}.cs"
                             for name in ("GymnasiouAcheloios", "Hippomenes", "Narkissos"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingGymnasion.cs", "三十激活组件/五十规则原生实现；双锤绝对角及四锤配对/真实Finish消费钟、四种Blaster顺序与六动作Native全局FIFO、仅首导航和R5中心约束；Sap累计五次/任意Finish、四方向2秒6.6强制行进/只查Sap末落点及迷乱诊断；231集中模型、生产0错误及实际DLL全目录495PASS，双视图/源当前导航/PR凝视/身份代际/旧raw屏障/Seek/owner清理已验，不扩强制行进或迷乱执行；实机待验"
    if source.endswith(tuple(f"/Shadowbringers/TreasureHunt/TheShiftingOubliettesOfLyheGhiah/{name}.cs"
                             for name in ("SecretCladoselache", "DaenOseTheAvariciousTyphon"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingOubliettes.cs", "十九激活组件/二十一规则原生实现；Clado双单槽配对六击全局效果FIFO/2.1消费钟，Typhon创建中心单圈14.3及双31击旋转14.5/1.1、隐藏期间推进和轴角匹配；动态宽5冲锋、分散/精确八人分摊及仅显示20码撞墙击退；204集中模型、生产0错误及实际DLL全目录476PASS，双视图/当前导航/切人/Seek/owner清理离线已验，实机待验"
    if source.endswith(tuple(f"/Shadowbringers/TreasureHunt/TheShiftingOubliettesOfLyheGhiah/{name}.cs"
                             for name in ("SecretKeeper", "DaenOseTheAvariciousUltros", "DaenOseTheAvariciousEchidna"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingOubliettes.cs", "三十三激活组件/四十二规则原生实现；Keeper锥与20码拉近独立/首槽hitbox起手缓存/max1有效位移、精确1.4d毒区三路及全同OID R12常驻顺劈；Ultros20码撞墙/水圈方向独立导航与免疫、R8显示R9分散；Echidna全局动态凝视槽/跨来源Finish/原目标代际冻结/PR面向、精确八人分摊、VoidStream expected99前四/晋升；193集中模型/生产0错误/实际DLL全目录467PASS，双视图/导航/Seek/owner清理；实机待验"
    if source.endswith(tuple(f"/Dawntrail/TreasureHunt/VaultOneiron/{name}.cs"
                             for name in ("Gwyddneu", "GreatGimmeCat", "VaultRoadripper", "Fastitocalon"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/VaultOneiron.cs", "三十二激活组件/五十一规则原生实现；Violet前四插入FIFO、真三角Prism八项源快排、Uplift十二/十六项全显示与逐项F-3风险/前四色；创建球锁点+7.9且Electrify全清、beam世界Z-21/锁向+7.7且每四Finish晋升；Tremblor三段轴向匹配/消费钟+3；四动态Finish bait含冲锋二维实时长度、源死亡隐藏复活/销毁冻结；Roadripper尸体AllDestroyed/首独立缓存及Wheel原目标FIFO；179集中模型/实际DLL全目录455PASS，双视图/导航/Seek/owner清理；实机待验"
    if source.endswith(tuple(f"/Endwalker/TreasureHunt/TheShiftingGymnasionAgonon/{name}.cs"
                             for name in ("GymnasiouPithekos", "GymnasiouStyphnolobion", "GymnasiouMeganereis"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingGymnasion.cs", "共二十六激活组件/三十九规则原生实现；Source111逐条六秒R18诱导及首目标R17.5、32212 Start清理；中心量化两段地震F+.5/Finish消费钟+2且忽略helper朝向；动态R60全30度EarthShaker真实Native source FIFO及目标Raidwide预测；20码撞墙击退仅投影、免疫外保留Hydrobomb方向导航/首KB时钟、R8显示R9分散导航target FIFO；164集中模型/生产0错误/实际DLL全目录439PASS，双视图/真实结束/切人/Seek/owner清理，实机待验"
    if source.endswith(tuple(f"/Shadowbringers/TreasureHunt/TheShiftingOubliettesOfLyheGhiah/{name}.cs" for name in ("SecretDjinn", "SecretWorm"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingOubliettes.cs", "Djinn九组件/八规则和Worm七组件/九规则原生实现；25码径向撞墙击退仅显示/提示、免疫/独立来源/真实结束；Source图标逐条五秒诱导R10及首目标R17.5导航，Start全清；创建圈锁点加5.7秒且保留销毁历史，任意21715真实Finish全局FIFO；显式销毁/同ID新代/旧帧屏障，155集中模型/实际DLL全目录429PASS、双视图/导航/切人/Seek/owner清理，实机待验"
    if source.endswith("/Endwalker/TreasureHunt/TheShiftingGymnasionAgonon/LyssaChrysine.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingGymnasion.cs", "八组件/十一规则原生实现；创建柱锁点加3.7秒且任意32315真实Finish全清，显式销毁/新代屏障；双同心队列独立中心量化锁点/F+.5首判定/逐轴匹配/Finish消费钟+2，helper朝向不参与，八人精确分摊；155集中模型及活视觉已消费补正定向、实际DLL全目录429PASS，双视图/导航/切人/Seek/owner清理，实机待验"
    if source.endswith(tuple(f"/Dawntrail/TreasureHunt/CenoteJaJaGural/Room{room}.cs" for room in (2, 3, 4))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/CenoteJaJaGural.cs", "三十二激活组件/五十六读条规则原生实现；按房间trash存在启动、不筛死亡/可选/战斗，原房间对象state7或销毁结束，同ID换OID不替代；保留独立Start锁点/方向/判定和真实结束，三真实组合场地/最终中心及每房3186点源oracle、完整trash/奖励priority/洋红且不画房间对象；143集中模型、实际DLL全目录418PASS，双视图/导航/短取消/切人/逆向Seek/owner清理；未激活吸引/击退不扩控制，实机待验"
    if source.endswith(tuple(f"/Stormblood/TreasureHunt/TheShiftingAltarsOfUznair/{name}.cs"
                             for name in ("AltarAiravata", "AltarKelpie"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingAltars.cs", "共十九激活组件/十九消费规则原生实现；Airavata Icon Source单槽覆盖/动态DirForward二十码撞墙击退与Buffet首读条诱导独立，保留Primary锥心/Source旋转/target-centered文字不对称及无额外伤害预测；Kelpie水球创建锁量化位置加8.6秒、死亡/空闲销毁/到期保留至13443真实结束，径向击退与免疫仍生效的场地中心水球方向导航分离；134集中模型、实际DLL全目录412PASS、双视图/导航/引用冻结/代际/取消/Seek/owner清理；真实物理与宿主执行待验"
    if source.endswith(tuple(f"/Stormblood/TreasureHunt/TheShiftingAltarsOfUznair/{name}.cs"
                             for name in ("AltarDullahan", "TheWinged"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingAltars.cs", "十激活组件/十二规则各自原生实现；保留二十码径向击退原始来源代际/起手锁点/判定/墙截断/免疫/真实结束，Dullahan插入顺序串联与TerrorEye-only落点提示、恰好八人分摊，Winged首个有效锥内击退及Feather矩形；KB源无导航仅显示，普通危险/分摊导航，奖励All与优先级完整；125集中模型、实际DLL全目录407PASS、取消/销毁/切人/逆向Seek/owner清理验证；实机待验"
    if source.endswith("/Endwalker/TreasureHunt/TheExcitatron6000/LuckyFace.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/Excitatron.cs", "CFC819双向核对Territory1000；十三激活组件/十七规则、源32边形入口差集及最终AABB中心、真实helper独立读条及Fake/MerryGoRound边界、R6显示/R7分散导航与原目标FIFO/引用冻结/死亡复活、源单体/全屏及奖励All/priority原生实现；117集中模型及实际DLL全目录401PASS，源场地3186点对照、双视图/导航/Seek/owner清理验证；实机待验"
    if source.endswith("/Stormblood/TreasureHunt/TheHiddenCanalsOfUznair/Airavata.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/HiddenCanals.cs", "CFC276双向核对Territory725；七激活组件/十一规则、真实三形状并集减入口及最终AABB中心、2064常驻顺劈与施法中/本人源队伍方向诱导、全部同OID主怪标记、完整16OID All和奖励优先级原生实现；未激活小怪类不接管，117集中模型及实际DLL全目录401PASS，源场地3186点对照、双视图/导航/Seek/owner清理验证；实机待验"
    if source.endswith("/Stormblood/TreasureHunt/TheLostCanalsOfUznair/CanalIcebeast.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/LostCanals.cs", "CFC268双向核对Territory712；七激活组件/六规则、真实并集减入口场地、1EBF常驻顺劈/源队伍诱导、9557默认10000范围锁点凝视/眼睛/瞳孔/视角弧与PR面向及回放执行隔离、实际R6 Freezeover与奖励All原生实现；117集中模型及实际DLL全目录401PASS，源场地3186点对照、双视图/导航/真实结束/Seek/owner清理验证；实机待验"
    if source.endswith(tuple(f"/Shadowbringers/TreasureHunt/TheDungeonsOfLyheGhiah/{name}.cs"
                             for name in ("Alichino", "Goliath"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/DungeonsOfLyheGhiah.cs", "CFC688双向核对Territory879；二十一唯一激活组件/二十九规则，130世界顶点凹场及AABB中心、真实独立读条、8人精确分摊目标FIFO/引用冻结/死亡复活、EventState-only原位置R8硬障碍、AllDeadOrDestroyed奖励与优先级原生实现；110集中模型及实际DLL全目录391PASS，源场地2964点对照、双视图/导航/Seek/owner清理验证；未激活Fount/吸引及HeatGaze凝视不扩控制；实机待验"
    if source.endswith("/Dawntrail/TreasureHunt/VaultOneiron/GildedSentry.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/VaultOneiron.cs", "七激活组件、固定方场、锁起手几何及观察结束、动态单体/全队预测、奖励怪优先级和洋红方向标记、All组生命周期原生迁移；模型及实际DLL覆盖双视图/导航、原桥八槽、Pointless与高差/FATE顺序、真实raw更正、逆向Seek和owner清理；实机待验"
    if source.endswith("/Dawntrail/TreasureHunt/VaultOneiron/VaultGargantuan.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/VaultOneiron.cs", "入口主OID4898；九激活组件/十四规则、固定方场及R15实际Scoop、Mash延迟原目标FIFO、全队预测、奖励优先级/洋红和全部trash标记原生实现；AllDestroyed保留尸体及首489A缓存独立死亡/销毁结束，检查先于首次缓存，同ID新代不重绑、packet DTO替换不漏标；模型及实际DLL验证双视图/导航/Seek/owner清理；未激活Inhale不扩吸引；实机待验"
    if source.endswith(tuple(f"/Dawntrail/TreasureHunt/VaultOneiron/{name}.cs"
                             for name in ("VaultBat", "VaultFluidSoul", "VaultWindSpirit"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/VaultOneiron.cs", "二十八激活组件/四十三规则；三入口小怪与首个独立缓存Boss、AllDestroyed尸体/代际及首次缓存顺序原生实现；三动态诱导死刑保留原来源/目标引用、销毁冻结/死亡清理、原八槽队友方向导航、列表首项伤害时钟及Native按source首项消费；取消保留、同代补正不复活已消费项、缺Actor保留槽位预测、奖励priority差异经102模型与实际DLL双视图/导航/Seek/owner集中验证；无额外特殊移动执行；实机待验"
    if source.endswith(tuple(f"/Shadowbringers/TreasureHunt/TheShiftingOubliettesOfLyheGhiah/{name}.cs"
                             for name in ("SecretBasket", "SecretPorxie"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingOubliettes.cs", "十八激活组件/二十八规则；Basket三段锁位锁向、首项轴向/角度匹配及处理时钟Finish+1.1，延迟全屏唯一代际时钟仅Native效果清；Porxie四爆三圈、原位置状态/量化输出、异来源首项方框匹配、实际效果位置及处理时钟+4.5、future缓存和取消销毁保留；同代原点补正/旧来源不可回滚或复活、普通组件/奖励All经88项模型与实际DLL双视图/导航/逆向Seek/owner集中验证；源无激活击退吸引不扩执行；实机待验"
    if source.endswith("/Shadowbringers/TreasureHunt/TheShiftingOubliettesOfLyheGhiah/FuathTroublemaker.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingOubliettes.cs", "五激活组件/五规则；R6精确8人分摊保留原目标引用/销毁冻结/死亡隐藏复活、目标FIFO及真实结束，R3同伴/满员拒绝/重叠目标R12避让/任一合法圈导航，死标记者显示与Active导航分离；十字臂40半宽2.5、动态单体/Calls adds、All/奖励经模型及实际DLL验证双视图/导航/Seek/owner清理，无额外Shared预测或源未激活动作；实机待验"
    if source.endswith(tuple(f"/Stormblood/TreasureHunt/TheShiftingAltarsOfUznair/{name}.cs"
                             for name in ("Hati", "AltarMandragora", "TheGreatGoldWhisker"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingAltars.cs", "十四激活组件、48边场地和中心轴投影例外、锁起手AOE/真实结束、奖励怪优先级及洋红标记原生迁移；两Delayable按捕获源槽与原目标FIFO/Native MainTarget清理，取消和销毁保留队列，raw真实变化与packet同代更正隔离；模型及实际DLL验证双视图/导航、源八槽、代际、反向Seek和owner清理；未激活凝视及变身不扩接管；实机待验"
    if source.endswith(tuple(f"/Stormblood/TreasureHunt/TheShiftingAltarsOfUznair/{name}.cs"
                             for name in ("AltarSkatene", "AltarBeast", "AltarArachne", "TheOlderOne"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingAltars.cs", "三十八激活组件/四十六规则原生迁移；全Matanga常驻顺劈在读条中保持，真实R9.42轮廓与非目标避让、目标本人的源八槽R100队友方向约束分离；三延迟单体保留原目标FIFO/取消历史且效果先到不残留预测；两默认10000凝视、独立三环及不可选Idol几何、奖励All/priority/颜色通过模型和实际DLL集中回归；未激活视觉和特殊移动不扩接管；实机待验"
    if source.endswith(tuple(f"/Stormblood/TreasureHunt/TheShiftingAltarsOfUznair/{name}.cs"
                             for name in ("AltarChimera", "AltarDiresaur", "AltarTotem"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingAltars.cs", "三十二激活组件/二十四规则原生迁移；Icon23来源身份、原位置R6/R10诱导、首目标R17.5导航、原八槽队友避让、死亡保留/销毁冻结及同ID新代显示与引用身份分离；真实Start恰一次/三次清全表，同代packet不重数、raw真实变化重启；毒区cast/native主目标/event/live三路及EventState过滤、每轮首项交接；Chimera两Interrupt意图和文字保留、不扩自动打断，Languorous为普通扇；共享Matanga/延迟单体/预测及All奖励通过模型与实际DLL双视图/导航/Seek/owner集中验证；实机待验"
    if source.endswith(tuple(f"/Endwalker/TreasureHunt/TheShiftingGymnasionAgonon/{name}.cs"
                             for name in ("GymnasiouMandragoras", "GymnasiouLeon", "LampasChrysine"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingGymnasion.cs", "十五激活组件/二十四读条、48边场地、三种当前CastInfo单体预测、Leon实际R12、奖励怪差异优先级与颜色/All生命期原生迁移；Lampas前四插入FIFO全部导航/总数大于二时前二危险色、隐藏项晋升及文字、取消/销毁/同ID重建/同代补正/逆向Seek和owner清理通过模型与实际DLL；无源特殊移动不扩执行；实机待验"
    if source.endswith(tuple(f"/Endwalker/TreasureHunt/TheShiftingGymnasionAgonon/{name}.cs"
                             for name in ("GymnasiouTigris", "GymnasiouSatyros", "GymnasiouTriton", "GymnasiouSphinx"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingGymnasion.cs", "二十八激活组件/三十九规则、48边场地、动态单体/全屏预测、奖励优先级/颜色及All生命期原生迁移；凝视眼睛/视角弧及PR面向保留窄安全缝；无过滤R4硬障碍；R5毒区cast/native主目标或包落点/event/live及每轮首项交接；R6显示/R7分散目标FIFO、销毁冻结与死亡复活；模型和实际DLL覆盖导航/双视图、当前对象采样、逆向Seek及owner隔离；未扩未激活拉近/囚禁；实机待验"
    if source.endswith(tuple(f"/Shadowbringers/TreasureHunt/TheShiftingOubliettesOfLyheGhiah/{name}.cs"
                             for name in ("SecretUndine", "SecretSwallow", "SecretPegasus", "GreedyPixie"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingOubliettes.cs", "三十五激活组件/五十读条、固定48边场地、分身独立时钟及锁起手几何、动态单体/全队预测、四套奖励优先级与All/辅助体排除原生迁移；Swallow仅激活九组件且21719圆21720环，BodySlam不扩击退；模型及实际DLL验证未激活动作接管边界、不可选辅助来源、双视图/导航、当前时钟、源八槽九人截断与死亡空洞、逆向Seek及owner清理；实机待验"
    if source.endswith(tuple(f"/Shadowbringers/TreasureHunt/TheShiftingOubliettesOfLyheGhiah/{name}.cs"
                             for name in ("SecretKorrigan", "SecretSerpent"))):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingOubliettes.cs", "十四激活组件/二十二规则、源奖励优先级/颜色及All生命周期原生迁移；Korrigan默认10000凝视/双视图/PR面向及原目标MainTarget延迟FIFO，Serpent独立R8读条/R7.5仅EventState过滤实时硬障碍/动态单体；模型和实际DLL验证观察结束、销毁历史、双视图/导航、逆向Seek及owner清理；未激活吸引不扩执行；实机待验"
    if source.endswith("/Endwalker/TreasureHunt/TheShiftingGymnasionAgonon/GymnasiouMegakantha.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/ShiftingGymnasion.cs", "八激活组件/十二读条及三动作真实效果原生迁移；32242锁R40半圆/新Start覆盖但不重置全局五效果计数、取消和销毁保留、第五次清零、旧代补正不覆盖后源或复活已结算状态；33015/33016只计数及来源级通用躲避压制不建新AOE；动态单体、全部rest标记及奖励All通过模型与实际DLL集中回归/Seek/owner清理；实机待验"
    if source.endswith("/Dawntrail/TreasureHunt/CenoteJaJaGural/BullApollyon.cs"):
        return "mp_native_offline_verified", "Presets/TreasureHunt/Entries/CenoteJaJaGural.cs", "十一激活组件/十八规则、独立4/11/2.5秒读条、当前单体/全屏预测、七奖励优先级/颜色及All生命期原生迁移；32边形减入口矩形并按差集AABB居中，源运行库2025点Contains及clamp对照通过；模型和实际DLL覆盖双视图/导航、真实结束、机制开关、逆向Seek和owner清理；未扩传送/吸引及其他房间接管；实机待验"
    if "/Hunt/" in source and module == "Aglaope":
        return "mp_native_offline_verified", "Presets/Hunts/Entries/SimpleHunts.cs", "八激活组件/七规则；Sonata锁R16.2单槽及done跨Start，真实native八槽raw/原TargetIndex/全世界pending状态/首任意状态ACK/原槽确认/严格三秒保留；Raid0等待不随视角，Finish不清圈；独立Away10/R30/严格免疫KB仅显示与危险文字，无新增导航或执行。首raw权威与NPC饱和时钟、未认领读条替换、显式销毁及接收者同ID新代均已验证；687集中模型、生产0错4既有警告、实际DLL全目录与强化专项通过，显示数据/真实Sonata解算/Seek/owner及旧录像缺失诊断已验；实机待验"
    for filename, entry in [
        ("DD60TheBlackRider.cs", "PalaceBlackRider"),
        ("DD70Yaquaru.cs", "PalaceYaquaru"),
    ]:
        if source.endswith(f"/Heavensward/DeepDungeon/{filename}"):
            return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅Boss机制，禁止深宫道中流程自动化；真实593/594区域核表，五/四组件原生迁移。BlackRider动态原引用冲锋/独立起读原点及队伍槽25撞墙击退/免疫门外方向约束/双视图落点与三路毒池，Yaquaru激活时捕获池引用/严格评分模型/原始Heavy四槽及逐副本Lose-Gain对账；Reset真实raw基线/缺视角同帧换目标和首饱和raw已补。687集中模型、生产0错4既有警告、两场各5772点源oracle、实际DLL专项与全目录exit0；显示/实际导航/Seek/owner及楼层共存已验，弱Goal及驱散不扩大执行，实机待验；见NativePalaceBosses.spec.md"
    if "/Hunt/" in source and module == "ForgivenRebellion":
        return "mp_native_offline_verified", "Presets/Hunts/Entries/SimpleHunts.cs", "Blizzard三候选与共享缓存、七次真实Finish旋转、SourceId图标配对/量化锁点及六次Effect旋转、每owner行进历史与两普通组件首项落点均原生迁移；模型及实际DLL验证精确时钟/参数、仅raw时长改变、代际更正、活动owner/helper销毁、显示/导航分离、逆向Seek及回放控制隔离；源行进仅显示提示，不新增执行；实机待验"
    if "/Hunt/" in source and module == "Sugriva":
        return "mp_native_offline_verified", "Presets/Hunts/Entries/SimpleHunts.cs", "九读条与九激活组件；Twister独立单槽20码击退/R8双视图与min8max8分摊导航、动态Butcher效果按来源FIFO及首项Tankbuster时钟、Prey累加/F+1.1/恰第二投石Start/Chocobo和raw事件Lose收据原生迁移；同帧Destroy先于新Start、各actor读条先于状态、helper补播、精确参数/严格免疫/引用代际/切人隔离/逆向Seek/owner清理通过模型及实际DLL；源无击退逆推导航或原生动作执行，不扩范围；实机待验"
    if "/Hunt/" in source and module in {
        "QueenHawk", "TheRaintriller", "Ker", "Gunitt", "AtticusThePrimogenitor", "Heshuala", "Ihnuxokiy", "Neyoozoteel", "Nechuciho",
        "ForgivenPedantry", "Ixtab", "Keheniheyamewi",
        "ForgivenRebellion",
        "KerShroud", "CrystalIncarnation", "Gajasura", "Orghana", "OPoorestPauldia", "ArchEta",
        "Hulder", "ForgivenGossip", "BoneCrawler", "Okina", "Angada", "Gamma", "LunatenderQueen",
        "Baal", "Huracan", "Grassman", "Maliktender", "FanAil",
        "Starcrier", "Storsie", "MoussePrincess", "Ophioneus", "Ruminator", "Sphatika", "Gurangatch", "Burfurlur",
        "Minerva", "Armstrong", "Supay", "TheMudman", "Petalodus", "LilMurderer", "Nuckelavee",
        "Rusalka", "Sugaar", "Aegeiros", "Nariphon", "Yilan", "NarrowRift", "SallyTheSweeper", "Tarchia",
        "Yehehetoauapyo", "RraxYitya", "Pkuucha", "TheForecaster", "KirlirgerTheAbhorrent", "Tyger", "CatsEye",
    }:
        return "mp_native_offline_verified", "Presets/Hunts/Entries/SimpleHunts.cs", "62模块432条读条及实际后续判定原生迁移；连续队列/双视图/PR凝视/热病停手移动/方向错乱/目标诱导分散/旋转十字/原生主目标/拉动投影/常驻顺劈/分摊截止时序/强制行进/记录逆序/Tarchia构造预览/取消后续、Omen方向缓存、Wingblade实际侧数、Pkuucha完整FIFO及隐藏R14、Forecaster气候替换、Kirlirger无限分摊、Tyger尾锥绘制导航分离、CatsEye两组件分摊及动态原始首项凝视、QueenHawk状态清圈与三秒行进、Raintriller辅助来源与三段FIFO、Ker逐帧PR停手禁读条取消施法及MP移动暂停、Gunitt原槽禁入mask及Shared聚合/死亡队首/真实Finish、Atticus喊话锁点及双风险吐息/辅助体FIFO、Heshuala几何匹配/真实Finish/冻结十字/未确认预测撤销、Ihnuxokiy效果队列/三秒行进/单体预测、Neyoozoteel全局索引三连/八击十字/目标FIFO、Nechuciho四段全局索引/前二风险晋升、Pedantry双段/动态Fever/Native主目标Witch/结束目标、Ixtab双重咏唱/组件目标FIFO/Doom转移对账、Slippery独立起点/全Risky队列/五秒行进窗口、公共按演员顺序补播及各owner输入基线均通过模型及实际DLL回放；实机待验"
    for filename, entry in [
        ("DD80Gudanna.cs", "PalaceGudanna"),
        ("DD90TheGodmother.cs", "PalaceGodmother"),
    ]:
        if source.endswith(f"/Heavensward/DeepDungeon/{filename}"):
            return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅Boss机制，不含深宫道中流程自动化；真实595/596区域核表，Gudanna八次native效果循环/7099锁存/原位置全Tornado硬障碍/构造攻略与缺视角历史，Godmother创建锁点10秒/任意7106真实Finish全清/首Giddy禁攻及四点重复索引/动态顺劈/灰炸弹priority5与独立DoT意图；weak0.5和10精确模型保留但不扩大旧MP导航。505集中模型、生产0错4既有警告、两场各5772点源oracle、实际DLL专项和全目录889条PASS/exit0；Director卸载/旧实体不重启/死亡缺视角/Seek/owner及楼层共存已验，实机待验；见NativePalaceBosses.spec.md"
    for filename, entry in [
        ("DD20Spurge.cs", "PalaceSpurge"),
        ("DD120Kirtimukha.cs", "PalaceKirtimukha"),
        ("DD100NybethObdilord.cs", "PalaceNybeth"),
    ]:
        if source.endswith(f"/Heavensward/DeepDungeon/{filename}"):
            return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅接管Boss；本机真实区域核表，双植物顺劈全来源/未知读条/蜂priority与独立禁DoT意图/当前NPC预测钟，Nybeth五激活动作/原引用目标圆/首存储预测钟/当前队伍mask/迟packet与raw代际/构造攻略loaded-pending-Director生命周期；场地实际源5772或5694点oracle、463集中模型、生产0错4既有警告、实际DLL专项与全目录exit0；双视图数据/生产导航/Seek/owner及楼层共存已验，禁DoT执行按总规格暂缓，实机待验；见NativePalaceBosses.spec.md"
    for filename, entry in [
        ("DD10PalaceDeathgaze.cs", "PalaceDeathgaze"),
        ("DD110Alicanto.cs", "PalaceAlicanto"),
        ("DD50EddaBlackbosom.cs", "PalaceEdda"),
        ("DD40Ixtab.cs", "PalaceIxtab"),
        ("DD140AhPuch.cs", "PalaceAhPuch"),
        ("DD150Tisiphone.cs", "PalaceTisiphone"),
        ("DD30Ningishzida.cs", "PalaceNingishzida"),
        ("DD130Alfard.cs", "PalaceAlfard"),
    ]:
        if source.endswith(f"/Heavensward/DeepDungeon/{filename}"):
            return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "仅接管Boss；精确场地/来源级通用躲避/观察结束/双视图已通过模型及实际DLL回放；含凝视、多路毒圈交接、顺劈诱导、四落圈后回中及Tisiphone职业优先级/滚动僵尸规划；楼层Zone会话持续保留；实机待验"
    if source.endswith("/Heavensward/Quest/MSQ/DivineIntervention.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/DivineIntervention.cs", "七组件及精确胶囊差集、锁起点冲锋、双Boss联合生命周期、铁链选敌及有色标记已通过模型和实际DLL回放；实机待验"
    if source.endswith("/Heavensward/Quest/Job/Dragoon/DragoonsFate.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/DragoonsFate.cs", "四AOE及精确四边形、Prey最近Gain及迟到Lose、NPC24槽空洞、恰三层薄冰低权重交接、隐藏导航与独立朝向轮廓、真实结束及旧帧隔离通过模型和实际DLL回放；旧录像缺原生敌我分类时不推断NPC槽；实机待验"
    for filename, entry, evidence in [
        ("/Endwalker/Quest/MSQ/WhereEverythingBegins/P1.cs", "WhereEverythingBegins",
         "真实1091/CFC874映射、精确36边形并集、任意trash入战触发与主体HP0终止、前五Nox显式FIFO、NPC动态R6分摊/R6显示R7分散导航、仅可选存活trash标记通过模型与实际DLL回放；P2仍保留"),
        ("/Endwalker/Quest/MSQ/FrostyReception.cs", "AFrostyReception",
         "真实1010/CFC812映射、精确20边形、八读条/七组件、LockOn动态创建时钟与冻结旧代、固定落圈全局FIFO、两独立分散按action和target清理、原生敌我标记通过模型和实际DLL回放；Zone仍保留"),
        ("/Endwalker/Quest/MSQ/TheGameIsAfoot.cs", "TheGameIsAfoot",
         "真实1177/CFC960映射、精确48边形加偏心矩形并集、前八落石FIFO、动态NPC分摊分散、冲锋锁起点与终点派生长度及仅恰三人导航/死亡联盟NPC计数、独立Raidwide与Tankbuster通过模型和实际DLL回放；Zone仍保留"),
        ("/Stormblood/Quest/MSQ/RhalgrsBeacon.cs", "RhalgrsBeacon",
         "真实671/CFC466映射、Termini动态朝向及共享/滑动时钟、销毁冻结代际与逐个效果、毒圈读条/效果/实体三路交接、10码锁点击退及全部实体导航与有效落点判定分离通过模型和实际DLL回放"),
        ("/Shadowbringers/Quest/MSQ/AFeastOfLies.cs", "AFeastOfLies",
         "真实863/CFC664映射、十四组件、前五Burn显式FIFO、十一/十二/十三雷圈显示与导航分离、最近hitbox选敌/PendingDead/空雷球回退及Serpent、20码撞墙击退通过模型和实际DLL回放"),
        ("/Stormblood/Quest/MSQ/TheMeasureOfHisReach.cs", "TheMeasureOfHisReach",
         "真实687/CFC468映射、四激活AOE及R10月光小队/NPC伤害预测、联盟排除、主怪独立结束和双视图通过模型及实际DLL回放"),
        ("/Shadowbringers/Quest/MSQ/FadedMemories/FlameGeneralAldynn.cs", "FadedMemories",
         "真实932/CFC743映射、两激活AOE、三将朝向标记、任意AID匹配施法来源及实际观察结束通过模型和实际DLL回放"),
        ("/Shadowbringers/Quest/MSQ/FadedMemories/KingThordan.cs", "FadedMemories",
         "真实932映射、10000凝视及PR面向/眼形弧双视图、真实结束/锁点、671仅单体优先级及事件快照交接、四种原生实体标记通过模型和实际DLL回放"),
        ("/Shadowbringers/Quest/MSQ/FadedMemories/Zenos.cs", "FadedMemories",
         "真实932映射、三剑任意入战触发与仅主体HP0结束、只画三剑、玩家来源21121纯全队预测及普通AOE观察结束通过模型和实际DLL回放"),
        ("/Shadowbringers/Quest/MSQ/FadedMemories/Nidhogg.cs", "FadedMemories",
         "真实932映射、R8高跳与全宽8前62龙眼雷光、分身施法不额外画分身、仅主怪结束通过模型和实际DLL回放"),
        ("/Shadowbringers/Quest/MSQ/DeathUntoDawn/P4LunarIfrit.cs", "DeathUntoDawn",
         "真实977/CFC780映射、前三冲锋/前二十字显式FIFO及空槽晋升、三独立Raidwide含联盟/NPC、钉子priority5保PendingDead及附带AOE许可通过模型和实际DLL回放；其他阶段与Zone仍保留"),
        ("/Shadowbringers/Quest/MSQ/TheOracleOfLight.cs", "TheOracleOfLight",
         "真实861/CFC662映射、双雷线及前八火圈显式FIFO、真实CastInfo变化重新排队、锁方向20码多源依次击退/撞墙射线/严格免疫/三角投影及位移线、raw时长和后续朝向修正通过模型和实际DLL回放；独立Zone仍保留"),
        ("/Stormblood/Quest/Job/Paladin/RaisingTheSword.cs", "RaisingTheSword",
         "真实706/CFC270映射、R20.5圆场、三AOE、EventState风圈与全部风圈锥导航、锁点10码击退/严格免疫/墙截断/角色投影及场外射线边界通过模型和实际DLL回放"),
        ("/Shadowbringers/Quest/Job/Dancer/GambolingForGil.cs", "GambolingForGil",
         "真实867任务映射和50段椭圆、动态Foxshot/NPC诱导/死亡目标/名单伤害、独立锁点25码击退、两套风圈集合、凝视PR面向和眼弧双视图通过模型和实际DLL回放；独立Zone仍保留"),
        ("/Stormblood/Quest/Job/Monk/ThePowerToProtect.cs", "ThePowerToProtect",
         "真实四边形场地、火圈读条/效果/实体逐帧交接、包落点修正与双视图、1269严格末一秒停手及移动保持至真实Lose、死亡/销毁重建独立状态通过模型和实际DLL回放"),
        ("/Stormblood/Quest/Job/Summoner/AnArtForTheLiving.cs", "AnArtForTheLiving",
         "真实16顶点场地、指示器原序创建时钟、逐轴炸弹替换及首位置销毁、死亡隐藏复活/冻结旧代、325选敌与PendingDead边界通过模型和实际DLL回放"),
        ("/Shadowbringers/Quest/Job/Gunbreaker/SteelAgainstSteel.cs", "SteelAgainstSteel",
         "动态剑组按Actor原序激活、无读条default时钟、销毁冻结同ID代际效果、前四直线FIFO晋升、独立半环及NPC动态R6分摊实际结束通过模型和实际DLL回放"),
        ("/Stormblood/Quest/Job/Scholar/OurUnsungHeroes.cs", "OurUnsungHeroes",
         "五激活组件、图标源对象/独立消费时钟/重复点名与逐项效果出队、NPC24伤害及冻结引用、死亡与同ID重建、325仅改变选敌并保持空目标续租通过模型和实际DLL回放"),
        ("/Endwalker/Quest/Job/Sage/LifeEphemeralPathEternal/AncelAndMahaud.cs", "LifeEphemeralPathEternal",
         "十激活组件、精确20边形、视觉建环/实际helper结束及消费时钟、NPC单人塔硬进入与满塔避让分支、超员轮廓和伤害、分摊分散目标交接通过模型和实际DLL回放"),
        ("/Endwalker/Quest/Job/Sage/LifeEphemeralPathEternal/Guildivain.cs", "LifeEphemeralPathEternal",
         "九激活组件、Player/Buddy双向动态诱导及NPC避让、同pair重连/效果清理/快照交接/包独有连线销毁、原生EventState与网络状态分离、重复缩场恢复通过模型和实际DLL回放"),
        ("/Stormblood/Quest/Job/Samurai/TheBattleOnBekko.cs", "TheBattleOnBekko",
         "四段半环保留真实朝向/逐轴和角度匹配/实际取消销毁推进及处理时钟、前八线插入顺序、原位置R4障碍与EventState、纯Raidwide通过模型和实际DLL回放"),
        ("/Endwalker/Quest/Job/Reaper/TheKillingArt.cs", "TheKillingArt",
         "精确64边形入口差集和源中心、前四半环FIFO及同caster多代独立身份、动态毒圈读条/效果/实体一对一交接与处理时钟、小怪选敌及未激活技能回退通过模型和实际DLL回放"),
        ("/Dawntrail/Quest/Job/Viper/FangsOfTheViper.cs", "FangsOfTheViper",
         "精确20边形、六读条范围、原始PlayerState/ARR对象零拉怪、Gowrow引用缓存与判定顺序、主代切换/同ID重建/Director、指定敌人绘制及SourcePlayerId回放通过模型和实际DLL回放"),
        ("/Stormblood/Quest/Job/Samurai/TheFaceOfTrueEvil.cs", "TheFaceOfTrueEvil",
         "四读条范围、动态全分身Arashi、三触发共享时钟、取消不清/8419效果清、旧快照屏障、纯Raidwide预测和主怪独立生命周期通过模型和实际DLL回放"),
        ("/Endwalker/Quest/Job/Sage/SagesFocus.cs", "SagesFocus",
         "十激活组件、精确20边形、NPC24单体及全队预测、R5显示/R6分散导航、死亡恢复/读条目标交接、未激活DosisIII不接管及三Boss标记通过模型和实际DLL回放"),
        ("/Stormblood/Quest/Job/DarkKnight/TheOrphansAndTheBrokenBlade.cs", "TheOrphansAndTheBrokenBlade",
         "四激活组件、NPC持续分摊及硬进入圈、8457取消/完成/效果不清、9298统一清、目标引用和权威目标交接、链priority5及原生敌我绘制通过模型和实际DLL回放"),
    ]:
        if source.endswith(filename):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", evidence + "；逆向Seek、回放控制隔离和owner清理通过；实机待验"
    for filename, entry in [
        ("/Stormblood/Quest/Job/Samurai/BloodOnTheDeck.cs", "BloodOnTheDeck"),
        ("/Dawntrail/Quest/Job/Pictomancer/MindOverManor.cs", "MindOverManor"),
        ("/Dawntrail/Quest/Job/Pictomancer/SomewhereOnlySheKnows/TheWingedSteed.cs", "SomewhereOnlySheKnows"),
        ("/Dawntrail/Quest/Job/Pictomancer/SomewhereOnlySheKnows/FlightOfTheGriffin.cs", "SomewhereOnlySheKnows"),
        ("/Dawntrail/Quest/Job/Pictomancer/SomewhereOnlySheKnows/JanquetilaquesPortrait.cs", "SomewhereOnlySheKnows"),
    ]:
        if source.endswith(filename):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", "原生职业任务Boss；精确场地和源中心、独立观察结束、两组联合生命周期、原生敌我标记、10000凝视及PR面向、花创建快照/地震实际结束/双侧水线校正和前九插入次序通过模型与实际DLL回放；伤害预测非AOE，回放控制隔离及owner清理通过；实机待验"
    for filename, entry in [
        ("PLD/BigSolleretsToFill.cs", "BigSolleretsToFill"),
        ("THM/TheThreatOfPerplexity.cs", "TheThreatOfPerplexity"),
    ]:
        if source.endswith(f"/QuestBattle/ARealmReborn/ClassJobQuests/{filename}"):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", "本机CFC435/325与Territory498/267双向核验；分别仅OID11D2→5、OID2A4→677(真实标量重载，2A5非第二OID)，未匹配保基础规则及Pointless；模型、实际DLL验证合法槽、预测致死、开关/逆向Seek/owner撤销；源无路线交互/专属AOE/移动；实机待验"
    for filename, entry in [
        ("BLM/TheVoidgateBreathesGloomy.cs", "TheVoidgateBreathesGloomy"),
        ("MNK/BrotherFromAnotherMother.cs", "BrotherFromAnotherMother"),
        ("SMN/AusteritiesofFlame.cs", "AusteritiesOfFlame"),
    ]:
        if source.endswith(f"/QuestBattle/ARealmReborn/ClassJobQuests/{filename}"):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", "本机CFC/Territory/Quest双向核验317/314/323；显式0/5精确部分覆盖，未匹配保留基础仇恨/队伍/高度/FATE/无敌规则及Pointless保护；合法敌人槽、设置、逆向Seek、实时PR目标发布和owner清理通过模型与实际DLL；源无专属AOE或移动，通用躲避保留；实机待验"
    if source.endswith("/QuestBattle/ARealmReborn/MSQ/TheLominsanWay.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/TheLominsanWay.cs", "本机CFC354/Territory307/Quest66347核验；OID6EA显式1、6E9显式Pointless(-1)，未匹配保留基础规则；仅合法敌人显式负优先级清当前PR目标，无禁攻/全停手/禁AOE/移动扩张；模型、实际DLL和实时Hints验证设置、预测致死回退、逆向Seek与owner撤销；实机待验"
    for filename, entry in [
        ("AST/TheHandsOfFate.cs", "TheHandsOfFate"),
        ("MCH/ThePowerofaTourney.cs", "ThePowerOfATourney"),
        ("NIN/NinjaAssassin.cs", "NinjaAssassin"),
        ("SCH/Quarantine.cs", "Quarantine"),
    ]:
        if source.endswith(f"/QuestBattle/Heavensward/ClassJobQuests/{filename}"):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", "区域原生优先级5选敌，其余保留仇恨/队伍含NPC/高度/FATE/无敌基础优先级及Pointless保护，无Boss或入战前提；合法敌人槽及原生敌我分类、可用性与设置开关、反向Seek和owner清理通过模型/实际DLL回放；通用躲避及其他区域机制保留；旧录像缺ObjectIndex/IsEnemy/FATE时不猜测；实机待验"
    if source.endswith("/QuestBattle/ARealmReborn/MSQ/OhCaptainMyCaptain.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/OhCaptainMyCaptain.cs", "本机CFC337/Territory273双向核验；OID3BC优先级2，其余保留源仇恨/战斗队伍含NPC/FATE/高度/无敌及Pointless基础规则；普通与原生NPC槽、FATE进出和逐帧PR目标发布、逆向Seek/回放隔离/owner清理通过模型及实际DLL；通用躲避保留；实机待验"
    for filename, entry in [
        ("ChasingShadows.cs", "ChasingShadows"), ("LurkersInTheGrotto.cs", "LurkersInTheGrotto"),
    ]:
        if source.endswith(f"/QuestBattle/ARealmReborn/MSQ/{filename}"):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", "本机CFC双向确认Territory233/252；全部合法候选优先级覆盖、未知OID最高组、零优先级仍可攻击、无入战前提及原生对象槽、开关/反向Seek/回放隔离/owner清理通过模型和实际DLL回放；通用躲避保留；实机待验"
    for filename, entry in [
        ("ARealmReborn/ClassJobQuests/MNK/StarcrossedRivals.cs", "StarcrossedRivals"),
        ("ARealmReborn/MSQ/LordOfTheInferno.cs", "LordOfTheInferno"),
        ("ARealmReborn/ClassJobQuests/MNK/FiveEasyPieces.cs", "FiveEasyPieces"),
        ("Heavensward/MSQ/FamiliarFaces.cs", "FamiliarFaces"),
        ("ARealmReborn/ClassJobQuests/NIN/TheCrowKnows.cs", "TheCrowKnows"),
        ("Stormblood/ClassJobQuests/BLM/ShadesofShatotto.cs", "ShadesOfShatotto"),
        ("Stormblood/ClassJobQuests/BLM/OneGolemtoRuleThemAll.cs", "OneGolemToRuleThemAll"),
        ("ARealmReborn/MSQ/NotoriousBiggs.cs", "NotoriousBiggs"),
        ("ARealmReborn/MSQ/EveryLittleThingSheDoesIsMagitek.cs", "EveryLittleThingSheDoesIsMagitek"),
        ("ARealmReborn/ClassJobQuests/MNK/ReturnoftheHolyfist.cs", "ReturnOfTheHolyfist"),
        ("ARealmReborn/MSQ/TheReasonRoaille.cs", "TheReasonRoaille"),
    ]:
        if source.endswith(f"/QuestBattle/{filename}"):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", "本机CFC/Territory双向核验；全部合法候选精确优先级、PrioritizeAll可达域及HP先行分支、Pointless保护/预测伤害/待生效治疗/高度顺序、零优先级回退、设置/反向Seek/回放隔离/owner清理通过模型和实际DLL回放；实时16ms内预测致死改目标及实际Hints发布验证通过；通用躲避保留；实机待验"
    if source.endswith("/Heavensward/Quest/TheWarringTriad/ABloodyReunion.cs"):
        return "mp_native_offline_verified", "Presets/Quests/Entries/ABloodyReunion.cs", "原生Regula及两炮台；锁定AOE/首登记炮台当前读条倒计时/当前爆炸优先级/来源接管/双视图标记已离线验证；实机待验"
    for filename, entry in [
        ("ASpectacleForTheAges.cs", "ASpectacleForTheAges"),
        ("CloseEncountersOfTheVIthKind.cs", "CloseEncountersOfTheVIthKind"),
    ]:
        if source.endswith(f"/Heavensward/Quest/MSQ/{filename}"):
            return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "本机表确认Territory533/459；原生范围/临时障碍/选敌和动态剑阵，死亡与销毁分离、来源级接管及双视图、Seek通过模型与实际DLL回放；仅接管对应Boss，区域Zone保留；实机待验"
    if "/Crucible/" in source:
        return "excluded_existing_mp", "Presets/Crucible/Entries", "MP 区域脚本；不导入 BMR"
    if source.endswith("/Raid/T01Caduceus/T01ADS.cs"):
        return "mp_native_offline_verified", "Presets/Raids/Entries/Coil1.cs", "T01 ADS 原生接管；卡杜凯乌斯独立核算"
    if source.endswith("/Raid/T01Caduceus/T01Caduceus.cs"):
        return "mp_native_offline_verified", "Presets/Raids/Entries/Coil1.cs", "平台/跳跃/分裂/软禁攻/待结算HP/坦克拉位及双视图实体标记已离线验证；禁DoT仅保留模型意图，执行暂缓；伤害预测保留诊断消费"
    if "/Raid/T02MultiADS/" in source:
        return "mp_native_offline_verified", "Presets/Raids/Entries/Coil2.cs", "七节点按主 OID 和实际能力隔离；含病毒分工与生命周期"
    if "/Raid/T04Gauntlet/" in source:
        return "mp_native_offline_verified", "Presets/Raids/Entries/Coil4.cs", "原生六波条件与超时、个人车点名和顺劈；保留终端名单销毁语义"
    if "/Raid/T05Twintania/" in source:
        return "mp_native_offline_verified", "Presets/Raids/Entries/Coil5.cs", "五阶段/六俯冲/分组/双蛇/真结束时采样旋风/孵化/五连液体地狱及减伤已离线验证；坦克归属/挑衅/拉位/双视图实体与持续伤害诊断通过实际DLL回放；未新增PR治疗策略"
    if "/RealmReborn/Extreme/Ex1Ultima/" in source:
        return "mp_native_offline_verified", "Presets/Trials/Entries/UltimaWeaponExtreme.cs", "蛮神独立时钟/实时转向、爆弹/追踪球/减伤及实际DLL回放通过；坦克归属/挑衅/拉位/朝向轴线与双视图实体标记已补；伤害预测保留诊断消费"
    if "/RealmReborn/Extreme/Ex2Garuda/" in source:
        return "mp_native_offline_verified", "Presets/Trials/Entries/GarudaExtreme.cs", "双寒风真实石柱遮挡/姐妹/Eye/Shriek/旋风/邪轮/刺羽护罩及实际DLL回放通过；坦克牵引/朝向/归属选敌与双视图实体标记已补；伤害预测保留诊断消费"
    if "/RealmReborn/Extreme/Ex3Titan/" in source:
        return "mp_native_offline_verified", "Presets/Trials/Entries/TitanExtreme.cs", "七阶段/缩圈/激震/牢狱/炸弹队列/最终循环及实际DLL回放通过；TankDistance0/狱卒归属/朝向/承伤强度与双视图实体标记已补；伤害预测保留诊断消费"
    if "/RealmReborn/Extreme/Ex4Ifrit/" in source:
        return "mp_native_offline_verified", "Presets/Trials/Entries/IfritExtreme.cs", "三轮火楔/灼热风/地火/锁链/光辉炎柱/深红旋风/减伤及实际DLL回放通过；坦克牵引与双视图实体标记已补；小钉禁DoT仅保留模型意图，执行暂缓；伤害预测保留诊断消费"
    for filename, entry in [
        ("OperationArchon.cs", "OperationArchon"),
        ("TheUltimateWeapon.cs", "TheUltimateWeapon"),
        ("TheStepsOfFaith.cs", "TheStepsOfFaith"),
    ]:
        if source.endswith(f"/RealmReborn/Quest/MSQ/{filename}"):
            return "mp_native_offline_verified", f"Presets/Quests/Entries/{entry}.cs", "原生主线单人战；方向格挡/缩圈及火球/滚动边界与连续5/14/35次机制均按源实现离线验证"
    for folders, entry, note in [
        (("A11BoneDragon", "A12Thanatos", "A13KingBehemoth", "A14Phlegethon"), "LabyrinthOfTheAncients",
         "四首领源已启用组件原生接管；骨龙复活/独立辅助体/彗星遮挡/漩涡已离线验证；源 WIP 未实现部分不计覆盖"),
        (("A21Scylla", "A22Glasya", "A23Amon", "A24Xande"), "SyrcusTower",
         "四首领源已启用组件原生接管；独立范围/全屏预告/谢幕冰块遮挡已离线验证；源 WIP 未实现部分不计覆盖"),
        (("A31AngraMainyu", "A32FiveheadedDragon", "A33Cerberus", "A34CloudofDarkness"), "WorldOfDarkness",
         "四首领源已启用组件原生接管；PR凝视/独立范围/动态冲锋/五连追踪/全屏预告已离线验证；源 WIP 未实现部分不计覆盖"),
    ]:
        if any(f"/Alliance/{folder}/" in source for folder in folders):
            return "mp_native_offline_verified", f"Presets/Raids/Entries/{entry}.cs", note
    for folder, entry in [
        ("T01IfritN", "IfritNormal"), ("T02TitanN", "TitanNormal"), ("T03GarudaN", "GarudaNormal"),
        ("T04PortaDecumana", "PortaDecumana"), ("T05IfritH", "IfritHard"),
        ("T06GarudaH", "GarudaHard"), ("T07TitanH", "TitanHard"),
        ("T08ThornmarchH", "ThornmarchHard"), ("T09WhorleaterH", "WhorleaterHard"),
        ("T01Susano", "Susano"), ("T02Lakshmi", "Lakshmi"),
        ("T03Shinryu", "Shinryu"), ("T04Tsukuyomi", "Tsukuyomi"),
        ("T05Yojimbo", "Yojimbo"), ("T07Byakko", "Byakko"),
        ("T08Suzaku", "Suzaku"), ("T09Seiryu", "Seiryu"),
        ("T01Titania", "Titania"), ("T02Innocence", "Innocence"), ("T03Hades", "Hades"),
        ("T04WarriorOfLight", "WarriorOfLight"),
        ("T02Hydaelyn", "Hydaelyn"), ("T08Asura", "Asura"), ("T04Zelenia", "Zelenia"),
        ("T01Valigarmanda", "Valigarmanda"), ("T06Arkveld", "GuardianArkveld"), ("T08Enuo", "Enuo"),
        ("T05Necron", "Necron"),
        ("T03QueenEternal", "QueenEternal"),
        ("T02ZoraalJa", "ZoraalJa"),
        ("T07Doomtrain", "Doomtrain"),
    ]:
        if f"/Trial/{folder}/" in source:
            return "mp_native_offline_verified", f"Presets/Trials/Entries/{entry}.cs", "按 Territory + Boss OID 隔离；讨伐战已由 MP 原生接管"
    for folder, entry in [
        ("D04Halatali", "Halatali"), ("D05Totorak", "Totorak"),
        ("D06Haukke", "HaukkeManor"), ("D07Brayflox", "BrayfloxLongstop"),
        ("D08Qarn", "Qarn"), ("D09CuttersCry", "CuttersCry"),
        ("D10StoneVigil", "StoneVigil"), ("D11DzemaelDarkhold", "DzemaelDarkhold"),
        ("D12AurumVale", "AurumVale"), ("D13CastrumMeridianum", "CastrumMeridianum"),
        ("D14Praetorium", "Praetorium"), ("D15WanderersPalace", "WanderersPalace"),
        ("D16Amdapor", "AmdaporKeep"), ("D17PharosSirius", "PharosSirius"),
        ("D26Snowcloak", "Snowcloak"), ("D27SastashaHard", "SastashaHard"),
        ("D29KeeperOfTheLake", "KeeperOfTheLake"), ("D02SohmAl", "SohmAl"),
        ("D03Aery", "Aery"), ("D04TheVault", "Vault"), ("D05GreatGubalLibrary", "GreatGubalLibrary"),
        ("D06AetherochemicalResearchFacility", "AetherochemicalResearchFacility"),
        ("D08FractalContinuum", "FractalContinuum"),
        ("D09SaintMociannesArboretum", "SaintMociannesArboretum"),
        ("D11Antitower", "Antitower"),
        ("D13SohrKhai", "SohrKhai"),
        ("D15Xelphatol", "Xelphatol"),
        ("D17BaelsarsWall", "BaelsarsWall"),
        ("D01SirensongSea", "SirensongSea"),
        ("D02ShisuiOfTheVioletTides", "ShisuiOfTheVioletTides"),
        ("D03BardamsMettle", "BardamsMettle"),
        ("D04DomaCastle", "DomaCastle"),
        ("D05CastrumAbania", "CastrumAbania"),
        ("D06AlaMhigo", "AlaMhigo"),
        ("D09DrownedCityOfSkalla", "DrownedCityOfSkalla"),
        ("D13Burn", "TheBurn"),
        ("D15GhimlytDark", "TheGhimlytDark"),
        ("D01Holminster", "HolminsterSwitch"),
        ("D03QitanaRavel", "QitanaRavel"),
        ("D04MalikahsWell", "MalikahsWell"),
        ("D05MtGulg", "MtGulg"),
        ("D06Amaurot", "Amaurot"),
        ("D07Twinning", "TheTwinning"),
        ("D08AkadaemiaAnyder", "AkadaemiaAnyder"),
        ("D09GrandCosmos", "GrandCosmos"),
        ("D10AnamnesisAnyder", "AnamnesisAnyder"),
        ("D11HeroesGauntlet", "HeroesGauntlet"),
        ("D12MatoyasRelict", "MatoyasRelict"),
        ("D13Paglthan", "Paglthan"),
        ("D01TowerOfZot", "TowerOfZot"),
        ("D02TowerOfBabil", "TowerOfBabil"),
        ("D03Vanaspati", "Vanaspati"),
        ("D04KtisisHyperboreia", "KtisisHyperboreia"),
        ("D05Aitiascope", "Aitiascope"),
        ("D06DeadEnds", "DeadEnds"),
        ("D07Smileton", "Smileton"),
        ("D08Stigma", "StigmaDreamscape"),
        ("D09AlzadaalsLegacy", "AlzadaalsLegacy"),
        ("D10FellCourtOfTroia", "FellCourtOfTroia"),
        ("D11LapisManalis", "LapisManalis"),
        ("D12Aetherfont", "Aetherfont"),
        ("D13LunarSubterrane", "LunarSubterrane"),
        ("D03SkydeepCenote", "SkydeepCenote"),
        ("D04Vanguard", "Vanguard"),
        ("D05Origenics", "Origenics"),
        ("D06Alexandria", "Alexandria"),
        ("D07TenderValley", "TenderValley"),
        ("D08StrayboroughDeadwalk", "StrayboroughDeadwalk"),
        ("D09YuweyawataFieldStation", "YuweyawataFieldStation"),
        ("D10Underkeep", "Underkeep"),
        ("D11MesoTerminal", "MesoTerminal"),
        ("D12Mistwake", "Mistwake"),
        ("D13TheClyteum", "TheClyteum"),
        ("D01Ihuykatumu", "Ihuykatumu"),
        ("D02WorqorZormor", "WorqorZormor"),
        ("D02DohnMheg", "DohnMheg"),
    ]:
        if f"/{folder}/" in source:
            return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", "按 Territory + Boss OID 隔离；未接管对象保留桥"
    for folder, entry in [
        ("D01Sastasha", "Sastasha"), ("D02TamTaraDeepcroft", "TamTaraDeepcroft"),
        ("D03Copperbell", "CopperbellMines"),
    ]:
        if f"/{folder}/" in source:
            mode = "原生状态及连续判定、守卫/小鬼选敌和敌人轮廓已定向验证；双视图预览、实际DLL回放及停止清理通过；道中按原模块范围隔离"
            return "mp_native_offline_verified", f"Presets/Dungeons/Entries/{entry}.cs", mode
    if "/PilgrimsTraverse/" in source and row["kind"] == "BossModule":
        floor = re.search(r"/DD(\d+)", source).group(1)
        return "mp_native_offline_verified", f"Presets/PilgrimsTraverse/Entries/PilgrimsTraverse{int(floor)}.cs", "十Boss连续时序/后续预览/真实形状与双视图击退投影已离线验证；PT80实时宿主六层停止已持有路线及清理通过；PT10持续伤害保留诊断，禁DoT执行暂缓；普通楼层保留桥"
    if source.endswith("/Modules/Heavensward/DeepDungeon/DD190TheGodfather.cs"):
        return "mp_script_needs_parity_review", "Presets/PalaceOfTheDead/Entries/Palace151To200.cs", "模型、真实读条结束/整波炸弹/原引用及双视图导航已离线验证；仅灰炸弹指定目标禁攻的宿主执行仍有缺口：PR MechanicControl.ApplyTarget遇任何ForbiddenTargets返回true，使TargetSelectorService跳过其他合法目标的普通重评估。不能换门面绕过、不全停手补偿、不修改PR。保留既有模型及native-palace-earlyzones-20261125-palace-02.log证据；待宿主能力与实机证据，详见PalaceOfTheDead151To200.spec.md"
    if "/DeepDungeon/DD" in source and re.match(r"DD(160|170|180)", module):
        return "mp_native_offline_verified", "Presets/PalaceOfTheDead/Entries/Palace151To200.cs", "独立复核后补齐：观察结束及短取消/毒圈逐项交接/冻水对象身份/首炸弹禁攻与整波结束/永久旋风/单向阶段及循环；击退专用方向禁区、双视图线与角色投影、个人提示和伤害预测诊断已接MP；模型、实际DLL四Boss与161条真实ARR读条验证通过；PR执行及最终像素实机待验"
    if source.endswith("/PalaceFloorModule.cs") and module in {f"Palace{n}" for n in range(10, 201, 10)}:
        entry = "Palace1To150" if int(module.removeprefix("Palace")) <= 150 else "Palace151To200"
        return "mp_native_offline_verified", f"Presets/PalaceOfTheDead/Entries/{entry}.cs", "仅授权战斗机制：20Zone共用raw真实结束/动态来源凝视及独立VFX25目标原引用、NPC float钟、60状态槽反伤停普攻、普通AOE/打断/HintDisabled与Boss楼层消费门控；1000房间墙体/6556历史陷阱生成对照，换层7248/旧图等待及即时Boss交接已验。77模型、生产0错4既有警告、同DLL29相关专项/18Palace检查/956全目录PASS且进程exit0，真实solver/逆向Seek/owner/回放隔离覆盖，见native-palace-earlyzones-20261125-*及PalaceOfTheDead151To200.spec.md。只迁机制，无探索/箱/清层目标/道具/层间推进，已删流程不恢复；独立Boss分别登记，宿主执行及最终像素待实机"
    return "bmr_pending", "", "BMR 候选；实际激活还受区域、成熟度、脚本和设置门控"



_ENTRY_INDEX: dict[str, str] | None = None


def relocated_entry(entry: str) -> str:
    """Resolve an ownership entry path to the file's current location.

    Entry scripts live under Presets/<Area>/Entries and were regrouped by area; ownership rules
    only need to name the file, so a missing path is looked up by basename under Presets/**/Entries.
    """
    global _ENTRY_INDEX
    if not entry or (ROOT / entry).is_file():
        return entry
    if _ENTRY_INDEX is None:
        _ENTRY_INDEX = {}
        for path in sorted((ROOT / "Presets").rglob("Entries/*.cs")):
            _ENTRY_INDEX.setdefault(path.name, path.relative_to(ROOT).as_posix())
    return _ENTRY_INDEX.get(Path(entry).name, entry)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify committed reports without writing.")
    parser.add_argument("--runtime-types", type=Path, help="JSON array exported from the newly built runtime's concrete module types.")
    args = parser.parse_args()
    inventory = load_csv(REFERENCE / "BMRModuleInventory.csv")
    coverage = {r["module"]: r for r in load_csv(REFERENCE / "MechanicRuntimeCoverage.csv")}
    names = [r["module"] for r in inventory]
    if len(names) != len(set(names)):
        raise ValueError("Duplicate inventory module.")
    included = {r["module"] for r in inventory if not r["status"].startswith("排除")}
    if included != coverage.keys():
        raise ValueError(f"Inventory/startup coverage mismatch: {included ^ coverage.keys()}")
    if args.runtime_types:
        actual = set(json.loads(args.runtime_types.read_text(encoding="utf-8")))
        if actual != included:
            raise ValueError(f"Inventory/live runtime mismatch: {actual ^ included}")
        print(f"Runtime census matched: {len(actual)} concrete module types.")

    # Restrict traversal to local encounter files and shared Components; do not
    # follow WorldState/core internals and accidentally label every boss alike.
    text_cache = {}
    def text(path):
        if path not in text_cache:
            text_cache[path] = path.read_text(encoding="utf-8-sig")
        return text_cache[path]

    shared = defaultdict(set)
    for path in sorted((UPSTREAM / "Components").glob("*.cs")):
        for symbol in SYMBOL.findall(text(path)):
            shared[symbol].add(path)
    folder_cache = {}
    signal_cache = {}

    def signal_hits(path):
        if path not in signal_cache:
            signal_cache[path] = {}
            for line, value in enumerate(text(path).splitlines(), 1):
                for signal, pattern in SIGNALS.items():
                    if signal not in signal_cache[path] and re.search(pattern, value):
                        signal_cache[path][signal] = line
        return signal_cache[path]

    def review_files(path):
        if path.parent not in folder_cache:
            symbols = defaultdict(set)
            for candidate in sorted(path.parent.glob("*.cs")):
                for symbol in SYMBOL.findall(text(candidate)):
                    symbols[symbol].add(candidate)
            folder_cache[path.parent] = symbols
        local = folder_cache[path.parent]
        seen, pending = set(), [path]
        while pending:
            current = pending.pop()
            if current in seen:
                continue
            seen.add(current)
            body = text(current)
            identifiers = set(re.findall(r"\b\w+\b", body))
            index = shared if current.parent == UPSTREAM / "Components" else local
            for identifier in identifiers:
                pending.extend(index.get(identifier, set()) - seen)
            for component in re.findall(r"\bComponents\.(\w+)", body):
                pending.extend(shared.get(component, set()) - seen)
        return sorted(seen)

    rows = []
    groups = defaultdict(list)
    for row in inventory:
        source = UPSTREAM / row["source"].removeprefix("BossMod/")
        state, entry, ownership = mp_ownership(row)
        entry = relocated_entry(entry)
        if row["kind"] == "ZoneModule" and row["category"] == "DeepDungeon":
            ownership += "；深宫楼层Zone含机制与流程混合职责，按2026-11-25用户范围仅迁移AOE、面向/视线、停手禁攻及机制所需站位，保持源机制及已有MP消费范围。禁止迁移道中探索、开箱、机关交互、自动前进、道具使用和层间推进等流程自动化。保留既有审计状态及历史验证记录；历史流程验证不构成本轮继续移植或扩展的授权，楼层会话共存不代表Zone机制已迁，未核实机制仍须逐项验收"
        if state == "excluded_existing_mp":
            files = []
        else:
            if not source.is_file():
                raise ValueError(f"Missing module source: {source}")
            if row["module"].rsplit(".", 1)[-1] not in SYMBOL.findall(text(source)):
                raise ValueError(f"Missing type declaration: {row['module']}")
            if entry and not (ROOT / entry).is_file():
                raise ValueError(f"Missing MP entry: {entry}")
            files = [source] + [p for p in review_files(source) if p != source]
        evidence = []
        signals = []
        for signal in SIGNALS:
            found = []
            for path in files:
                if line := signal_hits(path).get(signal):
                    found.append(f"{path.relative_to(ROOT).as_posix()}:{line}")
            if found:
                signals.append(signal)
                evidence.append(signal + "=" + ";".join(found[:2]))
        group_id = re.sub(r"(?<=\d)[uU]$", "", row["group_id"])
        # Preserve metadata meaning: GroupID may identify a quest, FATE or hunt
        # rank, and must never be passed to Territory APIs as a territory ID.
        group_key = f"{row['expansion']}/{row['category']}/{group_id or row['module']}"
        result = {
            "module": row["module"], "kind": row["kind"], "expansion": row["expansion"],
            "category": row["category"], "group_key": group_key, "group_id_expression": row["group_id"],
            "primary_oid": coverage.get(row["module"], {}).get("primary_oid", ""),
            "maturity": row["maturity"], "source": row["source"],
            "migration_state": state, "mp_entry": entry, "ownership": ownership,
            "review_signals": "|".join(signals), "signal_evidence": "|".join(evidence),
            "acceptance": "excluded" if state == "excluded_existing_mp" else
                "MP 原生状态/双视图几何/控制门面/解算与合成回放已定向验证；录像校准及实机待验"
                if state == "mp_native_offline_verified" else
                "逐机制时序/双视图/面向视线/ACR停手/移动/回放清理均待逐项验收",
        }
        rows.append(result)
        if state != "excluded_existing_mp":
            groups[group_key].append(result)
    group_rows = [{
        "group_key": key,
        "boss_modules": sum(r["kind"] == "BossModule" for r in values),
        "zone_modules": sum(r["kind"] == "ZoneModule" for r in values),
        "bmr_pending": sum(r["migration_state"] == "bmr_pending" for r in values),
        "mp_needs_parity_review": sum(r["migration_state"] == "mp_script_needs_parity_review" for r in values),
        "mp_native_offline_verified": sum(r["migration_state"] == "mp_native_offline_verified" for r in values),
        "review_signals": "|".join(sorted({s for r in values for s in r["review_signals"].split("|") if s})),
        "modules": "|".join(r["module"] for r in values),
    } for key, values in sorted(groups.items())]
    for filename, content in [
        ("BMRMigrationInventory.csv", csv_text(rows, list(rows[0]))),
        ("BMRMigrationGroups.csv", csv_text(group_rows, list(group_rows[0]))),
    ]:
        path = REFERENCE / filename
        if args.check:
            if not path.is_file() or path.read_bytes() != content.encode("utf-8"):
                raise ValueError(f"Stale report: {path}")
        else:
            path.write_text(content, encoding="utf-8", newline="")
    print("States:", dict(Counter(r["migration_state"] for r in rows)))
    print("Included:", dict(Counter(r["kind"] for r in rows if r["migration_state"] != "excluded_existing_mp")))
    print(f"Metadata groups: {len(groups)} (not a verified unique-duty/territory count)")
    print("Reports verified." if args.check else "Reports written.")


if __name__ == "__main__":
    main()
