#if RIMWORLD_1_7
using RimWorld;

namespace QuestEditor_Library;

public sealed partial class MapComponent_Domain
{
    internal void RefreshContestBackground()
    {
        var data = MapComponent_CustomMapData.GetComp(map);
        if (ActiveDomainCount > 1)
        {
            if (panoramaHidden) return;
            panoramaBackground ??= data.background?.Copy() ?? new();
            data.background = new CustomMapBackgroundData { drawScope = CustomMapBackgroundDrawScope.CameraVisible, alpha = 0f };
            panoramaHidden = true;
            panoramaOwner = null;
        }
        else
        {
            MapComponent_Domain? survivor = Instances.FirstOrDefault(side => side.Active);
            if (survivor?.panoramaBackground == null || (!panoramaHidden && ReferenceEquals(panoramaOwner, survivor))) return;
            data.background = survivor.panoramaBackground.Copy();
            panoramaHidden = false;
            panoramaOwner = survivor;
        }
        data.RefreshBackgroundDrawing();
        map.mapDrawer.WholeMapChanged(MapMeshFlagDefOf.Terrain);
    }

    private CustomMapBackgroundData? panoramaBackground;
    private MapComponent_Domain? panoramaOwner;
    private bool panoramaHidden;
}
#endif
