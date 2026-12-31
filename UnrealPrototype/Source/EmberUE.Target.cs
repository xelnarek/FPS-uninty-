using UnrealBuildTool;
public class EmberUETarget : TargetRules
{
    public EmberUETarget(TargetInfo Target) : base(Target)
    {
        Type = TargetType.Game;
        DefaultBuildSettings = BuildSettingsVersion.V5;
        ExtraModuleNames.Add("EmberUE");
    }
}
