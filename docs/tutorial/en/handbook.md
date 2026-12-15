# EdSharpNG 5.0.148 offline handbook — DRAFT of the new PL/EN menu

> **Unpublished DRAFT.** This handbook describes the frozen target PL/EN menu model, not Michał's installed release. It does not claim that the exercises were run in the GUI or measured with live NVDA. Work in a new file or an exercise copy, never in your own document.

<!-- lesson: document-save -->
## 1. Document and save

**Goal.** Create a small Markdown document and keep it under your own name.

1. Press `Ctrl+N`, type a title and two sentences.
2. Press `Ctrl+Shift+S`, choose an exercise folder and name it `note.md`.
3. Add a third sentence and press `Ctrl+S`.

**Expected result.** A separate `note.md` contains three sentences. `Ctrl+S` saves the current document and `Ctrl+Shift+S` asks for a new name.

**Safe return.** `Ctrl+Z` reverses the last edit; closing without saving can discard unsaved changes. This is not a replacement for your own file copy.

Exercise: [01 — document and save](exercises/01-document-and-save.md).

<!-- lesson: selection-search -->
## 2. Selection and search

**Goal.** Select two lines without a mouse and find a repeated word.

1. Put the caret before the first line and press `F8`.
2. Move to the end of the range and press `Shift+F8`.
3. Use `Ctrl+F`, then `F3` or `Shift+F3`.

**Expected result.** The selection runs from the `F8` point to the caret; search does not alter text. `Alt+F3` searches text at the caret or selection.

**Safe return.** `Ctrl+Shift+F8` restores the previous range and `Alt+Shift+F8` returns to the original `F8` point; after selecting upward, that point can be the lower end of the range.

Exercise: [02 — selection and search](exercises/02-selection-and-search.md).

<!-- lesson: markdown-preview -->
F7 – check the selection or the text from the cursor to the end.

Escape – close the spelling list. If you made no replacements, the original selection returns. When correcting a word from the list, the first press returns to the list.

F6 – open the heading tree after returning to the editor.

## 3. Markdown and preview

**Goal.** Write a heading, list, and link, then check preview.

1. In an `.md` file type `# Meeting`, a blank line, and `- coffee`.
2. Use `Escape` for the text Markdown preview; a second `Escape` returns to editing. Ctrl+Down and Ctrl+Up skip empty lines in preview. In the editor, blank lines separate paragraphs. Use the arrow keys alone to check the spacing. Press F6 for the heading tree. Enter jumps to a heading. Escape closes the tree and remembers your choice until the text changes. Ctrl+Page Down and Ctrl+Page Up visit headings. Add Shift for the same level. Shift+F6 moves between a contents entry and its chapter. Ctrl+B sets a bookmark. Use Shift+Page Down or Shift+Page Up to move between bookmarks, or press Alt+B. With one available bookmark you jump straight to it. With several you get a list. Press Left to hear a line without moving, Enter to jump, Escape to cancel or Delete to remove the bookmark. While the document stays open, EdSharp tries to follow the text at a newly set bookmark. If that text disappears or occurs twice, the jump may be unavailable. Reopening the file uses saved positions, so an old bookmark can lead to different text after edits. Ctrl+Shift+B names a bookmark and Alt+Shift+B lists named bookmarks. In editing mode Ctrl+F6 lists links. Type the first letters or use Ctrl+J to find part of a name. F3 and Shift+F3 repeat the search in either direction. In preview use F7 for elements, or H for headings, K for links, L for lists, I for items and T for tables. Add Shift to move backwards.
3. After saving, use `F5` or target-menu **View > Preview Markdown in Web Browser**.

**Expected result.** `Escape` opens a text `MarkdownReviewTextBox`, not a WebView. `F5` opens the saved document in the default browser. **View** also starts with **Word Wrap** and **Unwrap**.

**Safe return.** `Escape` leaves preview; `Ctrl+Z` after returning reverses only a text edit.

Exercise: [03 — Markdown and preview](exercises/03-markdown-and-preview.md).

