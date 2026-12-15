# NVDA appModule for EdSharpNG
# - Adds native NVDA spelling error reporting for the EdSharpNG editor control.
# - Uses Windows Spell Checking API (MsSpellCheckingFacility) and injects `invalid-spelling`
#   format changes into TextInfo so NVDA can announce errors in the user's language.

from __future__ import annotations

from collections import OrderedDict
import ctypes
from ctypes import wintypes
import locale
from typing import List, Optional, Tuple

import appModuleHandler
import config
import controlTypes
from logHandler import log
import textInfos

try:
	import ui
except Exception:
	ui = None

try:
	import languageHandler
except Exception:
	languageHandler = None


try:
	from ctypes import POINTER, c_byte, c_ulong, c_wchar_p

	from comtypes import COMError, GUID, HRESULT, IUnknown, COMMETHOD
	import comtypes.client

	_COMTYPES_OK = True
except Exception:  # NVDA always has comtypes, but keep the module safe.
	_COMTYPES_OK = False


if _COMTYPES_OK:

	class ISpellingError(IUnknown):
		_iid_ = GUID("{B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3}")
		_methods_ = [
			COMMETHOD([], HRESULT, "get_StartIndex", (["out"], POINTER(c_ulong), "val")),
			COMMETHOD([], HRESULT, "get_Length", (["out"], POINTER(c_ulong), "val")),
			COMMETHOD([], HRESULT, "get_CorrectiveAction", (["out"], POINTER(c_ulong), "val")),
			COMMETHOD([], HRESULT, "get_Replacement", (["out"], POINTER(c_wchar_p), "val")),
		]


	class IEnumSpellingError(IUnknown):
		_iid_ = GUID("{803E3BD4-2828-4410-8290-418D1D73C762}")
		_methods_ = [
			COMMETHOD(
				[],
				HRESULT,
				"Next",
				(["out"], POINTER(POINTER(ISpellingError)), "val"),
			),
		]


	class ISpellChecker(IUnknown):
		_iid_ = GUID("{B6FD0B71-E2BC-4653-8D05-F197E412770B}")
		_methods_ = [
			COMMETHOD([], HRESULT, "get_LanguageTag", (["out"], POINTER(c_wchar_p), "val")),
			COMMETHOD(
				[],
				HRESULT,
				"Check",
				(["in"], c_wchar_p, "text"),
				(["out"], POINTER(POINTER(IEnumSpellingError)), "val"),
			),
			COMMETHOD([], HRESULT, "Suggest", (["in"], c_wchar_p, "word"), (["out"], POINTER(c_ulong), "val")),
			COMMETHOD([], HRESULT, "Add", (["in"], c_wchar_p, "word")),
			COMMETHOD([], HRESULT, "Ignore", (["in"], c_wchar_p, "word")),
			COMMETHOD([], HRESULT, "AutoCorrect", (["in"], c_wchar_p, "from"), (["in"], c_wchar_p, "to")),
			COMMETHOD([], HRESULT, "GetOptionValue", (["in"], c_wchar_p, "option_id"), (["out"], POINTER(c_byte), "val")),
			COMMETHOD([], HRESULT, "get_OptionIds", (["out"], POINTER(c_ulong), "val")),
			COMMETHOD([], HRESULT, "get_Id", (["out"], POINTER(c_wchar_p), "val")),
			COMMETHOD([], HRESULT, "get_LocalizedName", (["out"], POINTER(c_wchar_p), "val")),
			COMMETHOD([], HRESULT, "add_SpellCheckerChanged", (["in"], POINTER(c_ulong), "handler"), (["out"], POINTER(c_ulong), "event_cookie")),
			COMMETHOD([], HRESULT, "remove_SpellCheckerChanged", (["in"], c_ulong, "event_cookie")),
			COMMETHOD([], HRESULT, "GetOptionDescription", (["in"], c_wchar_p, "optionId"), (["out"], POINTER(c_ulong), "val")),
			COMMETHOD(
				[],
				HRESULT,
				"ComprehensiveCheck",
				(["in"], c_wchar_p, "text"),
				(["out"], POINTER(POINTER(IEnumSpellingError)), "val"),
			),
		]


	class ISpellCheckerFactory(IUnknown):
		_iid_ = GUID("{8E018A9D-2415-4677-BF08-794EA61F94BB}")
		_methods_ = [
			COMMETHOD([], HRESULT, "get_SupportedLanguages", (["out"], POINTER(c_ulong), "val")),
			COMMETHOD([], HRESULT, "IsSupported", (["in"], c_wchar_p, "languageTag"), (["out"], POINTER(c_ulong), "val")),
			COMMETHOD(
				[],
				HRESULT,
				"CreateSpellChecker",
				(["in"], c_wchar_p, "languageTag"),
				(["out"], POINTER(POINTER(ISpellChecker)), "val"),
			),
		]


	CLSID_SpellCheckerFactory = GUID("{7AB36653-1796-484B-BDFA-E74F1DB7C1DC}")


