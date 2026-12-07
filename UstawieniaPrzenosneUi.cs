using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Homer;

namespace EdSharp {
public partial class MdiFrame {
    public ToolStripMenuItem menuSettingsShortcuts, menuSettingsExport, menuSettingsImport;
    readonly Dictionary<string, Keys> shortcutDefaults = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, ToolStripMenuItem> shortcutItems = new Dictionary<string, ToolStripMenuItem>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> fixedShortcuts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, Keys> customShortcuts = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase);
    bool shortcutLoadFailed;

    static IEnumerable<ToolStripMenuItem> LeafCommands(ToolStripItemCollection items) {
        foreach (ToolStripMenuItem item in items.OfType<ToolStripMenuItem>()) {
            if (item.DropDownItems.Count == 0) yield return item;
            else foreach (var leaf in LeafCommands(item.DropDownItems)) yield return leaf;
        }
    }

    void InitializeCustomShortcuts() {
        var displayed = new HashSet<ToolStripMenuItem>(LeafCommands(menuMain.Items));
        var fixedItems = new HashSet<ToolStripMenuItem>(new[] { menuEditSelectAll, menuEditCopy, menuEditCut, menuEditPaste,
            menuEditUndo, menuEditRedo, menuFileClose, menuHelpKeyDescriber, menuHelpCommandPalette, menuSettingsShortcuts });
        foreach (var entry in hashKey) {
            shortcutItems.Add(entry.Value.Name, entry.Value);
            shortcutDefaults.Add(entry.Value.Name, entry.Key);
            if (!displayed.Contains(entry.Value) || fixedItems.Contains(entry.Value)) fixedShortcuts.Add(entry.Value.Name);
        }
        foreach (var item in displayed) {
            if (item.Name.Length == 0 || !KeyMap.dMenuToCommand.ContainsKey(item) || shortcutItems.ContainsKey(item.Name)) continue;
            shortcutItems.Add(item.Name, item);
            shortcutDefaults.Add(item.Name, Keys.None);
            if (fixedItems.Contains(item)) fixedShortcuts.Add(item.Name);
        }
        try {
            var saved = PortableSettings.ReadShortcuts(App.IniFile);
            if (ValidateCustomShortcuts(saved).Length != 0) throw new InvalidDataException();
            ApplyCustomShortcuts(saved);
        } catch (IOException) { shortcutLoadFailed = true; }
          catch (UnauthorizedAccessException) { shortcutLoadFailed = true; }
          catch (InvalidDataException) { shortcutLoadFailed = true; }
        if (shortcutLoadFailed) Shown += delegate {
            BeginInvoke((Action)delegate { AddMessage(JezykInterfejsu.Wybierz(
                "Custom shortcuts could not be loaded. Default shortcuts are active.",
                "Nie wczytano własnych skrótów. Obowiązują skróty domyślne."), true); });
        };
    }

    string ShortcutCaption(string id) { return GetCommandAnnouncement(shortcutItems[id]); }

    string ValidateCustomShortcuts(IDictionary<string, Keys> values) {
        return ShortcutBindings.Validate(shortcutDefaults, fixedShortcuts, values, ShortcutCaption);
    }

    void ApplyCustomShortcuts(IDictionary<string, Keys> values) {
        // Dictionaries are used by the frame, command palette, key describer and menu.
        foreach (var entry in shortcutDefaults) {
            Keys previous = KeyMap.getKey(entry.Key);
            if (previous != Keys.None) { hashKey.Remove(previous); KeyMap.dKeyToMenu.Remove(previous); }
        }
        foreach (var entry in shortcutDefaults) {
            Keys now;
            if (!values.TryGetValue(entry.Key, out now)) now = entry.Value;
            var item = shortcutItems[entry.Key];
            KeyMap.dCommandToKey[entry.Key] = now;
            if (now != Keys.None) { hashKey.Add(now, item); KeyMap.dKeyToMenu.Add(now, item); }
            // Avoid changing any existing display text when no binding has changed.
            if (customShortcuts.ContainsKey(entry.Key) || values.ContainsKey(entry.Key)) {
                string key = Util.KeyToSpoken(now);
                item.ShortcutKeyDisplayString = key;
                item.AccessibleName = ShortcutCaption(entry.Key) + (key.Length == 0 ? "" : "   " + key);
            }
        }
        customShortcuts = new Dictionary<string, Keys>(values, StringComparer.OrdinalIgnoreCase);
        shortcutLoadFailed = false;
    }

