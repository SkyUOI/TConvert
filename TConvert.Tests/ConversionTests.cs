using System;
using System.IO;
using System.Linq;
using TConvert;
using TConvert.Convert;
using TConvert.Extract;
using TConvert.Util;
using Xunit;

namespace TConvert.Tests {
	public class ConversionTests : IDisposable {
		private readonly string tempDir;

		public ConversionTests() {
			tempDir = Path.Combine(Path.GetTempPath(), "TConvertTests", Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(tempDir);
		}
		public void Dispose() {
			try { Directory.Delete(tempDir, true); } catch { }
		}

		[Fact]
		public void PngToXnbAndBack_PreservesRgbaPixels() {
			byte[] pixels = {
				255, 0, 0, 255,      0, 255, 0, 255,
				0, 0, 255, 255,      255, 255, 0, 255,
			};
			string pngIn = Path.Combine(tempDir, "in.png");
			string xnb = Path.Combine(tempDir, "out.xnb");
			string pngOut = Path.Combine(tempDir, "out.png");
			TestHelpers.WritePng(pngIn, 2, 2, pixels);

			Assert.True(PngConverter.Convert(pngIn, xnb, true, false, true, false));
			Assert.True(File.Exists(xnb));

			Assert.True(XnbExtractor.Extract(xnb, pngOut, true, true, true, true));
			Assert.True(File.Exists(pngOut));

			byte[] decoded = TestHelpers.DecodePng(pngOut);
			Assert.Equal(pixels, decoded);
		}

		[Fact]
		public void PngToXnb_PremultipliesAlpha() {
			byte[] pixels = {
				200, 100, 50, 128,
				10, 20, 30, 0,
				255, 128, 64, 255,
				100, 50, 25, 64,
			};
			string pngIn = Path.Combine(tempDir, "premul.png");
			string xnb = Path.Combine(tempDir, "premul.xnb");
			string pngOut = Path.Combine(tempDir, "premul_out.png");
			TestHelpers.WritePng(pngIn, 2, 2, pixels);

			Assert.True(PngConverter.Convert(pngIn, xnb, true, false, true, true));
			Assert.True(XnbExtractor.Extract(xnb, pngOut, true, true, true, true));

			byte[] expected = new byte[16];
			for (int i = 0; i < 16; i += 4) {
				int a = pixels[i + 3];
				if (a == 0) {
					expected[i] = expected[i + 1] = expected[i + 2] = 0;
				}
				else {
					expected[i] = (byte)(pixels[i] * a / 255);
					expected[i + 1] = (byte)(pixels[i + 1] * a / 255);
					expected[i + 2] = (byte)(pixels[i + 2] * a / 255);
				}
				expected[i + 3] = pixels[i + 3];
			}
			Assert.Equal(expected, TestHelpers.DecodePng(pngOut));
		}

		[Fact]
		public void WavToXnbAndBack_PreservesPcmSamples() {
			byte[] pcm = new byte[64];
			for (int i = 0; i < pcm.Length; i++)
				pcm[i] = (byte)(i * 3 + 1);
			string wavIn = Path.Combine(tempDir, "in.wav");
			string xnb = Path.Combine(tempDir, "in.xnb");
			string wavOut = Path.Combine(tempDir, "out.wav");
			TestHelpers.WriteWav(wavIn, 2, 44100, pcm);

			Assert.True(WavConverter.Convert(wavIn, xnb, true));
			Assert.True(XnbExtractor.Extract(xnb, wavOut, true, true, true, true));
			Assert.Equal(pcm, TestHelpers.ReadWavData(wavOut));
		}

		[Fact]
		public void XnbExtract_Dxt1Texture() {
			using (MemoryStream ms = new MemoryStream()) {
				using (BinaryWriter writer = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) {
					writer.Write(System.Text.Encoding.ASCII.GetBytes("XNB"));
					writer.Write((byte)'w');
					writer.Write((byte)5);
					writer.Write((byte)0);
					writer.Write(0); // file size (ignored for uncompressed)
					writer.Write7BitEncodedInt(1);
					writer.Write7BitEncodedString("Microsoft.Xna.Framework.Content.Texture2DReader");
					writer.Write(0);
					writer.Write7BitEncodedInt(0);
					writer.Write7BitEncodedInt(1);
					writer.Write(4); // DXT1
					writer.Write(4); // width
					writer.Write(4); // height
					writer.Write(1); // mip count
					writer.Write(8); // data size
					writer.Write((ushort)0xF800); // color0 = red
					writer.Write((ushort)0x001F); // color1 = blue
					writer.Write(new byte[] { 0, 0, 0, 0 }); // all indices = 0 -> red
				}
				string xnb = Path.Combine(tempDir, "dxt1.xnb");
				File.WriteAllBytes(xnb, ms.ToArray());
				string pngOut = Path.Combine(tempDir, "dxt1.png");
				Assert.True(XnbExtractor.Extract(xnb, pngOut, true, true, true, true));
				byte[] pixels = TestHelpers.DecodePng(pngOut);
				Assert.Equal(4 * 4 * 4, pixels.Length);
				for (int i = 0; i < pixels.Length; i += 4) {
					Assert.Equal(255, pixels[i]);
					Assert.Equal(0, pixels[i + 1]);
					Assert.Equal(0, pixels[i + 2]);
					Assert.Equal(255, pixels[i + 3]);
				}
			}
		}

		[Fact]
		public void XactExtract_PcmWaveBank() {
			byte[] pcm = new byte[16];
			for (int i = 0; i < pcm.Length; i++)
				pcm[i] = (byte)(i + 1);

			const int headerSize = 52;
			const int bankHeaderSize = 4 + 4 + 64 + 4 + 4 + 4;
			const int metadataSize = 24;
			int bankHeaderOffset = headerSize;
			int metadataOffset = bankHeaderOffset + bankHeaderSize;
			int dataOffset = metadataOffset + metadataSize;

			using (MemoryStream ms = new MemoryStream()) {
				using (BinaryWriter writer = new BinaryWriter(ms)) {
					writer.Write(System.Text.Encoding.ASCII.GetBytes("WBND"));
					writer.Write(46);
					writer.Write(0);
					int[] offsets = { bankHeaderOffset, metadataOffset, 0, 0, dataOffset };
					int[] lengths = { bankHeaderSize, metadataSize, 0, 0, pcm.Length };
					for (int i = 0; i < 5; i++) {
						writer.Write(offsets[i]);
						writer.Write(lengths[i]);
					}
					// Bank header
					writer.Write(0); // flags
					writer.Write(1); // entry count
					writer.Write(new byte[64]); // bank name
					writer.Write(24); // entry metadata element size
					writer.Write(1); // entry name element size
					writer.Write(4); // alignment
					// Entry metadata
					writer.Write(0); // flags and duration
					int format = (0) | (2 << 2) | (44100 << 5) | (0 << 23); // PCM, 2 channels, 44100 Hz
					writer.Write(format);
					writer.Write(0); // play region offset (relative)
					writer.Write(pcm.Length); // play region length
					writer.Write(0); // loop region offset
					writer.Write(0); // loop region length
					// Data
					writer.Write(pcm);
				}
				string xwb = Path.Combine(tempDir, "music.xwb");
				File.WriteAllBytes(xwb, ms.ToArray());
				string outDir = Path.Combine(tempDir, "xwb_out");
				Directory.CreateDirectory(outDir);
				Assert.True(XactExtractor.Extract(xwb, outDir));
				string wav = Path.Combine(outDir, "01 Overworld Night.wav");
				Assert.True(File.Exists(wav));
				Assert.Equal(pcm, TestHelpers.ReadWavData(wav));
			}
		}

		[Fact]
		public void XactExtract_AdpcmNegativeNibblesStaySigned() {
			// XACT ADPCM block alignment = (align + 22) * channels = 140 bytes for
			// stereo align 48. Preamble = 14 bytes, then 126 nibble-pair bytes.
			byte[] block = new byte[140];
			block[0] = 0; // left predictor
			block[1] = 0; // right predictor
			// left/right delta = 16, sample_1 = 0, sample_2 = 0
			BitConverter.GetBytes((short)16).CopyTo(block, 2);
			BitConverter.GetBytes((short)16).CopyTo(block, 4);
			// First nibble pair: high = -1 (left), low = 0 (right).
			block[14] = 0xF0;
			// Second nibble pair: high = 0 (left), low = -1 (right).
			block[15] = 0x0F;

			byte[] pcm = ADPCMConverter.ConvertToPCM(block, 2, 48);
			short[] samples = new short[pcm.Length / 2];
			Buffer.BlockCopy(pcm, 0, samples, 0, pcm.Length);
			// Stereo output: preamble samples L,R,L,R then decoded L,R,L,R...
			// 126 nibble-pair bytes per XACT block -> 256 total samples.
			Assert.Equal(256, samples.Length);
			Assert.Equal(0, samples[0]);
			Assert.Equal(-16, samples[4]);
			Assert.Equal(0, samples[5]);
			Assert.Equal(-16, samples[6]);
			Assert.Equal(-16, samples[7]);
		}

		[Fact]
		public void XactExtract_NamesAllTerraria1462Tracks() {
			const int entryCount = 104;
			byte[] pcm = new byte[4];
			for (int i = 0; i < pcm.Length; i++)
				pcm[i] = (byte)(i + 1);

			const int headerSize = 52;
			const int bankHeaderSize = 4 + 4 + 64 + 4 + 4 + 4;
			const int metadataSize = 24;
			int bankHeaderOffset = headerSize;
			int metadataOffset = bankHeaderOffset + bankHeaderSize;
			int dataOffset = metadataOffset + metadataSize * entryCount;

			using (MemoryStream ms = new MemoryStream()) {
				using (BinaryWriter writer = new BinaryWriter(ms)) {
					writer.Write(System.Text.Encoding.ASCII.GetBytes("WBND"));
					writer.Write(46);
					writer.Write(0);
					int[] offsets = { bankHeaderOffset, metadataOffset, 0, 0, dataOffset };
					int[] lengths = { bankHeaderSize, metadataSize * entryCount, 0, 0, pcm.Length * entryCount };
					for (int i = 0; i < 5; i++) {
						writer.Write(offsets[i]);
						writer.Write(lengths[i]);
					}
					// Bank header
					writer.Write(0); // flags
					writer.Write(entryCount);
					writer.Write(new byte[64]); // bank name
					writer.Write(metadataSize); // entry metadata element size
					writer.Write(1); // entry name element size
					writer.Write(4); // alignment
					// Entry metadata
					int format = (0) | (2 << 2) | (44100 << 5) | (0 << 23); // PCM, 2 channels, 44100 Hz
					for (int i = 0; i < entryCount; i++) {
						writer.Write(0); // flags and duration
						writer.Write(format);
						writer.Write(pcm.Length * i); // play region offset (relative)
						writer.Write(pcm.Length); // play region length
						writer.Write(0); // loop region offset
						writer.Write(0); // loop region length
					}
					// Data
					for (int i = 0; i < entryCount; i++)
						writer.Write(pcm);
				}
				string xwb = Path.Combine(tempDir, "tracks.xwb");
				File.WriteAllBytes(xwb, ms.ToArray());
				string outDir = Path.Combine(tempDir, "tracks_out");
				Directory.CreateDirectory(outDir);
				Assert.True(XactExtractor.Extract(xwb, outDir));
				Assert.Equal(entryCount, Directory.GetFiles(outDir, "*.wav").Length);
				Assert.True(File.Exists(Path.Combine(outDir, "01 Overworld Night.wav")));
				Assert.True(File.Exists(Path.Combine(outDir, "42 Space Day.wav")));
				Assert.True(File.Exists(Path.Combine(outDir, "53 Graveyard.wav")));
				Assert.True(File.Exists(Path.Combine(outDir, "89 Journey's End.wav")));
				Assert.True(File.Exists(Path.Combine(outDir, "104 Skeletron.wav")));
			}
		}

		[Fact]
		public void CommandLine_ExtractAndConvert() {
			byte[] pixels = { 12, 34, 56, 255, 78, 90, 123, 255, 200, 150, 100, 255, 1, 2, 3, 255 };
			string pngIn = Path.Combine(tempDir, "cli.png");
			TestHelpers.WritePng(pngIn, 2, 2, pixels);
			string xnbOut = Path.Combine(tempDir, "cli.xnb");
			int code = CommandLine.Run(new[] { "-C", "-c", "-i", pngIn, "-o", xnbOut });
			Assert.Equal(0, code);
			Assert.True(File.Exists(xnbOut));

			string pngOut = Path.Combine(tempDir, "cli_out.png");
			code = CommandLine.Run(new[] { "-C", "-e", "-i", xnbOut, "-o", pngOut });
			Assert.Equal(0, code);
			Assert.True(File.Exists(pngOut));
			Assert.Equal(pixels, TestHelpers.DecodePng(pngOut));
		}

		[Fact]
		public void CommandLine_BackupAndRestore() {
			string content = Path.Combine(tempDir, "content");
			string backup = Path.Combine(tempDir, "backup");
			Directory.CreateDirectory(Path.Combine(content, "Images"));
			string file = Path.Combine(content, "Images", "a.txt");
			File.WriteAllText(file, "original");

			int code = CommandLine.Run(new[] { "-C", "-b", "-i", content, "-o", backup });
			Assert.Equal(0, code);
			string backed = Path.Combine(backup, "Images", "a.txt");
			Assert.True(File.Exists(backed));
			Assert.Equal("original", File.ReadAllText(backed));

			File.WriteAllText(file, "modified");
			File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(1));
			code = CommandLine.Run(new[] { "-C", "-r", "-i", backup, "-o", content });
			Assert.Equal(0, code);
			Assert.Equal("original", File.ReadAllText(file));
		}