def _guessDefaultLanguageTag() -> Optional[str]:
	lang = None
	if languageHandler is not None:
		try:
			lang = languageHandler.getLanguage()
		except Exception:
			lang = None
	if not lang:
		try:
			lang, _enc = locale.getdefaultlocale()  # e.g. "pl_PL"
		except Exception:
			lang = None
	if not lang:
		return None
	return lang.replace("_", "-")


def _normalizeLanguageTag(languageTag: Optional[str]) -> Optional[str]:
	if not languageTag:
		return None
	tag = languageTag.strip()
	if not tag:
		return None
	# NVDA sometimes returns locales like "pl_PL"; Windows spellcheck expects BCP-47 ("pl-PL").
	return tag.replace("_", "-")


def _pythonRanges(text, ranges):
	"""Convert sorted Windows UTF-16 ranges to TextInfo string indices."""
	if not ranges or not any(ord(ch) > 0xffff for ch in text):
		return ranges
	offset = index = 0
	converted = []
	for start, length in ranges:
		end = start + length
		while index < len(text) and offset < start:
			offset += 2 if ord(text[index]) > 0xffff else 1
			index += 1
		first = index
		while index < len(text) and offset < end:
			offset += 2 if ord(text[index]) > 0xffff else 1
			index += 1
		if index > first:
			converted.append((first, index-first))
	return converted


def _injectInvalidSpelling(
	items: textInfos.TextInfo.TextWithFieldsT,
	spellingRanges: List[Tuple[int, int]],
) -> textInfos.TextInfo.TextWithFieldsT:
	"""Inject `invalid-spelling` formatChange commands into an existing TextWithFields list.

	spellingRanges: list of (start, length) ranges over the concatenated text content.
	"""
	if not spellingRanges:
		return items

	events: List[Tuple[int, bool]] = []
	for start, length in spellingRanges:
		if length <= 0:
			continue
		end = start + length
		if end <= start:
			continue
		events.append((start, True))
		events.append((end, False))
	events.sort(key=lambda x: (x[0], 0 if x[1] is False else 1))
	if not events:
		return items

	out: textInfos.TextInfo.TextWithFieldsT = []
	eventIndex = 0
	offset = 0
	spelling = False
	currentFormat = textInfos.FormatField()
	hasCurrentFormat = False

	def _makeFormatField() -> textInfos.FormatField:
		ff = textInfos.FormatField()
		if hasCurrentFormat:
			ff.update(currentFormat)
		ff["invalid-spelling"] = spelling
		return ff

	for item in items:
		if isinstance(item, textInfos.FieldCommand) and item.command == "formatChange":
			hasCurrentFormat = True
			currentFormat = item.field or textInfos.FormatField()
			out.append(textInfos.FieldCommand("formatChange", _makeFormatField()))
			continue
		if isinstance(item, str):
			s = item
			while eventIndex < len(events):
				at, value = events[eventIndex]
				rel = at - offset
				if rel < 0:
					eventIndex += 1
					continue
				if rel > len(s):
					break
				if rel > 0:
					out.append(s[:rel])
					s = s[rel:]
					offset += rel
				spelling = value
				out.append(textInfos.FieldCommand("formatChange", _makeFormatField()))
				eventIndex += 1
			if s:
				out.append(s)
				offset += len(s)
		else:
			out.append(item)

	return out


