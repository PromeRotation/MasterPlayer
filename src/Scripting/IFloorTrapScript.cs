namespace MasterPlayer.Scripting;

/// <summary>暴露楼层隐藏陷阱手动修正能力的脚本接口。</summary>
public interface IFloorTrapScript
{
    bool HasFloorMap { get; }
    void IgnoreNearestFloorTrap();
}
