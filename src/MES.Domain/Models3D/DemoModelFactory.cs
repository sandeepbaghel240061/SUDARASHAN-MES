using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace MES.Domain.Models3D;

/// <summary>
/// Makes a small demonstration model without any CAD file: a pump made of a housing, cover, shaft, flange and four
/// bolts, every part a named box. It is written as a real GLB file, so it goes through the same upload checks and
/// the same viewer as any model a user uploads.
/// </summary>
public static class DemoModelFactory
{
    public const string HousingPartName = "HOUSING";
    public const string CoverPartName = "COVER";
    public const string ShaftPartName = "SHAFT";
    public const string FlangePartName = "FLANGE";

    /// <summary>The names of all parts, in the order they are written to the file.</summary>
    public static IReadOnlyList<string> PartNames => Parts.Select(part => part.Name).ToList();

    private sealed record BoxPart(string Name, double[] Size, double[] Centre, double[] Colour);

    private static readonly BoxPart[] Parts =
    [
        new(HousingPartName, [2.0, 1.0, 1.2], [0.0, 0.5, 0.0], [0.55, 0.60, 0.68]),
        new(CoverPartName, [2.0, 0.15, 1.2], [0.0, 1.075, 0.0], [0.35, 0.45, 0.70]),
        new(ShaftPartName, [1.6, 0.2, 0.2], [0.4, 0.5, 0.0], [0.85, 0.85, 0.88]),
        new(FlangePartName, [0.12, 0.9, 0.9], [-1.06, 0.5, 0.0], [0.80, 0.55, 0.20]),
        new("BOLT_1", [0.12, 0.15, 0.12], [-0.8, 1.225, -0.45], [0.15, 0.15, 0.15]),
        new("BOLT_2", [0.12, 0.15, 0.12], [0.8, 1.225, -0.45], [0.15, 0.15, 0.15]),
        new("BOLT_3", [0.12, 0.15, 0.12], [-0.8, 1.225, 0.45], [0.15, 0.15, 0.15]),
        new("BOLT_4", [0.12, 0.15, 0.12], [0.8, 1.225, 0.45], [0.15, 0.15, 0.15]),
    ];

    /// <summary>The camera position that shows the whole demo model, as "x,y,z".</summary>
    public const string OverviewCameraPosition = "3.5,2.8,3.5";
    public const string OverviewCameraTarget = "0,0.6,0";

    public static byte[] CreatePumpGlb()
    {
        var binaryChunk = BuildUnitCubeBuffer();
        var json = JsonSerializer.Serialize(BuildGltf(binaryChunk.Length));
        return WrapAsGlb(json, binaryChunk);
    }

    private static object BuildGltf(int bufferLength)
    {
        var nodes = Parts.Select((part, index) => new
        {
            name = part.Name,
            mesh = index,
            translation = part.Centre,
            scale = part.Size,
        }).ToArray();
        var meshes = Parts.Select((part, index) => new
        {
            name = part.Name + "_MESH",
            primitives = new[]
            {
                new { attributes = new { POSITION = 0, NORMAL = 1 }, indices = 2, material = index },
            },
        }).ToArray();
        var materials = Parts.Select(part => new
        {
            name = part.Name + "_MATERIAL",
            pbrMetallicRoughness = new
            {
                baseColorFactor = new[] { part.Colour[0], part.Colour[1], part.Colour[2], 1.0 },
                metallicFactor = 0.4,
                roughnessFactor = 0.5,
            },
        }).ToArray();