if _COMTYPES_OK:

	class _SpellCheckEngine:
		_MAX_TEXT = 10000
		_CACHE_SIZE = 256

		def __init__(self):
			self._factory: Optional[ISpellCheckerFactory] = None
			self._factoryFailed = False
			self._spellCheckers = {}
			self._unsupported = set()
			self._cache: "OrderedDict[Tuple[str, str], List[Tuple[int, int]]]" = OrderedDict()

		def _getFactory(self) -> Optional[ISpellCheckerFactory]:
			if self._factoryFailed:
				return None
			if self._factory is not None:
				return self._factory
			try:
				self._factory = comtypes.client.CreateObject(CLSID_SpellCheckerFactory, interface=ISpellCheckerFactory)
				return self._factory
			except Exception:
				self._factoryFailed = True
				log.warning("EdSharpNG spellcheck: SpellCheckerFactory not available", exc_info=True)
				return None

		def _getSpellChecker(self, languageTag: Optional[str]) -> Optional[ISpellChecker]:
			factory = self._getFactory()
			if not factory:
				return None

			lang = _normalizeLanguageTag(languageTag) or (_guessDefaultLanguageTag() or "")
			if not lang:
				return None

			if lang in self._spellCheckers:
				return self._spellCheckers[lang]

			# Some sources provide "pl" rather than "pl-PL". Try both.
			langCandidates = [lang]
			if "-" in lang:
				langCandidates.append(lang.split("-", 1)[0])
			else:
				# Try upgrading "pl" -> "pl-PL" based on current locale.
				defaultLang = _guessDefaultLanguageTag()
				if defaultLang and defaultLang.lower().startswith(lang.lower() + "-"):
					langCandidates.append(defaultLang)

			# A WinForms language run can refer to an unavailable Windows
			# dictionary. Try the reader language only after native choices.
			default = _guessDefaultLanguageTag()
			if default:
				langCandidates.extend([default, default.split("-", 1)[0]])
			for candidate in dict.fromkeys(langCandidates):
				if candidate in self._spellCheckers:
					return self._spellCheckers[candidate]
				if candidate in self._unsupported:
					continue
				try:
					if not factory.IsSupported(candidate):
						self._unsupported.add(candidate)
						continue
					checker = factory.CreateSpellChecker(candidate)
					if not checker:
						continue
					self._spellCheckers[candidate] = checker
					return checker
				except Exception:
					continue

			return None

		def check(self, text: str, languageTag: Optional[str]) -> List[Tuple[int, int]]:
			if not text:
				return []
			if len(text) > self._MAX_TEXT:
				return []
			if not any(ch.isalpha() for ch in text):
				return []

			langKey = _normalizeLanguageTag(languageTag) or (_guessDefaultLanguageTag() or "")
			cacheKey = (langKey, text)
			if cacheKey in self._cache:
				self._cache.move_to_end(cacheKey)
				return self._cache[cacheKey]

			checker = self._getSpellChecker(langKey)
			if not checker:
				return []

			try:
				enumErrors = checker.ComprehensiveCheck(text)
			except Exception:
				try:
					enumErrors = checker.Check(text)
				except Exception:
					return []

			ranges: List[Tuple[int, int]] = []
			try:
				while True:
					try:
						err = enumErrors.Next()
					except COMError:
						break
					if not err:
						break
					start = int(err.get_StartIndex())
					length = int(err.get_Length())
					if start >= 0 and length > 0:
						ranges.append((start, length))
			except Exception:
				log.warning("EdSharpNG spellcheck: enumeration failed", exc_info=True)
				ranges = []

			ranges.sort(key=lambda x: x[0])
			merged: List[Tuple[int, int]] = []
			for start, length in ranges:
				end = start + length
				if not merged:
					merged.append((start, end))
					continue
				prevStart, prevEnd = merged[-1]
				if start <= prevEnd:
					merged[-1] = (prevStart, max(prevEnd, end))
				else:
					merged.append((start, end))

			result: List[Tuple[int, int]] = [(s, e - s) for s, e in merged if e > s]

			result = _pythonRanges(text, result)
			self._cache[cacheKey] = result
			self._cache.move_to_end(cacheKey)
			while len(self._cache) > self._CACHE_SIZE:
				self._cache.popitem(last=False)
			return result


	_spellEngine = _SpellCheckEngine()


