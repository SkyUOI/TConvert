using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TConvert.Windows {
	/**<summary>A window to display credits for the program.</summary>*/
	public partial class CreditsWindow : Window {
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Constructs the credits window.</summary>*/
		public CreditsWindow() {
			InitializeComponent();
		}

		#endregion
		//============ EVENTS ============
		#region Events

		private void OnLinkClick(object sender, RoutedEventArgs e) {
			if (sender is Button button && button.Tag is string url) {
				try {
					Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
				}
				catch { }
			}
		}
		private void OnClose(object sender, RoutedEventArgs e) {
			Close();
		}

		#endregion
		//=========== SHOWING ============
		#region Showing

		/**<summary>Shows the credits window.</summary>*/
		public static async Task ShowAsync(Window owner) {
			CreditsWindow window = new CreditsWindow();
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
