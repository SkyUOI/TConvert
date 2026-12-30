using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TConvert.Windows {
	/**<summary>The window showing information about the program.</summary>*/
	public partial class AboutWindow : Window {
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Constructs the about window.</summary>*/
		public AboutWindow() {
			InitializeComponent();

			Assembly assembly = Assembly.GetExecutingAssembly();
			this.labelVersion.Content = assembly.GetName().Version.ToString() + " Release";
			DateTime buildDate;
			try {
				buildDate = File.GetLastWriteTime(assembly.Location);
			}
			catch {
				buildDate = DateTime.Now;
			}
			this.labelBuildDate.Content = buildDate.ToShortDateString() + " (" + buildDate.ToShortTimeString() + ")";
		}

		#endregion
		//============ EVENTS ============
		#region Events

		private void OnClose(object sender, RoutedEventArgs e) {
			Close();
		}

		#endregion
		//=========== SHOWING ============
		#region Showing

		/**<summary>Shows the window.</summary>*/
		public static async Task ShowAsync(Window owner) {
			AboutWindow window = new AboutWindow();
			Window validOwner = (owner != null && owner.IsVisible) ? owner : null;
			if (validOwner != null)
				window.Owner = validOwner;
			else
				window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
			await TriggerMessageBox.ShowDialogAsync(window, validOwner);
		}

		#endregion
	}
}