class _EdSharpTextInfoMixin:
	def getTextWithFields(self, formatConfig=None):
		items = super().getTextWithFields(formatConfig=formatConfig)
		if items is None:
			return []
		if not items:
			return items
		if not formatConfig:
			formatConfig = config.conf["documentFormatting"]
		if not formatConfig.get("reportSpellingErrors2", formatConfig.get("reportSpellingErrors", False)):
			return items
		if not _COMTYPES_OK:
			return items

		lang = None
		try:
			# Check each language run separately. A paragraph marker or a
			# leading format change may have a different language from the text.
			ranges = []
			position = 0
			run = []
			runLang = None
			length = 0
			for item in items:
				if isinstance(item, textInfos.FieldCommand) and item.command == "formatChange":
					lang = (item.field or {}).get("language") or lang
				elif isinstance(item, str) and item:
					length += len(item)
					if length > _spellEngine._MAX_TEXT:
						return items
					if run and lang != runLang:
						part = "".join(run)
						ranges.extend((position+i, n) for i, n in _spellEngine.check(part, runLang))
						position += len(part)
						run = []
					runLang = lang
					run.append(item)
			if run:
				ranges.extend((position+i, n) for i, n in _spellEngine.check("".join(run), runLang))
			if not ranges:
				return items
			global _injectionLogged
			if not _injectionLogged:
				_injectionLogged = True
				log.info("EdSharpNG spellcheck: spelling errors injected")
			return _injectInvalidSpelling(items, ranges)
		except Exception:
			log.warning("EdSharpNG spellcheck: failed to inject spelling errors", exc_info=True)
			return items


_overlayLogged = False
_injectionLogged = False
_fallbackLogged = 0


_SYNONYM_PROPERTY = "EdSharpNG.SynonymView"
_SYNONYM_DETAILS_TEXT = 1
_SYNONYM_FORMS_LIST = 2
_SYNONYM_MAIN_LIST = 3
_SYNONYM_DETAILS_FORM = 11
_SYNONYM_FORMS_FORM = 12
_SYNONYM_MAIN_FORM = 13

try:
	_GetPropW = ctypes.WinDLL("user32", use_last_error=True).GetPropW
	_GetPropW.argtypes = (wintypes.HWND, wintypes.LPCWSTR)
	_GetPropW.restype = wintypes.HANDLE
except Exception:
	_GetPropW = None


def _windowTag(obj, appModule) -> int:
	"""Return only the explicit synonym-view tag for this app's process."""
	try:
		if getattr(obj, "appModule", appModule) is not appModule:
			return 0
		appProcessID = getattr(appModule, "processID", None)
		objectProcessID = getattr(obj, "processID", None)
		if appProcessID is not None and objectProcessID is not None and appProcessID != objectProcessID:
			return 0
		hwnd = int(getattr(obj, "windowHandle", 0) or 0)
		if not hwnd or _GetPropW is None:
			return 0
		value = _GetPropW(wintypes.HWND(hwnd), _SYNONYM_PROPERTY)
		if hasattr(value, "value"):
			value = value.value
		return int(value or 0)
	except Exception:
		return 0


def _hasRole(obj, roleName: str) -> bool:
	try:
		return getattr(obj, "role", None) == getattr(controlTypes.Role, roleName)
	except Exception:
		return False


def _taggedAncestor(obj, appModule, expectedTag):
	"""Find a directly tagged accessible ancestor without using names or titles."""
	expectedTags = (expectedTag,) if isinstance(expectedTag, int) else expectedTag
	seen = set()
	current = obj
	while current is not None and len(seen) < 24 and id(current) not in seen:
		seen.add(id(current))
		if _windowTag(current, appModule) in expectedTags:
			return current
		try:
			current = getattr(current, "parent", None)
		except Exception:
			return None
	return None


def _selectedListText(obj) -> Optional[str]:
	try:
		if _hasRole(obj, "LISTITEM"):
			return getattr(obj, "name", None) or getattr(obj, "value", None)
		if not _hasRole(obj, "LIST"):
			return None
		for child in getattr(obj, "children", ()) or ():
			if _hasRole(child, "LISTITEM") and getattr(controlTypes.State, "SELECTED") in (getattr(child, "states", ()) or ()):
				return getattr(child, "name", None) or getattr(child, "value", None)
	except Exception:
		return None
	return None


