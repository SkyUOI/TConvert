/*******************************************************************************
 * Copyright (C) 2014-2015 Anton Gustafsson
 *
 *
 * Permission is hereby granted, free of charge, to any person obtaining a copy
 * of this software and associated documentation files (the "Software"), to deal
 * in the Software without restriction, including without limitation the rights
 * to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
 * copies of the Software, and to permit persons to whom the Software is
 * furnished to do so, subject to the following conditions:
 *
 * The above copyright notice and this permission notice shall be included in
 * all copies or substantial portions of the Software.
 *
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
 * IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
 * FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
 * AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
 * LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
 * OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
 * SOFTWARE.
 ******************************************************************************/
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using TConvert.Properties;
using TConvert.Util;

namespace TConvert.Extract {
	public static class FFmpeg {
		//========== CONSTANTS ===========
		#region Constants

		/**<summary>The path of the temporary Windows executable.</summary>*/
		private static readonly string TempFFmpeg = Path.Combine(Path.GetTempPath(), "TriggersToolsGames", "ffmpeg.exe");
		/**<summary>The resolved ffmpeg executable path.</summary>*/
		private static readonly string FFmpegPath;

		#endregion
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Resolves or extracts FFmpeg.</summary>*/
		static FFmpeg() {
			if (OperatingSystem.IsWindows()) {
				EmbeddedResources.Extract(TempFFmpeg, Resources.ffmpeg);
				FFmpegPath = TempFFmpeg;
			}
			else {
				FFmpegPath = FindSystemFFmpeg();
			}
		}

		/**<summary>Gets whether an FFmpeg executable is available.</summary>*/
		public static bool IsAvailable => FFmpegPath != null;

		private static string FindSystemFFmpeg() {
			string env = Environment.GetEnvironmentVariable("TCONVERT_FFMPEG");
			if (!string.IsNullOrEmpty(env) && File.Exists(env))
				return env;

			string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
			foreach (string dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)) {
				foreach (string name in new[] { "ffmpeg", "ffmpeg.exe", "avconv" }) {
					try {
						string candidate = Path.Combine(dir.Trim('"'), name);
						if (File.Exists(candidate))
							return candidate;
					}
					catch { }
				}
			}
			return null;
		}

		#endregion
		//========== CONVERTING ==========
		#region Converting

		/**<summary>Converts the specified input file to wave format.</summary>*/
		public static bool Convert(string input, string output) {
			if (string.IsNullOrEmpty(FFmpegPath) || !File.Exists(FFmpegPath))
				throw new FileNotFoundException("FFmpeg was not found. Install ffmpeg (or set TCONVERT_FFMPEG) and try again.");

			ProcessStartInfo start = new ProcessStartInfo();
			start.FileName = FFmpegPath;
			start.ArgumentList.Add("-i");
			start.ArgumentList.Add(Path.GetFullPath(input));
			start.ArgumentList.Add("-acodec");
			start.ArgumentList.Add("pcm_s16le");
			start.ArgumentList.Add("-nostdin");
			start.ArgumentList.Add("-ab");
			start.ArgumentList.Add("128k");
			start.ArgumentList.Add("-map_metadata");
			start.ArgumentList.Add("-1");
			start.ArgumentList.Add("-y");
			start.ArgumentList.Add(Path.GetFullPath(output));
			start.UseShellExecute = false;
			start.RedirectStandardOutput = true;
			start.RedirectStandardError = true;
			start.CreateNoWindow = true;

			using (Process process = Process.Start(start)) {
				if (process == null)
					return false;
				process.BeginOutputReadLine();
				process.BeginErrorReadLine();
				process.WaitForExit();
				return process.ExitCode == 0;
			}
		}

		#endregion
	}
}
