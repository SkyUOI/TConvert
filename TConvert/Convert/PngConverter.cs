/*******************************************************************************
 *	Copyright (C) 2017  sullerandras
 *	
 *	This program is free software: you can redistribute it and/or modify
 *	it under the terms of the GNU General Public License as published by
 *	the Free Software Foundation, either version 3 of the License, or
 *	(at your option) any later version.
 *	
 *	This program is distributed in the hope that it will be useful,
 *	but WITHOUT ANY WARRANTY; without even the implied warranty of
 *	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *	GNU General Public License for more details.
 *	
 *	You should have received a copy of the GNU General Public License
 *	along with this program.  If not, see <http://www.gnu.org/licenses/>.
 ******************************************************************************/
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using SkiaSharp;
using TConvert.Util;

namespace TConvert.Convert {
	/**<summary>A Png to Xnb Converter.</summary>*/
	public class PngConverter {
		//========== CONSTANTS ===========
		#region Constants

		private const string Texture2DType =
			"Microsoft.Xna.Framework.Content.Texture2DReader, " + 
			"Microsoft.Xna.Framework.Graphics, Version=4.0.0.0, " + 
			"Culture=neutral, PublicKeyToken=842cf8be1de50553";

		private const int HeaderSize = 3 + 1 + 1 + 1;
		private const int CompressedFileSize = 4;
		private const int TypeReaderCountSize = 1;
		private static readonly int TypeSize = 2 + Texture2DType.Length + 4;
		private const int SharedResourceCountSize = 1;
		private const int ObjectHeaderSize = 21;
		
		private static readonly int MetadataSize =
			HeaderSize + CompressedFileSize + TypeReaderCountSize +
			TypeSize + SharedResourceCountSize + ObjectHeaderSize;

		#endregion
		//========== CONVERTING ==========
		#region Converting

		/**<summary>Converts the specified input file and writes it to the output file.</summary>*/
		public static bool Convert(string inputFile, string outputFile, bool changeExtension, bool compressed, bool reach, bool premultiply) {
			if (changeExtension) {
				outputFile = Path.ChangeExtension(outputFile, ".xnb");
			}

			// Throw more helpful exceptions than what the decoder throws.
			if (!Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(inputFile))))
				throw new DirectoryNotFoundException("Could not find a part of the path '" + inputFile + "'.");
			else if (!File.Exists(inputFile))
				throw new FileNotFoundException("Could not find file '" + inputFile + "'.");

			using (SKBitmap bmp = DecodeToRgba(inputFile)) {
				// XNA LZX compression relies on the Windows-only xcompress library.
				// Uncompressed XNB files are valid and fully supported by XNA/FNA/Terraria.
				bool useCompression = compressed && XCompress.IsAvailable;
				using (FileStream stream = new FileStream(outputFile, FileMode.Create, FileAccess.Write)) {
					using (BinaryWriter writer = new BinaryWriter(stream)) {
						writer.Write(Encoding.UTF8.GetBytes("XNB"));    // format-identifier
						writer.Write(Encoding.UTF8.GetBytes("w"));      // target-platform
						writer.Write((byte)5);                          // xnb-format-version
						byte flagBits = 0;
						if (!reach) {
							flagBits |= 0x01;
						}
						if (useCompression) {
							flagBits |= 0x80;
						}
						writer.Write(flagBits); // flag-bits; 00=reach, 01=hiprofile, 80=compressed, 00=uncompressed
						if (useCompression) {
							WriteCompressedData(writer, bmp, premultiply);
						}
						else {
							writer.Write(MetadataSize + bmp.Width * bmp.Height * 4); // compressed file size
							WriteData(bmp, writer, premultiply);
						}
					}
				}
			}
			return true;
		}

		#endregion
		//=========== HELPERS ============
		#region Helpers

		/**<summary>Decodes an image file into a straight-alpha RGBA bitmap.</summary>*/
		private static SKBitmap DecodeToRgba(string inputFile) {
			using (FileStream stream = new FileStream(inputFile, FileMode.Open, FileAccess.Read)) {
				using (SKCodec codec = SKCodec.Create(stream)) {
					if (codec == null)
						throw new PngException("Failed to decode image: " + Path.GetFileName(inputFile) + ".");
					SKImageInfo info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
					SKBitmap bitmap = new SKBitmap(info);
					SKCodecResult result = codec.GetPixels(info, bitmap.GetPixels());
					if (result != SKCodecResult.Success && result != SKCodecResult.IncompleteInput) {
						bitmap.Dispose();
						throw new PngException("Failed to decode image: " + Path.GetFileName(inputFile) + " (" + result + ").");
					}
					return bitmap;
				}
			}
		}
		/**<summary>Reads the raw RGBA bytes of a straight-alpha RGBA bitmap.</summary>*/
		private static byte[] ReadRgbaBytes(SKBitmap bmp) {
			int width = bmp.Width;
			int height = bmp.Height;
			int rowBytes = width * 4;
			byte[] bytes = new byte[rowBytes * height];
			if (bmp.RowBytes == rowBytes) {
				Marshal.Copy(bmp.GetPixels(), bytes, 0, bytes.Length);
			}
			else {
				for (int y = 0; y < height; y++) {
					Marshal.Copy(
						bmp.GetPixels() + y * bmp.RowBytes,
						bytes, y * rowBytes, rowBytes
					);
				}
			}
			return bytes;
		}

		#endregion
		//=========== WRITING ============
		#region Writing

		/**<summary>Write compressed image data.</summary>*/
		private static void WriteCompressedData(BinaryWriter writer, SKBitmap png, bool premultiply) {
			using (MemoryStream stream = new MemoryStream()) {
				byte[] uncompressedData;
				using (BinaryWriter writer2 = new BinaryWriter(stream)) {
					WriteData(png, writer2, premultiply);
					uncompressedData = stream.ToArray();
				}
				byte[] compressedData = XCompress.Compress(uncompressedData);
				writer.Write(6 + 4 + 4 + compressedData.Length); // compressed file size including headers
				writer.Write(uncompressedData.Length); // uncompressed data size (excluding headers! only the data)
				writer.Write(compressedData);
			}
		}
		/**<summary>Write uncompressed image data.</summary>*/
		private static void WriteData(SKBitmap bmp, BinaryWriter writer, bool premultiply) {
			writer.Write7BitEncodedInt(1);                 // type-reader-count
			writer.Write7BitEncodedString(Texture2DType);  // type-reader-name
			writer.Write((int)0);                          // reader version number
			writer.Write7BitEncodedInt(0);                 // shared-resource-count

			// writing the image pixel data
			writer.Write((byte)1);
			writer.Write((int)0);
			writer.Write(bmp.Width);
			writer.Write(bmp.Height);
			writer.Write((int)1);
			writer.Write(bmp.Width * bmp.Height * 4);

			byte[] bytes = ReadRgbaBytes(bmp);
			if (premultiply) {
				for (int i = 0; i < bytes.Length; i += 4) {
					int a = bytes[i + 3];
					if (a == 255)
						continue;
					if (a != 0) {
						// Premultiply alpha (input is already R, G, B, A).
						bytes[i] = (byte)(bytes[i] * a / 255);
						bytes[i + 1] = (byte)(bytes[i + 1] * a / 255);
						bytes[i + 2] = (byte)(bytes[i + 2] * a / 255);
					}
					else {
						bytes[i] = 0;
						bytes[i + 1] = 0;
						bytes[i + 2] = 0;
					}
				}
			}
			writer.Write(bytes);
		}

		#endregion
	}
}
