namespace QuestEditor_Library;

public sealed class CQFSeamlessMapsModule : ICQFModule
{
    public void Initialize()
    {
        if (CQFModuleLoader.SeamlessFactory != null)
            throw new InvalidOperationException("[CQF] Duplicate SeamlessMaps registration.");
        CQFModuleLoader.SeamlessFactory = manager => new CQFSeamlessRuntime(manager);
    }
}
