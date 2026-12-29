using System;
using System.Collections.Generic;
using System.Text;

namespace Meitou.Game.Modding.Extensions;

public static class IOExt
{
    extension(byte[] bytes)
    {
        public MemoryStream ToMemoryStream(bool writeable = false) => new(bytes, 0, bytes.Length, writeable, publiclyVisible: true);
    }

    extension(Stream stream)
    {
        public void ReadBytes(byte[] buffer)
        {
            int r, pos = 0;

            while ((r = stream.Read(buffer, pos, buffer.Length - pos)) > 0)
                pos += r;

            if (pos != buffer.Length)
                throw new IOException($"Stream did not contain enough bytes ({pos}) < ({buffer.Length})");
        }

        public byte[] ReadBytes(long length)
        {
            var buffer = new byte[length];

            stream.ReadBytes(buffer);

            return buffer;
        }

        public byte[] ReadBytes(int length) => stream.ReadBytes((long)length);
    }
}
