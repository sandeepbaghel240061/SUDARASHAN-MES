using MES.Application.Common;

namespace MES.Models3D;

/// <summary>Reads an uploaded file from a stream while refusing anything larger than the limit.</summary>
public static class ModelFileReader
{
    public static async Task<byte[]> ReadLimitedAsync(Stream source, long maximumBytes, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        while (true)
        {
            var bytesRead = await source.ReadAsync(chunk, cancellationToken);
            if (bytesRead == 0)
            {
                break;
            }
            if (buffer.Length + bytesRead > maximumBytes)
            {
                throw new ValidationFailedException(
                    "File",
                    $"The file is larger than the limit of {maximumBytes / 1024 / 1024} MB. Reduce the model before uploading.");
            }
            buffer.Write(chunk, 0, bytesRead);
        }
        return buffer.ToArray();
    }
}
