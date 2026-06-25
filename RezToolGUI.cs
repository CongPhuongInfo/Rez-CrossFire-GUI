using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

// ════════════════════════════════════════════════════════════════
//  CrossFire VN REZ Tool  –  WinForms GUI
//  Compatible: C# 5 / .NET Framework 4.x
//  Build:  csc /target:winexe /out:RezToolGUI.exe RezToolGUI.cs
// ════════════════════════════════════════════════════════════════

// ── Virtual filesystem models ────────────────────────────────────
class VirtualFile
{
    public string   Name;        // basename without extension
    public string   Ext;         // without dot, e.g. "dat"
    public byte[]   Data;        // raw bytes
    public uint     ModTime;
    public uint     CrtTime;
    public string   Md5Hex;

    public string FullName { get { return Ext.Length > 0 ? Name + "." + Ext : Name; } }
}

class VirtualDir
{
    public string              Name;
    public List<VirtualDir>    Subdirs = new List<VirtualDir>();
    public List<VirtualFile>   Files   = new List<VirtualFile>();
}

// ── REZ codec (same logic as original CLI tool) ──────────────────
static class RezCodec
{
    const int    HEADER_SIZE = 143;
    const uint   FORMAT_VER  = 1;
    const string TITLE1 = "RezMgr Version 1 Copyright (C) 1995 MONOLITH INC.";
    const string TITLE2 = "LithTech Resource File v1.0";