		[Fact]
		public void CommandLine_Help() {
			int code = CommandLine.Run(new[] { "-h" });
			Assert.Equal(0, code);
		}

		[Fact]
		public void CommandLine_ScriptMode() {
			string inputDir = Path.Combine(tempDir, "scriptin");
			string outputDir = Path.Combine(tempDir, "scriptout");
			Directory.CreateDirectory(inputDir);
			Directory.CreateDirectory(outputDir);
			byte[] pixels = { 1, 2, 3, 255, 4, 5, 6, 255, 7, 8, 9, 255, 10, 11, 12, 255 };
			TestHelpers.WritePng(Path.Combine(inputDir, "img.png"), 2, 2, pixels);
			string script = Path.Combine(tempDir, "script.xml");
			File.WriteAllText(script,
				"<TConvertScript><Folder Path=\"scriptin\"><Output Path=\"scriptout\"/>" +
				"<File Path=\"img.png\"><Out Path=\"img.xnb\"/></File></Folder></TConvertScript>");

			int code = CommandLine.Run(new[] { "-C", "-x", script });
			Assert.Equal(0, code);
			string xnb = Path.Combine(outputDir, "img.xnb");
			Assert.True(File.Exists(xnb));
			string pngOut = Path.Combine(tempDir, "script_out.png");
			Assert.True(XnbExtractor.Extract(xnb, pngOut, true, true, true, true));
			Assert.Equal(pixels, TestHelpers.DecodePng(pngOut));
		}
	}
}
