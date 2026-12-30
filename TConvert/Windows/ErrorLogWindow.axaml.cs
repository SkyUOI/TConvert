using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TConvert.Windows {
	/**<summary>The log window for showing errors that occurred during file processing.</summary>*/
	public partial class ErrorLogWindow : Window {
		//=========== MEMBERS ============
		#region Members

		/**<summary>The number of lines written so far.</summary>*/
		int lines;

		#endregion
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Constructs an empty error log window for the XAML loader.</summary>*/
		public ErrorLogWindow() : this(new LogError[0]) { }
		/**<summary>Constructs and sets up the error log window.</summary>*/
		private ErrorLogWindow(LogError[] errors) {
			InitializeComponent();

			lines = 0;
			var sb = new System.Text.StringBuilder();
			foreach (LogError log in errors) {
				if (lines >= 300) {
					sb.AppendLine("Issues continued in log file...");
					break;
				}
				AddErrorLine(sb, log);
			}
			textBlockMessage.Text = sb.ToString();
		}

		#endregion
		//=========== HELPERS ============
		#region Helpers

		/**<summary>Adds an error to the log text.</summary>*/
		private void AddErrorLine(System.Text.StringBuilder sb, LogError log) {
			sb.AppendLine((log.IsWarning ? "Warning: " : "Error: ") + log.Message);
			lines++;
			if (!string.IsNullOrEmpty(log.Reason)) {
				sb.AppendLine("    Reason: " + log.Reason);
				lines++;
			}
		}

		#endregion
		//============ EVENTS ============
		#region Events

		private void OnOpenLogFile(object sender, RoutedEventArgs e) {
			try {
				Process.Start(new ProcessStartInfo { FileName = ErrorLogger.LogPath, UseShellExecute = true });
			}
			catch { }
		}
		private void OnClose(object sender, RoutedEventArgs e) {
			Close();
		}

		#endregion
		//=========== SHOWING ============
		#region Showing

		public static async Task ShowAsync(Window owner, LogError[] errors) {
			ErrorLogWindow window = new ErrorLogWindow(errors);
			Window validOwner = (owner != null && owner.IsVisible) ? owner : null;
			if (validOwner == null)
				window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
			await TriggerMessageBox.ShowDialogAsync(window, validOwner);
		}

		#endregion
	}
}