    static readonly byte[] KEY = new byte[]
    {
        0xF0,0xF0,0x9D,0x09,0x0A,0x66,0xAD,0x6A,0x85,0x1D,0xFD,0x3F,0x51,0x23,0xE7,0xF3,
        0xB1,0x0E,0x78,0xEC,0xD1,0x50,0x7B,0x6B,0x17,0x3F,0x61,0xC5,0x79,0x0C,0x57,0x32,
        0x1A,0xF3,0xB8,0x6B,0x68,0xDE,0x2A,0x5F,0x01,0xBA,0x98,0x3A,0x99,0xC0,0x54,0x02,
        0x24,0xF7,0x9B,0x09,0x87,0x23,0xC4,0x6F,0x0E,0x6C,0x44,0xFA,0xDB,0xFB,0xE8,0x85,
        0xAB,0xC2,0x65,0x3C,0x0E,0xC4,0x93,0xF6,0x6D,0x0B,0x8A,0xD6,0x11,0x8D,0xE3,0x8F,
        0x71,0x52,0x5D,0x6E,0xFC,0xFD,0x29,0x82,0xB0,0x1D,0x13,0x11,0xAE,0x5C,0xD5,0xA9,
        0x1B,0xF8,0xCE,0xFC,0x79,0x9C,0x5A,0xD6,0xCE,0xFD,0x0C,0x64,0xCA,0x60,0x16,0x12,
        0x31,0x5B,0x08,0x3A,0xCF,0x04,0x3E,0xEA,0x23,0xDC,0x28,0xFA,0x20,0xA5,0xC0,0xB8,
        0x21,0x73,0x5E,0x6C,0x6A,0x2B,0x31,0xE9,0x6D,0xBD,0x9A,0x73,0x11,0x4C,0xB1,0x43,
        0x3A,0x8E,0x28,0xCE,0xDC,0x9B,0xD4,0x31,0xCF,0x77,0x1D,0xE4,0x9F,0x8A,0x8B,0x0A,
        0xB2,0x4E,0xC0,0x8D,0xDD,0x74,0x0B,0x56,0xCF,0xB7,0xEE,0xD5,0x74,0xA7,0xB5,0x1B,
        0xA1,0xA9,0x85,0xCB,0x45,0x68,0xFF,0x1F,0x59,0xFB,0xCD,0x42,0xDA,0xFF,0x59,0x37,
        0x05,0xE7,0xDC,0x9E,0x12,0xBD,0x1B,0x87,0xBB,0x97,0x02,0x9A,0xC2,0x04,0x66,0xD3,
        0xBE,0xA7,0x2C,0x11,0x66,0x4E,0x10,0xBD,0xA8,0xB3,0x54,0xC2,0xC0,0x39,0x8D,0x17,
        0x91,0xDA,0xE0,0x21,0x86,0x8A,0xD3,0x24,0x37,0x4A,0x10,0x13,0x0A,0x38,0x45,0xE2,
        0x26,0xC6,0x66,0xC0,0xDE,0x73,0x9B,0x53,0xE2,0x2D,0x0A,0x57,0x7E,0xAC,0xC9,0xC4,
        0x0C,0x04,0x33,0xD5,0xFA,0x9F,0xE5,0x15,0x8A,0xFD,0x95,0xCF,0x9A,0x57,0x16,0x02,
        0xB2,0x81,0xBE,0x39,0x8C,0x3A,0x72,0x6A,0x6F,0x34,0x8A,0x2F,0x84,0x0E,0xEE,0x96,
        0x6D,0x80,0x83,0xBC,0x6A,0x02,0x45,0x84,0x3A,0x1C,0x49,0xA0,0x01,0xB7,0xDA,0x2C,
        0x76,0x96,0xFF,0x1D,0x8E,0x49,0xA7,0xCA,0xF5,0xD6,0xB0,0xBD,0x7F,0x51,0x21,0x25,
        0xEA,0xAC,0xB7,0x15,0x16,0xF6,0x24,0xD7,0x0E,0x54,0x27,0x96,0x0D,0xEC,0xD4,0x96,
        0xC9,0x00,0x33,0x4D,0x43,0x83,0x8C,0x7B,0x59,0x5E,0x96,0xAF,0x5F,0xAC,0xC3,0x4A,
        0xF9,0x23,0xFC,0x62,0x7B,0xFF,0xF5,0xB9,0x0C,0x91,0x6A,0x01,0xCD,0xC9,0x87,0xBB,
        0x43,0xFC,0xA4,0xE7,0x49,0x0D,0xB5,0xC7,0xC3,0x5A,0x95,0xF7,0x52,0x91,0x78,0x1D,
        0x52,0xC4,0xBC,0x63,0x5A,0xE4,0x6A,0x11,0x7B,0xFF,0x8D,0x72,0x8E,0x64,0xB5,0x53,
        0xB8,0x07,0xDD,0x4E,0x7F,0x4D,0xF4,0x35,0x99,0x96,0x4A,0xC6,0xC6,0xB7,0x20,0xF6,
        0xEB,0xA9,0xA1,0x18,0xAF,0xA7,0x77,0x07,0xE2,0x0B,0x49,0xBA,0xE1,0x12,0x60,0x55,
        0x41,0xDD,0xA8,0x21,0x03,0xE5,0x5B,0x8F,0x81,0x1E,0x8D,0x8B,0x6A,0x11,0xE0,0x6F,
        0xF9,0x2F,0x96,0xC1,0xBA,0x8E,0x4D,0x06,0x06,0x62,0x9A,0xE8,0x92,0x66,0xCC,0xFB,
        0x34,0x7B,0x11,0x42,0x34,0xBC,0x3D,0xDC,0x63,0x3E,0x7A,0xF7,0x2C,0xD4,0x19,0x60,
        0xF5,0xF3,0xC5,0xE1,0xF9,0x1D,0x5F,0xB4,0xEF,0xEF,0xBA,0x4E,0xB1,0x35,0x7B,0xBD,
        0x26,0x1D,0x61,0xD0,0xB0,0xF4,0x2C,0x65,0x64,0x84,0x6B,0xFB,0x3C,0x74,0x6D,0xE1,
        0x93,0xD2,0x98,0x36,0x2A,0x18,0x5F,0xFA,0xE2,0xE1,0x23,0x7C,0x8C,0x93,0x2E,0x53,
        0xEE,0x40,0x23,0x2C,0x56,0xF3,0xFB,0xB3,0xEC,0xBC,0xFA,0xC7,0x06,0xA6,0xC0,0x4B,
        0xCC,0xE8,0xBB,0xC1,0x4C,0x84,0x41,0x01,0x67,0xA2,0x8F,0x43,0xB2,0xD6,0xEA,0xB6,
        0xA4,0xA0,0x21,0xF7,0x45,0x5E,0xBC,0x8E,0x9F,0xF2,0x03,0xCC,0x3B,0x5F,0x35,0x36,
        0xD4,0x91,0x18,0xC3,0x9E,0xA6,0x36,0x32,0x44,0xE0,0xFA,0xB2,0xF1,0x91,0xEF,0x1F,
        0x9D,0x39,0x66,0x10,0xDA,0x18,0xC2,0xFE,0x66,0x73,0x9F,0xBA,0xC8,0xD2,0x2C,0x7B,
        0x23,0x6A,0xD9,0xBD,0x9E,0x02,0xB2,0x35,0x7E,0x87,0x9E,0x1B,0x58,0x9A,0xC1,0x06,
        0x70,0x49,0x3D,0x9A,0xB4,0x46,0x9F,0x4D,0x67,0xCB,0x2A,0x82,0xDC,0x75,0x4A,0x32,
        0x70,0x50,0x68,0x6E,0x0A,0x5C,0x65,0xF2,0x5E,0xC4,0xF6,0x0E,0x34,0x04,0x23,0x24,
        0xF3,0x4B,0x30,0xF3,0xB2,0x4E,0x26,0x02,0x07,0xC8,0x3D,0x54,0xE5,0xFB,0x6F,0xB4,
        0xB0,0x5E,0x71,0xD8,0xE1,0xB9,0x44,0x92,0x69,0x02,0xBB,0x5C,0x16,0x24,0x16,0x70,
        0x3E,0xFD,0x09,0xBD,0xF2,0xD2,0x69,0xE7,0xEE,0x74,0xB3,0xA1,0x92,0x5A,0xC0,0x99,
        0x1A,0xF2,0xDD,0x3A,0x62,0x5E,0x81,0x7D,0x66,0xF0,0xE9,0x14,0xCA,0x8F,0xDD,0x24,
        0xA6,0x5A,0xD4,0xD8,0xD3,0xB8,0xBB,0x03,0x03,0x1D,0xA6,0x19,0xD1,0xC6,0x9E,0xBA,
        0x25,0xA8,0xD8,0x16,0x0B,0xCF,0x8D,0x5C,0x5B,0x78,0xB9,0x88,0x60,0x19,0xFB,0xB8,
        0xC1,0xA0,0xD9,0x65,0xF3,0x24,0xAF,0x9F,0x6A,0x4F,0x72,0xAC,0xD2,0xB3,0xAC,0x2F,
        0x87,0x5C,0xCB,0x2B,0x9A,0xD0,0x1C,0x18,0x8F,0xC7,0xA7,0x47,0x26,0xD6,0x32,0xE5,
        0x68,0x4A,0xA5,0xC4,0x31,0x7C,0x16,0x44,0x8C,0xD8,0xB0,0x8C,0x01,0xD6,0xCD,0x51,
        0x37,0x2B,0x62,0x7B,0x0F,0x66,0x20,0xD8,0x88,0x4B,0x6C,0x23,0xAB,0x1C,0x84,0xA2,
        0xAF,0x15,0x01,0x95,0xAC,0x62,0x03,0xBB,0x0F,0xC2,0x3C,0x29,0x0F,0x24,0x22,0xB9,
        0x6B,0x72,0x86,0x46,0xA6,0xD6,0xCB,0x06,0x0E,0xB0,0x04,0x2C,0xBD,0x7E,0x35,0x29,
        0xED,0xFE,0xF9,0xB9,0xC1,0xBC,0xC9,0x0A,0xD8,0x5B,0x2F,0x33,0xE9,0xD0,0x0F,0x3E,
        0x9A,0xCC,0x63,0x0C,0xE0,0xA3,0x91,0x4A,0x25,0xE1,0xA9,0xB3,0x6B,0xD2,0xC6,0xF2,
        0xBA,0x41,0xD5,0x51,0x0F,0xAE,0xFB,0x7C,0x0F,0x30,0xE4,0x9A,0xBE,0x50,0x36,0xF9,
        0x7A,0x17,0x62,0x8E,0x7B,0x94,0x23,0x8C,0x15,0x0C,0xD5,0x48,0x02,0x2B,0xFB,0xB6,
        0xEB,0x5B,0x22,0xBE,0x75,0x9E,0x6A,0x99,0x1A,0x0D,0xF6,0x90,0xFC,0x57,0x79,0x43,
        0x01,0x6F,0x2F,0xCD,0x74,0xAB,0x74,0xF5,0x65,0x9D,0x43,0xBB,0x13,0xDE,0xD5,0x6D,
        0x97,0x08,0xA9,0x9E,0x11,0x2E,0x2A,0x29,0xA0,0xFD,0x3F,0x84,0x52,0xDB,0xFB,0xB4,
        0x67,0x30,0xB3,0x08,0x0B,0x2D,0xB7,0xEE,0xDA,0x41,0xED,0x1C,0x6A,0x7F,0x98,0x4F,
        0x14,0x45,0x75,0xD4,0x42,0x44,0x8C,0x34,0x86,0x4F,0xD9,0x28,0xAF,0x10,0x1E,0x25,
        0x22,0xF7,0x1A,0xC0,0xBE,0xA0,0x5D,0x1E,0x7C,0xE3,0x0F,0xBE,0x17,0xE4,0xC5,0xD5,
        0xF9,0x4D,0xD0,0x7F,0xA7
    };

