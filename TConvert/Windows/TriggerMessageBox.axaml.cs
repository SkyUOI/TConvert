using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using TConvert.Util;

namespace TConvert.Windows {
	/**<summary>The different types of icons available for message boxes.</summary>*/
	public enum MessageIcon {
		/**<summary>A blue (i) icon.</summary>*/
		Info,
		/**<summary>A blue (?) icon.</summary>*/
		Question,
		/**<summary>A yellow /!\ icon.</summary>*/
		Warning,
		/**<summary>A red (!) icon.</summary>*/
		Error
	}
	/**<summary>The buttons shown in a trigger message box.</summary>*/
	public enum MessageBoxButton {
		OK,
		OKCancel,
		YesNo,
		YesNoCancel
	}
	/**<summary>The result returned by a trigger message box.</summary>*/
	public enum MessageBoxResult {
		None,
		OK,
		Cancel,
		Yes,
		No
	}

	/**<summary>A custom message box that doesn't look like shite.</summary>*/
	public partial class TriggerMessageBox : Window {
		//=========== MEMBERS ============
		#region Members

		/**<summary>The result of from pressing one of the message box buttons.</summary>*/
		private MessageBoxResult result;
		/**<summary>The minimum width of the message box.</summary>*/
		private int minWidth;
		/**<summary>The message box buttons setup.</summary>*/
		private MessageBoxButton buttons;
		/**<summary>The icon of the message.</summary>*/
		private MessageIcon icon;

		#endregion
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Constructs an empty message box for the XAML loader.</summary>*/
		public TriggerMessageBox() : this(MessageIcon.Info, "", "", MessageBoxButton.OK) { }
		/**<summary>Constructs and sets up the message box.</summary>*/
		private TriggerMessageBox(MessageIcon icon, string title, string message, MessageBoxButton buttons, string buttonName1 = null, string buttonName2 = null, string buttonName3 = null) {
			InitializeComponent();
			this.buttons = buttons;
			this.icon = icon;
			this.minWidth = 280;

			#region Load Message Icons
			string iconUri;
			switch (icon) {
			case MessageIcon.Info: iconUri = "avares://TConvert/Resources/Icons/InfoIcon.png"; break;
			case MessageIcon.Question: iconUri = "avares://TConvert/Resources/Icons/QuestionIcon.png"; break;
			case MessageIcon.Warning: iconUri = "avares://TConvert/Resources/Icons/WarningIcon.png"; break;
			default: iconUri = "avares://TConvert/Resources/Icons/ErrorIcon.png"; break;
			}
			try {
				this.Icon = new WindowIcon(AssetLoader.Open(new Uri(iconUri)));
			}
			catch { }
			#endregion

			// Setup the buttons
			switch (buttons) {
			case MessageBoxButton.OK:
				button1.Content = "OK";
				button1.Tag = MessageBoxResult.OK;
				button2.IsVisible = false;
				button3.IsVisible = false;
				minWidth -= 85 * 2;
				result = MessageBoxResult.OK;
				if (buttonName1 != null)
					button1.Content = buttonName1;
				break;
			case MessageBoxButton.OKCancel:
				button1.Content = "OK";
				button1.Tag = MessageBoxResult.OK;
				button2.Content = "Cancel";
				button2.Tag = MessageBoxResult.Cancel;
				button3.IsVisible = false;
				minWidth -= 85;
				result = MessageBoxResult.Cancel;
				if (buttonName1 != null)
					button1.Content = buttonName1;
				if (buttonName2 != null)
					button2.Content = buttonName2;
				break;
			case MessageBoxButton.YesNo:
				button1.Content = "Yes";
				button1.Tag = MessageBoxResult.Yes;
				button2.Content = "No";
				button2.Tag = MessageBoxResult.No;
				button3.IsVisible = false;
				minWidth -= 85;
				result = MessageBoxResult.No;
				if (buttonName1 != null)
					button1.Content = buttonName1;
				if (buttonName2 != null)
					button2.Content = buttonName2;
				break;
			case MessageBoxButton.YesNoCancel:
				button1.Content = "Yes";
				button1.Tag = MessageBoxResult.Yes;
				button2.Content = "No";
				button2.Tag = MessageBoxResult.No;
				button3.Content = "Cancel";
				button3.Tag = MessageBoxResult.Cancel;
				result = MessageBoxResult.Cancel;
				if (buttonName1 != null)
					button1.Content = buttonName1;
				if (buttonName2 != null)
					button2.Content = buttonName2;
				if (buttonName3 != null)
					button3.Content = buttonName3;
				break;
			}

			this.Title = title;
			this.textBlockMessage.Text = message;
		}

