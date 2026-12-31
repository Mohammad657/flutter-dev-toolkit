using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace SdkManager
{
    /// <summary>
    /// Reads zip archives, also with files over 4 GB (Zip64). ZipArchive of .NET Framework refuses some valid Zip64
    /// archives, such as the newer emulator images, with "A local file header is corrupt".
    /// </summary>
    public sealed class ZipReader : IDisposable
    {
        public class Entry
        {
            public string Name;
            public long Length, Packed;
            public uint Crc;
            /// <summary>The rights and the kind of the file on Linux and macOS, or 0.</summary>
            public int Mode;
            public bool IsLink { get { return (Mode & 0xF000) == 0xA000; } }
            internal long Offset;
            internal int Method;
            internal bool Encrypted;
        }

        const uint Full = 0xFFFFFFFF;
        readonly FileStream file;
        public readonly List<Entry> Entries = new List<Entry>();

        public ZipReader(string path)
        {
            file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            try { ReadDirectory(); }
            catch { file.Dispose(); throw; }
        }

        public void Dispose() { file.Dispose(); }

        static ushort U16(byte[] b, int at) { return BitConverter.ToUInt16(b, at); }
        static uint U32(byte[] b, int at) { return BitConverter.ToUInt32(b, at); }

        static long I64(byte[] b, int at)
        {
            var v = BitConverter.ToInt64(b, at);
            if (v < 0) throw new InvalidDataException("bad 64-bit size");
            return v;
        }

        byte[] Read(long at, int count)
        {
            if (at < 0 || count < 0 || at + count > file.Length) throw new InvalidDataException("the archive is cut off");
            var b = new byte[count];
            file.Position = at;
            for (int done = 0, n; done < count; done += n)
                if ((n = file.Read(b, done, count - done)) == 0) throw new InvalidDataException("the archive is cut off");
            return b;
        }

        void ReadDirectory()
        {
            // The end record is last, before a comment of up to 64 KB.
            var size = (int)Math.Min(file.Length, 22 + 65535);
            var tail = Read(file.Length - size, size);
            var end = size - 22;
            while (end >= 0 && !(U32(tail, end) == 0x06054b50 && end + 22 + U16(tail, end + 20) <= size)) end--;
            if (end < 0) throw new InvalidDataException("no zip directory");
            long count = U16(tail, end + 10), length = U32(tail, end + 12), start = U32(tail, end + 16);
            var endAt = file.Length - size + end;
            if ((count == 0xFFFF || length == Full || start == Full) && endAt >= 20)
            {
                var locator = Read(endAt - 20, 20);
                if (U32(locator, 0) == 0x07064b50)
                {
                    var big = Read(I64(locator, 8), 56);
                    if (U32(big, 0) != 0x06064b50) throw new InvalidDataException("bad Zip64 directory");
                    count = I64(big, 32); length = I64(big, 40); start = I64(big, 48);
                }
            }
            if (length > 512 << 20) throw new InvalidDataException("directory too large");
            var d = Read(start, (int)length);
            var at = 0;
            for (long i = 0; i < count; i++)
            {
                if (at + 46 > d.Length || U32(d, at) != 0x02014b50) throw new InvalidDataException("bad directory entry");
                int name = U16(d, at + 28), extra = U16(d, at + 30), comment = U16(d, at + 32);
                if (at + 46 + name + extra + comment > d.Length) throw new InvalidDataException("bad directory entry");
                var e = new Entry { Encrypted = (U16(d, at + 8) & 1) != 0, Method = U16(d, at + 10), Mode = d[at + 5] == 3 || d[at + 5] == 19 ? U16(d, at + 40) : 0, Crc = U32(d, at + 16), Packed = U32(d, at + 20), Length = U32(d, at + 24), Offset = U32(d, at + 42), Name = Encoding.UTF8.GetString(d, at + 46, name) };
                ReadZip64(d, at + 46 + name, extra, e);
                Entries.Add(e);
                at += 46 + name + extra + comment;
            }
        }

        /// <summary>Field 1 holds the 64-bit values, in this order, of only those that are full in the entry itself.</summary>
        static void ReadZip64(byte[] d, int at, int length, Entry e)
        {
            for (var stop = at + length; at + 4 <= stop;)
            {
                int id = U16(d, at), size = U16(d, at + 2), v = at + 4, last = Math.Min(v + size, stop);
                at = v + size;
                if (id != 1) continue;
                if (e.Length == Full && v + 8 <= last) { e.Length = I64(d, v); v += 8; }
                if (e.Packed == Full && v + 8 <= last) { e.Packed = I64(d, v); v += 8; }
                if (e.Offset == Full && v + 8 <= last) e.Offset = I64(d, v);
                return;
            }
        }

        /// <summary>Unpacks one entry and checks that its size is right.</summary>
        public void CopyTo(Entry e, Stream to, byte[] buffer, Action<int> written)
        {
            if (e.Encrypted || e.Method != 0 && e.Method != 8) throw new InvalidDataException("unsupported compression " + e.Method + " in " + e.Name);
            var head = Read(e.Offset, 30);
            if (U32(head, 0) != 0x04034b50) throw new InvalidDataException("bad header of " + e.Name);
            var start = e.Offset + 30 + U16(head, 26) + U16(head, 28);
            if (start + e.Packed > file.Length) throw new InvalidDataException("the archive is cut off");
            file.Position = start;
            long total = 0;
            using (var part = new Part(file, e.Packed))
            using (var from = e.Method == 0 ? (Stream)part : new DeflateStream(part, CompressionMode.Decompress))
                for (int n; (n = from.Read(buffer, 0, buffer.Length)) > 0;)
                {
                    total += n;
                    if (total > e.Length) break;
                    to.Write(buffer, 0, n);
                    written(n);
                }
            if (total != e.Length) throw new InvalidDataException("wrong size of " + e.Name);
        }

        /// <summary>The packed bytes of one entry. Leaves the file open.</summary>
        sealed class Part : Stream
        {
            readonly Stream source; long left;
            public Part(Stream source, long length) { this.source = source; left = length; }
            public override int Read(byte[] b, int offset, int count)
            {
                var n = source.Read(b, offset, (int)Math.Min(count, left));
                left -= n;
                return n;
            }
            public override bool CanRead { get { return true; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { }
            public override long Seek(long o, SeekOrigin w) { throw new NotSupportedException(); }
            public override void SetLength(long v) { throw new NotSupportedException(); }
            public override void Write(byte[] b, int o, int c) { throw new NotSupportedException(); }
        }
    }
}