    static void Decrypt(byte[] buf, int size, int keyPos)
    {
        for (int i = 0; i < size; i++)
            buf[i] = (byte)(0x49 + (KEY[keyPos++ % KEY.Length] ^ (~buf[i] & 0xFF)));
    }

    static void Encrypt(byte[] buf, int size, int keyPos)
    {
        for (int i = 0; i < size; i++)
            buf[i] = (byte)(~((buf[i] - 0x49) ^ KEY[keyPos++ % KEY.Length]) & 0xFF);
    }

    public static string Md5Hex(byte[] data)
    {
        using (MD5 md5 = MD5.Create())
        {
            byte[] hash = md5.ComputeHash(data);
            return BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();
        }
    }

    static string CleanString(string s)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char c in s)
            if (c >= 32 && c <= 126) sb.Append(c);
        return sb.ToString().Trim();
    }

    static uint ExtToFileType(string ext)
    {
        if (string.IsNullOrEmpty(ext)) return 0;
        string up = ext.ToUpperInvariant();
        if (up.Length > 3) up = up.Substring(0, 3);
        byte[] b  = new byte[4];
        byte[] eb = Encoding.ASCII.GetBytes(up);
        if (eb.Length >= 1) b[2] = eb[0];
        if (eb.Length >= 2) b[1] = eb[1];
        if (eb.Length >= 3) b[0] = eb[2];
        b[3] = 0x00;
        return BitConverter.ToUInt32(b, 0);
    }

    static string FileTypeToExt(uint fileType)
    {
        byte[] b = BitConverter.GetBytes(fileType);
        Array.Reverse(b);
        return CleanString(Encoding.ASCII.GetString(b));
    }

    static uint ToUnixTime(DateTime dt)
    {
        DateTime epoch = new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
        double secs = (dt.ToUniversalTime() - epoch).TotalSeconds;
        if (secs < 0) secs = 0;
        if (secs > uint.MaxValue) secs = uint.MaxValue;
        return (uint)secs;
    }

    // ── READ ─────────────────────────────────────────────────────
    public static VirtualDir Load(string rezPath)
    {
        using (FileStream fs = new FileStream(rezPath, FileMode.Open, FileAccess.Read))
        using (BinaryReader br = new BinaryReader(fs))
        {
            uint rPos, rSz;
            ReadHeader(br, out rPos, out rSz);
            VirtualDir root = new VirtualDir();
            root.Name = "";
            ReadDir(br, root, (int)rPos, (int)rSz);
            return root;
        }
    }

    static void ReadHeader(BinaryReader br, out uint rootDirPos, out uint rootDirSize)
    {
        br.BaseStream.Seek(0, SeekOrigin.Begin);
        br.ReadBytes(2);
        br.ReadBytes(60);
        br.ReadBytes(2);
        br.ReadBytes(60);
        br.ReadBytes(3);
        br.ReadUInt32();
        rootDirPos  = br.ReadUInt32();
        rootDirSize = br.ReadUInt32();
        br.ReadUInt32();
    }

    static void ReadDir(BinaryReader br, VirtualDir dir, int pos, int size)
    {
        br.BaseStream.Seek(pos, SeekOrigin.Begin);
        byte[] buf = br.ReadBytes(size);
        Decrypt(buf, size, pos);
        int cur = 0;
        while (cur < size)
        {
            if (cur + 4 > size) break;
            int type = BitConverter.ToInt32(buf, cur); cur += 4;

            if (type == 1)   // directory
            {
                if (cur + 16 > size) break;
                uint dp      = BitConverter.ToUInt32(buf, cur);
                uint ds      = BitConverter.ToUInt32(buf, cur + 4);
                uint nameLen = BitConverter.ToUInt32(buf, cur + 12);
                cur += 16;
                if (nameLen == 0 || cur + (int)nameLen > size) break;
                string dname = CleanString(Encoding.ASCII.GetString(buf, cur, (int)nameLen));
                cur += (int)nameLen + 1;
                VirtualDir sub = new VirtualDir();
                sub.Name = dname;
                dir.Subdirs.Add(sub);
                ReadDir(br, sub, (int)dp, (int)ds);
            }
            else if (type == 0)  // file
            {
                if (cur + 28 > size) break;
                uint filePos  = BitConverter.ToUInt32(buf, cur);
                uint fileSize = BitConverter.ToUInt32(buf, cur + 4);
                uint modTime  = BitConverter.ToUInt32(buf, cur + 8);
                uint crtTime  = BitConverter.ToUInt32(buf, cur + 12);
                uint fileType = BitConverter.ToUInt32(buf, cur + 16);
                uint numKeys  = BitConverter.ToUInt32(buf, cur + 20);
                uint nameLen  = BitConverter.ToUInt32(buf, cur + 24);
                cur += 28;
                if (nameLen == 0 || cur + (int)nameLen > size) break;
                string fname = CleanString(Encoding.ASCII.GetString(buf, cur, (int)nameLen));
                cur += (int)nameLen + 1;
                string md5 = (cur + 33 <= size)
                    ? CleanString(Encoding.ASCII.GetString(buf, cur + 1, 32))
                    : "";
                cur += 33 + (int)numKeys * 4;

                string ext = FileTypeToExt(fileType);
                long savedPos = br.BaseStream.Position;
                br.BaseStream.Seek(filePos, SeekOrigin.Begin);
                byte[] data = br.ReadBytes((int)fileSize);
                br.BaseStream.Seek(savedPos, SeekOrigin.Begin);

                VirtualFile vf = new VirtualFile();
                vf.Name    = fname;
                vf.Ext     = ext;
                vf.Data    = data;
                vf.ModTime = modTime;
                vf.CrtTime = crtTime;
                vf.Md5Hex  = md5;
                dir.Files.Add(vf);
            }
            else break;
        }
    }

    // ── WRITE ────────────────────────────────────────────────────
    public static void Save(string rezPath, VirtualDir root)
    {
        MemoryStream ms = new MemoryStream();
        ms.Write(new byte[HEADER_SIZE], 0, HEADER_SIZE);

        Dictionary<VirtualFile, uint[]> offsets = new Dictionary<VirtualFile, uint[]>();
        WriteFileData(root, ms, offsets);

        uint dirPos, dirSize;
        WriteDir(root, ms, offsets, out dirPos, out dirSize);
        WriteHeader(ms, dirPos, dirSize);

        File.WriteAllBytes(rezPath, ms.ToArray());
    }

    static void WriteFileData(VirtualDir dir, Stream s,
        Dictionary<VirtualFile, uint[]> offsets)
    {
        foreach (VirtualFile vf in dir.Files)
        {
            uint off = (uint)s.Position;
            s.Write(vf.Data, 0, vf.Data.Length);
            offsets[vf] = new uint[] { off, (uint)vf.Data.Length };
        }
        foreach (VirtualDir sub in dir.Subdirs)
            WriteFileData(sub, s, offsets);
    }

    static void WriteDir(VirtualDir dir, Stream s,
        Dictionary<VirtualFile, uint[]> offsets,
        out uint dirPos, out uint dirSize)
    {
        uint[] subPos  = new uint[dir.Subdirs.Count];
        uint[] subSize = new uint[dir.Subdirs.Count];
        for (int i = 0; i < dir.Subdirs.Count; i++)
            WriteDir(dir.Subdirs[i], s, offsets, out subPos[i], out subSize[i]);

        MemoryStream ms = new MemoryStream();
        BinaryWriter bw = new BinaryWriter(ms, Encoding.ASCII);

        foreach (VirtualFile vf in dir.Files)
        {
            byte[] nb = Encoding.ASCII.GetBytes(vf.Name);
            uint   ft = ExtToFileType(vf.Ext);
            uint[] oi = offsets[vf];
            string md5 = (vf.Md5Hex != null && vf.Md5Hex.Length == 32)
                ? vf.Md5Hex
                : Md5Hex(vf.Data);

            bw.Write((int)0);
            bw.Write(oi[0]);
            bw.Write(oi[1]);
            bw.Write(vf.ModTime);
            bw.Write(vf.CrtTime);
            bw.Write(ft);
            bw.Write((uint)0);
            bw.Write((uint)nb.Length);
            bw.Write(nb);
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write(Encoding.ASCII.GetBytes(md5));
        }

        for (int i = 0; i < dir.Subdirs.Count; i++)
        {
            byte[] nb = Encoding.ASCII.GetBytes(dir.Subdirs[i].Name);
            bw.Write((int)1);
            bw.Write(subPos[i]);
            bw.Write(subSize[i]);
            bw.Write((uint)0);
            bw.Write((uint)nb.Length);
            bw.Write(nb);
            bw.Write((byte)0);
        }

        bw.Flush();
        byte[] block = ms.ToArray();
        dirPos  = (uint)s.Position;
        dirSize = (uint)block.Length;
        Encrypt(block, block.Length, (int)dirPos);
        s.Write(block, 0, block.Length);
    }

    static void WriteFixedString(BinaryWriter bw, string str, int len)
    {
        byte[] b = new byte[len];
        byte[] src = Encoding.ASCII.GetBytes(str);
        int n = Math.Min(src.Length, len);
        Array.Copy(src, b, n);
        bw.Write(b);
    }

    static void WriteHeader(Stream s, uint rootDirPos, uint rootDirSize)
    {
        s.Seek(0, SeekOrigin.Begin);
        BinaryWriter bw = new BinaryWriter(s, Encoding.ASCII);
        bw.Write((byte)0x0D); bw.Write((byte)0x0A);
        WriteFixedString(bw, TITLE1, 60);
        bw.Write((byte)0x0D); bw.Write((byte)0x0A);
        WriteFixedString(bw, TITLE2, 60);
        bw.Write((byte)0x0D); bw.Write((byte)0x0A); bw.Write((byte)0x1A);
        bw.Write(FORMAT_VER);
        bw.Write(rootDirPos);
        bw.Write(rootDirSize);
        bw.Write((uint)0);
    }
}

