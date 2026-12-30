using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using TConvert.Windows;

namespace TConvert {
	/**<summary>The application class.</summary>*/
	public partial class App : Application {
		//=========== MEMBERS ============
		#region Members

		/**<summary>The last exception. Used to prevent multiple error windows for the same error.</summary>*/
		private static object lastException = null;

		#endregion
		//========= CONSTRUCTORS =========
		#region Constructors

		public override void Initialize() {
			AvaloniaXamlLoader.Load(this);
		}

		#endregion
		//============ EVENTS ============
		#region Events

		public override void OnFrameworkInitializationCompleted() {
			// Catch exceptions not in a UI thread
			AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
			TaskScheduler.UnobservedTaskException += OnTaskSchedulerUnobservedTaskException;
			Dispatcher.UIThread.UnhandledException += OnDispatcherUnhandledException;

			if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
				if (CommandLine.HasPendingGuiWork) {
					// Started from the command line with a GUI progress window.
					CommandLine.ProcessFiles();
				}
				else {
					desktop.MainWindow = new MainWindow();
				}
			}
			base.OnFrameworkInitializationCompleted();
		}
		private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) {
			if (e.Exception != lastException) {
				lastException = e.Exception;
				e.Handled = true;
				Exception exception = e.Exception;
				Dispatcher.UIThread.Post(async () => {
					if (await ErrorMessageBox.ShowAsync(exception))
						Environment.Exit(0);
				});
			}
			else {
				e.Handled = true;
			}
		}
		private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e) {
			if (e.ExceptionObject != lastException) {
				lastException = e.ExceptionObject;
				Dispatcher.UIThread.Post(async () => {
					if (await ErrorMessageBox.ShowAsync(e.ExceptionObject))
						Environment.Exit(0);
				});
			}
		}
		private void OnTaskSchedulerUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e) {
			if (e.Exception != lastException) {
				lastException = e.Exception;
				Dispatcher.UIThread.Post(async () => {
					if (await ErrorMessageBox.ShowAsync(e.Exception))
						Environment.Exit(0);
				});
			}
		}

		#endregion
	}
}
