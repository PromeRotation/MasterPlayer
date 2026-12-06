namespace MasterPlayer.Mechanics.DeepDungeon;

/// <summary>A running boss script that tells a deep-dungeon floor script whether its boss encounter is active.</summary>
internal interface IDeepDungeonBossObserver
{
    bool ObserveDeepDungeonBoss(DateTime now, byte dungeonId);
}
