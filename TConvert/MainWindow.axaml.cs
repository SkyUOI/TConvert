using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using TConvert.Convert;
using TConvert.Extract;
using TConvert.Util;
using TConvert.Windows;
using Path = System.IO.Path;

#pragma warning disable CS0618 // Avalonia drag data API

namespace TConvert {
	/**<summary>The main TConvert window.</summary>*/
	public partial class MainWindow : Window {
		//=========== MEMBERS ============
		#region Members

		/**<summary>True if the window has been loaded.</summary>*/
		bool loaded;
		/**<summary>The last path visited with a folder browser.</summary>*/
		string lastFolderPath;
		/**<summary>The last path visited with a file browser.</summary>*/
		string lastFilePath;

		#endregion
		//========= CONSTRUCTORS =========
		#region Constructors

		/**<summary>Constructs the main window.</summary>*/
		public MainWindow() {
			loaded = false;
			InitializeComponent();
			lastFolderPath = "";
			lastFilePath = "";

			labelDrop.IsVisible = false;

			LoadConfig();
		}

		#endregion
		//============ CONFIG ============
		#region Config

		/**<summary>Loads the config and updates controls.</summary>*/
		private void LoadConfig() {
			loaded = false;

			Config.Load();

			textBoxTerrariaContent.Text = Config.TerrariaContentDirectory;

			comboBoxExtractMode.SelectedIndex = (int)Config.Extract.Mode;
			textBoxExtractInput.Text = Config.Extract.CurrentInput;
			textBoxExtractOutput.Text = Config.Extract.CurrentOutput;
			checkBoxExtractImages.IsChecked = Config.Extract.AllowImages;
			checkBoxExtractSounds.IsChecked = Config.Extract.AllowSounds;
			checkBoxExtractFonts.IsChecked = Config.Extract.AllowFonts;
			checkBoxExtractWaveBank.IsChecked = Config.Extract.AllowWaveBank;
			checkBoxExtractUseInput.IsChecked = Config.Extract.UseInput;
			textBoxExtractOutput.IsEnabled = !Config.Extract.UseInput;
			buttonExtractOutput.IsEnabled = !Config.Extract.UseInput;
			buttonExtractUseTerraria.IsEnabled = !Config.Extract.UseInput && Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractImages.IsEnabled = Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractSounds.IsEnabled = Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractFonts.IsEnabled = Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractWaveBank.IsEnabled = Config.Extract.Mode == InputModes.Folder;
			switch (Config.Extract.Mode) {
			case InputModes.Folder:
				labelExtractInput.Content = "Input Folder";
				labelExtractOutput.Content = "Output Folder";
				break;
			case InputModes.File:
				labelExtractInput.Content = "Input File";
				labelExtractOutput.Content = "Output File";
				break;
			}

			comboBoxConvertMode.SelectedIndex = (int)Config.Convert.Mode;
			textBoxConvertInput.Text = Config.Convert.CurrentInput;
			textBoxConvertOutput.Text = Config.Convert.CurrentOutput;
			checkBoxConvertImages.IsChecked = Config.Convert.AllowImages;
			checkBoxConvertSounds.IsChecked = Config.Convert.AllowSounds;
			checkBoxConvertUseInput.IsChecked = Config.Convert.UseInput;
			textBoxConvertOutput.IsEnabled = !Config.Convert.UseInput;
			buttonConvertOutput.IsEnabled = !Config.Convert.UseInput;
			buttonConvertUseTerraria.IsEnabled = !Config.Convert.UseInput && Config.Convert.Mode == InputModes.Folder;
			checkBoxConvertImages.IsEnabled = Config.Convert.Mode == InputModes.Folder;
			checkBoxConvertSounds.IsEnabled = Config.Convert.Mode == InputModes.Folder;
			switch (Config.Convert.Mode) {
			case InputModes.Folder:
				labelConvertInput.Content = "Input Folder";
				labelConvertOutput.Content = "Output Folder";
				break;
			case InputModes.File:
				labelConvertInput.Content = "Input File";
				labelConvertOutput.Content = "Output File";
				break;
			}

			textBoxContent.Text = Config.Backup.FolderContent;
			textBoxBackup.Text = Config.Backup.FolderBackup;

			textBoxScript.Text = Config.Script.File;

			tabControl.SelectedIndex = (int)Config.CurrentTab;

			menuItemCompressImages.IsEnabled = XCompress.IsAvailable;
			menuItemCompressImages.IsChecked = Config.CompressImages;
			menuItemPremultiply.IsChecked = Config.PremultiplyAlpha;
			menuItemCompletionSound.IsChecked = Config.CompletionSound;
			menuItemAutoCloseProgress.IsChecked = Config.AutoCloseProgress;
			menuItemAutoCloseDropProgress.IsChecked = Config.AutoCloseDropProgress;
			menuItemAutoCloseCmdProgress.IsChecked = Config.AutoCloseCmdProgress;
			loaded = true;
		}

