using System;
using System.IO;
using static System.Buffers.Binary.BinaryPrimitives;

internal static class PhotoInput
{
    internal const int MaxBytes = 32 * 1024 * 1024;

    internal static byte[] Read(string path, bool saved, out int orientation)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length < 24 || stream.Length > (saved ? 2 * 1024 * 1024 : MaxBytes))
            throw new InvalidDataException();
        using var reader = new BinaryReader(stream);
        var bytes = reader.ReadBytes((int)stream.Length);
        if (bytes.Length != stream.Length) throw new InvalidDataException();
        Inspect(bytes, saved, out orientation);
        return bytes;
    }

    // Bound decoded size before passing compressed data to Unity.
    internal static void Inspect(ReadOnlySpan<byte> data, bool saved, out int orientation)
    {
        orientation = 1;
        int width = 0, height = 0;
        if (data.Length < 24) throw new InvalidDataException();
        if (ReadUInt64BigEndian(data) == 0x89504E470D0A1A0AUL &&
            ReadUInt64BigEndian(data.Slice(8)) == 0x0000000D49484452UL)
        {
            width = ReadInt32BigEndian(data.Slice(16));
            height = ReadInt32BigEndian(data.Slice(20));
            for (int p = 8; p <= data.Length - 12;)
            {
                int length = ReadInt32BigEndian(data.Slice(p));
                if (length < 0 || length > data.Length - p - 12) throw new InvalidDataException();
                if (ReadUInt32BigEndian(data.Slice(p + 4)) == 0x65584966) // eXIf
                    orientation = Orientation(data.Slice(p + 8, length));
                p += length + 12;
            }
        }
        else if (!saved && ReadUInt16BigEndian(data) == 0xffd8)
        {
            int p = 2;
            while (p < data.Length && data[p] == 0xff)
            {
                while (p < data.Length && data[p] == 0xff) p++;
                if (p > data.Length - 3) throw new InvalidDataException();
                int marker = data[p++];
                if (marker == 0xda || marker == 0xd9) break;
                int length = ReadUInt16BigEndian(data.Slice(p));
                if (length < 2 || length > data.Length - p) throw new InvalidDataException();
                var segment = data.Slice(p + 2, length - 2);
                if (orientation == 1 && marker == 0xe1 && segment.Length >= 6 &&
                    ReadUInt32BigEndian(segment) == 0x45786966 && ReadUInt16BigEndian(segment.Slice(4)) == 0)
                    orientation = Orientation(segment.Slice(6));
                if (marker >= 0xc0 && marker <= 0xc2)
                {
                    if (segment.Length < 6 || width != 0) throw new InvalidDataException();
                    height = ReadUInt16BigEndian(segment.Slice(1));
                    width = ReadUInt16BigEndian(segment.Slice(3));
                }
                p += length;
            }
        }
        if (width <= 0 || height <= 0 || width > 8192 || height > 8192 ||
            (long)width * height > 25000000 || (saved && (width != 512 || height != 512)))
            throw new InvalidDataException();
    }

    private static int Orientation(ReadOnlySpan<byte> tiff)
    {
        if (tiff.Length < 10) return 1;
        bool little = ReadUInt32BigEndian(tiff) == 0x49492a00;
        if (!little && ReadUInt32BigEndian(tiff) != 0x4d4d002a) return 1;
        int offset = little ? ReadInt32LittleEndian(tiff.Slice(4)) : ReadInt32BigEndian(tiff.Slice(4));
        if (offset < 8 || offset > tiff.Length - 2) return 1;
        int count = Number(tiff.Slice(offset), little);
        for (int p = offset + 2; count-- > 0 && p <= tiff.Length - 12; p += 12)
        {
            if (Number(tiff.Slice(p), little) != 274 || Number(tiff.Slice(p + 2), little) != 3) continue;
            int value = Number(tiff.Slice(p + 8), little);
            return value >= 1 && value <= 8 ? value : 1;
        }
        return 1;
    }

    private static int Number(ReadOnlySpan<byte> value, bool little) =>
        little ? ReadUInt16LittleEndian(value) : ReadUInt16BigEndian(value);

    // Transform bottom-left-origin pixel coordinates into the upright image.
    internal static int Destination(int x, int y, int w, int h, int orientation)
    {
        if (orientation == 2 || orientation == 3 || orientation == 5 || orientation == 6) x = w - 1 - x;
        if (orientation == 3 || orientation == 4 || orientation == 5 || orientation == 8) y = h - 1 - y;
        return orientation >= 5 ? x * h + y : y * w + x;
    }
}
