using System;
using System.IO;
using System.Text.Json;

namespace TConvert.Properties {
	/**<summary>Application settings persisted as JSON in the user's config directory.</summary>*/
	public sealed class Settings {
		private static readonly Lazy<Settings> defaultInstance = new Lazy<Settings>(LoadOrDefault);

		/**<summary>Gets the singleton settings instance.</summary>*/
		public static Settings Default => defaultInstance.Value;

		/**<summary>Gets the path of the settings file.</summary>*/
		public static string SettingsPath {
			get {
				string configDir = Environment.GetEnvironmentVariable("TCONVERT_CONFIG_DIR");
				if (string.IsNullOrEmpty(configDir)) {
					configDir = Path.Combine(
						Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
						"TConvert"
					);
				}
				return Path.Combine(configDir, "settings.json");
			}
		}

		private static Settings LoadOrDefault() {
			Settings settings = new Settings();
			try {
				string path = SettingsPath;
				if (File.Exists(path)) {
					Settings loaded = JsonSerializer.Deserialize<Settings>(
						File.ReadAllText(path),
						new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
					);
					if (loaded != null)
						settings = loaded;
				}
			}
			catch {
				// Fall back to defaults if the settings file is corrupt or unreadable.
			}
			return settings;
		}

		/**<summary>Saves the settings to disk.</summary>*/
		public void Save() {
			try {
				string path = SettingsPath;
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
				File.WriteAllText(path, json);
			}
			catch {
				// Ignore failures to persist settings (e.g. read-only config directory).
			}
		}

		// General
		public string TerrariaContentDirectory { get; set; } = "";
		public string CurrentTab { get; set; } = "Extract";
		public bool AutoCloseProgress { get; set; } = false;
		public bool AutoCloseDropProgress { get; set; } = true;
		public bool AutoCloseCmdProgress { get; set; } = true;
		public bool CompressImages { get; set; } = true;
		public bool CompletionSound { get; set; } = false;
		public bool PremultiplyAlpha { get; set; } = true;

		// Extract
		public string ExtractFolderInput { get; set; } = "";
		public string ExtractFolderOutput { get; set; } = "";
		public string ExtractFileInput { get; set; } = "";
		public string ExtractFileOutput { get; set; } = "";
		public string ExtractMode { get; set; } = "";
		public bool ExtractAllowImages { get; set; } = true;
		public bool ExtractAllowSounds { get; set; } = true;
		public bool ExtractAllowFonts { get; set; } = true;
		public bool ExtractAllowWaveBank { get; set; } = true;
		public bool ExtractUseInput { get; set; } = false;

		// Convert
		public string ConvertFolderInput { get; set; } = "";
		public string ConvertFolderOutput { get; set; } = "";
		public string ConvertFileInput { get; set; } = "";
		public string ConvertFileOutput { get; set; } = "";
		public string ConvertMode { get; set; } = "";
		public bool ConvertAllowImages { get; set; } = true;
		public bool ConvertAllowSounds { get; set; } = true;
		public bool ConvertUseInput { get; set; } = false;

		// Backup
		public string BackupFolderContent { get; set; } = "";
		public string BackupFolderBackup { get; set; } = "";

		// Script
		public string ScriptFile { get; set; } = "";
	}
}
