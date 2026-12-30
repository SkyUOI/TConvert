using System;
using Avalonia;

namespace TConvert {
	/**<summary>The entry point of the program.</summary>*/
	public static class Program {
		[STAThread]
		public static int Main(string[] args) {
			if (args.Length > 0) {
				int exitCode = CommandLine.Run(args);
				if (CommandLine.HasPendingGuiWork) {
					BuildAvaloniaApp().StartWithClassicDesktopLifetime(Array.Empty<string>());
				}
				return exitCode;
			}
			BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
			return 0;
		}

		/**<summary>Builds the Avalonia application.</summary>*/
		public static AppBuilder BuildAvaloniaApp() {
			return AppBuilder.Configure<App>()
				.UsePlatformDetect()
				.WithInterFont()
				.LogToTrace();
		}
	}
}
