using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace LightColorPicker
{
    // Lightweight persistence: a single text file under %APPDATA%\LightColorPicker\.
    // Holds the preferred copy format and the recent-color history.
    internal class Settings
    {
        private const int MaxHistory = 16;
        private const string RunKeyName = "LightColorPicker";
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public string CopyFormat = ColorUtils.FormatHex;
        public List<Color> History = new List<Color>();

        private static string Dir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "LightColorPicker");
            }
        }

        private static string FilePath
        {
            get { return Path.Combine(Dir, "config.txt"); }
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (var raw in File.ReadAllLines(FilePath))
                {
                    var line = raw.Trim();
                    if (line.Length == 0) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (key == "format")
                    {
                        if (val == ColorUtils.FormatRgb || val == ColorUtils.FormatHsl || val == ColorUtils.FormatHex)
                            s.CopyFormat = val;
                    }
                    else if (key == "history")
                    {
                        foreach (var part in val.Split(','))
                        {
                            Color c;
                            if (ColorUtils.TryParseHex(part, out c))
                                s.History.Add(c);
                        }
                    }
                }
            }
            catch { /* corrupt config is non-fatal: fall back to defaults */ }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var sb = new StringBuilder();
                sb.AppendLine("format=" + CopyFormat);
                var parts = new List<string>();
                foreach (var c in History) parts.Add(ColorUtils.ToHex(c));
                sb.AppendLine("history=" + string.Join(",", parts.ToArray()));
                File.WriteAllText(FilePath, sb.ToString());
            }
            catch { /* best-effort persistence */ }
        }

        // Adds a color to the front of history (most-recent-first), de-duplicated.
        public void AddHistory(Color c)
        {
            string hex = ColorUtils.ToHex(c);
            History.RemoveAll(delegate(Color x) { return ColorUtils.ToHex(x) == hex; });
            History.Insert(0, c);
            while (History.Count > MaxHistory)
                History.RemoveAt(History.Count - 1);
        }

        // ---- "Start with Windows" via the HKCU Run key ----
        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    var v = key.GetValue(RunKeyName) as string;
                    return !string.IsNullOrEmpty(v);
                }
            }
            catch { return false; }
        }

        public static void SetAutoStart(bool enabled)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exe = System.Windows.Forms.Application.ExecutablePath;
                        key.SetValue(RunKeyName, "\"" + exe + "\"");
                    }
                    else
                    {
                        if (key.GetValue(RunKeyName) != null)
                            key.DeleteValue(RunKeyName, false);
                    }
                }
            }
            catch { /* registry may be locked down; ignore */ }
        }
    }
}
