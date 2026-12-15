using System.Globalization;

namespace LocalShot {
    // All UI captions are resolved from the active preference, including menu items.
    public static class Strings {
        public static string DefaultLanguage {get{return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru"?"ru":"en";}}
        public static string LanguageCode {get; private set;}
        static Strings(){Use(DefaultLanguage);}
        public static void Use(string language){
            LanguageCode=language=="en"||language=="ru"?language:DefaultLanguage;
        }
        static string Pick(string ru,string en){return LanguageCode=="en"?en:ru;}
        public static string Accent {get{return Pick("Цвет интерфейса","Accent color");}}
        public static string ActionError {get{return Pick("Не удалось выполнить действие.\n\n","Could not complete the action.\n\n");}}
        public static string Actions {get{return Pick("Действия","Actions");}}
        public static string ActiveTasks {get{return Pick("Активных задач","Active tasks");}}
        public static string AdjustStrength {get{return Pick("Толщина линии или сила эффекта скрытия","Change line width or redaction strength");}}
        public static string AppSettings {get{return Pick("Настройки Kadr","Kadr settings");}}
        public static string Arrow {get{return Pick("Стрелка","Arrow");}}
        public static string BeforeAfter {get{return Pick("Было / Стало","Old / New");}}
        public static string Blue {get{return Pick("Синий","Blue");}}
        public static string Blur {get{return Pick("Размыть","Blur");}}
        public static string Browse {get{return Pick("Выбрать…","Browse…");}}
        public static string Cancel {get{return Pick("Отмена","Cancel");}}
        public static string Capture {get{return Pick("Новый скриншот","New screenshot");}}
        public static string CaptureError {get{return Pick("Не удалось захватить экран.\n","Could not capture the screen.\n");}}
        public static string CaptureKey {get{return Pick("Горячая клавиша снимка","Capture shortcut");}}
        public static string CaptureLabel {get{return Pick("Новый скриншот, ","New screenshot, ");}}
        public static string ChooseButton {get{return Pick("Выбрать кнопку панели","Select a toolbar button");}}
        public static string ChooseFolder {get{return Pick("Папка для снимков","Select a screenshots folder");}}
        public static string Close {get{return Pick("Закрыть","Close");}}
        public static string CloseKey {get{return Pick("закрыть","close");}}
        public static string CloseMenu {get{return Pick("Закрыть     Esc","Close     Esc");}}
        public static string CloseTray {get{return Pick("Закрыть в трей","Close to tray");}}
        public static string ColorTitle {get{return Pick("Выбор цвета · Kadr","Color picker · Kadr");}}
        public static string Completed {get{return Pick("Готово за неделю","Completed this week");}}
        public static string Constrain {get{return Pick("Квадрат, круг или угол 45°","Draw a square, circle or 45° angle");}}
        public static string Copied {get{return Pick("Снимок скопирован. Вставь его через Ctrl+V.","Screenshot copied. Press Ctrl+V to paste.");}}
        public static string Copy {get{return Pick("Копировать","Copy");}}
        public static string CopyAndClose {get{return Pick("Скопировать снимок и закрыть редактор","Copy screenshot and close editor");}}
        public static string CopyError {get{return Pick("Не удалось скопировать снимок. Попробуй ещё раз.\n","Could not copy the screenshot. Try again.\n");}}
        public static string CopyKey {get{return Pick("копировать","copy");}}
        public static string CopyMenu {get{return Pick("Копировать     Ctrl+C","Copy     Ctrl+C");}}
        public static string CopyPinned {get{return Pick("Копировать / закрыть закреплённый снимок","Copy / close pinned screenshot");}}
        public static string Cover {get{return Pick("Закрасить","Cover");}}
        public static string CoverAdvice {get{return Pick("Для секретных данных выбирай «Закрасить»","Use Cover for sensitive information");}}
        public static string CoverHelp {get{return Pick("Полностью закрывает выбранную область","Completely covers the selected area");}}
        public static string CtrlMouse {get{return Pick("Ctrl + мышь / Backspace","Ctrl + drag / Backspace");}}
        public static string CtrlWheel {get{return Pick("Ctrl + колесо","Ctrl + wheel");}}
        public static string Cursor {get{return Pick("Показывать указатель мыши на снимке","Include mouse pointer in screenshots");}}
        public static string CustomColor {get{return Pick("Другой цвет","Custom color");}}
        public static string DarkFill {get{return Pick("Тёмная заливка","Dark fill");}}
        public static string Date {get{return Pick("12 ноя","Nov 12");}}
        public static string DemoSubtitle {get{return Pick("Все ключевые показатели — под рукой","Key metrics at a glance");}}
        public static string DemoTitle {get{return Pick("Планы становятся результатом","Weekly progress");}}
        public static string Designs {get{return Pick("Обновить макеты","Update mockups");}}
        public static string Discard {get{return Pick("Закрыть без сохранения","Close without saving");}}
        public static string DismissHelp {get{return Pick("Закрыть панель или редактор / эта справка","Close panel or editor / show shortcuts");}}
        public static string Done {get{return Pick("Готово","Done");}}
        public static string DragSelect {get{return Pick("Выделить область перетаскиванием","Drag to select an area");}}
        public static string DrawingTools {get{return Pick("Карандаш / линия / стрелка","Pen / line / arrow");}}
        public static string EditorTitle {get{return Pick("Kadr — редактор","Kadr — Editor");}}
        public static string Ellipse {get{return Pick("Эллипс","Ellipse");}}
        public static string Exit {get{return Pick("Выход","Exit");}}
        public static string FilePrefix {get{return Pick("Снимок ","Screenshot ");}}
        public static string Fill {get{return Pick("Цвет заливки","Fill color");}}
        public static string FinishText {get{return Pick("Завершить текст / новая строка","Finish typing / insert a new line");}}
        public static string Folder {get{return Pick("Папка снимков","Screenshots folder");}}
        public static string FolderPath {get{return Pick("Путь к папке снимков","Screenshots folder path");}}
        public static string Green {get{return Pick("Зелёный","Green");}}
        public static string Help {get{return Pick("Справка","Help");}}
        public static string HelpIntro {get{return Pick("Сочетания для редактора и закреплённых снимков","Keyboard shortcuts for editing and pinned screenshots");}}
        public static string HelpKey {get{return Pick("подсказка","help");}}
        public static string HelpTitle {get{return Pick("Горячие клавиши · Kadr","Keyboard shortcuts · Kadr");}}
        public static string HexError {get{return Pick("Введите 6 знаков от 0 до F","Enter 6 digits from 0 to F");}}
        public static string Hi {get{return Pick("Привет, скриншот!","Hello, screenshot!");}}
        public static string High {get{return Pick("Сильно","High");}}
        public static string ImageFilter {get{return Pick("Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Все файлы|*.*","Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|All files|*.*");}}
        public static string IntroKeys {get{return Pick("Ctrl+A   Весь экран      Esc   Отмена","Ctrl+A   Full screen      Esc   Cancel");}}
        public static string KeyError {get{return Pick("Эта горячая клавиша уже занята. Выбери другую или освободи её в другом приложении.","This shortcut is already in use. Choose another one or free it in the other app.");}}
        public static string KeyTaken {get{return Pick("Горячая клавиша занята. Выбери другую в настройках. Снимок доступен из трея.","This shortcut is in use. Choose another in Settings or capture from the tray.");}}
        public static string Language {get{return Pick("Язык интерфейса","Language");}}
        public static string LanguageHint {get{return Pick("Применится после сохранения","Applies when you save");}}
        public static string Lilac {get{return Pick("Сирень","Lilac");}}
        public static string Line {get{return Pick("Линия","Line");}}
        public static string LineWidth {get{return Pick("Толщина линии: ","Line width: ");}}
        public static string Low {get{return Pick("Мягко","Low");}}
        public static string Marker {get{return Pick("Маркер","Highlighter");}}
        public static string Medium {get{return Pick("Средне","Medium");}}
        public static string Meeting {get{return Pick("Подготовить заметки к встрече","Prepare meeting notes");}}
        public static string MinTray {get{return Pick("Свернуть в трей","Minimize to tray");}}
        public static string Minimize {get{return Pick("Свернуть","Minimize");}}
        public static string Mode {get{return Pick("M — режим","M — mode");}}
        public static string ModeKey {get{return Pick("   ·   M — режим","   ·   M — mode");}}
        public static string Mouse {get{return Pick("Мышь","Mouse");}}
        public static string MouseWheel {get{return Pick("Мышь / колесо","Drag / wheel");}}
        public static string MoveSelection {get{return Pick("Переместить область","Move the selection");}}
        public static string MoveZoom {get{return Pick("Переместить / масштабировать закреплённый снимок","Move / zoom pinned screenshot");}}
        public static string Nav {get{return Pick("Обзор\n\nЗадачи\n\nМатериалы\n\nКоманда","Overview\n\nTasks\n\nFiles\n\nTeam");}}
        public static string NextGoal {get{return Pick("Следующая цель","Next milestone");}}
        public static string NextStep {get{return Pick("Согласовать следующий шаг","Agree on next steps");}}
        public static string NoSelection {get{return Pick("Сначала выделите область снимка.","Select an area first.");}}
        public static string Nudge {get{return Pick("Сдвинуть на 1 px, с Shift — на 10 px","Move by 1 px, or 10 px with Shift");}}
        public static string OK {get{return Pick("Понятно","OK");}}
        public static string Opacity {get{return Pick("Непрозрачность 70%","70% opacity");}}
        public static string Opaque {get{return Pick("Непрозрачный","Opaque");}}
        public static string OpenApp {get{return Pick("Открыть Kadr","Open Kadr");}}
        public static string OpenError {get{return Pick("Не удалось открыть изображение.\n","Could not open the image.\n");}}
        public static string OpenFile {get{return Pick("Открыть файл","Open file");}}
        public static string OpenFolder {get{return Pick("Открывать папку после сохранения","Open folder after saving");}}
        public static string OpenFromHome {get{return Pick("Открыть файл из главного окна","Open a file from the main window");}}
        public static string OpenImage {get{return Pick("Открыть изображение","Open image");}}
        public static string OpenImageMenu {get{return Pick("Открыть изображение…","Open image…");}}
        public static string OpenMenu {get{return Pick("Открыть меню","Open menu");}}
        public static string Overview {get{return Pick("Обзор проекта","Project overview");}}
        public static string Palette {get{return Pick("Палитра","Palette");}}
        public static string Panels {get{return Pick("Панели и закреплённый снимок","Panels and pinned screenshots");}}
        public static string PathError {get{return Pick("Укажи полный путь к папке для снимков.","Enter the full path to your screenshots folder.");}}
        public static string Peach {get{return Pick("Персик","Peach");}}
        public static string Pen {get{return Pick("Карандаш","Pen");}}
        public static string Pin {get{return Pick("Закрепить","Pin");}}
        public static string PinMenu {get{return Pick("Закрепить     Ctrl+D","Pin     Ctrl+D");}}
        public static string PinPrint {get{return Pick("Закрепить снимок / печать","Pin screenshot / print");}}
        public static string PinnedTitle {get{return Pick("Kadr — закреплённый снимок","Kadr — Pinned screenshot");}}
        public static string Pixelate {get{return Pick("Пиксели","Pixelate");}}
        public static string PressButton {get{return Pick("Нажать выбранную кнопку","Activate selected button");}}
        public static string Print {get{return Pick("Печать","Print");}}
        public static string PrintError {get{return Pick("Не удалось напечатать снимок.\n","Could not print the screenshot.\n");}}
        public static string PrintMenu {get{return Pick("Печать…     Ctrl+P","Print…     Ctrl+P");}}
        public static string PrintName {get{return Pick("Снимок Kadr","Kadr screenshot");}}
        public static string PrivacyTools {get{return Pick("Скрыть данные / переключить режим","Redact / switch mode");}}
        public static string QuickMenu {get{return Pick("Быстро сохранить     Ctrl+Shift+S","Quick save     Ctrl+Shift+S");}}
        public static string QuickSave {get{return Pick("Быстро сохранить в последнюю папку","Save to the last folder");}}
        public static string Rectangle {get{return Pick("Рамка","Rectangle");}}
        public static string Red {get{return Pick("Красный","Red");}}
        public static string Redact {get{return Pick("Скрыть данные","Redact");}}
        public static string RedactHint {get{return Pick("Повторный клик откроет настройки","Click again to change options");}}
        public static string RedactPrefix {get{return Pick("Скрыть данные: ","Redact: ");}}
        public static string RedactTitle {get{return Pick("Скрыть личные данные","Redact private data");}}
        public static string Redo {get{return Pick("Повторить","Redo");}}
        public static string Repeat {get{return Pick("Повторить область","Repeat region");}}
        public static string Reselect {get{return Pick("Выбрать область заново","Start a new selection");}}
        public static string RgbError {get{return Pick("Введите число от 0 до 255","Enter a number from 0 to 255");}}
        public static string RightClick {get{return Pick("Правый клик","Right-click");}}
        public static string SampleText {get{return Pick("Всё важное\nв одном кадре","All in\none frame");}}
        public static string Save {get{return Pick("Сохранить","Save");}}
        public static string SaveAs {get{return Pick("Сохранить как…","Save as…");}}
        public static string SaveError {get{return Pick("Не удалось сохранить снимок.\n","Could not save the screenshot.\n");}}
        public static string SaveFilter {get{return Pick("PNG — без потерь|*.png|JPEG — компактный файл|*.jpg|BMP|*.bmp","PNG — lossless|*.png|JPEG — smaller file|*.jpg|BMP|*.bmp");}}
        public static string SaveKey {get{return Pick("сохранить","save");}}
        public static string SaveMenu {get{return Pick("Сохранить как…     Ctrl+S","Save as…     Ctrl+S");}}
        public static string SaveTitle {get{return Pick("Сохранить скриншот","Save screenshot");}}
        public static string Saved {get{return Pick("Сохранено: ","Saved: ");}}
        public static string SavedShots {get{return Pick("Сохранённые снимки","Saved screenshots");}}
        public static string SavedTo {get{return Pick("Снимок сохранён в ","Screenshot saved to ");}}
        public static string Scrollable {get{return Pick("Прокручиваемое содержимое","Scrollable content");}}
        public static string Select {get{return Pick("Изменить область","Adjust selection");}}
        public static string SelectAll {get{return Pick("Выделить всё изображение","Select the entire image");}}
        public static string SelectAllMenu {get{return Pick("Выделить всё     Ctrl+A","Select all     Ctrl+A");}}
        public static string SelectArea {get{return Pick("Выдели область","Select an area");}}
        public static string Selection {get{return Pick("Снимок и выделение","Capture and selection");}}
        public static string Settings {get{return Pick("Настройки","Settings");}}
        public static string SettingsError {get{return Pick("Не удалось сохранить настройки: ","Could not save settings: ");}}
        public static string SettingsMenu {get{return Pick("Настройки…","Settings…");}}
        public static string SettingsTitle {get{return Pick("Настройки · Kadr","Settings · Kadr");}}
        public static string ShapeTools {get{return Pick("Рамка / эллипс / маркер / текст","Rectangle / ellipse / highlighter / text");}}
        public static string ShiftMouse {get{return Pick("Shift + мышь","Shift + drag");}}
        public static string ShortcutLabel {get{return Pick("Горячая клавиша для захвата экрана","Keyboard shortcut for screenshots");}}
        public static string Shortcuts {get{return Pick("Горячие клавиши","Shortcuts");}}
        public static string Sizes {get{return Pick("Толщина и размер текста","Line width and text size");}}
        public static string Sky {get{return Pick("Небо","Sky");}}
        public static string SpaceMouse {get{return Pick("Space + мышь","Space + drag");}}
        public static string Strength {get{return Pick("Сила","Strength");}}
        public static string StrokeColor {get{return Pick("Цвет штриха","Stroke color");}}
        public static string Teal {get{return Pick("Бирюза","Teal");}}
        public static string Text {get{return Pick("Текст","Text");}}
        public static string TextPrefix {get{return Pick("Текст ","Text ");}}
        public static string TextSize {get{return Pick("Размер текста","Text size");}}
        public static string TextSizeValue {get{return Pick(" px · Текст: "," px · Text: ");}}
        public static string Tools {get{return Pick("Инструменты","Tools");}}
        public static string Tray {get{return Pick("В трей","To tray");}}
        public static string Undo {get{return Pick("Отменить","Undo");}}
        public static string UndoKey {get{return Pick("отменить","undo");}}
        public static string UndoMenu {get{return Pick("Отменить     Ctrl+Z","Undo     Ctrl+Z");}}
        public static string UndoNote {get{return Pick("   ·   Ctrl+Z — отменить","   ·   Ctrl+Z — undo");}}
        public static string Updates {get{return Pick("Последние обновления","Recent updates");}}
        public static string UseColor {get{return Pick("Выбрать цвет","Use color");}}
        public static string Wheel {get{return Pick("Колесо","Wheel");}}
        public static string WheelKey {get{return Pick("   ·   Колесо — сила","   ·   Wheel — strength");}}
        public static string WhiteFill {get{return Pick("Белая заливка","White fill");}}
        public static string Width {get{return Pick("Толщина: ","Width: ");}}
        public static string ZoomFull {get{return Pick("Масштаб 100%","Zoom 100%");}}
        public static string ZoomHalf {get{return Pick("Масштаб 50%","Zoom 50%");}}
    }
}
