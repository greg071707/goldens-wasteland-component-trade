using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace VRage.Game.Utils;

public static class MyCloudStorageHelper
{
	private static class Marvin
	{
		public static ulong DefaultSeed { get; } = 12874512uL;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int ComputeHash32(ReadOnlySpan<byte> data, ulong seed)
		{
			long num = ComputeHash(data, seed);
			return (int)(num >> 32) ^ (int)num;
		}

		public static long ComputeHash(ReadOnlySpan<byte> data, ulong seed)
		{
			uint rp = (uint)seed;
			uint rp2 = (uint)(seed >> 32);
			if (data.Length >= 4)
			{
				ReadOnlySpan<uint> readOnlySpan = MemoryMarshal.Cast<byte, uint>(data);
				for (int i = 0; i < readOnlySpan.Length; i++)
				{
					rp += readOnlySpan[i];
					Block(ref rp, ref rp2);
				}
				int start = data.Length & -4;
				data = data.Slice(start);
			}
			switch (data.Length)
			{
			case 0:
				rp += 128;
				break;
			case 1:
				rp += (uint)(0x8000 | data[0]);
				break;
			case 2:
				rp += (uint)(0x800000 | MemoryMarshal.Cast<byte, ushort>(data)[0]);
				break;
			case 3:
				rp += (uint)(int.MinValue | (data[2] << 16) | MemoryMarshal.Cast<byte, ushort>(data)[0]);
				break;
			}
			Block(ref rp, ref rp2);
			Block(ref rp, ref rp2);
			return (long)(((ulong)rp2 << 32) | rp);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static void Block(ref uint rp0, ref uint rp1)
		{
			uint num = rp0;
			uint num2 = rp1;
			num2 ^= num;
			num = _rotl(num, 20);
			num += num2;
			num2 = _rotl(num2, 9);
			num2 ^= num;
			num = _rotl(num, 27);
			num += num2;
			num2 = _rotl(num2, 19);
			rp0 = num;
			rp1 = num2;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static uint _rotl(uint value, int shift)
		{
			return (value << shift) | (value >> 32 - shift);
		}
	}

	public static void CreateStorageAndBlobName(string filePath, out string storageName, out string storageDisplayName, out string blobName)
	{
		(string, string) tuple = CreateBlobName(filePath);
		(blobName, _) = tuple;
		CreateStorageName(tuple.Item2, out storageName, out storageDisplayName);
	}

	public static (string BlobName, string Directory) CreateBlobName(string filePath)
	{
		string text = Path.GetFileName(filePath);
		if (text == null)
		{
			throw new Exception("Could not resolve blob name");
		}
		string item = filePath.Substring(0, filePath.Length - text.Length);
		if (text.Length > 55)
		{
			string text2 = GetHashCode(text).ToString("X");
			text = text.Substring(0, 63 - text2.Length) + text2;
		}
		return (BlobName: text, Directory: item);
	}

	public static void CreateStorageName(string fileName, out string storageName, out string storageDisplayName, bool appendHashCode = true, bool ignoreChecks = false)
	{
		StringBuilder stringBuilder = new StringBuilder(fileName);
		for (int i = 0; i < fileName.Length; i++)
		{
			char c = fileName[i];
			char c2 = char.ToUpper(c);
			if ((c2 < 'A' || c2 > 'Z') && !char.IsDigit(c) && c != '_' && c != '/')
			{
				stringBuilder[i] = ((c == '\\') ? '/' : '_');
			}
		}
		if (appendHashCode)
		{
			if (!ignoreChecks)
			{
				List<StringBuilder> list = stringBuilder.Split('/');
				if (list.Count < 2 || list[1].ToString() != "cloud")
				{
					throw new Exception("Invalid cloud path: " + stringBuilder);
				}
			}
			stringBuilder.Append(".");
			stringBuilder.Append(GetHashCode(fileName));
		}
		storageName = stringBuilder.ToString();
		storageDisplayName = fileName;
		if (storageDisplayName.Length > 127)
		{
			throw new Exception("Storage names longer than 127 characters are not supported");
		}
	}

	private static int GetHashCode(string str)
	{
		return Marvin.ComputeHash32(new ReadOnlySpan<byte>(Encoding.Unicode.GetBytes(str)), Marvin.DefaultSeed);
	}
}