        return new
        {
            asset = new { version = "2.0", generator = "SUDARASHAN-MES demo model" },
            scene = 0,
            scenes = new[] { new { nodes = Enumerable.Range(0, Parts.Length).ToArray() } },
            nodes,
            meshes,
            materials,
            accessors = new object[]
            {
                new { bufferView = 0, componentType = 5126, count = 24, type = "VEC3", min = new[] { -0.5, -0.5, -0.5 }, max = new[] { 0.5, 0.5, 0.5 } },
                new { bufferView = 1, componentType = 5126, count = 24, type = "VEC3" },
                new { bufferView = 2, componentType = 5123, count = 36, type = "SCALAR" },
            },
            bufferViews = new[]
            {
                new { buffer = 0, byteOffset = 0, byteLength = 288, target = 34962 },
                new { buffer = 0, byteOffset = 288, byteLength = 288, target = 34962 },
                new { buffer = 0, byteOffset = 576, byteLength = 72, target = 34963 },
            },
            buffers = new[] { new { byteLength = bufferLength } },
        };
    }

    /// <summary>Positions, normals and triangle indices of a cube with sides of length 1 centred on the origin.</summary>
    private static byte[] BuildUnitCubeBuffer()
    {
        // Each face: its outward normal and the two directions that span it.
        var faces = new (double[] Normal, double[] Across, double[] Up)[]
        {
            ([1, 0, 0], [0, 0, -1], [0, 1, 0]),
            ([-1, 0, 0], [0, 0, 1], [0, 1, 0]),
            ([0, 1, 0], [1, 0, 0], [0, 0, -1]),
            ([0, -1, 0], [1, 0, 0], [0, 0, 1]),
            ([0, 0, 1], [1, 0, 0], [0, 1, 0]),
            ([0, 0, -1], [-1, 0, 0], [0, 1, 0]),
        };
        var buffer = new byte[648];
        var positionOffset = 0;
        var normalOffset = 288;
        var indexOffset = 576;
        for (var faceIndex = 0; faceIndex < faces.Length; faceIndex++)
        {
            var face = faces[faceIndex];
            var corners = new (int AcrossSign, int UpSign)[] { (-1, -1), (1, -1), (1, 1), (-1, 1) };
            foreach (var corner in corners)
            {
                for (var axis = 0; axis < 3; axis++)
                {
                    var coordinate = 0.5 * face.Normal[axis]
                        + 0.5 * corner.AcrossSign * face.Across[axis]
                        + 0.5 * corner.UpSign * face.Up[axis];
                    WriteSingle(buffer, positionOffset, (float)coordinate);
                    WriteSingle(buffer, normalOffset, (float)face.Normal[axis]);
                    positionOffset += 4;
                    normalOffset += 4;
                }
            }
            var firstVertex = (ushort)(faceIndex * 4);
            ushort[] faceIndices = [firstVertex, (ushort)(firstVertex + 1), (ushort)(firstVertex + 2),
                                    firstVertex, (ushort)(firstVertex + 2), (ushort)(firstVertex + 3)];
            foreach (var vertexIndex in faceIndices)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(indexOffset), vertexIndex);
                indexOffset += 2;
            }
        }
        return buffer;
    }

    private static void WriteSingle(byte[] buffer, int offset, float value)
    {
        BinaryPrimitives.WriteSingleLittleEndian(buffer.AsSpan(offset), value);
    }

    private static byte[] WrapAsGlb(string json, byte[] binaryChunk)
    {
        var jsonBytes = Encoding.UTF8.GetBytes(json);
        var paddedJsonLength = (jsonBytes.Length + 3) / 4 * 4;
        var paddedBinaryLength = (binaryChunk.Length + 3) / 4 * 4;
        var totalLength = 12 + 8 + paddedJsonLength + 8 + paddedBinaryLength;

        var file = new byte[totalLength];
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(0), 0x46546C67);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(8), (uint)totalLength);

        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(12), (uint)paddedJsonLength);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(16), 0x4E4F534A);
        jsonBytes.CopyTo(file, 20);
        for (var index = jsonBytes.Length; index < paddedJsonLength; index++)
        {
            file[20 + index] = (byte)' ';
        }

        var binaryStart = 20 + paddedJsonLength;
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(binaryStart), (uint)paddedBinaryLength);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(binaryStart + 4), 0x004E4942);
        binaryChunk.CopyTo(file, binaryStart + 8);
        return file;
    }
}
