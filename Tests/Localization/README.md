# Localization checks

Run `dotnet run --project Tests/Localization/Localization.Tests.csproj` from the project root.

The catalog contains seven selectable languages: English, Spanish, French, German,
Portuguese, Indonesian and Hinglish. Hinglish uses Latin letters and its translations
live in `Assets/Scripts/Data/IndianLanguageCatalog.cs`.
Unknown UI strings fall back to their authored English text. Existing image artwork is not translated.

The settings bar always reads `Language` and opens an editable `LanguageSelectionPanel`.
Selecting an option saves the device preference and closes the panel. The selected option
has a marker; the Close button and backdrop dismiss without changing the selection.
Previously saved Hindi, Tamil, Telugu, Odia, Assamese, Manipuri or Urdu preferences resolve
to Hinglish, so an old preference cannot bring back unreadable native-script text.

`LocalizedLabel`
components retain the source text authored in TextMeshPro. Edit that label's RectTransform, font size,
alignment, margins and color in the Hierarchy as usual.

All labels use the existing TMP fonts. The native-script renderers, their scene children,
and bundled native fonts have been removed. The panel's layout is saved in the scene;
runtime code only fits the panel uniformly to the screen and updates selection state.

Logic tests use a small PlayerPrefs stand-in; they do not replace Unity/device rendering tests.