<!-- lesson: tasks-tables -->
## 4. Tasks and tables

**Goal.** Create a checklist and a small table in a new file.

1. Use `Ctrl+Shift+F2` to create a task list.
2. Press `Ctrl+Shift+X` to change a task; `Alt+Shift+F2` reports progress.
3. Use `Ctrl+Shift+T`, supply wizard data, and confirm with `Ctrl+Enter`.

**Expected result.** In target **Review > Tasks**, the dynamic command says **Mark as Done** or **Mark as Not Done**. Help and the command palette use the neutral name **Toggle Task Completion**. After toggling, the application announces **Done** or **Not Done**. The table is in the current document; target menu location is **Insert > Insert Table…**.

**Safe return.** `Ctrl+Z` reverses the latest operation only in the exercise file.

Exercise: [04 — tasks and table](exercises/04-tasks-and-table.md).

<!-- lesson: snippets -->
## 5. Snippets: durable folder, ZIP, and expansion

**Goal.** Choose one durable library folder, save and insert a snippet, then safely export or import a ZIP.

1. Press `Ctrl+,`. In target **Settings > Configuration Options…**, choose **Snippet library folder** and use **Browse…** to select an existing durable folder, such as a folder in your documents. Confirm the change.
2. Select test text and use `Alt+S` (**Save Snippet…**). Insert with `Alt+V` (**Insert Snippet…**) and open for editing with `Alt+Shift+V` (**Edit Snippet…**).
3. Type a name fragment immediately before the caret and use `Ctrl+Shift+Space` (**Expand Snippet**).
4. In **Tools > Snippets**, choose **Export Snippet Library…**, save a ZIP outside the library, then use **Import Snippet Library…** with a test ZIP.

**Expected result.** The same folder serves saving, inserting, editing, tokens, and manual expansion. An empty setting uses the existing `Snippets\Default`; an explicit unavailable folder reports an error and does not silently fall back. Expansion prefers an exact name, then a prefix, then a middle/end fragment; several results require a choice. ZIP import asks how to handle conflicts: skip, keep both, or replace with backup. Export creates a ZIP, not another library tree.

**Safe return.** `Ctrl+Z` reverses insertion in the current document. Keep your own folder copy before import; canceling a dialog should not modify files. `Ctrl+Space` still selects a non-blank chunk; it does not expand a snippet.

Exercise: [05 — snippets](exercises/05-snippets.md).

<!-- lesson: lists -->
## 6. List operations

**Goal.** Work on selected lines and compare two lists.

1. Select a range and use `Alt+Shift+O`, `Alt+Shift+Z`, or `Alt+Shift+K`.
2. For a comparison, put the caret so the first list is above the current row and the second begins at it.
3. Use `Alt+Shift+G` or `Alt+Shift+Q`.

**Expected result.** Sorting and deduplication ignore case and retain the first spelling. Two-list comparisons retain first-list order and duplicates but are case-sensitive. The target location is **Tools > Text Transformations**.

**Safe return.** Work in a copy; `Ctrl+Z` reverses the latest text change.

Exercise: [06 — lists](exercises/06-lists.md).

<!-- lesson: transform-files -->
## 7. Transform Files: copies and Test first

**Goal.** Run a find-and-replace job only on copied files.

1. Prepare copies in a separate folder and a document containing their full paths, one per line.
2. Use `Alt+=` or **Tools > Text Transformations > Transform Files**, then choose an `.inix` job.
3. Choose **Test** first, and only then **Run** or **Verbose**.

**Expected result.** **Test** counts matches without writing. **Run** writes matching files. **Verbose** also writes files and reports sections and match counts. `Extract=true` collects matches to the clipboard without modifying files.

**Safe return.** No complete Undo or multi-file rollback is promised. Keep your own copy before `Run` or `Verbose`; if needed, delete only the copy folder and restore it from backup.

Exercise: [07 — Transform Files](exercises/07-transform-files.md).