// ── Main WinForms window ─────────────────────────────────────────
class MainForm : Form
{
    TreeView   tree;
    ListView   listView;
    StatusStrip status;
    ToolStripStatusLabel statusLabel;
    string     currentFile;
    VirtualDir rootDir;
    bool       isDirty;

    // Tree node tags: VirtualDir or VirtualFile
    public MainForm()
    {
        Text            = "CrossFire VN REZ Tool – GUI";
        Size            = new Size(900, 600);
        MinimumSize     = new Size(600, 400);
        StartPosition   = FormStartPosition.CenterScreen;
        Font            = new Font("Segoe UI", 9f);

        BuildMenu();
        BuildLayout();
        BuildStatusBar();
        UpdateTitle();
    }

    void BuildMenu()
    {
        MenuStrip ms = new MenuStrip();

        ToolStripMenuItem mFile = new ToolStripMenuItem("Tệp (&F)");
        mFile.DropDownItems.Add("Mở tệp .rez...", null, OnOpen);
        mFile.DropDownItems.Add("Lưu", null, OnSave);
        mFile.DropDownItems.Add("Lưu thành...", null, OnSaveAs);
        mFile.DropDownItems.Add(new ToolStripSeparator());
        mFile.DropDownItems.Add("Thoát", null, (s,e) => Close());

        ToolStripMenuItem mEdit = new ToolStripMenuItem("Chỉnh sửa (&E)");
        mEdit.DropDownItems.Add("Thêm file vào thư mục này...", null, OnAddFile);
        mEdit.DropDownItems.Add("Thêm thư mục con...", null, OnAddDir);
        mEdit.DropDownItems.Add(new ToolStripSeparator());
        mEdit.DropDownItems.Add("Đổi tên...", null, OnRename);
        mEdit.DropDownItems.Add("Thay thế nội dung file...", null, OnReplace);
        mEdit.DropDownItems.Add(new ToolStripSeparator());
        mEdit.DropDownItems.Add("Xóa mục đã chọn", null, OnDelete);

        ToolStripMenuItem mExport = new ToolStripMenuItem("Xuất (&X)");
        mExport.DropDownItems.Add("Xuất file đã chọn...", null, OnExportFile);
        mExport.DropDownItems.Add("Xuất toàn bộ ra thư mục...", null, OnExportAll);

        ms.Items.AddRange(new ToolStripItem[] { mFile, mEdit, mExport });
        MainMenuStrip = ms;
        Controls.Add(ms);
    }

