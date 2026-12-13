using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PottersCraft;

public sealed class WheelRenderer(ICoreClientAPI api, WheelEntity wheel) : IRenderer
{
    public double RenderOrder => 0.5;
    public int RenderRange => 40;
    readonly Matrixf matrix = new();
    MultiTextureMeshRef mesh;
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

    void Rebuild()
    {
        var data = Part("head");
        if (wheel.Color != "")
        {
            var clay = Part(wheel.Color == "blue" ? "clay" : "clay" + wheel.Color);
            for (int i = 0; i < clay.VerticesCount * 3; i += 3)
            {
                var xyz = clay.xyz;
                float t = Math.Clamp((xyz[i+1]*16 - 11.45f)/4.55f, 0, 1);
                float radius = 2 + (wheel.Rim * .72f - 2)*t + (wheel.Height > 2 ? 1.35f : .4f)*MathF.Sin(t*MathF.PI);
                xyz[i] = .5f + (xyz[i] - .5f)*radius/2;
                xyz[i+2] = .5f + (xyz[i+2] - .5f)*radius/2;
                xyz[i+1] += t * (wheel.Height*1.35f - 3.8f)/16;
            }
            data.AddMeshData(clay);
        }
        mesh?.Dispose();
        mesh = api.Render.UploadMultiTextureMesh(data);
        dirty = false;
    }

    public void OnRenderFrame(float dt, EnumRenderStage stage)
    {
        if (disposed) return;
        seconds = Math.Max(0, seconds - dt);
        angle = (angle + seconds * dt) % MathF.Tau;
        var p = wheel.Pos;
        var cam = api.World.Player.Entity.CameraPos;
        if (cam.SquareDistanceTo(p.X,p.Y,p.Z) > 1600) return;
        if (dirty) Rebuild();
        var r = api.Render;
        var shader = r.PreparedStandardShader(p.X,p.Y,p.Z);
        shader.ModelMatrix = matrix.Identity().Translate(p.X-cam.X+.5,p.Y-cam.Y,p.Z-cam.Z+.5)
            .RotateY(angle).Translate(-.5f,0,-.5f).Values;
        shader.ViewMatrix = r.CameraMatrixOriginf;
        shader.ProjectionMatrix = r.CurrentProjectionMatrix;
        r.RenderMultiTextureMesh(mesh, "tex");
        shader.Stop();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        api.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        mesh?.Dispose();
    }
}
