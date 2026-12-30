using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace TConvert.Windows {
	/**<summary>Shows an error that occured in the program.</summary>*/
	public partial class ErrorMessageBox : Window {
		//=========== MEMBERS ============
		#region Members

		/**<summary>The exception that was raised.</summary>*/
		private Exception exception = null;
		/**<summary>The non-exception object that was raised.</summary>*/
		private object exceptionObject = null;
		/**<summary>True if viewing the full exception.</summary>*/
		private bool viewingFull = false;
		/**<summary>True if the user chose to exit.</summary>*/
		private bool exitSelected = false;
		/**<summary>The timer for changing the copy button back to its original text.</summary>*/
		private DispatcherTimer copyTimer = new DispatcherTimer();
		/**<summary>The text of the copy to clipboard button.</summary>*/
		private readonly string copyText;

		#endregion
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Constructs an empty error message box for the XAML loader.</summary>*/
		public ErrorMessageBox() : this(new Exception("No exception."), false) { }
		/**<summary>Constructs the error message box with an exception.</summary>*/
		public ErrorMessageBox(Exception exception, bool alwaysContinue) {
			InitializeComponent();

			this.textBlockMessage.Text = "Exception:\n" + exception.Message;
			this.exception = exception;
			this.copyTimer.Interval = TimeSpan.FromSeconds(1);
			this.copyTimer.Tick += OnCopyTimer;
			this.copyText = buttonCopy.Content as string;
			if (alwaysContinue) {
				this.buttonExit.IsVisible = false;
			}
		}
		/**<summary>Constructs the error message box with an exception object.</summary>*/
		public ErrorMessageBox(object exceptionObject, bool alwaysContinue) {
			InitializeComponent();

			this.textBlockMessage.Text = "Exception:\n" + (exceptionObject is Exception ? (exceptionObject as Exception).Message : exceptionObject.ToString());
			this.exception = (exceptionObject is Exception ? exceptionObject as Exception : null);
			this.exceptionObject = (exceptionObject is Exception ? null : exceptionObject);
			this.copyTimer.Interval = TimeSpan.FromSeconds(1);
			this.copyTimer.Tick += OnCopyTimer;
			this.copyText = buttonCopy.Content as string;
			if (!(exceptionObject is Exception)) {
				this.buttonException.IsEnabled = false;
			}
			if (alwaysContinue) {
				this.buttonExit.IsVisible = false;
			}
		}

		#endregion
		//============ EVENTS ============
		#region Events

		protected override void OnClosed(EventArgs e) {
			base.OnClosed(e);
			copyTimer.Stop();
		}
		private void OnExit(object sender, RoutedEventArgs e) {
			exitSelected = true;
			Close();
		}
		private void OnContinue(object sender, RoutedEventArgs e) {
			Close();
		}
		private void OnCopyTimer(object sender, EventArgs e) {
			copyTimer.Stop();
			buttonCopy.Content = copyText;
		}
		private async void OnCopyToClipboard(object sender, RoutedEventArgs e) {
			string text = exception != null ? exception.ToString() : exceptionObject.ToString();
			try {
				var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
				if (clipboard != null)
					await clipboard.SetTextAsync(text);
			}
			catch { }
			buttonCopy.Content = "Exception Copied!";
			copyTimer.Stop();
			copyTimer.Start();
		}
		private void OnSeeFullException(object sender, RoutedEventArgs e) {
			viewingFull = !viewingFull;
			if (!viewingFull) {
				buttonException.Content = "See Full Exception";
				textBlockMessage.Text = "Exception:\n" + exception.Message;
				clientArea.Height = 230;
			}
			else {
				buttonException.Content = "Hide Full Exception";
				textBlockMessage.Text = "Exception:\n" + exception.ToString();
				clientArea.Height = 480;
			}
			scrollViewer.Offset = new Vector(0, 0);
		}
		private void OnRequestNavigate(object sender, RoutedEventArgs e) {
			try {
				Process.Start(new ProcessStartInfo {
					FileName = "https://github.com/trigger-death/TConvert",
					UseShellExecute = true,
				});
			}
			catch { }
		}

		#endregion
		//=========== SHOWING ============
		#region Showing

		/**<summary>Shows an error message box with an exception.</summary>*/
		public static async Task<bool> ShowAsync(Exception exception, bool alwaysContinue = false) {
			ErrorMessageBox messageBox = new ErrorMessageBox(exception, alwaysContinue);
			await TriggerMessageBox.ShowDialogAsync(messageBox, null);
			return messageBox.exitSelected;
		}
		/**<summary>Shows an error message box with an exception object.</summary>*/
		public static async Task<bool> ShowAsync(object exceptionObject, bool alwaysContinue = false) {
			ErrorMessageBox messageBox = new ErrorMessageBox(exceptionObject, alwaysContinue);
			await TriggerMessageBox.ShowDialogAsync(messageBox, null);
			return messageBox.exitSelected;
		}

		#endregion
	}
}
