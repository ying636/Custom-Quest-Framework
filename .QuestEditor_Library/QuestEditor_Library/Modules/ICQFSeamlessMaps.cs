#if RIMWORLD_1_7
using Verse;

namespace QuestEditor_Library;

internal interface ICQFSeamlessMaps : IDisposable
{
    void Register(CQFCompositeMapInstance group, CQFCompositeMapConnection link);
    void Forget(Map map);
    bool TryQueue(Pawn pawn, Map map, IntVec3 cell);
}
#endif
