using UnrealBuildTool;
public class EmberUEEditorTarget : TargetRules
{
    public EmberUEEditorTarget(TargetInfo Target) : base(Target)
    {
        Type = TargetType.Editor;
        DefaultBuildSettings = BuildSettingsVersion.V8;
        IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_9;
        ExtraModuleNames.Add("EmberUE");
    }
}