    bool ProfileIsOpen() {
        string profile = Path.GetFullPath(App.IniFile), overlay = Path.ChangeExtension(profile, ".inix");
        return MdiChildren.OfType<MdiChild>().Any(c => String.Equals(c.File, profile, StringComparison.OrdinalIgnoreCase)
            || String.Equals(c.File, overlay, StringComparison.OrdinalIgnoreCase));
    }

    void EditCustomShortcuts() {
        var commands = shortcutDefaults.Where(x => !fixedShortcuts.Contains(x.Key))
            .Select(x => new ShortcutEditor.Command(x.Key, ShortcutCaption(x.Key), x.Value)).ToList();
        using (var dialog = new ShortcutEditor(commands, customShortcuts, ValidateCustomShortcuts, values => {
            if (ProfileIsOpen()) return JezykInterfejsu.Wybierz("Close the configuration file in the editor first.", "Najpierw zamknij plik konfiguracji w edytorze.");
            if (!shortcutLoadFailed && values.Count == customShortcuts.Count && values.All(x => customShortcuts.ContainsKey(x.Key) && customShortcuts[x.Key] == x.Value)) return "";
            try {
                PortableSettings.SaveShortcuts(App.IniFile, values);
                ApplyCustomShortcuts(values);
                return "";
            } catch (IOException) { }
              catch (UnauthorizedAccessException) { }
              catch (InvalidDataException) { }
            return JezykInterfejsu.Wybierz("Could not save your shortcuts.", "Nie udało się zapisać skrótów.");
        })) {
            if (dialog.ShowDialog(this) == DialogResult.OK)
                AddMessage(JezykInterfejsu.Wybierz("Shortcuts saved.", "Zapisano skróty."), true);
        }
    }

    string SettingsFileFilter() {
        return JezykInterfejsu.Wybierz("EdSharpNG settings (*.json)|*.json", "Ustawienia EdSharpNG (*.json)|*.json");
    }

