using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace EdSharp {
    // A self-contained editor: the caller owns binding validation, persistence and
    // application of the saved shortcuts.
    internal sealed class ShortcutEditor : Form {
        internal sealed class Command {
            internal readonly string Id;
            internal readonly string Caption;
            internal readonly Keys DefaultKey;

            internal Command(string id, string caption, Keys defaultKey) {
                Id = id;
                Caption = caption;
                DefaultKey = defaultKey;
            }
        }

        readonly IList<Command> commands;
        readonly Dictionary<string, Keys> overrides;
        readonly Func<IDictionary<string, Keys>, string> validate;
        readonly Func<IDictionary<string, Keys>, string> save;
        readonly TextBox filter;
        readonly ListView commandList;
        readonly Button change;
        readonly Button remove;
        readonly Button restoreSelected;
        readonly Button restoreAll;
        readonly Label message;

        internal ShortcutEditor(IList<Command> commands, IDictionary<string, Keys> overrides,
            Func<IDictionary<string, Keys>, string> validate,
            Func<IDictionary<string, Keys>, string> save) {
            if (commands == null) throw new ArgumentNullException("commands");
            if (overrides == null) throw new ArgumentNullException("overrides");
            if (validate == null) throw new ArgumentNullException("validate");
            if (save == null) throw new ArgumentNullException("save");

            this.commands = commands;
            this.overrides = new Dictionary<string, Keys>(overrides, StringComparer.Ordinal);
            this.validate = validate;
            this.save = save;

            Text = T("Keyboard shortcuts", "Skróty klawiszowe");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(560, 370);
            Size = new Size(680, 490);
            MinimizeBox = false;
            MaximizeBox = true;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10);
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);

            Label introduction = new Label();
            introduction.AutoSize = true;
            introduction.MaximumSize = new Size(620, 0);
            introduction.Text = T("Choose a command, then change, remove, or restore its shortcut. Changes are saved only when you choose Save.",
                "Wybierz polecenie, a potem zmień, usuń albo przywróć jego skrót. Zmiany zostaną zapisane dopiero po wybraniu Zapisz.");
            layout.Controls.Add(introduction, 0, 0);

            FlowLayoutPanel filterLine = new FlowLayoutPanel();
            filterLine.AutoSize = true;
            filterLine.Dock = DockStyle.Fill;
            filterLine.FlowDirection = FlowDirection.LeftToRight;
            Label filterLabel = new Label();
            filterLabel.AutoSize = true;
            filterLabel.Text = T("&Filter commands:", "&Filtruj polecenia:");
            filterLabel.Margin = new Padding(0, 8, 6, 0);
            filter = new TextBox();
            filter.Name = "filter";
            filter.AccessibleName = T("Filter commands", "Filtruj polecenia");
            filter.AccessibleDescription = T("Type part of a command name to reduce the list.", "Wpisz część nazwy polecenia, aby zawęzić listę.");
            filter.Width = 340;
            filterLabel.TabIndex = 0;
            filter.TabIndex = 1;
            filterLabel.UseMnemonic = true;
            filterLabel.Click += delegate { filter.Focus(); };
            filter.TextChanged += delegate { RefreshList(SelectedId()); };
            filterLine.Controls.Add(filterLabel);
            filterLine.Controls.Add(filter);
            layout.Controls.Add(filterLine, 0, 1);

            commandList = new ListView();
            commandList.Name = "commands";
            commandList.AccessibleName = T("Commands and current shortcuts", "Polecenia i bieżące skróty");
            commandList.AccessibleDescription = T("Use Up and Down Arrow to browse commands. The second column is the current shortcut.",
                "Użyj strzałek w górę i w dół, aby przeglądać polecenia. Druga kolumna zawiera bieżący skrót.");
            commandList.View = View.Details;
            commandList.FullRowSelect = true;
            commandList.HideSelection = false;
            commandList.MultiSelect = false;
            commandList.Dock = DockStyle.Fill;
            commandList.Columns.Add(T("Command", "Polecenie"), 390);
            commandList.Columns.Add(T("Current shortcut", "Bieżący skrót"), 200);
            commandList.SelectedIndexChanged += delegate { UpdateButtons(); };
            commandList.DoubleClick += delegate { ChangeSelected(); };
            layout.Controls.Add(commandList, 0, 2);

            message = new Label();
            message.Name = "message";
            message.AccessibleName = T("Shortcut editor message", "Komunikat edytora skrótów");
            message.AutoSize = true;
            message.MaximumSize = new Size(620, 0);
            message.ForeColor = SystemColors.ControlText;
            layout.Controls.Add(message, 0, 3);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.AutoSize = true;
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.LeftToRight;
            change = NewButton("change", T("C&hange shortcut…", "Z&mień skrót…"));
            remove = NewButton("remove", T("R&emove shortcut", "&Usuń skrót"));
            restoreSelected = NewButton("restoreSelected", T("Restore se&lected default", "Przywróć &domyślny"));
            restoreAll = NewButton("restoreAll", T("Restore &all defaults", "Przywróć domyślne &wszystkie"));
            Button saveButton = NewButton("save", T("&Save", "Zapi&sz"));
            Button cancel = NewButton("cancel", T("Cancel", "Anuluj"));
            change.Click += delegate { ChangeSelected(); };
            remove.Click += delegate { RemoveSelected(); };
            restoreSelected.Click += delegate { RestoreSelected(); };
            restoreAll.Click += delegate { RestoreAll(); };
            saveButton.Click += delegate { Save(); };
            cancel.DialogResult = DialogResult.Cancel;
            actions.Controls.Add(change);
            actions.Controls.Add(remove);
            actions.Controls.Add(restoreSelected);
            actions.Controls.Add(restoreAll);
            actions.Controls.Add(saveButton);
            actions.Controls.Add(cancel);
            layout.Controls.Add(actions, 0, 4);
            CancelButton = cancel;

            RefreshList(null);
        }

        static string T(string en, string pl) { return JezykInterfejsu.Wybierz(en, pl); }

        Button NewButton(string name, string text) {
            Button button = new Button();
            button.Name = name;
            button.Text = text;
            button.AutoSize = true;
            button.UseMnemonic = true;
            return button;
        }

        string SelectedId() {
            if (commandList.SelectedItems.Count != 0) return commandList.SelectedItems[0].Tag as string;
            return commandList.FocusedItem == null ? null : commandList.FocusedItem.Tag as string;
        }

        Command SelectedCommand() {
            string id = SelectedId();
            if (id == null) return null;
            foreach (Command command in commands)
                if (String.Equals(command.Id, id, StringComparison.Ordinal)) return command;
            return null;
        }

        Keys EffectiveKey(Command command) {
            Keys value;
            return overrides.TryGetValue(command.Id, out value) ? value : command.DefaultKey;
        }

        string ShortcutText(Keys key) {
            return key == Keys.None ? T("No shortcut", "Brak skrótu") : Util.KeyToSpoken(key);
        }

        void RefreshList(string selectedId) {
            if (selectedId == null) selectedId = SelectedId();
            commandList.BeginUpdate();
            commandList.Items.Clear();
            string needle = filter == null ? "" : filter.Text.Trim();
            foreach (Command command in commands) {
                if (needle.Length > 0 && command.Caption.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0) continue;
                ListViewItem item = new ListViewItem(command.Caption);
                item.SubItems.Add(ShortcutText(EffectiveKey(command)));
                item.Tag = command.Id;
                commandList.Items.Add(item);
                if (String.Equals(command.Id, selectedId, StringComparison.Ordinal)) item.Selected = true;
            }
            commandList.EndUpdate();
            UpdateButtons();
        }

        void UpdateButtons() {
            Command command = SelectedCommand();
            bool selected = command != null;
            change.Enabled = selected;
            remove.Enabled = selected && EffectiveKey(command) != Keys.None;
            restoreSelected.Enabled = selected && overrides.ContainsKey(command.Id);
            restoreAll.Enabled = overrides.Count > 0;
        }

        IDictionary<string, Keys> SnapshotWith(string id, Keys key) {
            Dictionary<string, Keys> copy = new Dictionary<string, Keys>(overrides, StringComparer.Ordinal);
            copy[id] = key;
            return copy;
        }

        void ChangeSelected() {
            Command command = SelectedCommand();
            if (command == null) return;
            string correction = "";
            while (true) {
                using (ShortcutCaptureDialog capture = new ShortcutCaptureDialog(command.Caption, EffectiveKey(command), correction)) {
                    if (capture.ShowDialog(this) != DialogResult.OK) return;
                    IDictionary<string, Keys> candidate = SnapshotWith(command.Id, capture.CapturedShortcut);
                    string error = validate(candidate);
                    if (String.IsNullOrEmpty(error)) {
                        overrides[command.Id] = capture.CapturedShortcut;
                        message.Text = "";
                        RefreshList(command.Id);
                        commandList.Focus();
                        return;
                    }
                    correction = error;
                    message.Text = error;
                    MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        void RemoveSelected() {
            Command command = SelectedCommand();
            if (command == null) return;
            overrides[command.Id] = Keys.None;
            message.Text = "";
            RefreshList(command.Id);
            commandList.Focus();
        }

        void RestoreSelected() {
            Command command = SelectedCommand();
            if (command == null) return;
            Dictionary<string, Keys> candidate = new Dictionary<string, Keys>(overrides, StringComparer.Ordinal);
            candidate.Remove(command.Id);
            string error = validate(candidate);
            if (!String.IsNullOrEmpty(error)) {
                ShowError(error);
                return;
            }
            overrides.Remove(command.Id);
            message.Text = "";
            RefreshList(command.Id);
            commandList.Focus();
        }

        void RestoreAll() {
            Dictionary<string, Keys> candidate = new Dictionary<string, Keys>(overrides, StringComparer.Ordinal);
            foreach (Command command in commands) candidate.Remove(command.Id);
            string error = validate(candidate);
            if (!String.IsNullOrEmpty(error)) {
                ShowError(error);
                return;
            }
            foreach (Command command in commands) overrides.Remove(command.Id);
            message.Text = "";
            RefreshList(SelectedId());
            commandList.Focus();
        }

        void Save() {
            IDictionary<string, Keys> snapshot = new Dictionary<string, Keys>(overrides, StringComparer.Ordinal);
            string error = validate(snapshot);
            if (String.IsNullOrEmpty(error)) error = save(snapshot);
            if (!String.IsNullOrEmpty(error)) {
                ShowError(error);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        void ShowError(string error) {
            message.Text = error;
            MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        protected override bool ProcessDialogKey(Keys keyData) {
            if (keyData == Keys.Enter) {
                if (commandList.ContainsFocus) { ChangeSelected(); return true; }
                if (filter.Focused) return true;
            }
            return base.ProcessDialogKey(keyData);
        }
    }

    internal sealed class ShortcutCaptureDialog : Form {
        readonly Label pressed;
        internal Keys CapturedShortcut { get; private set; }

        internal ShortcutCaptureDialog(string caption, Keys current) : this(caption, current, "") { }

        internal ShortcutCaptureDialog(string caption, Keys current, string correction) {
            Text = T("Change shortcut", "Zmień skrót");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(500, 170);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10);
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);

            Label command = new Label();
            command.AutoSize = true;
            command.Text = T("Command: ", "Polecenie: ") + caption;
            layout.Controls.Add(command, 0, 0);

            Label currentLabel = new Label();
            currentLabel.AutoSize = true;
            currentLabel.Text = T("Current shortcut: ", "Bieżący skrót: ") + ShortcutText(current);
            layout.Controls.Add(currentLabel, 0, 1);

            pressed = new Label();
            pressed.Name = "capturedShortcut";
            pressed.AccessibleName = T("Captured shortcut", "Przechwycony skrót");
            pressed.AutoSize = true;
            pressed.MaximumSize = new Size(470, 0);
            pressed.Text = String.IsNullOrEmpty(correction)
                ? T("Press the new shortcut now. Press Escape to cancel.", "Naciśnij teraz nowy skrót. Naciśnij Escape, aby anulować.")
                : correction + Environment.NewLine + T("Press another shortcut now. Press Escape to cancel.", "Naciśnij inny skrót. Naciśnij Escape, aby anulować.");
            layout.Controls.Add(pressed, 0, 2);

            Button cancel = new Button();
            cancel.Name = "cancelCapture";
            cancel.Text = T("Cancel", "Anuluj");
            cancel.DialogResult = DialogResult.Cancel;
            cancel.AutoSize = true;
            layout.Controls.Add(cancel, 0, 3);
            CancelButton = cancel;
        }

        static string T(string en, string pl) { return JezykInterfejsu.Wybierz(en, pl); }

        static string ShortcutText(Keys key) {
            return key == Keys.None ? T("No shortcut", "Brak skrótu") : Util.KeyToSpoken(key);
        }

        static bool IsModifierOnly(Keys code) {
            return code == Keys.None || code == Keys.ControlKey || code == Keys.LControlKey || code == Keys.RControlKey
                || code == Keys.ShiftKey || code == Keys.LShiftKey || code == Keys.RShiftKey
                || code == Keys.Menu || code == Keys.LMenu || code == Keys.RMenu;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
            Keys code = keyData & Keys.KeyCode;
            if (code == Keys.Tab || code == Keys.Escape || IsModifierOnly(code)) return base.ProcessCmdKey(ref msg, keyData);
            CapturedShortcut = keyData & (Keys.KeyCode | Keys.Modifiers);
            pressed.Text = T("Captured shortcut: ", "Przechwycony skrót: ") + ShortcutText(CapturedShortcut);
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }
    }
}
