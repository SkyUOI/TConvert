using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;
using SkiaSharp;

namespace TConvert.Tests {
	internal static class TestHelpers {
		private static readonly uint[] CrcTable = CreateCrcTable();

		private static uint[] CreateCrcTable() {
			uint[] table = new uint[256];
			for (uint n = 0; n < 256; n++) {
				uint c = n;
				for (int k = 0; k < 8; k++) {
					c = ((c & 1) != 0) ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
				}
				table[n] = c;
			}
			return table;
		}

		private static uint Crc32(byte[] type, byte[] data) {
			uint c = 0xFFFFFFFFu;
			foreach (byte b in type)
				c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
			foreach (byte b in data)
				c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
			return c ^ 0xFFFFFFFFu;
		}

		private static void WriteChunk(Stream stream, string type, byte[] data) {
			byte[] typeBytes = Encoding.ASCII.GetBytes(type);
			byte[] len = new byte[4];
			BinaryPrimitives.WriteInt32BigEndian(len, data.Length);
			stream.Write(len, 0, 4);
			stream.Write(typeBytes, 0, 4);
			stream.Write(data, 0, data.Length);
			byte[] crc = new byte[4];
			BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(typeBytes, data));
			stream.Write(crc, 0, 4);
		}

		/**<summary>Writes a minimal PNG with exact straight-alpha RGBA pixels.</summary>*/
		public static void WritePng(string path, int width, int height, byte[] rgba) {
			using (MemoryStream png = new MemoryStream()) {
				png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);

				byte[] ihdr = new byte[13];
				BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
				BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
				ihdr[8] = 8; // bit depth
				ihdr[9] = 6; // RGBA
				ihdr[10] = 0;
				ihdr[11] = 0;
				ihdr[12] = 0;
				WriteChunk(png, "IHDR", ihdr);

				using (MemoryStream raw = new MemoryStream()) {
					for (int y = 0; y < height; y++) {
						raw.WriteByte(0); // filter type: none
						raw.Write(rgba, y * width * 4, width * 4);
					}
					using (MemoryStream compressed = new MemoryStream()) {
						using (ZLibStream z = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true)) {
							byte[] rawBytes = raw.ToArray();
							z.Write(rawBytes, 0, rawBytes.Length);
						}
						WriteChunk(png, "IDAT", compressed.ToArray());
					}
				}
				WriteChunk(png, "IEND", Array.Empty<byte>());
				File.WriteAllBytes(path, png.ToArray());
			}
		}

		/**<summary>Decodes a PNG into straight-alpha RGBA pixels.</summary>*/
		public static byte[] DecodePng(string path) {
			using (FileStream stream = File.OpenRead(path)) {
				using (SKCodec codec = SKCodec.Create(stream)) {
					SKImageInfo info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
					byte[] data = new byte[info.Width * info.Height * 4];
					var handle = System.Runtime.InteropServices.GCHandle.Alloc(data, System.Runtime.InteropServices.GCHandleType.Pinned);
					try {
						SKCodecResult result = codec.GetPixels(info, handle.AddrOfPinnedObject());
						if (result != SKCodecResult.Success && result != SKCodecResult.IncompleteInput)
							throw new Exception("Failed to decode PNG: " + result);
					}
					finally {
						handle.Free();
					}
					return data;
				}
			}
		}

		/**<summary>Writes a minimal 16-bit PCM WAV file.</summary>*/
		public static void WriteWav(string path, short channels, int sampleRate, byte[] pcm) {
			using (BinaryWriter writer = new BinaryWriter(File.Create(path))) {
				writer.Write(Encoding.ASCII.GetBytes("RIFF"));
				writer.Write(pcm.Length + 36);
				writer.Write(Encoding.ASCII.GetBytes("WAVE"));
				writer.Write(Encoding.ASCII.GetBytes("fmt "));
				writer.Write(16);
				writer.Write((short)1);
				writer.Write(channels);
				writer.Write(sampleRate);
				writer.Write(sampleRate * channels * 2);
				writer.Write((short)(channels * 2));
				writer.Write((short)16);
				writer.Write(Encoding.ASCII.GetBytes("data"));
				writer.Write(pcm.Length);
				writer.Write(pcm);
			}
		}

		/**<summary>Reads the PCM data chunk of a WAV file.</summary>*/
		public static byte[] ReadWavData(string path) {
			byte[] bytes = File.ReadAllBytes(path);
			using (BinaryReader reader = new BinaryReader(new MemoryStream(bytes))) {
				string riff = new string(reader.ReadChars(4));
				if (riff != "RIFF")
					throw new Exception("Not a RIFF file");
				reader.ReadInt32();
				string wave = new string(reader.ReadChars(4));
				if (wave != "WAVE")
					throw new Exception("Not a WAVE file");
				while (reader.BaseStream.Position < reader.BaseStream.Length) {
					string chunk = new string(reader.ReadChars(4));
					int size = reader.ReadInt32();
					if (chunk == "data")
						return reader.ReadBytes(size);
					reader.BaseStream.Position += size;
				}
			}
			throw new Exception("No data chunk");
		}
	}
}
