using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class HaloneCatalog
{
    internal static readonly BozjaDefinition Definition = new("A23Halone", "哈罗妮", 0x3DAD, 0,
        new(-700, 0, 600), new CircleGeometry(new(-700, 0, 600), 29.5f),
        [
            new("RainOfSpearsFirst", [32122], BozjaRuleKind.CastCounter),
            new("RainOfSpearsRest", [32123], BozjaRuleKind.CastCounter),
            new("SpearsThree", [32120], BozjaRuleKind.CircleBait, new CircleTemplate(5)),
            new("WrathOfHalone", [32100], BozjaRuleKind.Aoe, new CircleTemplate(25)),
            new("GlacialSpearSmall", [], BozjaRuleKind.Artillery, EnemyOid: 0x3DAE),
            new("GlacialSpearLarge", [], BozjaRuleKind.Artillery, EnemyOid: 0x3DAF),
            new("IceDart", [32102], BozjaRuleKind.Spread, new CircleTemplate(6)),
            new("IceRondel", [32103], BozjaRuleKind.Stack, new CircleTemplate(6), MinStackSize: 8, MaxStackSize: 8),
            new("Niphas", [32105], BozjaRuleKind.Aoe, new CircleTemplate(9)),
            new("FurysAegis", [32111, 32112, 32113, 32114, 32115, 32116, 32117], BozjaRuleKind.CastCounter),
            new("Tetrapagos", [32070, 32071, 32072, 32073, 32078, 32079, 32080, 32081], BozjaRuleKind.Artillery),
            new("Lochos1", [32091, 32092], BozjaRuleKind.Artillery),
            new("Lochos2", [32091, 32092], BozjaRuleKind.Artillery),
            new("DoomSpear", [32943, 32944, 32945], BozjaRuleKind.Tower, new CircleTemplate(6), TowerMinSoakers: 8, TowerMaxSoakers: 8),
            new("ThousandfoldThrust", [32087, 32088], BozjaRuleKind.Artillery),
            new("WillOfTheFury", [32094, 32095, 32096, 32097, 32098], BozjaRuleKind.Artillery),
            new("Octagons", [], BozjaRuleKind.Artillery),
        ], PullRadius: float.PositiveInfinity, SampleRadius: 29.5f, Territory: 1118);
}