    void BuildLayout()
    {
        SplitContainer split = new SplitContainer();
        split.Dock          = DockStyle.Fill;
        split.SplitterWidth = 4;
        split.SplitterDistance = 260;

        // LEFT – TreeView
        tree = new TreeView();
        tree.Dock            = DockStyle.Fill;
        tree.HideSelection   = false;
        tree.ShowLines       = true;
        tree.ShowPlusMinus   = true;
        tree.ShowRootLines   = true;
        tree.AfterSelect    += OnTreeSelect;
        tree.NodeMouseClick += OnTreeRightClick;
        split.Panel1.Controls.Add(tree);

        // RIGHT – ListView
        listView = new ListView();
        listView.Dock        = DockStyle.Fill;
        listView.View        = View.Details;
        listView.FullRowSelect = true;
        listView.GridLines   = true;
        listView.MultiSelect = false;
        listView.Columns.Add("Tên file",  220);
        listView.Columns.Add("Kích thước", 90, HorizontalAlignment.Right);
        listView.Columns.Add("Loại",       60);
        listView.Columns.Add("MD5",        230);
        listView.DoubleClick += OnListDoubleClick;
        listView.MouseClick  += OnListRightClick;
        split.Panel2.Controls.Add(listView);

        Controls.Add(split);
    }

