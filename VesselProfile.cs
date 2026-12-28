using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace PottersCraft;

// Zero means hand-built or pre-0.12. Only completed, trimmed pieces get a
// profile. Keep the two slider values and rib bit together across batch saves.
internal readonly record struct VesselProfile(int Height, int Rim, bool Smooth)
{
    internal const string Key = "potterscraftProfile";
    internal int Code => Height | Rim << 3 | (Smooth ? 64 : 0);
    // Creative /giveblock parses JSON numbers as Int64. Read only small
    // whole codes so oversized values cannot wrap into valid shapes or bands.
    internal static int ReadCode(ITreeAttribute data, string key) => data?[key] switch
    {
        IntAttribute i => i.value,
        LongAttribute l when l.value is >= 0 and <= 127 => (int)l.value,
        _ => 0
    };

    internal static VesselProfile Read(ITreeAttribute data, string key = Key)
    {
        int n = ReadCode(data, key);
        var p = new VesselProfile(n & 7, (n >> 3) & 7, (n & 64) != 0);
        return n == p.Code && p.Height is >= 1 and <= 5 && p.Rim is >= 1 and <= 6 ? p : default;
    }
    internal void Write(ITreeAttribute data, string key = Key)
    {
        if (Code == 0) data.RemoveAttribute(key);
        else data.SetInt(key, Code);
    }

    // Same dimensions as the pulled wheel mesh, in sixteenths of a block.
    internal float Radius(float t, bool trimmed)
    {
        float belly = (Height > 2 ? 1.35f : .4f) - (Smooth ? .22f : 0);
        return 2 + (Rim * .72f - 2)*t + belly*MathF.Sin(t*MathF.PI) - (trimmed ? .55f*(1-t) : 0);
    }

    // Use the largest mapped face of the original vessel as a swatch so
    // glaze, clay and resource packs keep their own atlas and texture.
    internal MeshData Display(MeshData source, GlazePattern pattern = GlazePattern.Full, TextureAtlasPosition clay = null)
    {
        if (Code == 0 || source.Uv == null || source.TextureIndicesCount == 0) return source;
        float area = 0, u = 0, v = 0, du = 0, dv = 0;
        int texture = 0;
        for (int f = 0; f < Math.Min(source.TextureIndicesCount, source.VerticesCount/4); f++)
        {
            float x = 1, y = 1, x2 = 0, y2 = 0;
            for (int k = f*8; k < f*8+8; k += 2)
            {
                x = Math.Min(x,source.Uv[k]); x2 = Math.Max(x2,source.Uv[k]);
                y = Math.Min(y,source.Uv[k+1]); y2 = Math.Max(y2,source.Uv[k+1]);
            }
            if ((x2-x)*(y2-y) <= area) continue;
            du = x2-x; dv = y2-y; u = x; v = y; area = du*dv;
            texture = source.TextureIds[source.TextureIndices[f]];
        }
        if (area == 0) return source;
        var mesh = new MeshData(1200,1800);
        const int sides = 12;
        // Ground storage has four half-block quadrants. Keep even the
        // widest belly inside one quadrant and anchor the foot at floor level.
        const float scale = .85f / 16;
        float top = 5 + Height*1.35f - 3.8f;
        float r = 0, h = 0;
        void Ring(float radius, float level, int tint = 255, int band = 0)
        {
            bool bare = clay != null && !pattern.Covered(band);
            float left = bare ? clay.x1 : u, topUv = bare ? clay.y1 : v;
            float width = bare ? clay.x2 - clay.x1 : du, height = bare ? clay.y2 - clay.y1 : dv;
            for (int i = 0; i < sides; i++)
            {
                float a = i*MathF.Tau/sides, b = (i+1)*MathF.Tau/sides;
                float mid = (a+b)/2;
                var face = Math.Abs(level-h) < Math.Abs(radius-r)
                    ? radius > r ? BlockFacing.DOWN : BlockFacing.UP
                    : BlockFacing.FromNormal(new Vec3f(MathF.Cos(mid),0,MathF.Sin(mid)) * Math.Sign(level-h));
                int start = mesh.VerticesCount;
                void Point(float angle, float size, float elevation, float s)
                {
                    mesh.AddVertexWithFlags(.5f+size*scale*MathF.Cos(angle), elevation*scale,
                        .5f+size*scale*MathF.Sin(angle), left+width*s, topUv+height*(.95f-.9f*elevation/top),
                        unchecked((int)0xff000000) | tint*0x10101, face.NormalPackedFlags);
                }
                Point(a,r,h,.05f); Point(a,radius,level,.05f);
                Point(b,radius,level,.95f); Point(b,r,h,.95f);
                mesh.AddIndices(start,start+1,start+2,start,start+2,start+3);
                mesh.AddTextureId(bare ? clay.atlasTextureId : texture);
                mesh.AddXyzFace(face.MeshDataIndex);
                mesh.AddRenderPass((short)EnumChunkRenderPass.Opaque);
                mesh.AddColorMapIndex(0,0);
            }
            r = radius; h = level;
        }
        Ring(1.45f,0); Ring(1.45f,.36f,215); Ring(1.38f,.45f);
        for (int j = 1; j <= 10; j++)
        {
            float t = j/10f;
            bool ridge = !Smooth && j % 2 == 1;
            Ring(Radius(t,true)+(ridge ? .045f : 0), .45f+(top-.45f)*t, ridge ? 238 : 255, j);
        }
        // The lip and inner wall are glazed even on exterior-only bands.
        pattern = GlazePattern.Full;
        Ring(Radius(1,true)-.26f,top);
        for (int j = 9; j >= 0; j--)
            Ring(Radius(j/10f,true)-.26f,.55f+(top-.55f)*j/10,205);
        Ring(0,.55f,185);
        return mesh;
    }
}
