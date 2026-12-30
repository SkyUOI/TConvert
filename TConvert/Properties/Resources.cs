using System;
using System.IO;
using System.Reflection;

namespace TConvert.Properties {
	/**<summary>Provides access to embedded binary resources.</summary>*/
	internal static class Resources {
		private static readonly Lazy<byte[]> ffmpegData = new Lazy<byte[]>(() => Load("TConvert.Resources.ffmpeg.exe"));
		private static readonly Lazy<byte[]> xcompress32Data = new Lazy<byte[]>(() => Load("TConvert.Resources.xcompress32.dll"));

		/**<summary>The embedded Windows ffmpeg executable.</summary>*/
		internal static byte[] ffmpeg => ffmpegData.Value;
		/**<summary>The embedded Windows xcompress library.</summary>*/
		internal static byte[] xcompress32 => xcompress32Data.Value;

		private static byte[] Load(string resourceName) {
			Assembly assembly = typeof(Resources).Assembly;
			using (Stream stream = assembly.GetManifestResourceStream(resourceName)) {
				if (stream == null)
					throw new InvalidOperationException("Missing embedded resource: " + resourceName);
				using (MemoryStream memory = new MemoryStream()) {
					stream.CopyTo(memory);
					return memory.ToArray();
				}
			}
		}
	}
}
