namespace MasterPlayer.Spatial.SafeZone;

/// <summary>支持按危险余量外扩的自定义几何模板。</summary>
public interface IDangerInflatableTemplate
{
    GeometryTemplate Inflate(float margin);
}
