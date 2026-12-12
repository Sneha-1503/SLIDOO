using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class AndroidAssetOptimizer : EditorWindow
{
	[Serializable]
	private class BackupEntry
	{
		public string guid;

		public string path;

		public string meta;
	}

	[Serializable]
	private class Backup
	{
		public List<BackupEntry> entries = new List<BackupEntry>();
	}

	private class AssetRow
	{
		public string path;

		public long bytes;

		public bool selected;

		public bool texture;
	}

	private readonly List<AssetRow> rows = new List<AssetRow>();

	private Vector2 scroll;

	private int maxTextureSize = 1024;

	private bool optimizeAudio = true;

	private float audioQuality = 0.65f;

	private TextureImporterFormat format = TextureImporterFormat.ASTC_6x6;

	private string status = "Scan assets to preview Android optimization candidates.";

	private const string BackupFolder = "AndroidAssetBackups";

	[MenuItem("Slidoo/Android Asset Optimizer")]
	public static void Open()
	{
		EditorWindow.GetWindow<AndroidAssetOptimizer>("Android Assets");
	}

	private void OnGUI()
	{
		EditorGUILayout.LabelField("Android Asset Optimizer", EditorStyles.boldLabel);
		EditorGUILayout.HelpBox("Android import overrides reduce built texture/audio data. Original PNG/WAV files and the Library cache still occupy project disk space. Measure the final result with an Android build.", MessageType.Info);
		maxTextureSize = EditorGUILayout.IntPopup("Maximum texture size", maxTextureSize, new string[3] { "512", "1024", "2048" }, new int[3] { 512, 1024, 2048 });
		format = (TextureImporterFormat)(object)EditorGUILayout.EnumPopup("Texture format", format);
		optimizeAudio = EditorGUILayout.Toggle("Compress audio (Vorbis)", optimizeAudio);
		audioQuality = EditorGUILayout.Slider("Audio quality", audioQuality, 0.3f, 1f);
		EditorGUILayout.HelpBox("Default selection covers game UI, puzzle textures and audio. Font atlases and other assets require explicit selection. Sprite slicing, alpha, readability and audio loading behavior are preserved. Inspect UI text and puzzle detail after compression.", MessageType.None);
		using (new EditorGUILayout.HorizontalScope())
		{
			if (GUILayout.Button("Scan / Refresh"))
			{
				Scan();
			}
			if (GUILayout.Button("Select game assets"))
			{
				foreach (AssetRow row in rows)
				{
					row.selected = IsGameAsset(row.path);
				}
			}
			if (GUILayout.Button("Clear selection"))
			{
				foreach (AssetRow row2 in rows)
				{
					row2.selected = false;
				}
			}
		}
		EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
		EditorGUILayout.LabelField($"Selected {rows.Count((AssetRow row) => row.selected)} / {rows.Count} assets");
		scroll = EditorGUILayout.BeginScrollView(scroll);
		foreach (AssetRow row3 in rows)
		{
			using (new EditorGUILayout.HorizontalScope())
			{
				row3.selected = EditorGUILayout.Toggle(row3.selected, GUILayout.Width(18f));
				EditorGUILayout.LabelField($"{(float)row3.bytes / 1048576f:F2} MB", GUILayout.Width(70f));
				if (GUILayout.Button(row3.path, EditorStyles.linkLabel))
				{
					EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(row3.path));
				}
			}
		}
		EditorGUILayout.EndScrollView();
		using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || !rows.Any((AssetRow row) => row.selected)))
		{
			if (GUILayout.Button("Apply selected Android overrides (creates backup)"))
			{
				Apply();
			}
		}
		if (GUILayout.Button("Restore from backup…"))
		{
			Restore();
		}
		if (GUILayout.Button("Export source-size report…"))
		{
			Export();
		}
	}

	private static bool IsGameAsset(string path)
	{
		if (!path.StartsWith("Assets/UI/", StringComparison.Ordinal) && !path.StartsWith("Assets/Resources/Puzzles/", StringComparison.Ordinal))
		{
			return AssetImporter.GetAtPath(path) is AudioImporter;
		}
		return true;
	}

	private void Scan()
	{
		rows.Clear();
		long num = 0L;
		string[] allAssetPaths = AssetDatabase.GetAllAssetPaths();
		foreach (string text in allAssetPaths)
		{
			if (text.StartsWith("Assets/", StringComparison.Ordinal) && File.Exists(text))
			{
				long length = new FileInfo(text).Length;
				num += length;
				AssetImporter atPath = AssetImporter.GetAtPath(text);
				if (atPath is TextureImporter || atPath is AudioImporter)
				{
					rows.Add(new AssetRow
					{
						path = text,
						bytes = length,
						texture = (atPath is TextureImporter),
						selected = IsGameAsset(text)
					});
				}
			}
		}
		rows.Sort((AssetRow a, AssetRow b) => b.bytes.CompareTo(a.bytes));
		status = $"Assets source files: {(float)num / 1048576f:F1} MB. Listed textures/audio: {(float)rows.Sum((AssetRow row) => row.bytes) / 1048576f:F1} MB. These are source sizes, not APK estimates.";
	}

	private void Apply()
	{
		if (format != TextureImporterFormat.ASTC_4x4 && format != TextureImporterFormat.ASTC_6x6 && format != TextureImporterFormat.ASTC_8x8 && format != TextureImporterFormat.ETC2_RGBA8)
		{
			EditorUtility.DisplayDialog("Choose a mobile format", "Use ASTC 4x4, 6x6, 8x8 or ETC2 RGBA8. ETC2 is available for devices without ASTC support.", "OK");
			return;
		}
		AssetRow[] array = rows.Where((AssetRow row) => row.selected && (row.texture || optimizeAudio)).ToArray();
		if (array.Length == 0)
		{
			return;
		}
		Backup backup = new Backup();
		AssetRow[] array2 = array;
		foreach (AssetRow assetRow in array2)
		{
			backup.entries.Add(new BackupEntry
			{
				guid = AssetDatabase.AssetPathToGUID(assetRow.path),
				path = assetRow.path,
				meta = File.ReadAllText(assetRow.path + ".meta")
			});
		}
		Directory.CreateDirectory("AndroidAssetBackups");
		string text = Path.Combine("AndroidAssetBackups", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".json");
		File.WriteAllText(text, JsonUtility.ToJson(backup, prettyPrint: true));
		int num2 = 0;
		try
		{
			array2 = array;
			foreach (AssetRow assetRow2 in array2)
			{
				if (EditorUtility.DisplayCancelableProgressBar("Android optimization", assetRow2.path, (float)num2 / (float)array.Length))
				{
					break;
				}
				if (AssetImporter.GetAtPath(assetRow2.path) is TextureImporter textureImporter)
				{
					TextureImporterPlatformSettings platformTextureSettings = textureImporter.GetPlatformTextureSettings("Android");
					int b = (platformTextureSettings.overridden ? platformTextureSettings.maxTextureSize : textureImporter.maxTextureSize);
					platformTextureSettings.name = "Android";
					platformTextureSettings.overridden = true;
					platformTextureSettings.maxTextureSize = Mathf.Min(maxTextureSize, b);
					platformTextureSettings.format = format;
					platformTextureSettings.textureCompression = TextureImporterCompression.Compressed;
					platformTextureSettings.crunchedCompression = false;
					textureImporter.SetPlatformTextureSettings(platformTextureSettings);
					textureImporter.SaveAndReimport();
				}
				else if (AssetImporter.GetAtPath(assetRow2.path) is AudioImporter audioImporter)
				{
					AudioImporterSampleSettings settings = (audioImporter.ContainsSampleSettingsOverride("Android") ? audioImporter.GetOverrideSampleSettings("Android") : audioImporter.defaultSampleSettings);
					settings.compressionFormat = AudioCompressionFormat.Vorbis;
					settings.quality = audioQuality;
					if (!audioImporter.SetOverrideSampleSettings("Android", settings))
					{
						throw new InvalidOperationException("Audio override rejected: " + assetRow2.path);
					}
					audioImporter.SaveAndReimport();
				}
				num2++;
			}
			status = $"Applied {num2}/{array.Length}. Backup: {text}. Build Android to compare package size.";
		}
		catch (Exception ex)
		{
			status = $"Stopped after {num2} assets. Restore backup {text} if needed. {ex.Message}";
			Debug.LogException(ex);
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
	}

	private void Restore()
	{
		string text = EditorUtility.OpenFilePanel("Restore Android optimization backup", "AndroidAssetBackups", "json");
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		Backup backup = JsonUtility.FromJson<Backup>(File.ReadAllText(text));
		if (backup == null || backup.entries == null || !EditorUtility.DisplayDialog("Restore importer settings", "This restores all import settings recorded in this backup, including any later importer edits. Source images and audio are unchanged.", "Restore", "Cancel"))
		{
			return;
		}
		int num = 0;
		foreach (BackupEntry entry in backup.entries)
		{
			string text2 = AssetDatabase.GUIDToAssetPath(entry.guid);
			if (text2.StartsWith("Assets/", StringComparison.Ordinal) && File.Exists(text2 + ".meta"))
			{
				File.WriteAllText(text2 + ".meta", entry.meta);
				AssetDatabase.ImportAsset(text2, ImportAssetOptions.ForceUpdate);
				num++;
			}
		}
		status = $"Restored {num} asset import settings.";
	}

	private void Export()
	{
		string text = EditorUtility.SaveFilePanel("Export asset report", "", "android-assets.csv", "csv");
		if (!string.IsNullOrEmpty(text))
		{
			List<string> list = new List<string> { "Asset,SourceBytes,Selected" };
			string quote = '"'.ToString();
			list.AddRange(rows.Select((AssetRow row) => quote + row.path.Replace(quote, quote + quote) + quote + "," + row.bytes + "," + row.selected));
			File.WriteAllLines(text, list);
		}
	}
}
