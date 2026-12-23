using System.Buffers.Binary;
using System.Text.Json;
using MES.Domain.Common;

namespace MES.Models3D;

/// <summary>What the system learns about a model file when it is uploaded.</summary>
public sealed record GlbInspection(IReadOnlyList<string> PartNames, int MeshCount, int NodeCount);

/// <summary>
/// Checks that an uploaded file really is a binary glTF 2.0 file (GLB) and lists its named parts. Only the
/// structure is read; the geometry is not decoded, so a large file costs little to inspect.
/// </summary>
public static class GlbReader
{
    private const uint GlbMagic = 0x46546C67;     // "glTF"
    private const uint JsonChunkType = 0x4E4F534A; // "JSON"
    private const int HeaderLength = 12;
    private const int ChunkHeaderLength = 8;

    public static GlbInspection Inspect(ReadOnlySpan<byte> fileBytes)
    {
        if (fileBytes.Length < HeaderLength + ChunkHeaderLength)
        {
            throw new DomainException("The file is too small to be a GLB model.");
        }

        var magic = BinaryPrimitives.ReadUInt32LittleEndian(fileBytes);
        if (magic != GlbMagic)
        {
            throw new DomainException("The file is not a GLB model. Convert STEP, CATIA or other CAD files to GLB first.");
        }

        var version = BinaryPrimitives.ReadUInt32LittleEndian(fileBytes[4..]);
        if (version != 2)
        {
            throw new DomainException($"GLB version {version} is not supported; version 2 is required.");
        }

        var declaredLength = BinaryPrimitives.ReadUInt32LittleEndian(fileBytes[8..]);
        if (declaredLength != fileBytes.Length)
        {
            throw new DomainException("The file is damaged: its declared length does not match its size.");
        }

        var jsonChunkLength = BinaryPrimitives.ReadUInt32LittleEndian(fileBytes[HeaderLength..]);
        var jsonChunkType = BinaryPrimitives.ReadUInt32LittleEndian(fileBytes[(HeaderLength + 4)..]);
        var jsonStart = HeaderLength + ChunkHeaderLength;
        if (jsonChunkType != JsonChunkType || jsonChunkLength > fileBytes.Length - jsonStart)
        {
            throw new DomainException("The file is damaged: the first chunk is not valid glTF JSON.");
        }

        return InspectJson(fileBytes.Slice(jsonStart, (int)jsonChunkLength));
    }

    private static GlbInspection InspectJson(ReadOnlySpan<byte> jsonBytes)
    {
        try
        {
            using var document = JsonDocument.Parse(jsonBytes.ToArray());
            var root = document.RootElement;
            var assetVersion = root.TryGetProperty("asset", out var asset) && asset.TryGetProperty("version", out var versionElement)
                ? versionElement.GetString()
                : null;
            if (assetVersion is null || !assetVersion.StartsWith("2."))
            {
                throw new DomainException("The file is not glTF 2.0.");
            }

            var partNames = new List<string>();
            var nodeCount = 0;
            if (root.TryGetProperty("nodes", out var nodes) && nodes.ValueKind == JsonValueKind.Array)
            {
                foreach (var node in nodes.EnumerateArray())
                {
                    nodeCount++;
                    var hasMesh = node.TryGetProperty("mesh", out _);
                    var name = node.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
                    if (hasMesh && !string.IsNullOrWhiteSpace(name) && !partNames.Contains(name, StringComparer.Ordinal))
                    {
                        partNames.Add(name);
                    }
                }
            }

            var meshCount = root.TryGetProperty("meshes", out var meshes) && meshes.ValueKind == JsonValueKind.Array
                ? meshes.GetArrayLength()
                : 0;
            if (meshCount == 0)
            {
                throw new DomainException("The model contains no geometry.");
            }

            return new GlbInspection(partNames, meshCount, nodeCount);
        }
        catch (JsonException)
        {
            throw new DomainException("The file is damaged: its glTF JSON cannot be read.");
        }
    }
}