class _EdSharpSynonymOverlay:
	"""Report compact text only for WinForms controls explicitly tagged by EdSharpNG."""

	def reportFocus(self):
		appModule = getattr(self, "appModule", None)
		tag = appModule._windowTag(self) if appModule is not None else 0
		# WinForms briefly focuses the form itself before its initial control.
		# Keep normal braille/vision handling, silencing only this report.
		if tag in (_SYNONYM_DETAILS_FORM, _SYNONYM_FORMS_FORM):
			return
		if tag == _SYNONYM_MAIN_FORM and appModule is not None and appModule._returnPending:
			return
		if tag in (_SYNONYM_MAIN_LIST, _SYNONYM_FORMS_LIST) and appModule is not None and appModule._duplicateCompactFocus:
			return
		if tag == _SYNONYM_DETAILS_TEXT:
			try:
				text = self.makeTextInfo(textInfos.POSITION_ALL).text
			except Exception:
				text = None
			if not text:
				text = getattr(self, "value", "")
			if text and ui is not None:
				ui.message(text)
				return
		elif tag == _SYNONYM_FORMS_LIST and appModule._consumeInitialFormsFocus(self):
			form = _taggedAncestor(self, appModule, _SYNONYM_FORMS_FORM)
			title = getattr(form, "name", None) or "Odmiany"
			row = _selectedListText(self)
			if ui is not None:
				ui.message("\n".join(part for part in (title, row) if part))
				return
		elif tag == _SYNONYM_MAIN_LIST and appModule._consumeReturningMainFocus(self):
			row = _selectedListText(self)
			if row and ui is not None:
				ui.message(row)
				return
		return super().reportFocus()


