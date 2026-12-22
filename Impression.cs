using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace PottersCraft;

internal static class Impression
{
    static readonly string[] Moon = ["...###...", "..###....", ".###.....", ".###.....", ".###.....", ".####...#", "..######.", "...####.."];
    static readonly string[] Sun = ["....#....", ".#.....#.", "...###...", "..#####..", "#.#####.#", "..#####..", "...###...", ".#.....#.", "....#...."];
    internal static string[] Symbol(bool moon) => moon ? Moon : Sun;

    // Five rows of three bits per initial. Non-Latin names retain their full
    // signature in inspection even when there is no miniature letter here.
    const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    static readonly string[] Glyphs = ("25755 65656 34443 65556 74647 74644 34553 55755 72227 11152 55655 44447 57755 " +
        "57775 25552 65644 25573 65655 34216 72222 55557 55552 55775 55255 55222 71247 " +
        "75557 26227 71647 71317 55711 74617 34757 71222 75757 75716").Split(' ');

    internal static MeshData Flip(MeshData original, string mark, TextureAtlasPosition shade = null)
    {
        if (original.VerticesCount < 4) return original;
        // The shared mesh already includes vanilla's display scale. Use its
        // actual vertical span so the rim lands exactly where the foot stood.
        var mesh = original.Clone();
        float min = float.MaxValue, max = float.MinValue;
        for (int i = 1; i < mesh.VerticesCount*3; i += 3)
        {
            min = Math.Min(min, mesh.xyz[i]);
            max = Math.Max(max, mesh.xyz[i]);
        }
        mesh.Rotate(new Vec3f(.5f, (min+max)/2, .5f), MathF.PI, 0, 0);
        if (string.IsNullOrEmpty(mark) || mesh.TextureIndicesCount == 0) return mesh;
        var parts = mark.Split(' ', 3);
        var rows = Maker.Rows(parts[0]);
        if (rows == null) return mesh;

        // Use the foot's own atlas tile as a fallback for missing basalt.
        int face = -1;
        float left = 1, right = 0, near = 1, far = 0;
        for (int i = 0; i < mesh.VerticesCount; i++)
        {
            if (Math.Abs(mesh.xyz[3*i+1]-max) > .0001f) continue;
            float x = mesh.xyz[3*i], z = mesh.xyz[3*i+2];
            left = Math.Min(left,x); right = Math.Max(right,x);
            near = Math.Min(near,z); far = Math.Max(far,z);
            if (face < 0 && i/4 < mesh.TextureIndicesCount) face = i/4;
        }
        if (face < 0 || right <= left || far <= near) return mesh;
        float pitch = Math.Min(right-left,far-near)/22;
        int texture = mesh.TextureIds[mesh.TextureIndices[face]];
        float u = 0, v = 0;
        for (int i=face*8; i<face*8+8; i+=2) { u += mesh.Uv[i]/4; v += mesh.Uv[i+1]/4; }
        if (shade != null)
        {
            texture = shade.atlasTextureId;
            u = (shade.x1 + shade.x2) / 2;
            v = (shade.y1 + shade.y2) / 2;
        }

        void Line(float x, float z, int length)
        {
            float x0 = (left+right)/2 + x*pitch;
            float z0 = (near+far)/2 + z*pitch;
            float x1 = x0 + length*pitch;
            float z1 = z0 + pitch;
            int start = mesh.VerticesCount;
            void Vertex(float a, float b) => mesh.AddVertexWithFlags(a, max+.001f, b, u, v,
                unchecked((int)0xff383838), BlockFacing.UP.NormalPackedFlags);
            Vertex(x1,z1); Vertex(x1,z0); Vertex(x0,z0); Vertex(x0,z1);
            mesh.AddIndices(start,start+1,start+2,start,start+2,start+3);
            mesh.AddTextureId(texture);
            mesh.AddXyzFace(BlockFacing.UP.MeshDataIndex);
            mesh.AddRenderPass((short)EnumChunkRenderPass.Opaque);
            mesh.AddColorMapIndex(0,0);
        }
        for (int row=0; row<rows.Length; row++)
        for (int col=0; col<9; col++)
        {
            if (rows[row][col] != '#') continue;
            int first = col;
            while (col < 8 && rows[row][col+1] == '#') col++;
            Line(first-4.5f,row-8,col-first+1);
        }
        var initials = parts.ElementAtOrDefault(1) ?? "";
        for (int i=0; i<Math.Min(2,initials.Length); i++)
        {
            int glyph = Alphabet.IndexOf(initials[i]);
            if (glyph < 0) continue;
            for (int row=0; row<5; row++)
            for (int col=0; col<3; col++)
                if (((Glyphs[glyph][row]-'0') & (4 >> col)) != 0)
                    Line(col + i*4 - (initials.Length == 1 ? 1.5f : 3.5f),row+3,1);
        }
        return mesh;
    }
}
