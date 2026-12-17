using System.Xml.Linq;
using RimWorld;
using Verse;

namespace QuestEditor_Library;

public class CQFAction_MapPassage : CQFAction
{
    public override CQFActionCategory ActionCategory => CQFActionCategory.MapAction;

    public override void Work(Dictionary<string, TargetInfo> targets, Quest quest)
    {
        if (!targets.TryGetValue("Position", out TargetInfo position) || position.Map == null)
            throw new InvalidOperationException("[CQF] Missing passage map for " + regionKey);
        MapComponent_CustomMapData.GetComp(position.Map).RegisterPassage(this);
    }

    public virtual bool CanEnter(Pawn pawn) => true;

    public virtual (Map? Map, IntVec3 Cell) ResolveDestination(Pawn pawn)
    {
        CQFCompositeMapInstance? group = GameComponent_MapManager.Instance?.GetCompositeMap(pawn.Map);
        return (group?.MapDatabase.Find(destination, lookup), arrival);
    }

    public virtual void OnArrived(Pawn pawn, Map source) { }

    public override XElement SaveToXElement(string nodeName)
    {
        XElement result = base.SaveToXElement(nodeName);
        result.Add(new XElement("regionKey", regionKey), new XElement("destination", destination),
            new XElement("lookup", lookup), new XElement("arrivalRegion", arrivalRegion),
            new XElement("requireUnfogged", requireUnfogged), new XElement("focus", focus));
        if (arrival.IsValid) result.Add(new XElement("arrival", arrival));
        if (conditions.Count > 0) result.Add(CQFSerialization.SaveList_Saveable(conditions, "conditions"));
        if (actions.Count > 0) result.Add(CQFSerialization.SaveList_Saveable(actions, "actions"));
        return result;
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref regionKey, "regionKey", "");
        Scribe_Values.Look(ref destination, "destination", "");
        Scribe_Values.Look(ref lookup, "lookup", CQFCompositeMapLookup.MapKey);
        Scribe_Values.Look(ref arrival, "arrival", IntVec3.Invalid);
        Scribe_Values.Look(ref arrivalRegion, "arrivalRegion", "");
        Scribe_Values.Look(ref requireUnfogged, "requireUnfogged", true);
        Scribe_Values.Look(ref focus, "focus", true);
        Scribe_Collections.Look(ref conditions, "conditions", LookMode.Deep);
        Scribe_Collections.Look(ref actions, "actions", LookMode.Deep);
    }

    public string regionKey = "";
    public string destination = "";
    public CQFCompositeMapLookup lookup = CQFCompositeMapLookup.MapKey;
    public IntVec3 arrival = IntVec3.Invalid;
    public string arrivalRegion = "";
    public bool requireUnfogged = true;
    public bool focus = true;
    public List<DialogCondition> conditions = new();
    public List<CQFAction> actions = new();
}