class AppModule(appModuleHandler.AppModule):
	def __init__(self, *args, **kwargs):
		super().__init__(*args, **kwargs)
		self._initialFormsFormHandle = None
		self._returnPending = False
		self._returningMainHandle = None
		self._lastCompactFocusKey = None
		self._duplicateCompactFocus = False

	def _windowTag(self, obj) -> int:
		return _windowTag(obj, self)

	def _compactFocusKey(self, obj):
		row = _selectedListText(obj)
		hwnd = int(getattr(obj, "windowHandle", 0) or 0)
		return (hwnd, row) if hwnd and row else None

	def _consumeInitialFormsFocus(self, obj) -> bool:
		try:
			form = _taggedAncestor(obj, self, _SYNONYM_FORMS_FORM)
			formHandle = int(getattr(form, "windowHandle", 0) or 0)
			if self._initialFormsFormHandle and (not formHandle or formHandle == self._initialFormsFormHandle):
				self._initialFormsFormHandle = None
				self._lastCompactFocusKey = self._compactFocusKey(obj)
				return True
		except Exception:
			pass
		return False

	def _consumeReturningMainFocus(self, obj) -> bool:
		try:
			hwnd = int(getattr(obj, "windowHandle", 0) or 0)
			if hwnd and hwnd == self._returningMainHandle:
				self._returnPending = False
				self._returningMainHandle = None
				self._lastCompactFocusKey = self._compactFocusKey(obj)
				return True
		except Exception:
			pass
		return False

	def _resetSynonymReturn(self):
		self._returnPending = False
		self._returningMainHandle = None
		self._initialFormsFormHandle = None
		self._lastCompactFocusKey = None
		self._duplicateCompactFocus = False

	def event_gainFocus(self, obj, nextHandler):
		self._duplicateCompactFocus = False
		try:
			tag = self._windowTag(obj)
			key = self._compactFocusKey(obj) if tag in (_SYNONYM_MAIN_LIST, _SYNONYM_FORMS_LIST) else None
			if key is not None and key == self._lastCompactFocusKey:
				# WinForms emits two gainFocus events for the same returned row.
				# Deduplicate only this event chain, never a manual focus report.
				self._duplicateCompactFocus = True
			else:
				self._lastCompactFocusKey = None
			if tag in (_SYNONYM_DETAILS_TEXT, _SYNONYM_FORMS_LIST):
				self._returnPending = True
			elif tag == _SYNONYM_MAIN_LIST and self._returnPending:
				self._returningMainHandle = int(getattr(obj, "windowHandle", 0) or 0)
		except Exception:
			pass
		try:
			nextHandler()
		finally:
			self._duplicateCompactFocus = False

	def event_appModule_loseFocus(self):
		# A later Alt+Tab return is a fresh focus event, not a duplicate of
		# the compact report issued before leaving this application.
		self._lastCompactFocusKey = None
		self._duplicateCompactFocus = False

	def event_focusEntered(self, obj, nextHandler):
		try:
			tag = self._windowTag(obj)
			if tag == _SYNONYM_FORMS_FORM:
				self._initialFormsFormHandle = int(getattr(obj, "windowHandle", 0) or 0)
				return
			if tag == _SYNONYM_DETAILS_FORM:
				return
			if tag == _SYNONYM_FORMS_LIST and self._initialFormsFormHandle:
				return
			if tag in (_SYNONYM_MAIN_FORM, _SYNONYM_MAIN_LIST) and self._returnPending:
				return
			# Anonymous WinForms layout HWNDs are not a new dialog context.
			if not tag and (self._returnPending or self._initialFormsFormHandle or self._returningMainHandle) and _taggedAncestor(obj, self, (
				_SYNONYM_MAIN_FORM, _SYNONYM_DETAILS_FORM, _SYNONYM_FORMS_FORM,
			)) is None:
				self._resetSynonymReturn()
		except Exception:
			pass
		nextHandler()

	def event_foreground(self, obj, nextHandler):
		try:
			tag = self._windowTag(obj)
			if tag == _SYNONYM_FORMS_FORM:
				self._initialFormsFormHandle = int(getattr(obj, "windowHandle", 0) or 0)
				return
			if tag == _SYNONYM_DETAILS_FORM:
				return
			if tag == _SYNONYM_MAIN_FORM and self._returnPending:
				return
			if not tag:
				self._resetSynonymReturn()
		except Exception:
			pass
		nextHandler()

	def chooseNVDAObjectOverlayClasses(self, obj, clsList):
		try:
			tag = self._windowTag(obj)
			if tag in (_SYNONYM_DETAILS_TEXT, _SYNONYM_DETAILS_FORM, _SYNONYM_FORMS_FORM, _SYNONYM_MAIN_FORM) or (
				tag in (_SYNONYM_FORMS_LIST, _SYNONYM_MAIN_LIST)
				and (_hasRole(obj, "LIST") or _hasRole(obj, "LISTITEM"))
			):
				clsList.insert(0, _EdSharpSynonymOverlay)
			# EdSharpNG uses WinForms RichTextBox (RichEdit/MSFTEDIT). Depending on the NVDA
			# backend/overlay, the reported class name can vary (or be generic).
			windowClassName = getattr(obj, "windowClassName", None) or ""
			windowClass = windowClassName.upper()
			isEditorByClass = any(token in windowClass for token in ("RICHEDIT", "RICHTEXT", "MSFTEDIT"))
			if not isEditorByClass:
				role = getattr(obj, "role", None)
				states = getattr(obj, "states", ()) or ()
				# Fallback: treat any multi-line editable text/document as the editor.
				if role not in (controlTypes.Role.EDITABLETEXT, controlTypes.Role.DOCUMENT):
					return
				if controlTypes.State.MULTILINE not in states:
					return
				global _fallbackLogged
				if _fallbackLogged < 5:
					_fallbackLogged += 1
					log.debug(
						"EdSharpNG spellcheck: overlay fallback candidate (role=%s, class=%s)",
						getattr(role, "name", str(role)),
						windowClassName,
					)
			global _overlayLogged
			if not _overlayLogged:
				_overlayLogged = True
				log.info(
					"EdSharpNG spellcheck: overlay active (class=%s, role=%s)",
					windowClassName,
					getattr(getattr(obj, "role", None), "name", str(getattr(obj, "role", ""))),
				)
			clsList.insert(0, _EdSharpRichEditOverlay)
		except Exception:
			return


class _EdSharpRichEditOverlay:
	@property
	def TextInfo(self):
		baseTextInfo = super().TextInfo
		if not _COMTYPES_OK:
			return baseTextInfo

		# Wrap any TextInfo that implements getTextWithFields (UIA or ITextDocument).
		if getattr(self, "_edsharpMixedBaseTextInfo", None) is not baseTextInfo:
			self._edsharpMixedBaseTextInfo = baseTextInfo
			self._edsharpMixedTextInfo = type(
				"EdSharpTextInfo",
				(_EdSharpTextInfoMixin, baseTextInfo),
				{},
			)
			log.debug(
				"EdSharpNG spellcheck: TextInfo wrapped (%s)",
				getattr(baseTextInfo, "__name__", str(baseTextInfo)),
			)
		return self._edsharpMixedTextInfo


log.info("EdSharpNG spellcheck: appModule loaded")