		#endregion
		//============ EVENTS ============
		#region Events
		//--------------------------------
		#region General

		private void OnWindowLoaded(object sender, EventArgs e) {
			loaded = true;
		}
		private void OnWindowClosing(object sender, WindowClosingEventArgs e) {
			try {
				Config.Save();
			}
			catch { }
		}
		private void OnPreviewMouseDown(object sender, PointerPressedEventArgs e) {
			// Make text boxes lose focus on click away
			TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
		}
		private void OnTabChanged(object sender, SelectionChangedEventArgs e) {
			if (!loaded)
				return;
			Config.CurrentTab = (Tabs)tabControl.SelectedIndex;
		}
		private async void OnBrowseTerraria(object sender, RoutedEventArgs e) {
			string path = await PickFolderAsync("Choose Terraria Content folder", Config.TerrariaContentDirectory);
			if (path != null) {
				Config.TerrariaContentDirectory = path;
				textBoxTerrariaContent.Text = path;
			}
		}
		private void OnTerrariaContentChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.TerrariaContentDirectory = textBoxTerrariaContent.Text ?? "";
		}

		#endregion
		//--------------------------------
		#region Extracting

		private async void OnExtract(object sender, RoutedEventArgs e) {
			string input = Config.Extract.CurrentInput;
			string output = (Config.Extract.UseInput ? Config.Extract.CurrentInput : Config.Extract.CurrentOutput);
			bool allowImages = Config.Extract.AllowImages;
			bool allowSounds = Config.Extract.AllowSounds;
			bool allowFonts = Config.Extract.AllowFonts;
			bool allowWaveBank = Config.Extract.AllowWaveBank;

			Thread thread;
			if (Config.Extract.Mode == InputModes.Folder) {
				if (!Helpers.DirectoryExistsSafe(input)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the input folder.", "Invalid Path");
					return;
				}
				if (!Helpers.IsPathValid(output)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Output folder path is invalid.", "Invalid Path");
					return;
				}
				input = Helpers.FixPathSafe(input);
				output = Helpers.FixPathSafe(output);
				thread = new Thread(() => {
					Processing.ExtractAll(input, output, allowImages, allowSounds, allowFonts, allowWaveBank);
				});
			}
			else {
				if (!Helpers.FileExistsSafe(input)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the input file.", "Invalid Path");
					return;
				}
				if (!Helpers.IsPathValid(output)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Output file path is invalid.", "Invalid Path");
					return;
				}
				input = Helpers.FixPathSafe(input);
				output = Helpers.FixPathSafe(output);
				thread = new Thread(() => {
					Processing.ExtractSingleFile(input, output);
				});
			}
			Processing.StartProgressThread(this, "Extracting...", Config.AutoCloseProgress, Config.CompressImages, Config.CompletionSound, Config.PremultiplyAlpha, thread);
		}
		private void OnExtractModeChanged(object sender, SelectionChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.Mode = (InputModes)comboBoxExtractMode.SelectedIndex;

			switch (Config.Extract.Mode) {
			case InputModes.Folder:
				labelExtractInput.Content = "Input Folder";
				labelExtractOutput.Content = "Output Folder";
				break;
			case InputModes.File:
				labelExtractInput.Content = "Input File";
				labelExtractOutput.Content = "Output File";
				break;
			}
			textBoxExtractInput.Text = Config.Extract.CurrentInput ?? "";
			textBoxExtractOutput.Text = Config.Extract.CurrentOutput ?? "";
			buttonExtractUseTerraria.IsEnabled = !Config.Extract.UseInput && Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractImages.IsEnabled = Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractSounds.IsEnabled = Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractFonts.IsEnabled = Config.Extract.Mode == InputModes.Folder;
			checkBoxExtractWaveBank.IsEnabled = Config.Extract.Mode == InputModes.Folder;
		}
		private async void OnExtractChangeInput(object sender, RoutedEventArgs e) {
			string path = await GetPathAsync(Config.Extract.CurrentInput, true, true);
			if (path != null) {
				Config.Extract.CurrentInput = path;
				textBoxExtractInput.Text = path;
			}
		}
		private async void OnExtractChangeOutput(object sender, RoutedEventArgs e) {
			string path = await GetPathAsync(Config.Extract.CurrentOutput, false, true);
			if (path != null) {
				Config.Extract.CurrentOutput = path;
				textBoxExtractOutput.Text = path;
			}
		}
		private void OnExtractUseInputChecked(object sender, RoutedEventArgs e) {
			Config.Extract.UseInput = checkBoxExtractUseInput.IsChecked == true;
			textBoxExtractOutput.IsEnabled = !Config.Extract.UseInput;
			buttonExtractOutput.IsEnabled = !Config.Extract.UseInput;
			buttonExtractUseTerraria.IsEnabled = !Config.Extract.UseInput && Config.Extract.Mode == InputModes.Folder;
		}
		private void OnExtractImagesChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.AllowImages = checkBoxExtractImages.IsChecked == true;
		}
		private void OnExtractSoundsChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.AllowSounds = checkBoxExtractSounds.IsChecked == true;
		}
		private void OnExtractFontsChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.AllowFonts = checkBoxExtractFonts.IsChecked == true;
		}
		private void OnExtractWaveBankChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.AllowWaveBank = checkBoxExtractWaveBank.IsChecked == true;
		}
		private void OnExtractUseTerraria(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.FolderInput = Config.TerrariaContentDirectory;
			textBoxExtractInput.Text = Config.TerrariaContentDirectory ?? "";
		}
		private void OnExtractInputChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.CurrentInput = textBoxExtractInput.Text ?? "";
		}
		private void OnExtractOutputChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Extract.CurrentOutput = textBoxExtractOutput.Text ?? "";
		}

		#endregion
		//--------------------------------
		#region Converting

		private async void OnConvert(object sender, RoutedEventArgs e) {
			string input = Config.Convert.CurrentInput;
			string output = (Config.Convert.UseInput ? Config.Convert.CurrentInput : Config.Convert.CurrentOutput);
			bool allowImages = Config.Convert.AllowImages;
			bool allowSounds = Config.Convert.AllowSounds;

			Thread thread;
			if (Config.Convert.Mode == InputModes.Folder) {
				if (!Helpers.DirectoryExistsSafe(input)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the input folder.", "Invalid Path");
					return;
				}
				if (!Helpers.IsPathValid(output)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Output folder path is invalid.", "Invalid Path");
					return;
				}
				input = Helpers.FixPathSafe(input);
				output = Helpers.FixPathSafe(output);
				thread = new Thread(() => {
					Processing.ConvertAll(input, output, allowImages, allowSounds);
				});
			}
			else {
				if (!Helpers.FileExistsSafe(input)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the input file", "Invalid Path");
					return;
				}
				if (!Helpers.IsPathValid(output)) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Output file path is invalid.", "Invalid Path");
					return;
				}
				input = Helpers.FixPathSafe(input);
				output = Helpers.FixPathSafe(output);
				thread = new Thread(() => {
					Processing.ConvertSingleFile(input, output);
				});
			}
			Processing.StartProgressThread(this, "Converting...", Config.AutoCloseProgress, Config.CompressImages, Config.CompletionSound, Config.PremultiplyAlpha, thread);
		}
		private void OnConvertModeChanged(object sender, SelectionChangedEventArgs e) {
			if (!loaded)
				return;

			Config.Convert.Mode = (InputModes)comboBoxConvertMode.SelectedIndex;

			switch (Config.Convert.Mode) {
			case InputModes.Folder:
				labelConvertInput.Content = "Input Folder";
				labelConvertOutput.Content = "Output Folder";
				break;
			case InputModes.File:
				labelConvertInput.Content = "Input File";
				labelConvertOutput.Content = "Output File";
				break;
			}
			textBoxConvertInput.Text = Config.Convert.CurrentInput ?? "";
			textBoxConvertOutput.Text = Config.Convert.CurrentOutput ?? "";
			buttonConvertUseTerraria.IsEnabled = !Config.Convert.UseInput && Config.Convert.Mode == InputModes.Folder;
			checkBoxConvertImages.IsEnabled = Config.Convert.Mode == InputModes.Folder;
			checkBoxConvertSounds.IsEnabled = Config.Convert.Mode == InputModes.Folder;
		}
		private async void OnConvertChangeInput(object sender, RoutedEventArgs e) {
			string path = await GetPathAsync(Config.Convert.CurrentInput, true, false);
			if (path != null) {
				Config.Convert.CurrentInput = path;
				textBoxConvertInput.Text = path;
			}
		}
		private async void OnConvertChangeOutput(object sender, RoutedEventArgs e) {
			string path = await GetPathAsync(Config.Convert.CurrentOutput, false, false);
			if (path != null) {
				Config.Convert.CurrentOutput = path;
				textBoxConvertOutput.Text = path;
			}
		}
		private void OnConvertUseInputChecked(object sender, RoutedEventArgs e) {
			Config.Convert.UseInput = checkBoxConvertUseInput.IsChecked == true;
			textBoxConvertOutput.IsEnabled = !Config.Convert.UseInput;
			buttonConvertOutput.IsEnabled = !Config.Convert.UseInput;
			buttonConvertUseTerraria.IsEnabled = !Config.Convert.UseInput && Config.Convert.Mode == InputModes.Folder;
		}
		private void OnConvertImagesChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Convert.AllowImages = checkBoxConvertImages.IsChecked == true;
		}
		private void OnConvertSoundsChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Convert.AllowSounds = checkBoxConvertSounds.IsChecked == true;
		}
		private void OnConvertUseTerraria(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.Convert.FolderOutput = Config.TerrariaContentDirectory;
			textBoxConvertOutput.Text = Config.TerrariaContentDirectory ?? "";
		}
		private void OnConvertInputChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Convert.CurrentInput = textBoxConvertInput.Text ?? "";
		}
		private void OnConvertOutputChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Convert.CurrentOutput = textBoxConvertOutput.Text ?? "";
		}

		#endregion
		//--------------------------------
		#region Backup/Restore

		private async void OnBackup(object sender, RoutedEventArgs e) {
			string input = Config.Backup.FolderContent;
			string output = Config.Backup.FolderBackup;

			if (!Helpers.DirectoryExistsSafe(input)) {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the Content folder.", "Invalid Path");
				return;
			}
			if (!Helpers.IsPathValid(output)) {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "The Backup folder path is invalid.", "Invalid Path");
				return;
			}
			if (string.Compare(Path.GetFullPath(input), Path.GetFullPath(output), true) == 0) {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Backup paths cannot be the same folder.", "Invalid Path");
				return;
			}

			input = Helpers.FixPathSafe(input);
			output = Helpers.FixPathSafe(output);
			Thread thread = new Thread(() => {
				Processing.BackupFiles(input, output);
			});
			Processing.StartProgressThread(this, "Backing Up...", Config.AutoCloseProgress, Config.CompressImages, Config.CompletionSound, Config.PremultiplyAlpha, thread);
		}
		private async void OnRestore(object sender, RoutedEventArgs e) {
			string input = Config.Backup.FolderBackup;
			string output = Config.Backup.FolderContent;

			if (!Helpers.DirectoryExistsSafe(input)) {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the Backup folder.", "Invalid Path");
				return;
			}
			if (!Helpers.DirectoryExistsSafe(output)) {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the Content folder.", "Invalid Path");
				return;
			}
			if (string.Compare(Path.GetFullPath(input), Path.GetFullPath(output), true) == 0) {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Restore paths cannot be the same folder.", "Invalid Path");
				return;
			}

			input = Helpers.FixPathSafe(input);
			output = Helpers.FixPathSafe(output);
			Thread thread = new Thread(() => {
				Processing.RestoreFiles(input, output);
			});
			Processing.StartProgressThread(this, "Restoring...", Config.AutoCloseProgress, Config.CompressImages, Config.CompletionSound, Config.PremultiplyAlpha, thread);
		}
		private async void OnBackupChangeContent(object sender, RoutedEventArgs e) {
			string path = await PickFolderAsync("Choose Content folder", Config.Backup.FolderContent);
			if (path != null) {
				Config.Backup.FolderContent = path;
				textBoxContent.Text = path;
			}
		}
		private async void OnBackupChangeBackup(object sender, RoutedEventArgs e) {
			string path = await PickFolderAsync("Choose Backup folder", Config.Backup.FolderBackup);
			if (path != null) {
				Config.Backup.FolderBackup = path;
				textBoxBackup.Text = path;
			}
		}
		private void OnBackupUseTerraria(object sender, RoutedEventArgs e) {
			Config.Backup.FolderContent = Config.TerrariaContentDirectory;
			textBoxContent.Text = Config.TerrariaContentDirectory ?? "";
		}
		private void OnContentChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Backup.FolderContent = textBoxContent.Text ?? "";
		}
		private void OnBackupChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Backup.FolderBackup = textBoxBackup.Text ?? "";
		}

		#endregion
		//--------------------------------
		#region Scripting

		private async void OnRunScript(object sender, RoutedEventArgs e) {
			string input = Config.Script.File;

			if (!Helpers.FileExistsSafe(input)) {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Could not find the script file.", "Invalid Path");
				return;
			}
			input = Helpers.FixPathSafe(input);
			Thread thread = new Thread(() => {
				Processing.RunScript(input);
			});
			Processing.StartProgressThread(this, "Running Script...", Config.AutoCloseProgress, Config.CompressImages, Config.CompletionSound, Config.PremultiplyAlpha, thread);
		}
		private async void OnChangeScript(object sender, RoutedEventArgs e) {
			IStorageFolder start = await ResolveFolderAsync(Config.Script.File) ?? await ResolveFolderAsync(lastFilePath);
			FilePickerOpenOptions options = new FilePickerOpenOptions {
				Title = "Choose script file",
				AllowMultiple = false,
				SuggestedStartLocation = start,
				FileTypeFilter = new[] {
					new FilePickerFileType("Xml files (*.xml)") { Patterns = new[] { "*.xml" } },
					new FilePickerFileType("All files (*.*)") { Patterns = new[] { "*" } },
				}
			};
			if (!string.IsNullOrEmpty(Config.Script.File)) {
				try { options.SuggestedFileName = Path.GetFileName(Config.Script.File); } catch { }
			}
			IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(options);
			if (files.Count > 0) {
				string path = files[0].TryGetLocalPath();
				if (!string.IsNullOrEmpty(path)) {
					textBoxScript.Text = path;
					Config.Script.File = path;
					try { lastFilePath = Path.GetDirectoryName(path); } catch { }
				}
			}
		}
		private void OnScriptChanged(object sender, TextChangedEventArgs e) {
			if (!loaded)
				return;
			Config.Script.File = textBoxScript.Text ?? "";
		}

		#endregion
		//--------------------------------
		#region File Drop

		private async void OnFileDrop(object sender, DragEventArgs e) {
			labelDrop.IsVisible = false;
			var items = e.Data.GetFiles();
			if (OwnedWindows.Count == 0 && items != null) {
				List<string> files = new List<string>();
				List<string> extractFiles = new List<string>();
				List<string> convertFiles = new List<string>();
				List<string> scriptFiles = new List<string>();

				// Allow extracting/converting of directories too
				foreach (IStorageItem item in items) {
					string file = item.TryGetLocalPath();
					if (string.IsNullOrEmpty(file))
						continue;
					if (Directory.Exists(file))
						files.AddRange(Helpers.FindAllFiles(file));
					else
						files.Add(file);
				}

				foreach (string file in files) {
					string ext = Path.GetExtension(file).ToLower();
					switch (ext) {
					case ".xnb":
					case ".xwb":
						extractFiles.Add(file);
						break;
					case ".png":
					case ".bmp":
					case ".jpg":
						convertFiles.Add(file);
						break;
					case ".xml":
						scriptFiles.Add(file);
						break;
					default:
						if (Processing.IsAudioExtension(ext))
							convertFiles.Add(file);
						break;
					}
				}

				if (extractFiles.Count == 0 && convertFiles.Count == 0 && scriptFiles.Count == 0) {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "No files to convert or extract, or scripts to run!", "File Drop");
				}
				else {
					Thread thread = new Thread(() => {
						Processing.ProcessDropFiles(extractFiles.ToArray(), convertFiles.ToArray(), scriptFiles.ToArray());
					});
					Processing.StartProgressThread(this, "Processing Drop Files...", Config.AutoCloseDropProgress, Config.CompressImages, Config.CompletionSound, Config.PremultiplyAlpha, thread);
				}
			}
		}
		private void OnFileDropEnter(object sender, DragEventArgs e) {
			var items = e.Data.GetFiles();
			if (OwnedWindows.Count == 0 && items != null) {
				labelDrop.IsVisible = true;
				e.DragEffects = DragDropEffects.Copy;
			}
			else {
				e.DragEffects = DragDropEffects.None;
			}
			e.Handled = true;
		}
		private void OnFileDropOver(object sender, DragEventArgs e) {
			var items = e.Data.GetFiles();
			if (OwnedWindows.Count == 0 && items != null) {
				e.DragEffects = DragDropEffects.Copy;
			}
			else {
				e.DragEffects = DragDropEffects.None;
			}
			e.Handled = true;
		}
		private void OnFileDropLeave(object sender, DragEventArgs e) {
			labelDrop.IsVisible = false;
		}

		#endregion
		//--------------------------------
		#region Menu Items

		private async void OnLaunchTerraria(object sender, RoutedEventArgs e) {
			if (!string.IsNullOrEmpty(Config.TerrariaContentDirectory)) {
				try {
					string dir = Path.GetDirectoryName(Config.TerrariaContentDirectory);
					string terraria = Path.Combine(dir, "Terraria.exe");
					if (!File.Exists(terraria))
						terraria = Path.Combine(dir, "Terraria");
					if (File.Exists(terraria)) {
						ProcessStartInfo start = new ProcessStartInfo();
						start.FileName = terraria;
						start.WorkingDirectory = dir;
						start.UseShellExecute = false;
						Process.Start(start);
						return;
					}
				}
				catch { }
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Failed to locate Terraria executable.", "Missing Exe");
			}
			else {
				await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "No path to Terraria specified.", "No Path");
			}
		}
		private async void OnOpenTerrariaFolder(object sender, RoutedEventArgs e) {
			if (!string.IsNullOrEmpty(Config.TerrariaContentDirectory)) {
				string dir = Config.TerrariaContentDirectory;
				try {
					dir = Path.GetDirectoryName(Config.TerrariaContentDirectory);
					Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
				}
				catch {
					await TriggerMessageBox.ShowAsync(this, MessageIcon.Warning, "Failed to locate Terraria folder.", "Missing Folder");
				}
			}
		}
		private void OnExit(object sender, RoutedEventArgs e) {
			Close();
		}

		private void OnPremultiplyAlphaChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.PremultiplyAlpha = menuItemPremultiply.IsChecked == true;
		}
		private void OnCompressImagesChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.CompressImages = menuItemCompressImages.IsChecked == true;
		}
		private void OnCompletionSoundChecked(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.CompletionSound = menuItemCompletionSound.IsChecked == true;
		}
		private void OnAutoCloseProgress(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.AutoCloseProgress = menuItemAutoCloseProgress.IsChecked == true;
		}
		private void OnAutoCloseDropProgress(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.AutoCloseDropProgress = menuItemAutoCloseDropProgress.IsChecked == true;
		}
		private void OnAutoCloseCmdProgress(object sender, RoutedEventArgs e) {
			if (!loaded)
				return;
			Config.AutoCloseCmdProgress = menuItemAutoCloseCmdProgress.IsChecked == true;
		}

		private async void OnAbout(object sender, RoutedEventArgs e) {
			await AboutWindow.ShowAsync(this);
		}
		private void OnHelp(object sender, RoutedEventArgs e) {
			OpenUrl("https://github.com/trigger-death/TConvert/wiki");
		}
		private async void OnCredits(object sender, RoutedEventArgs e) {
			await CreditsWindow.ShowAsync(this);
		}
		private void OnViewOnGitHub(object sender, RoutedEventArgs e) {
			OpenUrl("https://github.com/trigger-death/TConvert");
		}

		#endregion
		//--------------------------------
		#endregion
		//=========== HELPERS ============
		#region Helpers

		private void OpenUrl(string url) {
			try {
				Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
			}
			catch { }
		}
		private async Task<IStorageFolder> ResolveFolderAsync(string path) {
			try {
				if (!string.IsNullOrWhiteSpace(path)) {
					string dir = path;
					if (!Directory.Exists(dir))
						dir = Path.GetDirectoryName(dir);
					if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) {
						IStorageFolder folder = await StorageProvider.TryGetFolderFromPathAsync(dir);
						if (folder != null)
							return folder;
					}
				}
			}
			catch { }
			return null;
		}
		private async Task<string> PickFolderAsync(string title, string currentPath) {
			IStorageFolder start = await ResolveFolderAsync(currentPath) ?? await ResolveFolderAsync(lastFolderPath);
			try {
				IReadOnlyList<IStorageFolder> folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions {
					Title = title,
					AllowMultiple = false,
					SuggestedStartLocation = start,
				});
				if (folders.Count > 0) {
					string path = folders[0].TryGetLocalPath();
					if (!string.IsNullOrEmpty(path)) {
						lastFolderPath = path;
						return path;
					}
				}
			}
			catch { }
			return null;
		}
		private async Task<string> GetPathAsync(string currentPath, bool input, bool extract) {
			switch (extract ? Config.Extract.Mode : Config.Convert.Mode) {
			case InputModes.Folder: {
					string title = "Choose " + (input ? "input" : "output") + " folder";
					return await PickFolderAsync(title, currentPath);
				}
			case InputModes.File: {
					FilePickerFileType allType = new FilePickerFileType("All files") { Patterns = new[] { "*" } };
					List<FilePickerFileType> filters = new List<FilePickerFileType>();
					if (extract == input) {
						filters.Add(new FilePickerFileType("Xna files") { Patterns = new[] { "*.xnb", "*.xwb" } });
						filters.Add(new FilePickerFileType("Xnb files") { Patterns = new[] { "*.xnb" } });
						filters.Add(new FilePickerFileType("Xwb files") { Patterns = new[] { "*.xwb" } });
					}
					else {
						filters.Add(new FilePickerFileType("Image & Audio files") {
							Patterns = new[] { "*.png", "*.bmp", "*.jpg", "*.wav", "*.mp3", "*.mp2", "*.mpga", "*.m4a", "*.aac", "*.flac", "*.ogg", "*.wma", "*.aif", "*.aiff", "*.aifc" }
						});
						filters.Add(new FilePickerFileType("Image files") { Patterns = new[] { "*.png", "*.bmp", "*.jpg" } });
						filters.Add(new FilePickerFileType("Audio files") { Patterns = new[] { "*.wav", "*.mp3", "*.mp2", "*.mpga", "*.m4a", "*.aac", "*.flac", "*.ogg", "*.wma", "*.aif", "*.aiff", "*.aifc" } });
					}
					filters.Add(allType);

					string dir = null;
					string fileName = null;
					if (!string.IsNullOrEmpty(currentPath)) {
						try { fileName = Path.GetFileName(currentPath); } catch { }
						try {
							dir = Path.GetDirectoryName(currentPath);
							if (!Directory.Exists(dir))
								dir = null;
						}
						catch { }
					}
					if (dir == null)
						dir = lastFilePath;
					IStorageFolder start = await ResolveFolderAsync(dir);

					string title = "Choose " + (input ? "input" : "output") + " file";
					if (input) {
						FilePickerOpenOptions options = new FilePickerOpenOptions {
							Title = title,
							AllowMultiple = false,
							SuggestedStartLocation = start,
							FileTypeFilter = filters,
						};
						if (!string.IsNullOrEmpty(fileName))
							options.SuggestedFileName = fileName;
						try {
							IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(options);
							if (files.Count > 0) {
								string path = files[0].TryGetLocalPath();
								if (!string.IsNullOrEmpty(path)) {
									try { lastFilePath = Path.GetDirectoryName(path); } catch { }
									return path;
								}
							}
						}
						catch { }
					}
					else {
						FilePickerSaveOptions options = new FilePickerSaveOptions {
							Title = title,
							SuggestedStartLocation = start,
							FileTypeChoices = filters,
							ShowOverwritePrompt = true,
						};
						if (!string.IsNullOrEmpty(fileName))
							options.SuggestedFileName = fileName;
						try {
							IStorageFile file = await StorageProvider.SaveFilePickerAsync(options);
							if (file != null) {
								string path = file.TryGetLocalPath();
								if (!string.IsNullOrEmpty(path)) {
									try { lastFilePath = Path.GetDirectoryName(path); } catch { }
									return path;
								}
							}
						}
						catch { }
					}
					break;
				}
			}
			return null;
		}

		#endregion
	}
}
