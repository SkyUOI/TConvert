using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace TConvert.Util {
	/**<summary>Extract embedded resources.</summary>*/
	public static class EmbeddedResources {
		//========== EXTRACTING ==========
		#region Extracting

		/**<summary>Extract an embedded resource from byte array.</summary>*/
		public static void Extract(string resourcePath, byte[] resourceBytes) {
			string dirName = Path.GetDirectoryName(resourcePath);
			if (!string.IsNullOrEmpty(dirName) && !Directory.Exists(dirName)) {
				Directory.CreateDirectory(dirName);
			}

			bool rewrite = true;
			if (File.Exists(resourcePath)) {
				byte[] existing = File.ReadAllBytes(resourcePath);
				if (resourceBytes.SequenceEqual(existing)) {
					rewrite = false;
				}
			}
			if (rewrite) {
				File.WriteAllBytes(resourcePath, resourceBytes);
			}
		}
		/**<summary>Extract an embedded resource from stream.</summary>*/
		public static void Extract(string resourcePath, Stream resourceStream) {
			using (MemoryStream memory = new MemoryStream()) {
				resourceStream.CopyTo(memory);
				Extract(resourcePath, memory.ToArray());
			}
		}
		/**<summary>Extract an embedded resource from name.</summary>*/
		public static void Extract(string resourcePath, string resourceName) {
			using (Stream resourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)) {
				if (resourceStream == null)
					throw new FileNotFoundException("Embedded resource not found: " + resourceName);
				Extract(resourcePath, resourceStream);
			}
		}

		#endregion
		//=========== LOADING ============
		#region Loading

		/**<summary>Load a native library.</summary>*/
		public static void LoadDll(string dllPath) {
			try {
				NativeLibrary.Load(dllPath);
			}
			catch (Exception e) {
				throw new DllNotFoundException("Unable to load library: " + dllPath, e);
			}
		}

		#endregion
	}
}
