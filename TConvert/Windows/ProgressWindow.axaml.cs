using System;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace TConvert.Windows {
	/**<summary>The TConvert progress window.</summary>*/
	public partial class ProgressWindow : Window {
		//=========== MEMBERS ============
		#region Members

		/**<summary>The thread being run.</summary>*/
		private Thread thread;
		/**<summary>The start time of the operation.</summary>*/
		private DateTime startTime;
		/**<summary>The timer to update the time taken.</summary>*/
		private DispatcherTimer timer;
		/**<summary>The action to call when canceled.</summary>*/
		private Action cancel;

		#endregion
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Constructs the progress window.</summary>*/
		public ProgressWindow() : this(new Thread(() => { }), null) { }
		public ProgressWindow(Thread thread, Action cancel) {
			InitializeComponent();

			this.thread = thread;
			this.cancel = cancel;
			this.timer = new DispatcherTimer();
			this.timer.Interval = TimeSpan.FromMilliseconds(200);
			this.timer.Tick += TimerEllapsed;
		}

		#endregion
		//=========== PROGRESS ===========
		#region Progress

		/**<summary>Updates the progress on the window.</summary>*/
		public void Update(string status, double progress) {
			labelStatus.Content = status;
			progressBar.Value = progress;
		}
		/**<summary>Tells the window the progress is finished.</summary>*/
		public void Finish(string status, bool error) {
			timer.Stop();
			labelStatus.Content = status;
			progressBar.Value = 1.0;
			labelTime.Content = "Total Time: " + (DateTime.Now - startTime).ToString(@"m\:ss");
			buttonFinish.IsEnabled = true;
			buttonCancel.IsVisible = false;
			buttonFinish.Margin = new Thickness(0, 0, 10, 10);
			buttonFinish.Focus();
		}

		#endregion
		//============ EVENTS ============
		#region Events

		private void TimerEllapsed(object sender, EventArgs e) {
			labelTime.Content = "Time: " + (DateTime.Now - startTime).ToString(@"m\:ss");
		}
		private void OnWindowLoaded(object sender, EventArgs e) {
			startTime = DateTime.Now;
			timer.Start();
			thread.Start();
		}
		private void OnClosing(object sender, WindowClosingEventArgs e) {
			timer.Stop();
			if (thread.IsAlive) {
				Processing.CancelRequested = true;
			}
		}
		private void OnCancel(object sender, RoutedEventArgs e) {
			Processing.CancelRequested = true;
			timer.Stop();
			Close();
			if (cancel != null)
				cancel();
		}
		private void OnFinish(object sender, RoutedEventArgs e) {
			Close();
		}

		#endregion
	}
}