    void BuildStatusBar()
    {
        status      = new StatusStrip();
        statusLabel = new ToolStripStatusLabel("Chưa mở tệp nào.");
        statusLabel.Spring = true;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        status.Items.Add(statusLabel);
        Controls.Add(status);
    }

    // ── Helpers ──────────────────────────────────────────────────
    void UpdateTitle()
    {
        string name = currentFile != null ? Path.GetFileName(currentFile) : "Chưa có tệp";
        Text = (isDirty ? "* " : "") + name + " – CrossFire VN REZ Tool";
    }

    void SetStatus(string msg) { statusLabel.Text = msg; }

    void MarkDirty() { isDirty = true; UpdateTitle(); }

    VirtualDir GetSelectedDir()
    {
        if (tree.SelectedNode == null) return null;
        return tree.SelectedNode.Tag as VirtualDir;
    }

    VirtualFile GetSelectedFile()
    {
        if (listView.SelectedItems.Count == 0) return null;
        return listView.SelectedItems[0].Tag as VirtualFile;
    }

    // ── Tree building ─────────────────────────────────────────────
    void RefreshTree()
    {
        tree.BeginUpdate();
        tree.Nodes.Clear();
        if (rootDir != null)
        {
            TreeNode root = BuildNode(rootDir);
            root.Text = currentFile != null
                ? Path.GetFileName(currentFile)
                : "(root)";
            tree.Nodes.Add(root);
            root.Expand();
        }
        tree.EndUpdate();
        listView.Items.Clear();
    }

    TreeNode BuildNode(VirtualDir dir)
    {
        TreeNode tn = new TreeNode(dir.Name.Length > 0 ? dir.Name : "(root)");
        tn.Tag = dir;
        foreach (VirtualDir sub in dir.Subdirs)
            tn.Nodes.Add(BuildNode(sub));
        return tn;
    }

    void RefreshList(VirtualDir dir)
    {
        listView.Items.Clear();
        if (dir == null) return;
        foreach (VirtualFile vf in dir.Files)
        {
            ListViewItem li = new ListViewItem(vf.FullName);
            li.SubItems.Add(FormatSize(vf.Data.Length));
            li.SubItems.Add(vf.Ext.ToUpperInvariant());
            li.SubItems.Add(vf.Md5Hex ?? "");
            li.Tag = vf;
            listView.Items.Add(li);
        }
        SetStatus(string.Format("Thư mục: {0}  |  {1} file(s)",
            dir.Name.Length > 0 ? dir.Name : "(root)", dir.Files.Count));
    }

    string FormatSize(long bytes)
    {
        if (bytes < 1024)       return bytes + " B";
        if (bytes < 1024*1024)  return (bytes/1024).ToString("N0") + " KB";
        return (bytes/1024.0/1024.0).ToString("N2") + " MB";
    }

    // ── Events: Tree ─────────────────────────────────────────────
    void OnTreeSelect(object sender, TreeViewEventArgs e)
    {
        VirtualDir dir = e.Node.Tag as VirtualDir;
        RefreshList(dir);
    }

    void OnTreeRightClick(object sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        tree.SelectedNode = e.Node;
        VirtualDir dir = e.Node.Tag as VirtualDir;
        if (dir == null) return;

        ContextMenuStrip cm = new ContextMenuStrip();
        cm.Items.Add("Thêm file vào đây...", null, OnAddFile);
        cm.Items.Add("Thêm thư mục con...", null, OnAddDir);
        cm.Items.Add(new ToolStripSeparator());
        if (dir != rootDir)
        {
            cm.Items.Add("Đổi tên thư mục...", null, OnRename);
            cm.Items.Add("Xóa thư mục này", null, OnDelete);
        }
        cm.Show(tree, e.Location);
    }

    // ── Events: List ─────────────────────────────────────────────
    void OnListDoubleClick(object sender, EventArgs e)
    {
        OnExportFile(sender, e);
    }

    void OnListRightClick(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        if (GetSelectedFile() == null) return;
        ContextMenuStrip cm = new ContextMenuStrip();
        cm.Items.Add("Xuất file...", null, OnExportFile);
        cm.Items.Add("Thay thế nội dung...", null, OnReplace);
        cm.Items.Add("Đổi tên...", null, OnRename);
        cm.Items.Add(new ToolStripSeparator());
        cm.Items.Add("Xóa file này", null, OnDelete);
        cm.Show(listView, e.Location);
    }

