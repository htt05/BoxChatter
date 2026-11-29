using System.Buffers.Binary;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Reads image pixel dimensions directly from image stream headers without native graphics dependencies.
    /// </summary>
    public static class ImageDimensionReader
    {
        /// <summary>
        /// Attempts to extract image width and height from PNG, GIF, JPEG, or WebP headers.
        /// </summary>
        /// <param name="stream">A seekable image stream.</param>
        /// <param name="extension">The lowercase file extension including leading dot.</param>
        /// <returns>A tuple containing nullable width and height in pixels.</returns>
        public static (int? Width, int? Height) TryReadDimensions(Stream stream, string extension)
        {
            if (!stream.CanSeek)
            {
                return (null, null);
            }

            var originalPosition = stream.Position;
            try
            {
                stream.Position = 0;

                return extension.ToLowerInvariant() switch
                {
                    ".png" => ReadPng(stream),
                    ".gif" => ReadGif(stream),
                    ".webp" => ReadWebp(stream),
                    ".jpg" or ".jpeg" => ReadJpeg(stream),
                    _ => (null, null)
                };
            }
            catch
            {
                return (null, null);
            }
            finally
            {
                stream.Position = originalPosition;
            }
        }

        private static (int? Width, int? Height) ReadPng(Stream stream)
        {
            Span<byte> buffer = stackalloc byte[24];
            if (stream.Read(buffer) < 24)
            {
                return (null, null);
            }

            var width = BinaryPrimitives.ReadInt32BigEndian(buffer[16..20]);
            var height = BinaryPrimitives.ReadInt32BigEndian(buffer[20..24]);
            return width > 0 && height > 0 ? (width, height) : (null, null);
        }

        private static (int? Width, int? Height) ReadGif(Stream stream)
        {
            Span<byte> buffer = stackalloc byte[10];
            if (stream.Read(buffer) < 10)
            {
                return (null, null);
            }

            var width = BinaryPrimitives.ReadUInt16LittleEndian(buffer[6..8]);
            var height = BinaryPrimitives.ReadUInt16LittleEndian(buffer[8..10]);
            return width > 0 && height > 0 ? (width, height) : (null, null);
        }

        private static (int? Width, int? Height) ReadWebp(Stream stream)
        {
            Span<byte> buffer = stackalloc byte[30];
            var read = stream.Read(buffer);
            if (read < 24)
            {
                return (null, null);
            }

            // VP8X extended chunk
            if (buffer[12] == (byte)'V' && buffer[13] == (byte)'P' && buffer[14] == (byte)'8' && buffer[15] == (byte)'X' && read >= 30)
            {
                var width = 1 + (buffer[24] | (buffer[25] << 8) | (buffer[26] << 16));
                var height = 1 + (buffer[27] | (buffer[28] << 8) | (buffer[29] << 16));
                return (width, height);
            }

            // VP8 lossy
            if (buffer[12] == (byte)'V' && buffer[13] == (byte)'P' && buffer[14] == (byte)'8' && buffer[15] == (byte)' ' && read >= 30)
            {
                var width = BinaryPrimitives.ReadUInt16LittleEndian(buffer[26..28]) & 0x3FFF;
                var height = BinaryPrimitives.ReadUInt16LittleEndian(buffer[28..30]) & 0x3FFF;
                return width > 0 && height > 0 ? (width, height) : (null, null);
            }

            // VP8L lossless
            if (buffer[12] == (byte)'V' && buffer[13] == (byte)'P' && buffer[14] == (byte)'8' && buffer[15] == (byte)'L' && read >= 25)
            {
                var bits = BinaryPrimitives.ReadUInt32LittleEndian(buffer[21..25]);
                var width = (int)(bits & 0x3FFF) + 1;
                var height = (int)((bits >> 14) & 0x3FFF) + 1;
                return (width, height);
            }

            return (null, null);
        }

        private static (int? Width, int? Height) ReadJpeg(Stream stream)
        {
            Span<byte> marker = stackalloc byte[2];
            if (stream.Read(marker) < 2 || marker[0] != 0xFF || marker[1] != 0xD8)
            {
                return (null, null);
            }

            Span<byte> lengthBytes = stackalloc byte[2];
            Span<byte> sofPayload = stackalloc byte[5];

            while (stream.Position < stream.Length)
            {
                var b = stream.ReadByte();
                if (b < 0)
                {
                    break;
                }

                if (b != 0xFF)
                {
                    continue;
                }

                var code = stream.ReadByte();
                while (code == 0xFF)
                {
                    code = stream.ReadByte();
                }

                if (code < 0 || code == 0xD9 || code == 0xDA)
                {
                    break;
                }

                // SOF0..SOF3, SOF5..SOF7, SOF9..SOF11, SOF13..SOF15
                var isSof = (code >= 0xC0 && code <= 0xC3)
                    || (code >= 0xC5 && code <= 0xC7)
                    || (code >= 0xC9 && code <= 0xCB)
                    || (code >= 0xCD && code <= 0xCF);

                if (stream.Read(lengthBytes) < 2)
                {
                    break;
                }

                var segmentLength = BinaryPrimitives.ReadUInt16BigEndian(lengthBytes);
                if (segmentLength < 2)
                {
                    break;
                }

                if (isSof)
                {
                    if (stream.Read(sofPayload) < 5)
                    {
                        break;
                    }

                    var height = BinaryPrimitives.ReadUInt16BigEndian(sofPayload[1..3]);
                    var width = BinaryPrimitives.ReadUInt16BigEndian(sofPayload[3..5]);
                    return width > 0 && height > 0 ? (width, height) : (null, null);
                }

                stream.Seek(segmentLength - 2, SeekOrigin.Current);
            }

            return (null, null);
        }
    }
}