<!-- lesson: updates-settings-and-file-lists -->
## 8. Verified updates, recovery, settings, and file lists

**Goal.** Know which protection applies to an update, a crash, or a move to another computer, and move quickly through a file list without changing its other keys.

### Offline help

`Help > Documentation` (`F1`) opens the installed local `EdSharp.htm`. `Help > Tutorial` (`Ctrl+Alt+F1`) opens this offline handbook from `docs\tutorial\html`: `pl\podrecznik.html` for a Polish interface or `en\handbook.html` for English. These pages use no network resources. The existing Start-menu **EdSharpNG Tutorial** shortcut still points to the separate legacy `Tutorial.htm`; use `Help > Tutorial` for this paired handbook.

### Verified program update and recovery

`F11` (**Help > Elevate Version**) is the manual update route. EdSharp downloads the installer, checks its published SHA-256 checksum, and does not start it when that check fails. Before an accepted update closes the application, EdSharp creates a one-use update checkpoint of the open documents, including their text, selection, and bookmarks, so it can restore that work after the update.

The Configuration Options setting **Automatically install a verified update at the next normal start** is off by default. When enabled, EdSharp may download and verify a newer installer in the background. It starts only a prepared, verified package at a later ordinary start, before a document is opened. A recovery start and a file opened from the command line never trigger that automatic installation.

This update checkpoint is for one update only, not a general document archive or a portable profile backup. Keep your own copies of important documents.

`Settings > Work Continuity` is separate. Its **Restore open files and cursor positions on startup** option restores the previous session. **Auto save a recovery copy of unsaved changes** stores a recovery copy in EdSharp's data folder; it does not write over your own document on disk. It is for recovery after a crash, restart, or power cut, not a backup of every document, every previous version, or the whole profile.

For a separate manual backup, close EdSharp and copy `%APPDATA%\EdSharp` to a safe location. Also back up your documents and any snippet folders or configuration files kept elsewhere; copying the profile does not copy files outside it. To restore the profile on the same computer, close EdSharp first and keep a copy of the current profile before replacing it.

### Portable settings are not recovery data

Use `Settings > Export Settings ...` to create `EdSharpNG-settings.json` outside the EdSharpNG profile, and `Settings > Import Settings ...` to apply it on another installation. The JSON contains selected interface preferences and custom shortcut overrides. Import replaces those shortcuts and keeps a backup of the current settings when a settings file exists; the imported shortcuts are active immediately, while some preferences apply after the next restart.

The JSON is not a live copy of the profile. It does **not** export documents, document history, `Data`, `Recent`, `Favorites`, `Tokens`, session/recovery data, diagnostic logs, or the automatic-install choice. Import likewise leaves documents and history unchanged. If an active `EdSharp.inix` overrides an imported option, EdSharp imports nothing; review the active configuration before trying again.

### Quick name-prefix navigation in pickers

In **Recent Files ...** (`Alt+R`) and **List Favorites ...** (`Alt+L`), type a name prefix to move the selection. For example, type `A` and then `U` promptly to select `Audio...`. These file lists match the actual file name (the basename), not its folder path or a decorative list row. The same prefix navigation is available in ordinary Lbc pickers.

If the longer prefix no longer matches, pressing the same letter again retains the familiar one-letter cycling. `Ctrl+J` remains the case-insensitive substring alternative: enter a fragment, then use `F3` for the next match or `Shift+F3` for the previous one. Control/Alt commands and text-editing keys keep their existing behavior.

**Safe return.** `Escape` closes a picker without choosing. Do not treat recovery copies, an update checkpoint, or `EdSharpNG-settings.json` as the only copy of work you need to keep.

## Boundaries of this DRAFT

This content comes from the frozen 210-command menu model. It does not prove final integration, the installer, live GUI shortcut routing, or NVDA speech. Removed commands — Styles, Copy All, Alternate Menu, Clear Favorite, Topic/Alt+T, Read All/Alt+F8, Read Clipboard/Alt+apostrophe, Env Vars editor, and Speech Log — are neither restored nor documented.
