// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using System.IO.Compression;

namespace GwFastLoad
{
    // One file inside a zip, read straight from its place, so the zip's list isn't read again.
    // It behaves like the stream the game hands out for zipped files (MyStreamWrapper): it says it can't seek,
    // but Seek and Position still work, by reading on or by starting over.
    public sealed class ZipPart : Stream
    {
        private readonly FileStream _file;
        private readonly ZipIndex.Spot _spot;
        private readonly long _start;
        private Stream _in;
        private long _pos;

        public ZipPart(string zip, ZipIndex.Spot spot)
        {
            _spot = spot;
            _file = new FileStream(zip, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
            try
            {
                _file.Position = spot.At;
                var h = new byte[30];
                Fill(_file, h);
                if (ZipIndex.U32(h, 0) != 0x04034b50) throw new InvalidDataException("the zip changed");
                _start = spot.At + 30 + ZipIndex.U16(h, 26) + ZipIndex.U16(h, 28);
                if (_start + spot.Packed > _file.Length) throw new InvalidDataException("the zip is cut off");
                Restart();
            }
            catch { _file.Dispose(); throw; }
        }

        private void Restart()
        {
            _in?.Dispose();
            _file.Position = _start;
            var packed = new Window(_file, _spot.Packed);
            _in = _spot.Deflated ? new DeflateStream(packed, CompressionMode.Decompress) : (Stream)packed;
            _pos = 0;
        }

        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return false; } }
        public override long Length { get { return _spot.Real; } }
        public override long Position { get { return _pos; } set { Seek(value, SeekOrigin.Begin); } }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int n = _in.Read(buffer, offset, count);
            _pos += n;
            return n;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            // From the end the game counts backwards with a positive number.
            long to = origin == SeekOrigin.Begin ? offset : origin == SeekOrigin.Current ? _pos + offset : Length - offset;
            if (to == _pos) return _pos;
            if (to < _pos) Restart();
            var skip = new byte[(int)Math.Min(65536, Math.Max(1, to - _pos))];
            for (int n; _pos < to && (n = _in.Read(skip, 0, (int)Math.Min(skip.Length, to - _pos))) > 0;) _pos += n;
            return _pos = to;
        }

        public override void Flush() { }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _in?.Dispose(); _file.Dispose(); }
            base.Dispose(disposing);
        }

        internal static void Fill(Stream s, byte[] b)
        {
            for (int at = 0; at < b.Length;)
            {
                int n = s.Read(b, at, b.Length - at);
                if (n <= 0) throw new EndOfStreamException();
                at += n;
            }
        }

        // The packed bytes of one file and nothing after them.
        private sealed class Window : Stream
        {
            private readonly Stream _s;
            private long _left;

            public Window(Stream s, long length) { _s = s; _left = length; }

            public override int Read(byte[] buffer, int offset, int count)
            {
                if (_left <= 0) return 0;
                int n = _s.Read(buffer, offset, (int)Math.Min(count, _left));
                _left -= n;
                return n;
            }

            public override bool CanRead { get { return true; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
            public override void SetLength(long value) { throw new NotSupportedException(); }
            public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
        }
    }
}
