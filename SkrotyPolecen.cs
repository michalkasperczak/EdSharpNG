using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace EdSharp {
internal static class ShortcutBindings {
    // New bindings must not take over text entry, native editing, navigation,
    // menu access keys or the fixed contextual gestures. Existing defaults are exempt.
    static bool IsAssignable(Keys key) {
        Keys code = key & Keys.KeyCode, mods = key & Keys.Modifiers;
        if ((mods & ~(Keys.Control | Keys.Alt | Keys.Shift)) != 0 || (mods & (Keys.Control | Keys.Alt)) == (Keys.Control | Keys.Alt)) return false;
        if (code >= Keys.F1 && code <= Keys.F12) {
            if (key == Keys.F7 || key == Keys.F10 || code == Keys.F4 && mods == Keys.Alt
                || code == Keys.F6 && (mods & Keys.Control) != 0
                || key == (Keys.Alt | Keys.F10) || key == (Keys.Shift | Keys.F10)) return false;
            return true;
        }
        if (code < Keys.A || code > Keys.Z) return false;
        if (key == (Keys.Alt | Keys.Shift | Keys.P) || key == (Keys.Control | Keys.Shift | Keys.C)
            || key == (Keys.Control | Keys.Shift | Keys.Z)) return false;
        if (mods == Keys.Control && "ACHVWXYZ".IndexOf((char)code) >= 0) return false;
        return mods == Keys.Control || mods == (Keys.Control | Keys.Shift) || mods == (Keys.Alt | Keys.Shift);
    }

    internal static string Validate(IDictionary<string, Keys> defaults, ISet<string> fixedCommands,
        IDictionary<string, Keys> custom, Func<string, string> caption) {
        foreach (var binding in custom) {
            Keys defaultKey;
            if (!defaults.TryGetValue(binding.Key, out defaultKey))
                return JezykInterfejsu.Wybierz("This file contains an unknown command.", "Plik zawiera nieznane polecenie.");
            if (fixedCommands.Contains(binding.Key))
                return String.Format(JezykInterfejsu.Wybierz("The shortcut for {0} cannot be changed.", "Nie można zmienić skrótu polecenia {0}."), caption(binding.Key));
            if (binding.Value != Keys.None && binding.Value != defaultKey && !IsAssignable(binding.Value))
                return String.Format(JezykInterfejsu.Wybierz("{0} is reserved or is not supported as a custom shortcut.", "{0}: ten skrót jest zastrzeżony albo nie można go przypisać."), Util.KeyToSpoken(binding.Value));
        }
        var used = new Dictionary<Keys, string>();
        foreach (var entry in defaults) {
            Keys chord;
            if (!custom.TryGetValue(entry.Key, out chord)) chord = entry.Value;
            if (chord == Keys.None) continue;
            string previous;
            if (used.TryGetValue(chord, out previous))
                return String.Format(JezykInterfejsu.Wybierz("{0} is already assigned: {1} and {2}.", "{0} jest już przypisany: {1} i {2}."), Util.KeyToSpoken(chord), caption(previous), caption(entry.Key));
            used.Add(chord, entry.Key);
        }
        return "";
    }
}
}
