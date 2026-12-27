using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PottersCraft;

/// <summary>Draws the rotating head and workpiece together. The block mesh supplies the fixed frame.</summary>
public sealed class WheelRenderer(ICoreClientAPI api, WheelEntity wheel) : IRenderer
{
    public double RenderOrder => 0.5;
    public int RenderRange => 40;
    readonly Matrixf matrix = new();
    MultiTextureMeshRef mesh, marker;
    float seconds, angle;
    bool dirty = true, disposed;
    public void Sync(int remaining)
    {
        seconds = remaining / 1000f;
        dirty = true;
    }

    MeshData Part(string name)
    {
        var shape = Shape.TryGet(api, new AssetLocation("potterscraft", "shapes/block/" + name + ".json"));
        api.Tesselator.TesselateShape(wheel.Block, shape, out var data);
        return data;
    }

    internal static void Profile(MeshData clay, int height, int rim, bool smooth, bool trimmed,
        ThrowStage progress = ThrowStage.Pulled)
    {
        for (int i = 0; i < clay.VerticesCount * 3; i += 3)
        {
            var xyz = clay.xyz;
            // Clay walls span 11.45 to 16 model units. Convert block coordinates to
            // a fraction up the wall, keeping the foot anchored at t = 0.
            float t = Math.Clamp((xyz[i+1]*16 - 11.45f)/4.55f, 0, 1);
            if (progress < ThrowStage.Opened)
            {
                // Close the upper rings into a dome. The lump orbits one model unit
                // off the spindle until the potter braces it into the center.
                float scale = MathF.Sqrt(1 - t*t);
                xyz[i] = .5f + (xyz[i] - .5f)*scale + (progress == ThrowStage.Lump ? 1f/16 : 0);
                xyz[i+2] = .5f + (xyz[i+2] - .5f)*scale;
                xyz[i+1] -= t * 1.65f/16;
                continue;
            }
            // Interpolate from the base to the rim. The sine adds belly only between them.
            float radius = 2 + (rim * .72f - 2)*t + (height > 2 ? 1.35f : .4f)*MathF.Sin(t*MathF.PI);
            if (smooth) radius -= .22f * MathF.Sin(t*MathF.PI);
            // Pare the lower shoulder without changing the rim or vessel class.
            if (trimmed) radius -= .55f * (1 - t);
            xyz[i] = .5f + (xyz[i] - .5f)*radius/2;
            xyz[i+2] = .5f + (xyz[i+2] - .5f)*radius/2;
            xyz[i+1] += t * (height*1.35f - 3.8f)/16;
        }
    }

    void Rebuild()
    {
        var data = Part("flywheel");
        if (wheel.Stage >= 2) data.AddMeshData(Part("axle"));
        if (wheel.Stage >= 3) data.AddMeshData(Part("bearing"));
        if (wheel.Stage >= 4) data.AddMeshData(Part("head"));
        marker?.Dispose();
        marker = wheel.Stage is >= 4 and < WheelEntity.Complete
            ? api.Render.UploadMultiTextureMesh(Part("marker" + wheel.Stage)) : null;
        if (wheel.Bat) data.AddMeshData(Part("bat").Translate(0, 11f/16, 0));
        if (wheel.Color != "")
        {
            var clay = Part(wheel.Color == "blue" ? "clay" : "clay" + wheel.Color);
            Profile(clay, wheel.Height, wheel.Rim, wheel.Smooth, wheel.Finish >= FinishStage.Skimmed, wheel.Progress);
            if (wheel.Bat) clay.Translate(0, .5f/16, 0);
            // Rotate around the midpoint between foot and rim so the inverted
            // rim rests on the head. A half turn preserves winding.
            if (wheel.Inverted)
                clay.Rotate(new Vec3f(.5f, (11 + 16 + wheel.Height*1.35f - 3.8f)/32, .5f), MathF.PI, 0, 0);
            if (wheel.Burnished) Burnishing.Polish(clay, wheel.Finish == FinishStage.FinalDry
                ? Burnishing.Surface.DryOrBisque : Burnishing.Surface.LeatherHard);
            data.AddMeshData(clay);
        }
        mesh?.Dispose();
        mesh = api.Render.UploadMultiTextureMesh(data);
        dirty = false;
    }

    public void OnRenderFrame(float dt, EnumRenderStage stage)
    {
        if (disposed || wheel.Stage == 0) return;
        seconds = Math.Max(0, seconds - dt);
        // Speed falls linearly as the kick runs out. Only the server decides when shaping ends.
        angle = (angle + seconds * dt) % MathF.Tau;
        var p = wheel.Pos;
        var cam = api.World.Player.Entity.CameraPos;
        if (cam.SquareDistanceTo(p.X,p.Y,p.Z) > 1600) return;
        if (dirty) Rebuild();
        var r = api.Render;
        var shader = r.PreparedStandardShader(p.X,p.Y,p.Z);
        shader.ModelMatrix = matrix.Identity().Translate(p.X-cam.X+.5,p.Y-cam.Y,p.Z-cam.Z+.5)
            .RotateY(angle)
            // Each successful tap reduces the tilt around the spindle.
            .RotateZ(marker == null ? 0 : .018f * (WheelEntity.Complete - wheel.Stage))
            .Translate(-.5f,0,-.5f).Values;
        shader.ViewMatrix = r.CameraMatrixOriginf;
        shader.ProjectionMatrix = r.CurrentProjectionMatrix;
        r.RenderMultiTextureMesh(mesh, "tex");
        if (marker != null)
        {
            shader.ModelMatrix = matrix.Identity().Translate(p.X-cam.X,p.Y-cam.Y,p.Z-cam.Z).Values;
            r.RenderMultiTextureMesh(marker, "tex");
        }
        shader.Stop();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        api.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        mesh?.Dispose();
        marker?.Dispose();
    }
}
