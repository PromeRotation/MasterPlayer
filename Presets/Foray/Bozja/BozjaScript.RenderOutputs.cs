using System.Numerics;
using ECommons.DalamudServices;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.MechanicHost;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;
using MasterPlayer.Settings;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using PromeRotation.LogSystem;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

// Enemy markers, facing, target priority and predicted-damage outputs that close a render.
public abstract partial class BozjaScript
{
    private void DrawEnemyOutputsFromMoko(RenderFrame f)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var viewer = f.Viewer!;
        if (encounter.HasMokoDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } moko)
            f.Preview("bozja/moko/primary", new CircleGeometry(moko.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasShishioDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } lion)
            f.Preview($"bozja/shishio/enemy/{lion.BirthOrder}", new CircleGeometry(lion.Actor.Position, lion.Actor.HitboxRadius),
                color: new(1, 0, 0, 1), outline: true);
        if (encounter.HasGeryonDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } geryon)
            f.Preview("bozja/geryon/primary", new CircleGeometry(geryon.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasSilkieDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } silkie)
            f.Preview("bozja/silkie/primary", new CircleGeometry(silkie.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasGladiatorDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } gladiator)
            f.Preview("bozja/gladiator/primary", new CircleGeometry(gladiator.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasZelessDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } zeless)
            f.Preview("bozja/zeless/primary", new CircleGeometry(zeless.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.GoraiDrawEnemies().Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            f.Preview($"bozja/gorai/enemy/{enemy.BirthOrder}", new CircleGeometry(enemy.Actor.Position, enemy.Actor.HitboxRadius),
                color: new(1, 0, 0, 1), outline: true);
        foreach (var enemy in encounter.YozakuraDrawEnemies().Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            f.Preview($"bozja/yozakura/enemy/{enemy.BirthOrder}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.EnenraDrawEnemies().Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            f.Preview($"bozja/enenra/enemy/{enemy.BirthOrder}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.ShishuChochinDrawEnemies())
            f.Preview($"bozja/shishuchochin/enemy/{enemy.BirthOrder}",
                new CircleGeometry(enemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasForkedNormalDrawing && encounter.Primary is { Destroyed: false } forkedNormalPrimary)
            f.Preview("bozja/forkednormal/enemy",
                new CircleGeometry(encounter.QuestControlMarkerPoint(forkedNormalPrimary.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasMerchantsDrawing
            && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } merchantBoss)
            f.Preview("bozja/merchant/primary",
                new CircleGeometry(encounter.QuestControlMarkerPoint(merchantBoss.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasForkedNormalSwordDrawing
            && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } swordBoss)
            f.Preview("bozja/forkedsword/primary",
                new CircleGeometry(encounter.QuestControlMarkerPoint(swordBoss.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var head in encounter.ForkedNormalAevisEnemies())
            f.Preview("bozja/forkednormal/aevis/head/" + head.BirthOrder,
                new CircleGeometry(encounter.QuestControlMarkerPoint(head.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var forkedPrimary in encounter.ForkedMagicEnemies())
            f.Preview(encounter.IsForkedAevis ? $"bozja/forkedmagic/head/{forkedPrimary.BirthOrder}" : "bozja/forkedmagic/enemy",
                new CircleGeometry(encounter.QuestControlMarkerPoint(forkedPrimary.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasSliceDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } sliceBoss)
            f.Preview("bozja/slice/enemy",
                new CircleGeometry(encounter.QuestControlMarkerPoint(sliceBoss.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        var alZahbiEnemyIndex = 0;
        foreach (var enemy in encounter.AlZahbiDrawEnemies())
            f.Preview($"bozja/alzahbi/enemy/{alZahbiEnemyIndex++}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        var awaernEnemyIndex = 0;
        foreach (var enemy in encounter.AwaernDrawEnemies())
            f.Preview($"bozja/awaern/enemy/{awaernEnemyIndex++}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.CriterionTrashEnemies())
            f.Preview($"bozja/criterion/enemy/{enemy.BirthOrder}",
                new CircleGeometry(encounter.CriterionTrashMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.AegisEnemies())
            f.Preview($"bozja/aegis/enemy/{enemy.BirthOrder}",
                new CircleGeometry(encounter.AegisMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.SuperiorEnemies())
            f.Preview($"bozja/superior/enemy/{enemy.BirthOrder}",
                new CircleGeometry(((AllianceArenaGeometry)encounter.Arena).MarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasHeavyFlightDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } heavyFlightBoss)
            f.Preview("bozja/heavyflight/enemy",
                new CircleGeometry(((AllianceArenaGeometry)encounter.Arena).MarkerPoint(heavyFlightBoss.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.CompoundDrawEnemy() is { } compoundBoss)
            f.Preview("bozja/compound/enemy",
                new CircleGeometry(encounter.CompoundMarkerPoint(compoundBoss.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasKnaveDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } knaveBoss)
            f.Preview("bozja/knave/enemy",
                new CircleGeometry(encounter.KnaveMarkerPoint(knaveBoss.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.RidoranaDrawEnemies())
            f.Preview($"bozja/ridorana/enemy/{enemy.BirthOrder}",
                new CircleGeometry(encounter.RidoranaMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.XunDrawEnemies())
            f.Preview($"bozja/xun/enemy/{enemy.BirthOrder}",
                new CircleGeometry(((AllianceArenaGeometry)encounter.Arena).MarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasMustadioDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } mustadio)
            f.Preview("bozja/mustadio/enemy",
                new CircleGeometry(encounter.MustadioMarkerPoint(mustadio.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasAgriasDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } agrias)
            f.Preview("bozja/agrias/enemy",
                new CircleGeometry(encounter.RidoranaMarkerPoint(agrias.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.ThunderGodDrawEnemies())
            f.Preview($"bozja/thundergod/enemy/{enemy.Actor.Id}",
                new CircleGeometry(((AllianceArenaGeometry)encounter.Arena).MarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasUltimaDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } ultima)
            f.Preview("bozja/ultima/enemy",
                new CircleGeometry(encounter.RidoranaMarkerPoint(ultima.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.IsInfernalShadow && encounter.Active && encounter.InfernalDefendClive is { Actor.Targetable: true } defendClive)
            f.Preview("bozja/infernal/clive/qte", new CircleGeometry(defendClive.Actor.Position with { Y = player!.Position.Y }, 1.4f), safe: true, outline: true);
        foreach (var bruteEnemy in encounter.BruteEnemies())
            if (bruteEnemy is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }
                && encounter.Arena.Contains(bruteEnemy.Actor.Position, 0))
                f.Preview($"bozja/brute/enemy/{bruteEnemy.BirthOrder}", new CircleGeometry(
                    bruteEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var lakshmiEnemy in encounter.LakshmiExtremeEnemies())
            if (lakshmiEnemy is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }
                && encounter.Arena.Contains(lakshmiEnemy.Actor.Position, 0))
                f.Preview($"bozja/lakshmiextreme/enemy/{lakshmiEnemy.BirthOrder}", new CircleGeometry(
                    lakshmiEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasHowlingDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } howlingPrimary
            && encounter.Arena.Contains(howlingPrimary.Actor.Position, 0))
            f.Preview("bozja/howling/enemy", new CircleGeometry(howlingPrimary.Actor.Position with { Y = player!.Position.Y }, .5f));
        if (encounter.HasBomberDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } bomberPrimary
            && encounter.Arena.Contains(bomberPrimary.Actor.Position, 0))
            f.Preview("bozja/bomber/enemy", new CircleGeometry(bomberPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasVampDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } vampPrimary
            && encounter.Arena.Contains(vampPrimary.Actor.Position, 0))
            f.Preview("bozja/vamp/enemy", new CircleGeometry(vampPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasSugarDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } sugarPrimary
            && encounter.Arena.Contains(sugarPrimary.Actor.Position, 0))
            f.Preview("bozja/sugar/enemy", new CircleGeometry(sugarPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var daringEnemy in encounter.DaringEnemies())
            if (daringEnemy is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }
                && encounter.Arena.Contains(daringEnemy.Actor.Position, 0))
                f.Preview($"bozja/daring/enemy/{daringEnemy.BirthOrder}", new CircleGeometry(
                    daringEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasBlackCatDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } blackCatPrimary
            && encounter.Arena.Contains(blackCatPrimary.Actor.Position, 0))
            f.Preview("bozja/blackcat/enemy", new CircleGeometry(blackCatPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasTyrantDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } tyrantPrimary
            && encounter.Arena.Contains(tyrantPrimary.Actor.Position, 0))
            f.Preview("bozja/tyrant/enemy", new CircleGeometry(tyrantPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasLindwurmDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } lindwurmPrimary
            && encounter.Arena.Contains(lindwurmPrimary.Actor.Position, 0))
            f.Preview("bozja/lindwurm/enemy", new CircleGeometry(lindwurmPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasShantotoDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } shantotoPrimary
            && encounter.Arena.Contains(shantotoPrimary.Actor.Position, 0))
            f.Preview("bozja/shantoto/enemy", new CircleGeometry(shantotoPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasAlexanderA32Drawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } alexanderPrimary
            && encounter.Arena.Contains(alexanderPrimary.Actor.Position, 0))
            f.Preview("bozja/alexander/enemy", new CircleGeometry(alexanderPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasShinryuDrawing)
        {
            var shinryuEnemyIdx = 0;
            foreach (var shinryuEnemy in encounter.ShinryuDrawEnemies())
                if (encounter.Arena.Contains(shinryuEnemy.Actor.Position, 0))
                    f.Preview($"bozja/shinryu/enemy/{shinryuEnemyIdx++}",
                        new CircleGeometry(shinryuEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        }
        if (encounter.HasUltimaOmegaDrawing)
        {
            var ultimaEnemyIdx = 0;
            foreach (var ultimaEnemy in encounter.UltimaEnemies())
                if (encounter.Arena.Contains(ultimaEnemy.Actor.Position, 0))
                    f.Preview($"bozja/ultima/enemy/{ultimaEnemyIdx++}",
                        new CircleGeometry(ultimaEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        }
        if (encounter.HasKamlanautDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } kamlanautPrimary
            && encounter.Arena.Contains(kamlanautPrimary.Actor.Position, 0))
            f.Preview("bozja/kamlanaut/enemy", new CircleGeometry(kamlanautPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasKirinDrawing)
        {
            var kirinEnemyIdx = 0;
            foreach (var kirinEnemy in encounter.KirinDrawEnemies())
                if (!kirinEnemy.Destroyed && !kirinEnemy.Actor.Dead && kirinEnemy.Actor.Targetable
                    && encounter.Arena.Contains(kirinEnemy.Actor.Position, 0))
                    f.Preview($"bozja/kirin/enemy/{kirinEnemyIdx++}",
                        new CircleGeometry(kirinEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        }
        if (encounter.HasEaldnarcheDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } ealdPrimary
            && encounter.Arena.Contains(ealdPrimary.Actor.Position, 0))
            f.Preview("bozja/eald/enemy", new CircleGeometry(ealdPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasPrisheDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } prishePrimary
            && encounter.Arena.Contains(prishePrimary.Actor.Position, 0))
            f.Preview("bozja/prishe/enemy", new CircleGeometry(prishePrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasFafnirDrawing)
        {
            var fafnirEnemyIdx = 0;
            foreach (var fafnirEnemy in encounter.FafnirDrawEnemies())
                if (!fafnirEnemy.Destroyed && !fafnirEnemy.Actor.Dead && fafnirEnemy.Actor.Targetable
                    && encounter.Arena.Contains(fafnirEnemy.Actor.Position, 0))
                    f.Preview($"bozja/fafnir/enemy/{fafnirEnemyIdx++}",
                        new CircleGeometry(fafnirEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        }
        if (encounter.HasArkAngelsDrawing)
        {
            var arkEnemyIdx = 0;
            foreach (var arkEnemy in encounter.ArkAngelsDrawEnemies(viewer))
                if (!arkEnemy.Destroyed && !arkEnemy.Actor.Dead && arkEnemy.Actor.Targetable
                    && encounter.Arena.Contains(arkEnemy.Actor.Position, 0))
                    f.Preview($"bozja/ark/enemy/{arkEnemyIdx++}",
                        new CircleGeometry(arkEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        }
        if (encounter.HasShadowLordDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } slPrimary
            && encounter.Arena.Contains(slPrimary.Actor.Position, 0))
            f.Preview("bozja/shadowlord/enemy", new CircleGeometry(slPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasBozjaDuelDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } duelPrimary
            && encounter.Arena.Contains(duelPrimary.Actor.Position, 0))
            f.Preview("bozja/duel/enemy", new CircleGeometry(duelPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasAd01MerchantsTaleDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } ad01Primary
            && encounter.Arena.Contains(ad01Primary.Actor.Position, 0))
            f.Preview("bozja/ad01/enemy", new CircleGeometry(ad01Primary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasC01AssDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } c01Primary
            && encounter.Arena.Contains(c01Primary.Actor.Position, 0))
            f.Preview("bozja/c01ass/enemy", new CircleGeometry(c01Primary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasC02AmrDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } c02Primary
            && encounter.Arena.Contains(c02Primary.Actor.Position, 0))
            f.Preview("bozja/c02amr/enemy", new CircleGeometry(c02Primary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasC03AaiDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } c03Primary
            && encounter.Arena.Contains(c03Primary.Actor.Position, 0))
            f.Preview("bozja/c03aai/enemy", new CircleGeometry(c03Primary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasC01AmtDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } c01AmtPrimary
            && encounter.Arena.Contains(c01AmtPrimary.Actor.Position, 0))
            f.Preview("bozja/c01amt/enemy", new CircleGeometry(c01AmtPrimary.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasAllianceFinishDrawing)
        {
            var afEnemyIdx = 0;
            foreach (var (afEnemy, afIsWall) in encounter.AllianceFinishDrawEnemies())
                if (!afEnemy.Destroyed && !afEnemy.Actor.Dead && afEnemy.Actor.Targetable
                    && encounter.Arena.Contains(afEnemy.Actor.Position, 0))
                    f.Preview($"bozja/af/enemy/{afEnemyIdx++}",
                        new CircleGeometry(afEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: afIsWall ? new Vector4(192f / 255f, 192f / 255f, 192f / 255f, 1) : new Vector4(1, 0, 0, 1));
        }
    }
    private void DrawEnemyOutputsFromDrsPart1(RenderFrame f)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var navigating = f.Navigating;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.HasDrsPart1Drawing)
        {
            var drsEnemyIdx = 0;
            foreach (var (drsEnemy, drsIsObject) in encounter.DrsPart1DrawEnemies())
                if (!drsEnemy.Destroyed && !drsEnemy.Actor.Dead && drsEnemy.Actor.Targetable
                    && encounter.Arena.Contains(drsEnemy.Actor.Position, 0))
                    f.Preview($"bozja/drs/enemy/{drsEnemyIdx++}",
                        new CircleGeometry(drsEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: drsIsObject ? new Vector4(1, 128f / 255f, 0, 1) : new Vector4(1, 0, 0, 1));
        }
        if (encounter.HasDrsPart2Drawing)
        {
            var drs2EnemyIdx = 0;
            foreach (var (drsEnemy, drsIsObject) in encounter.DrsPart2DrawEnemies())
                if (!drsEnemy.Destroyed && !drsEnemy.Actor.Dead && drsEnemy.Actor.Targetable
                    && encounter.Arena.Contains(drsEnemy.Actor.Position, 0))
                    f.Preview($"bozja/drs2/enemy/{drs2EnemyIdx++}",
                        new CircleGeometry(drsEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: drsIsObject ? new Vector4(1, 128f / 255f, 0, 1) : new Vector4(1, 0, 0, 1));
        }
        if (encounter.HasStormbloodExtremeDrawing)
        {
            var sbExEnemyIdx = 0;
            foreach (var (sbExEnemy, sbExIsObject) in encounter.StormbloodExtremeDrawEnemies())
                if (!sbExEnemy.Destroyed && !sbExEnemy.Actor.Dead && sbExEnemy.Actor.Targetable
                    && encounter.Arena.Contains(sbExEnemy.Actor.Position, 0))
                    f.Preview($"bozja/sbex/enemy/{sbExEnemyIdx++}",
                        new CircleGeometry(sbExEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: sbExIsObject ? new Vector4(1, 128f / 255f, 0, 1) : new Vector4(1, 0, 0, 1));
        }
        if (encounter.HasEndwalkerExtremeDrawing)
        {
            var ewExEnemyIdx = 0;
            foreach (var (ewEnemy, ewIsObject, ewDanger) in encounter.EndwalkerExtremeDrawEnemies())
                if (!ewEnemy.Destroyed && !ewEnemy.Actor.Dead && ewEnemy.Actor.Targetable
                    && encounter.Arena.Contains(ewEnemy.Actor.Position, 0))
                    f.Preview($"bozja/ewex/enemy/{ewExEnemyIdx++}",
                        new CircleGeometry(ewEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: ewDanger ? new Vector4(1, 0, 0, 1) : (ewIsObject ? new Vector4(1, 128f / 255f, 0, 1) : new Vector4(0, 1, 0, 1)));
        }
        if (encounter.HasForkedBloodDrawing)
        {
            var fbEnemyIdx = 0;
            foreach (var (fbEnemy, fbIsObject, fbDanger) in encounter.ForkedBloodDrawEnemies())
                if (!fbEnemy.Destroyed && !fbEnemy.Actor.Dead && fbEnemy.Actor.Targetable
                    && encounter.Arena.Contains(fbEnemy.Actor.Position, 0))
                    f.Preview($"bozja/fb/enemy/{fbEnemyIdx++}",
                        new CircleGeometry(fbEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: fbDanger ? new Vector4(1, 0, 0, 1) : (fbIsObject ? new Vector4(1, 128f / 255f, 0, 1) : new Vector4(0, 1, 0, 1)));
        }
        if (encounter.HasDawntrailSavageDrawing)
        {
            var dtSavEnemyIdx = 0;
            foreach (var (dtSavEnemy, dtSavPrimary) in encounter.DawntrailSavageDrawEnemies())
                if (!dtSavEnemy.Destroyed && !dtSavEnemy.Actor.Dead && dtSavEnemy.Actor.Targetable
                    && encounter.Arena.Contains(dtSavEnemy.Actor.Position, 0))
                    f.Preview(dtSavPrimary ? "bozja/dtsav/primary" : $"bozja/dtsav/enemy/{dtSavEnemyIdx++}",
                        new CircleGeometry(dtSavEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: new Vector4(1, 0, 0, 1));
        }
        if (encounter.HasDawntrailChaoticDrawing)
        {
            var dtChEnemyIdx = 0;
            foreach (var (dtChEnemy, dtChPrimary) in encounter.DawntrailChaoticDrawEnemies())
                if (!dtChEnemy.Destroyed && !dtChEnemy.Actor.Dead && dtChEnemy.Actor.Targetable
                    && encounter.Arena.Contains(dtChEnemy.Actor.Position, 0))
                    f.Preview(dtChPrimary ? "bozja/dtch/primary" : $"bozja/dtch/enemy/{dtChEnemyIdx++}",
                        new CircleGeometry(dtChEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: new Vector4(1, 0, 0, 1));
        }
        if (encounter.HasStormbloodUltimateDrawing)
        {
            var sbUltActorIdx = 0;
            foreach (var (sbActor, isObject, isDanger) in encounter.StormbloodUltimateDrawActors())
                if (!sbActor.Destroyed && !sbActor.Actor.Dead && (isObject || sbActor.Actor.Targetable)
                    && encounter.Arena.Contains(sbActor.Actor.Position, 0))
                    f.Preview($"bozja/sbult/actor/{sbUltActorIdx++}",
                        new CircleGeometry(sbActor.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: isDanger ? new Vector4(1, 0, 0, 1) : (isObject ? new Vector4(1, 128f / 255f, 0, 1) : new Vector4(0, 1, 0, 1)));
        }
        if (encounter.HasEndwalkerSavageDrawing)
        {
            var ewSavEnemyIdx = 0;
            foreach (var (ewSavEnemy, ewSavPrimary) in encounter.EndwalkerSavageDrawEnemies())
                if (!ewSavEnemy.Destroyed && !ewSavEnemy.Actor.Dead && ewSavEnemy.Actor.Targetable
                    && encounter.Arena.Contains(ewSavEnemy.Actor.Position, 0))
                    f.Preview(ewSavPrimary ? "bozja/ewsav/primary" : $"bozja/ewsav/enemy/{ewSavEnemyIdx++}",
                        new CircleGeometry(ewSavEnemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                        color: new Vector4(1, 0, 0, 1));
            if (encounter.IsP1SErichthonios)
            {
                var p1sIdx = 0;
                foreach (var (bFrom, bTo) in encounter.P1SCellsBorderLines())
                {
                    if (p1sIdx == 0)
                        f.Preview("bozja/ewsav/p1s/inner", new CircleGeometry(encounter.Center with { Y = player!.Position.Y }, 12f),
                            color: new Vector4(1, 1, 1, 1), outline: true);
                    var key = $"bozja/ewsav/p1s/border/{p1sIdx++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, bFrom with { Y = player!.Position.Y }, bTo with { Y = player.Position.Y }, false));
                }
            }
        }
        foreach (var falseFlame in encounter.Ad01PariFalseFlames())
            if (encounter.Arena.Contains(falseFlame.Actor.Position, 0))
                f.Preview($"bozja/ad01/falseflame/{falseFlame.BirthOrder}",
                    new CircleGeometry(falseFlame.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var promathiaEnemy in encounter.PromathiaDrawEnemies())
            if (encounter.Arena.Contains(promathiaEnemy.Actor.Position, 0))
                f.Preview($"bozja/promathia/enemy/{promathiaEnemy.BirthOrder}", new CircleGeometry(
                    promathiaEnemy.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var (enemy, color) in encounter.InfernalDrawEnemies())
            if (!enemy.Destroyed && !enemy.Actor.Dead && enemy.Actor.Targetable && encounter.Arena.Contains(enemy.Actor.Position, 0))
                f.Preview($"bozja/infernal/enemy/{enemy.BirthOrder}",
                    new CircleGeometry(enemy.Actor.Position with { Y = player!.Position.Y }, .5f),
                    color: color switch { 1 => new(1, 0, 1, 1), 2 => new(1, 128f / 255, 0, 1), _ => new(1, 0, 0, 1) });
        foreach (var enemy in encounter.MateusDrawEnemies())
            f.Preview($"bozja/mateus/enemy/{enemy.Actor.Id}",
                new CircleGeometry(encounter.RidoranaMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.FalseIdolDrawEnemies())
            f.Preview($"bozja/falseidol/enemy/{enemy.Actor.Id}",
                new CircleGeometry(encounter.FalseIdolMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.HasHaloneDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } halonePrimary)
            f.Preview($"bozja/halone/enemy/{halonePrimary.Actor.Id}", new CircleGeometry(
                encounter.HaloneMarkerPoint(halonePrimary.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasThaliakDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } thaliakPrimary)
            f.Preview($"bozja/thaliak/enemy/{thaliakPrimary.Actor.Id}", new CircleGeometry(
                encounter.ThaliakMarkerPoint(thaliakPrimary.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasAlthykDrawing)
            foreach (var boss in new[] { encounter.Primary, encounter.AlthykNymeia })
                if (boss is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
                    f.Preview($"bozja/althyk/boss/{boss.BirthOrder}", new CircleGeometry(
                        encounter.AlthykMarkerPoint(boss.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasNophicaDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } nophicaPrimary)
            f.Preview("bozja/nophica/primary", new CircleGeometry(
                encounter.NophicaMarkerPoint(nophicaPrimary.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        if (encounter.HasFatherDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } fatherPrimary)
            f.Preview("bozja/father/primary", new CircleGeometry(
                encounter.FatherMarkerPoint(fatherPrimary.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var enemy in encounter.MenphinaDrawEnemies().Where(e => ReferenceEquals(e, encounter.Primary)))
            f.Preview($"bozja/menphina/enemy/{enemy.Actor.Id}",
                new CircleGeometry(encounter.MenphinaMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        var crescentEnemyIndex = 0;
        foreach (var enemy in encounter.CrescentCEDrawEnemies())
            if (!enemy.Destroyed && !enemy.Actor.Dead && enemy.Actor.Targetable)
                f.Preview($"bozja/crescent/enemy/{crescentEnemyIndex++}", new CircleGeometry(
                    encounter.CrescentCEMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new Vector4(1, 0, 0, 1));
        foreach (var coin in encounter.CE115CoinObjects(viewer))
            if (!coin.Actor.Dead)
                f.Preview($"bozja/crescent/coin/{coin.Actor.Id}", new CircleGeometry(
                    encounter.CrescentCEMarkerPoint(coin.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new Vector4(1, 128f / 255, 0, 1));
        if (encounter.HasSanguineRecluseDrawing && encounter.Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } ftb0Primary)
            f.Preview("bozja/ftb0/enemy", new CircleGeometry(
                encounter.QuestControlMarkerPoint(ftb0Primary.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new Vector4(1, 0, 0, 1));
        var controlEnemyIndex = 0;
        foreach (var (enemy, objectColor) in encounter.QuestControlDrawEnemies())
            if (!enemy.Destroyed && !enemy.Actor.Dead && enemy.Actor.Targetable)
                f.Preview($"bozja/control/enemy/{controlEnemyIndex++}",
                    new CircleGeometry(encounter.QuestControlMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: objectColor ? new Vector4(1, 128f / 255, 0, 1) : new Vector4(1, 0, 0, 1));
        foreach (var enemy in encounter.DawntrailQuestDrawEnemies())
            f.Preview($"bozja/dt/enemy/{enemy.BirthOrder}",
                new CircleGeometry(encounter.DawntrailQuestMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        var ewMsqEnemyIdx = 0;
        foreach (var enemy in encounter.EndwalkerMsqDrawEnemies())
            f.Preview($"bozja/ewmsq/enemy/{ewMsqEnemyIdx++}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        var w1EnemyIdx = 0;
        foreach (var (enemy, colorKind) in encounter.QuestBossWave1DrawEnemies()
            .Concat(encounter.QuestBossWave2ADrawEnemies())
            .Concat(encounter.QuestBossWave2BDrawEnemies())
            .Concat(encounter.QuestBossWave2CDrawEnemies()))
            f.Preview($"bozja/w1/enemy/{w1EnemyIdx++}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: colorKind switch
                {
                    1 => new(0, 1, 0, 1),
                    2 => new(1, 0.5f, 0, 1),
                    3 => new(1, 1, 0, 1),
                    _ => new(1, 0, 0, 1),
                });
        foreach (var marker in encounter.DawntrailQuestPriorityPlayers(viewer))
            f.Preview($"bozja/dt/priority/{marker.Slot}",
                new CircleGeometry(encounter.DawntrailQuestMarkerPoint(marker.Actor.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: marker.Danger ? new Vector4(1, 0, 0, 1) : new Vector4(192f / 255, 192f / 255, 192f / 255, 1));
        if (encounter.IsTturuhhetso && encounter.TturuhhetsoOrbs.Any())
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, "收球阶段建议疾跑" }.Where(t => t != null));
        foreach (var enemy in encounter.NaldthalDrawEnemies())
            f.Preview($"bozja/naldthal/enemy/{enemy.Actor.Id}",
                new CircleGeometry(((AllianceArenaGeometry)encounter.Arena).MarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        if (encounter.BruteInterruptTargets.Any())
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, "打断意图（仅诊断）" }.Where(t => t != null));
        if (encounter.BomberImmunityIntent(viewer))
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, "防击退动作意图（仅诊断）" }.Where(t => t != null));
        if (encounter.ShishioSprintIntent(viewer))
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, "疾跑意图（仅诊断）" }.Where(t => t != null));
        if (encounter.IsMateus && encounter.Active && encounter.MateusAir.ActionIntent(viewer) is { } sprintIntent)
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, sprintIntent }.Where(t => t != null));
        if (encounter.CE115InteractTarget(viewer) is { } ce115CoinTarget)
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, $"可交互金币：{ce115CoinTarget.Actor.Name}（仅诊断）" }.Where(t => t != null));
        foreach (var dispel in encounter.ForkedBloodDispelTargets())
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, $"可驱散目标：{dispel.Actor.Name}（仅诊断）" }.Where(t => t != null));
        if (navigating) PredictedDamage = encounter.UsesDrawnArena ? preparedArenaDamage : encounter.DamageForHost(viewer).ToArray();
        if (navigating && IsMechanismEnabled("面向控制")) PlannedFacing = encounter.UsesDrawnArena ? preparedArenaFacing : encounter.Facing(player!);
        if (navigating && (encounter.IsCh01CloudOfDarkness || encounter.IsRedGirl || encounter.IsEx5Necron || encounter.IsForkedBlood || encounter.IsBruteNormal || encounter.IsAlexanderA32 || encounter.IsPromathia || encounter.IsShinryuParadox || encounter.IsMerchantObjects || encounter.IsAd01Pari || encounter.IsFafnir || encounter.IsArkAngels || encounter.IsRokkonGorai || encounter.IsRokkonYozakura || encounter.IsAlZahbi || encounter.IsAwaern || encounter.IsCriterionAloaloFront || encounter.IsAlbeleo || encounter.IsQuestControl || encounter.IsWorthyOfHisBack || encounter.IsQuestBossWave1 || encounter.IsQuestBossWave2A || encounter.IsQuestBossWave2B || encounter.IsQuestBossWave2C || encounter.IsCrescentCE || encounter.IsSkirmish || encounter.IsHalone || encounter.IsNaldthal || encounter.IsMenphina || encounter.IsAegis || encounter.IsSuperiorFlight || encounter.IsHeavyFlight || encounter.IsMateus || encounter.Definition.Rules.Any(r => r.Kind is BozjaRuleKind.Gaze or BozjaRuleKind.TooHot)))
        {
            var partyPlayer = encounter.Party.FirstOrDefault(p => p.Slot == 0);
            var playerHeight = partyPlayer == null ? 0
                : encounter.Actors.GetValueOrDefault(partyPlayer.EntityId)?.Actor.Position.Y ?? 0;
            PlannedTargetId = QuestTargetPriority.Select(encounter.Definition.Territory,
                encounter.Actors.Values.Select(a => encounter.IsCriterionAloaloFront
                    ? a.Actor with { ObjectIndex = a.CreationObjectIndex, FateId = a.CreationFateId } : a.Actor), player!.TargetId, player.Position,
                encounter.Party.Select(p => p.EntityId).ToHashSet(), allowedFate,
                encounter.IsCh01CloudOfDarkness ? actor => encounter.Ch01TargetPriority(viewer, actor)
                : encounter.IsRedGirl ? actor => encounter.RedGirlTargetPriority(viewer, actor)
                : encounter.IsEx5Necron ? actor => encounter.DtEx5TargetPriority(viewer, actor)
                : encounter.IsM08SHowlingBlade ? actor => encounter.M08STargetPriority(viewer, actor)
                : encounter.IsForkedBlood ? actor => encounter.ForkedBloodTargetPriority(viewer, actor)
                : encounter.IsMagitekVanguard ? actor => encounter.VanguardTargetPriority(viewer, actor)
                : encounter.IsShinryuParadox ? actor => encounter.ShinryuTargetPriority(viewer, actor)
                : encounter.IsFafnir ? encounter.FafnirTargetPriority
                : encounter.IsArkAngels ? actor => encounter.Actors.TryGetValue(actor.Id, out var bozja) ? encounter.ArkAngelsTargetPriority(bozja, viewer) : null
                : encounter.IsImmaculateWarrior ? actor => encounter.ImmaculateTargetPriority(viewer, actor)
                    : encounter.IsSuperiorFlight ? actor => encounter.SuperiorTargetPriority(viewer, actor)
                    : encounter.IsCrescentCursed ? actor => encounter.CrescentCursedTargetPriority(viewer, actor)
                    : encounter.IsWorthyOfHisBack ? actor => encounter.EndwalkerMsqTargetPriority(viewer, actor)
                    : encounter.IsQuestBossWave1 ? actor => encounter.QuestBossWave1TargetPriority(viewer, actor)
                    : encounter.IsQuestBossWave2A ? actor => encounter.QuestBossWave2ATargetPriority(viewer, actor)
                    : encounter.IsQuestBossWave2B ? actor => encounter.QuestBossWave2BTargetPriority(viewer, actor)
                    : encounter.IsQuestBossWave2C ? actor => encounter.QuestBossWave2CTargetPriority(viewer, actor)
                    : encounter.TargetPriority, playerHeight);
            if (encounter.IsCrescentTiny && encounter.CrescentTinyForcedTarget(viewer) is not 0 and var tinyTarget)
                PlannedTargetId = tinyTarget;
            if (encounter.IsQuestBossWave2A && encounter.QuestBossWave2AForcedTarget(viewer) is not 0 and var w2aTarget)
                PlannedTargetId = w2aTarget;
        }
        PredictedDamageText = PredictedDamage.Length == 0 ? null
            : $"预计伤害：{PredictedDamage.Length}组，{PredictedDamage.Sum(d => BitOperations.PopCount(d.Mask))}人次";
    }
}