		#endregion
		//=========== HELPERS ============
		#region Helpers

		/**<summary>Gets the number of message box buttons.</summary>*/
		private int ButtonCount {
			get {
				switch (buttons) {
				case MessageBoxButton.OK:
					return 1;
				case MessageBoxButton.OKCancel:
				case MessageBoxButton.YesNo:
					return 2;
				case MessageBoxButton.YesNoCancel:
					return 3;
				}
				return 3;
			}
		}
		/**<summary>Gets the button at the specified index.</summary>*/
		private Button GetButtonAt(int index) {
			switch (index) {
			case 0: return button1;
			case 1: return button2;
			case 2: return button3;
			}
			return null;
		}
		/**<summary>Gets the index of the button.</summary>*/
		private int IndexOfButton(Button button) {
			if (button == button1)
				return 0;
			else if (button == button2)
				return 1;
			else if (button == button3)
				return 2;
			return -1;
		}

		#endregion
		//============ EVENTS ============
		#region Events

		private void OnWindowLoaded(object sender, EventArgs e) {
			clientArea.Width = Math.Max(minWidth, Math.Max(textBlockMessage.Bounds.Width + 60, stackPanelButtons.Bounds.Width + 40));
			double extra = textBlockMessage.Bounds.Height - 16;
			if (extra > 0)
				clientArea.Height += extra;

			#region Load Message Sounds
			PlatformSound.PlayForIcon(icon);
			#endregion

			button1.Focus();
		}
		private void OnButtonClicked(object sender, RoutedEventArgs e) {
			result = (MessageBoxResult)((Button)sender).Tag;
			Close();
		}
		private void OnPreviewKeyDown(object sender, KeyEventArgs e) {
			switch (e.Key) {
			case Key.Left:
			case Key.Right: {
					Button button = FocusManager?.GetFocusedElement() as Button;
					int index = button != null ? IndexOfButton(button) : -1;
					if (e.Key == Key.Right) {
						if (index >= 0 && index < ButtonCount - 1)
							GetButtonAt(index + 1).Focus();
					}
					else {
						if (index > 0)
							GetButtonAt(index - 1).Focus();
					}
					e.Handled = true;
					break;
				}
			case Key.Escape:
				if (buttons == MessageBoxButton.OKCancel) {
					result = MessageBoxResult.Cancel;
					Close();
				}
				else if (buttons == MessageBoxButton.YesNo || buttons == MessageBoxButton.YesNoCancel) {
					result = MessageBoxResult.No;
					Close();
				}
				e.Handled = true;
				break;
			}
		}

		#endregion
		//=========== SHOWING ============
		#region Showing

		/**<summary>Shows the message box.</summary>*/
		public static Task<MessageBoxResult> ShowAsync(Window window, MessageIcon icon, string message) {
			return ShowAsync(window, icon, message, "", MessageBoxButton.OK);
		}
		/**<summary>Shows the message box.</summary>*/
		public static Task<MessageBoxResult> ShowAsync(Window window, MessageIcon icon, string message, string title) {
			return ShowAsync(window, icon, message, title, MessageBoxButton.OK);
		}
		/**<summary>Shows the message box.</summary>*/
		public static Task<MessageBoxResult> ShowAsync(Window window, MessageIcon icon, string message, MessageBoxButton buttons) {
			return ShowAsync(window, icon, message, "", buttons);
		}
		/**<summary>Shows the message box.</summary>*/
		public static async Task<MessageBoxResult> ShowAsync(Window window, MessageIcon icon, string message, string title, MessageBoxButton buttons, string buttonName1 = null, string buttonName2 = null, string buttonName3 = null) {
			TriggerMessageBox messageBox = new TriggerMessageBox(icon, title, message, buttons, buttonName1, buttonName2, buttonName3);
			Window owner = (window != null && window.IsVisible) ? window : null;
			if (owner != null)
				messageBox.Owner = owner;
			else
				messageBox.WindowStartupLocation = WindowStartupLocation.CenterScreen;
			await ShowDialogAsync(messageBox, owner);
			return messageBox.result;
		}
		/**<summary>Shows a window modally even when no owner window is available.</summary>*/
		internal static async Task ShowDialogAsync(Window dialog, Window owner) {
			if (owner != null && owner.IsVisible) {
				await dialog.ShowDialog(owner);
			}
			else {
				TaskCompletionSource<bool> closed = new TaskCompletionSource<bool>();
				dialog.Closed += (s, e) => closed.TrySetResult(true);
				dialog.Show();
				await closed.Task;
			}
		}

		#endregion
	}
}