    // ── File menu ────────────────────────────────────────────────
    void OnOpen(object sender, EventArgs e)
    {
        if (isDirty && !AskSaveChanges()) return;
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title  = "Mở tệp REZ";
            dlg.Filter = "REZ files (*.rez)|*.rez|All files (*.*)|*.*";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                rootDir     = RezCodec.Load(dlg.FileName);
                currentFile = dlg.FileName;
                isDirty     = false;
                RefreshTree();
                UpdateTitle();
                SetStatus("Đã mở: " + Path.GetFileName(dlg.FileName));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi mở tệp:\n" + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    void OnSave(object sender, EventArgs e)
    {
        if (rootDir == null) return;
        if (currentFile == null) { OnSaveAs(sender, e); return; }
        SaveTo(currentFile);
    }

    void OnSaveAs(object sender, EventArgs e)
    {
        if (rootDir == null) return;
        using (SaveFileDialog dlg = new SaveFileDialog())
        {
            dlg.Title  = "Lưu tệp REZ";
            dlg.Filter = "REZ files (*.rez)|*.rez|All files (*.*)|*.*";
            if (currentFile != null)
                dlg.FileName = Path.GetFileName(currentFile);
            if (dlg.ShowDialog() != DialogResult.OK) return;
            SaveTo(dlg.FileName);
            currentFile = dlg.FileName;
            UpdateTitle();
        }
    }

    void SaveTo(string path)
    {
        try
        {
            RezCodec.Save(path, rootDir);
            isDirty = false;
            UpdateTitle();
            SetStatus("Đã lưu: " + Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi khi lưu:\n" + ex.Message, "Lỗi",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    bool AskSaveChanges()
    {
        DialogResult r = MessageBox.Show(
            "Có thay đổi chưa lưu. Lưu trước khi tiếp tục?",
            "Lưu thay đổi?",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
        if (r == DialogResult.Yes)  { OnSave(null, null); return !isDirty; }
        if (r == DialogResult.No)   return true;
        return false;
    }

    // ── Edit: Add file ───────────────────────────────────────────
    void OnAddFile(object sender, EventArgs e)
    {
        VirtualDir dir = GetSelectedDir();
        if (dir == null) { SetStatus("Chọn thư mục trước."); return; }

        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title     = "Chọn file để thêm vào REZ";
            dlg.Multiselect = true;
            if (dlg.ShowDialog() != DialogResult.OK) return;
            foreach (string path in dlg.FileNames)
            {
                byte[] data = File.ReadAllBytes(path);
                VirtualFile vf = new VirtualFile();
                vf.Name    = Path.GetFileNameWithoutExtension(path);
                vf.Ext     = Path.GetExtension(path).TrimStart('.');
                vf.Data    = data;
                vf.Md5Hex  = RezCodec.Md5Hex(data);
                vf.ModTime = ToUnix(File.GetLastWriteTimeUtc(path));
                vf.CrtTime = ToUnix(File.GetCreationTimeUtc(path));
                dir.Files.Add(vf);
            }
            MarkDirty();
            RefreshList(dir);
            SetStatus("Đã thêm " + dlg.FileNames.Length + " file(s).");
        }
    }

    // ── Edit: Add directory ──────────────────────────────────────
    void OnAddDir(object sender, EventArgs e)
    {
        VirtualDir parent = GetSelectedDir();
        if (parent == null) { SetStatus("Chọn thư mục trước."); return; }

        string name = InputBox("Tên thư mục mới:", "Thêm thư mục con", "");
        if (string.IsNullOrEmpty(name)) return;

        VirtualDir sub = new VirtualDir();
        sub.Name = name;
        parent.Subdirs.Add(sub);
        MarkDirty();
        RefreshTree();
        SetStatus("Đã thêm thư mục: " + name);
    }

    // ── Edit: Rename ─────────────────────────────────────────────
    void OnRename(object sender, EventArgs e)
    {
        VirtualDir  dir  = GetSelectedDir();
        VirtualFile file = GetSelectedFile();

        if (file != null)
        {
            string newName = InputBox("Tên mới (không cần đuôi):", "Đổi tên file", file.Name);
            if (string.IsNullOrEmpty(newName)) return;
            file.Name = newName;
            MarkDirty();
            RefreshList(dir ?? FindParentDir(rootDir, file));
        }
        else if (dir != null && dir != rootDir)
        {
            string newName = InputBox("Tên mới:", "Đổi tên thư mục", dir.Name);
            if (string.IsNullOrEmpty(newName)) return;
            dir.Name = newName;
            MarkDirty();
            RefreshTree();
        }
    }

    // ── Edit: Replace content ─────────────────────────────────────
    void OnReplace(object sender, EventArgs e)
    {
        VirtualFile file = GetSelectedFile();
        if (file == null) { SetStatus("Chọn file trước."); return; }

        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Chọn file thay thế nội dung cho: " + file.FullName;
            if (dlg.ShowDialog() != DialogResult.OK) return;
            byte[] data = File.ReadAllBytes(dlg.FileName);
            file.Data    = data;
            file.Md5Hex  = RezCodec.Md5Hex(data);
            file.ModTime = ToUnix(File.GetLastWriteTimeUtc(dlg.FileName));
            MarkDirty();
            VirtualDir dir = GetSelectedDir();
            RefreshList(dir);
            SetStatus("Đã thay thế nội dung: " + file.FullName);
        }
    }

    // ── Edit: Delete ─────────────────────────────────────────────
    void OnDelete(object sender, EventArgs e)
    {
        VirtualDir  dir  = GetSelectedDir();
        VirtualFile file = GetSelectedFile();

        if (file != null)
        {
            if (MessageBox.Show("Xóa file \"" + file.FullName + "\"?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            VirtualDir parent = dir ?? FindParentDir(rootDir, file);
            if (parent != null) parent.Files.Remove(file);
            MarkDirty();
            RefreshList(parent);
        }
        else if (dir != null && dir != rootDir)
        {
            if (MessageBox.Show("Xóa thư mục \"" + dir.Name + "\" và toàn bộ nội dung bên trong?",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            VirtualDir parent = FindParentDirOf(rootDir, dir);
            if (parent != null) parent.Subdirs.Remove(dir);
            MarkDirty();
            RefreshTree();
            listView.Items.Clear();
        }
    }

    // ── Export ───────────────────────────────────────────────────
    void OnExportFile(object sender, EventArgs e)
    {
        VirtualFile file = GetSelectedFile();
        if (file == null) { SetStatus("Chọn file cần xuất trước."); return; }
        using (SaveFileDialog dlg = new SaveFileDialog())
        {
            dlg.Title    = "Xuất file";
            dlg.FileName = file.FullName;
            dlg.Filter   = "All files (*.*)|*.*";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            File.WriteAllBytes(dlg.FileName, file.Data);
            SetStatus("Đã xuất: " + Path.GetFileName(dlg.FileName));
        }
    }

    void OnExportAll(object sender, EventArgs e)
    {
        if (rootDir == null) return;
        using (FolderBrowserDialog dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Chọn thư mục xuất toàn bộ";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            int count = 0;
            ExportDir(rootDir, dlg.SelectedPath, ref count);
            SetStatus("Đã xuất " + count + " file(s) ra: " + dlg.SelectedPath);
            MessageBox.Show("Xuất xong " + count + " file(s).", "Hoàn thành",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    void ExportDir(VirtualDir dir, string outPath, ref int count)
    {
        if (!Directory.Exists(outPath)) Directory.CreateDirectory(outPath);
        foreach (VirtualFile vf in dir.Files)
        {
            File.WriteAllBytes(Path.Combine(outPath, vf.FullName), vf.Data);
            count++;
        }
        foreach (VirtualDir sub in dir.Subdirs)
            ExportDir(sub, Path.Combine(outPath, sub.Name), ref count);
    }

    // ── Utility ──────────────────────────────────────────────────
    static uint ToUnix(DateTime dt)
    {
        DateTime epoch = new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
        double s = (dt.ToUniversalTime() - epoch).TotalSeconds;
        if (s < 0) s = 0; if (s > uint.MaxValue) s = uint.MaxValue;
        return (uint)s;
    }

    VirtualDir FindParentDir(VirtualDir root, VirtualFile target)
    {
        if (root.Files.Contains(target)) return root;
        foreach (VirtualDir sub in root.Subdirs)
        {
            VirtualDir r = FindParentDir(sub, target);
            if (r != null) return r;
        }
        return null;
    }

    VirtualDir FindParentDirOf(VirtualDir root, VirtualDir target)
    {
        if (root.Subdirs.Contains(target)) return root;
        foreach (VirtualDir sub in root.Subdirs)
        {
            VirtualDir r = FindParentDirOf(sub, target);
            if (r != null) return r;
        }
        return null;
    }

    static string InputBox(string prompt, string title, string defaultVal)
    {
        Form f  = new Form();
        f.Text  = title;
        f.Size  = new Size(380, 130);
        f.FormBorderStyle = FormBorderStyle.FixedDialog;
        f.StartPosition   = FormStartPosition.CenterParent;
        f.MaximizeBox = false; f.MinimizeBox = false;

        Label lbl = new Label();
        lbl.Text = prompt;
        lbl.SetBounds(8, 12, 360, 18);

        TextBox tb = new TextBox();
        tb.Text = defaultVal;
        tb.SetBounds(8, 32, 354, 22);

        Button ok  = new Button(); ok.Text  = "OK";     ok.SetBounds(200, 60, 75, 26);
        Button can = new Button(); can.Text = "Hủy";    can.SetBounds(285, 60, 75, 26);
        ok.DialogResult  = DialogResult.OK;
        can.DialogResult = DialogResult.Cancel;

        f.Controls.AddRange(new Control[] { lbl, tb, ok, can });
        f.AcceptButton = ok; f.CancelButton = can;

        return (f.ShowDialog() == DialogResult.OK) ? tb.Text.Trim() : null;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (isDirty && !AskSaveChanges()) e.Cancel = true;
        base.OnFormClosing(e);
    }
}

// ── Entry point ──────────────────────────────────────────────────
static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        MainForm frm = new MainForm();
        // Allow drag-drop open from command line
        if (args.Length > 0 && File.Exists(args[0]))
        {
            try
            {
                frm.Show();
                // simulate open after load
                var root = RezCodec.Load(args[0]);
                typeof(MainForm).GetField("rootDir",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance).SetValue(frm, root);
                typeof(MainForm).GetField("currentFile",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance).SetValue(frm, args[0]);
                frm.GetType().GetMethod("RefreshTree",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance).Invoke(frm, null);
                frm.GetType().GetMethod("UpdateTitle",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance).Invoke(frm, null);
                Application.Run(frm);
            }
            catch { Application.Run(new MainForm()); }
        }
        else
        {
            Application.Run(frm);
        }
    }
}
