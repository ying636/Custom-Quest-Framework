using QuestEditor_Library;
using UnityEngine;
using Verse;

namespace CQF.MapProjectionChecks;

public sealed partial class ProjectionChecksDriver
{
    private IEnumerable<object?> CheckProjectionRefreshPolicy()
    {
        Map hostMap = host!;
        CQFMapProjection projection = control!;
        CQFMapProjection? previousFocus = CQFMapProjectionContext.Focused;
        CQFMapProjectionContext.ReturnToHost();
        Find.CameraDriver.SetRootPosAndSize(new Vector3(44f, 0f, 34f), 32f);
        foreach (object? wait in Frames(10)) yield return wait;

        int refreshFrames = 60;
        int policyCalls = 0;
        Camera? sampledCamera = null;
        Rect sampledScreen = default;
        CQFMapProjection? sampledProjection = null;
        projection.RefreshFramesForView = (current, camera, screen) =>
        {
            policyCalls++;
            sampledProjection = current;
            sampledCamera = camera;
            sampledScreen = screen;
            return refreshFrames;
        };

        try
        {
            using (CQFMapProjection copy = projection.Copy())
            {
                int callsBeforePreview = policyCalls;
                Check(copy.RefreshFramesForView == projection.RefreshFramesForView, "an in-memory projection copy preserves its view refresh policy");
                copy.RenderPreview(hostMap);
                Check(policyCalls == callsBeforePreview, "the source preview keeps its configured interval without calling the view refresh policy");
            }

            foreach (object? wait in Frames(2)) yield return wait;
            int distantFrame = projection.RenderedFrame;
            Check(distantFrame >= 0 && policyCalls > 0 && sampledProjection == projection
                && sampledCamera == Current.Camera && sampledScreen == projection.ScreenRect(Current.Camera),
                "the view refresh policy receives the live projection, host camera and screen rectangle");
            foreach (object? wait in Frames(5)) yield return wait;
            Check(projection.RenderedFrame == distantFrame, "an unfocused distant projection reuses its rendered frame");

            refreshFrames = 1;
            foreach (object? wait in Frames(3)) yield return wait;
            Check(projection.RenderedFrame > distantFrame, "a near view refreshes promptly after leaving the distant policy interval");

            refreshFrames = 60;
            CQFMapProjectionContext.Focus(hostMap, projection);
            int callsBeforeFocus = policyCalls;
            foreach (object? wait in Frames(2)) yield return wait;
            int firstFocusedFrame = projection.RenderedFrame;
            foreach (object? wait in Frames(4)) yield return wait;
            Check(CQFMapProjectionContext.Focused == projection && projection.RenderedFrame - firstFocusedFrame >= 3
                && policyCalls == callsBeforeFocus, "a focused projection renders each frame without applying its distant policy");
        }
        finally
        {
            projection.RefreshFramesForView = null;
            CQFMapProjectionContext.Focus(hostMap, previousFocus);
        }
    }
}