    void SettingsProblem(string text) {
        MessageBox.Show(this, text, JezykInterfejsu.Wybierz("EdSharpNG settings", "Ustawienia EdSharpNG"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    void ExportPortableSettings() {
        if (shortcutLoadFailed) {
            SettingsProblem(JezykInterfejsu.Wybierz("Repair or restore custom shortcuts before exporting.", "Popraw lub przywróć skróty przed eksportem."));
            return;
        }
        using (var dialog = new SaveFileDialog { Filter = SettingsFileFilter(), FileName = "EdSharpNG-settings.json", DefaultExt = "json",
            AddExtension = true, OverwritePrompt = true, RestoreDirectory = true, Title = JezykInterfejsu.Wybierz("Export settings", "Eksportuj ustawienia") }) {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            string target = Path.GetFullPath(dialog.FileName);
            string dataPrefix = Path.GetFullPath(App.DataDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (target.StartsWith(dataPrefix, StringComparison.OrdinalIgnoreCase)) {
                SettingsProblem(JezykInterfejsu.Wybierz("Choose a folder outside the EdSharpNG profile.", "Wybierz folder poza profilem EdSharpNG.")); return;
            }
            try {
                PortableSettings.Export(target, key => App.ReadOption(key, null), customShortcuts);
                AddMessage(JezykInterfejsu.Wybierz("Settings exported.", "Wyeksportowano ustawienia."), true);
            } catch (IOException) { SettingsExportFailed(); }
              catch (UnauthorizedAccessException) { SettingsExportFailed(); }
              catch (InvalidDataException) { SettingsExportFailed(); }
        }
    }

    void SettingsExportFailed() {
        SettingsProblem(JezykInterfejsu.Wybierz("Could not export settings.", "Nie udało się wyeksportować ustawień."));
    }

    void ImportPortableSettings() {
        if (ProfileIsOpen()) {
            SettingsProblem(JezykInterfejsu.Wybierz("Close the configuration file in the editor first.", "Najpierw zamknij plik konfiguracji w edytorze.")); return;
        }
        using (var dialog = new OpenFileDialog { Filter = SettingsFileFilter(), CheckFileExists = true, RestoreDirectory = true,
            Title = JezykInterfejsu.Wybierz("Import settings", "Importuj ustawienia") }) {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try {
                var imported = PortableSettings.Read(dialog.FileName);
                string issue = ValidateCustomShortcuts(imported.Shortcuts);
                if (issue.Length != 0) { SettingsProblem(issue); return; }
                foreach (string key in imported.Options.Keys) {
                    string ignored;
                    if (Inix.tryGet("Options", key, out ignored)) {
                        SettingsProblem(JezykInterfejsu.Wybierz("An active EdSharp.inix overrides one of these settings. Nothing was imported.",
                            "Aktywny plik EdSharp.inix nadpisuje jedno z tych ustawień. Niczego nie zaimportowano.")); return;
                    }
                }
                string title = JezykInterfejsu.Wybierz("Import settings", "Importuj ustawienia");
                string backupNote = File.Exists(App.IniFile) ? JezykInterfejsu.Wybierz(
                    " A backup of your current settings will be kept.", " Program zachowa kopię dotychczasowych ustawień.") : "";
                string question = String.Format(JezykInterfejsu.Wybierz(
                    "Apply the preferences from this file ({0} entries) and replace your custom shortcuts ({1} entries)? Documents and history will not change.",
                    "Zastosować opcje z pliku (liczba wpisów: {0}) i zastąpić własne skróty (liczba wpisów: {1})? Dokumenty i historia się nie zmienią."),
                    imported.Options.Count, imported.Shortcuts.Count) + backupNote;
                if (MessageBox.Show(this, question, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                PortableSettings.Apply(App.IniFile, imported);
                Ini.FlushFile(App.IniFile);
                ApplyCustomShortcuts(imported.Shortcuts);
                AddMessage(JezykInterfejsu.Wybierz("Settings imported. Shortcuts are active. Restart EdSharpNG when convenient to apply all preferences.",
                    "Zaimportowano ustawienia. Skróty już działają. Przy następnym uruchomieniu EdSharpNG zastosuje wszystkie opcje."), true);
            } catch (InvalidDataException e) { SettingsProblem(e.Message); }
              catch (IOException) { SettingsImportFailed(); }
              catch (UnauthorizedAccessException) { SettingsImportFailed(); }
        }
    }

    void SettingsImportFailed() {
        SettingsProblem(JezykInterfejsu.Wybierz("Could not import settings.", "Nie udało się zaimportować ustawień."));
    }

    void ShowCurrentShortcutSummary() {
        var lines = shortcutItems.Values.Select(item => GetKeySummary(item)).OrderBy(row => row[0], StringComparer.CurrentCultureIgnoreCase);
        var text = new StringBuilder();
        foreach (var row in lines) text.AppendLine(row[0] + (row[1].Length > 0 ? ": " + row[1] : "") + (row[2].Length > 0 ? " — " + row[2] : ""));
        text.AppendLine().AppendLine(JezykInterfejsu.Wybierz("On the recent and favorite files lists: Ctrl+C names; Ctrl+Shift+C files; Alt+C append paths; Alt+Shift+P paths as text.",
            "Na listach Ostatnie i Ulubione: Ctrl+C nazwy; Ctrl+Shift+C pliki; Alt+C dopisz ścieżki; Alt+Shift+P ścieżki jako tekst."));
        Dialog.Show(JezykInterfejsu.Wybierz("Current shortcuts", "Bieżące skróty"), text.ToString());
    }
}
}
