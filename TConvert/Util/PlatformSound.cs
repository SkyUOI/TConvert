using System;
using System.Runtime.InteropServices;
using TConvert.Windows;

namespace TConvert.Util {
	/**<summary>Plays system notification sounds on platforms that support them.</summary>*/
	internal static class PlatformSound {
		[DllImport("user32.dll")]
		private static extern bool MessageBeep(uint uType);

		public static void PlayForIcon(MessageIcon icon) {
			uint type;
			switch (icon) {
			case MessageIcon.Info:
			case MessageIcon.Question:
				type = 0x00000040; // MB_ICONASTERISK
				break;
			case MessageIcon.Warning:
				type = 0x00000030; // MB_ICONEXCLAMATION
				break;
			default:
				type = 0x00000010; // MB_ICONHAND
				break;
			}
			Play(type);
		}
		public static void PlayCompletion(bool error) {
			Play(error ? 0x00000030u : 0x00000040u);
		}
		public static void Play(uint type) {
			if (!OperatingSystem.IsWindows())
				return;
			try {
				MessageBeep(type);
			}
			catch { }
		}
	}
}
