using System.Buffers.Binary;
using System.IO.Compression;

namespace AnoMech.Tests;

// 8-bit RGB(A) PNGs in and out, for the window previews.
internal sealed record PreviewImage(int Width, int Height, byte[] Rgba)
{
    private static ReadOnlySpan<byte> Signature => [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

    public PreviewImage(int width, int height) : this(width, height, new byte[width * height * 4]) { }

    public static PreviewImage Load(string path)
    {
        ReadOnlySpan<byte> file = File.ReadAllBytes(path);
        var at = Signature.Length;
        int width = 0, height = 0, channels = 4;
        using var packed = new MemoryStream();
        while (at < file.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(file[at..]);
            var type = System.Text.Encoding.ASCII.GetString(file.Slice(at + 4, 4));
            var body = file.Slice(at + 8, length);
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(body);
                height = BinaryPrimitives.ReadInt32BigEndian(body[4..]);
                channels = (body[8], body[9], body[12]) switch
                {
                    (8, 6, 0) => 4,
                    (8, 2, 0) => 3,
                    _ => throw new InvalidDataException($"{path} is not a plain 8-bit RGB or RGBA PNG"),
                };
            }
            else if (type == "IDAT") packed.Write(body);
            at += 12 + length;
        }
        packed.Position = 0;
        using var zlib = new ZLibStream(packed, CompressionMode.Decompress);
        var stride = width * channels;
        var line = new byte[stride];
        var above = new byte[stride];
        var image = new PreviewImage(width, height);
        for (var y = 0; y < height; y++)
        {
            var filter = zlib.ReadByte();
            zlib.ReadExactly(line);
            for (var x = 0; x < stride; x++)
            {
                int left = x >= channels ? line[x - channels] : 0, up = above[x], corner = x >= channels ? above[x - channels] : 0;
                line[x] += (byte)(filter switch
                {
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, corner),
                    _ => 0,
                });
            }
            for (var x = 0; x < width; x++)
            {
                var to = (y * width + x) * 4;
                line.AsSpan(x * channels, 3).CopyTo(image.Rgba.AsSpan(to));
                image.Rgba[to + 3] = channels == 4 ? line[x * 4 + 3] : (byte)255;
            }
            (line, above) = (above, line);
        }
        return image;
    }

    private static int Paeth(int left, int up, int corner)
    {
        var estimate = left + up - corner;
        int toLeft = Math.Abs(estimate - left), toUp = Math.Abs(estimate - up), toCorner = Math.Abs(estimate - corner);
        return toLeft <= toUp && toLeft <= toCorner ? left : toUp <= toCorner ? up : corner;
    }

    public PreviewImage Crop(int left, int top, int width, int height)
    {
        var cut = new PreviewImage(width, height);
        for (var y = 0; y < height; y++)
            Rgba.AsSpan(((top + y) * Width + left) * 4, width * 4).CopyTo(cut.Rgba.AsSpan(y * width * 4));
        return cut;
    }

    public void Save(string path)
    {
        using var file = File.Create(path);
        file.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), Height);
        (header[8], header[9]) = (8, 2);
        Chunk(file, "IHDR", header);
        using var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.Fastest, leaveOpen: true))
        {
            var line = new byte[1 + Width * 3];
            line[0] = 1;
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                    for (var c = 0; c < 3; c++)
                    {
                        var from = (y * Width + x) * 4 + c;
                        line[1 + x * 3 + c] = (byte)(Rgba[from] - (x > 0 ? Rgba[from - 4] : 0));
                    }
                zlib.Write(line);
            }
        }
        Chunk(file, "IDAT", packed.ToArray());
        Chunk(file, "IEND", []);
    }

    private static void Chunk(Stream to, string type, byte[] body)
    {
        var named = System.Text.Encoding.ASCII.GetBytes(type).Concat(body).ToArray();
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, body.Length);
        to.Write(number);
        to.Write(named);
        BinaryPrimitives.WriteUInt32BigEndian(number, Checksum(named));
        to.Write(number);
    }

    private static uint Checksum(byte[] bytes)
    {
        var sum = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            sum ^= b;
            for (var i = 0; i < 8; i++) sum = (sum & 1) != 0 ? (sum >> 1) ^ 0xEDB88320u : sum >> 1;
        }
        return ~sum;
    }
}
