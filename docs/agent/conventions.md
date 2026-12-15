# Как менять код

Игровой код — один каталог `Assets/Scripts`, глобальный namespace, сборка по умолчанию `Assembly-CSharp`. Стиль существующего кода важнее нового каркаса: публичные поля, `MonoBehaviour` на объектах сцены, логика в крупных классах систем.

Не рефакторить файл целиком попутно с задачей. Не переименовывать публичные поля и методы, которые уже висят на префабах и в `UnityEvent` кнопок.

## Опечатки, которые нельзя «исправить»

Они сохранены в сценах, ключах и вызовах:

- Сцена `CharecterCreator`
- `Room.radiactive`
- `Slot.UpdateStot`
- `Inventory.TakeEquppedWeapon`, `TakeEquppedArmor`
- `EffectsUI.SteathEffect`, `AccuracySteathEffect`
- `Interactable.InteracteblePosition`
- `MedkitItem.UseMedTik`
- `BackpackItem.dopSlots`
- Ключ `PlayerMapPotionIndex`
- `TrainingPart.crafingBlueprintsOn/Off`

Новый код писать с нормальными именами. Старые имена не трогать.

## Языки

Индексы `Language` в `PlayerPrefs` (`Language`) фиксированы: Russian = 0, English = 1, Indonesian = 2. Новые языки только дописываются в конец enum, в том же порядке, что пул td-tanks: French, German, SpanishSpain, Japanese, Korean, Polish, PortugueseBrazil, PortuguesePortugal, ChineseSimplified, SpanishLatinAmerica, ChineseTraditional, Turkish, Ukrainian, Vietnamese.

Русский, английский и индонезийский по-прежнему лежат в сериализованных полях сцен и префабов. Остальные языки берёт `Localization.T` из `Assets/Resources/Localization/<Language>.json`, ключ — хеш английской и русской строки. Пустое поле одного из трёх базовых языков добирается из такого же файла, если перевод туда положили. Не подключать вторую систему локализации рядом с этой.

Видимый текст проходит через `Localization.T` / `Localization.Format` или через `LocalizedName` / `LocalizedDescription` на предмете, навыке, перке, квесте, реплике. Имена предметов на английском (`englishItemName`) не переписывать: по ним сверяется логика, не подпись.

Базовый шрифт подписей — Mustica Pro (`MusticaproSemibold SDF`). Не подменять его другим атласом на текстах. Недостающие глифы идут через его fallback: `SourceHanSansJP/KR/CN/TW SDF` в `Assets/Fonts/Fallback`. Порядок этого списка при смене языка выставляет `LanguageManager`.

## Камеры

Мир на экран рисует только `MainCamera`. Камеры с `targetTexture` (`Dialogue Camera`, портрет игрока, `Inventory Camera`) включает и выключает `PortraitCameras`. Новую камеру с текстурой туда же: выключена, пока её окно скрыто, без теней и пост-обработки.

## Ввод

Новые тапы и клики — через `PrimaryPointerInput.GetPrimaryDownThisFrame`, `GetPrimaryUpThisFrame`, `GetPrimaryScreenPosition`. Не вызывать `Input.GetMouseButton` в новом коде и не переключать Player Settings на новый Input System: `activeInputHandler` сейчас 0, пакет Input System в манифесте не подключён.

## Поиск объектов

В проекте приняты теги `Player` и `Dialogue Camera`, плюс `FindFirstObjectByType` для `LanguageManager` и `SceneManagerScript`. Повторять этот приём в том же методе нормально. Не заменять его синглтоном в рамках маленькой правки.

`Camera.main` используется камерой инвентаря, диалогом и здоровьем NPC. У основной камеры должен остаться тег `MainCamera`.

## Интерактивы и сцены

Новый объект, чьё состояние должно пережить перезаход:

1. Компонент-наследник `Interactable`.
2. Ссылка добавлена в **конец** нужного массива `SceneManagerScript` (`rooms`, `characters`, `dialogues`, `repairObjects`, `powerBoxes`, `interactableObjects`, `inventories`).
3. Параллельный массив флагов в `SaveScene` / `LoadScene` удлинен тем же индексом.
4. Описано в `docs/agent/persistence.md`, если появился новый ключ.

Объект только для одной сессии (эффект, UI-кнопка) в эти массивы не добавлять.

## Предметы

Новый предмет — префаб с `Item` или наследником и уникальным `ID`. Сохранение узнаёт предмет по `ID`. Смена ID у уже выпущенного предмета оставит в сейвах пустые ячейки.

Имя для логики агрессии сравнивается как `item.itemName == aggressiveItem.name` (имя Unity-объекта, не локализованное имя). Не опираться на `itemName` для новых проверок, если можно сравнить `ID`.

## UI

Не менять порядок дочерних объектов `Canvas`: панель инвентаря — child 11. Новые ссылки на UI — `[SerializeField]`, не `GetChild`.

Кнопки часто вызывают публичные методы напрямую (`Save`, `Attack`, `SelectLanguage`). Удаление или смена сигнатуры `public void` ломает сцену без ошибки компиляции. Перед удалением метода искать его имя в `.unity` и префабах.

## Сохранения

- Новый ключ `PlayerPrefs` — константная строка рядом с записью и чтением, чтение только если `HasKey`.
- Не менять смысл существующих ключей. `fpsTarget == -1` уже занят режимом «без лимита».
- Не вызывать `PlayerPrefs.DeleteAll`.
- `Save()` не должен вызываться посреди боя и скрытности: UI это запрещает, код это не гарантирует. Не обходить `CheckSave`.
- После правки `SaveScript` обновить таблицы в `docs/agent/persistence.md`.

## Настройки графики

Три уровня качества соответствуют трём URP-ассетам. `Settings.Quality` сам назначает пайплайн. Четвёртый уровень потребует нового ассета, миграции `Settings_QualityLevel` и правки `Settings_QualityMigratedToUrp3Tiers`.

На мобильном `Application.targetFrameRate = -1` не означает «без лимита». Для режима 60+ использовать уже существующий путь `FPSUnlimited` (значение 9999).

## Чего не делать

- Не форматировать весь файл и не переписывать комментарии в `SaveScript`: часть комментариев уже испорчена кодировкой, это не текст для правки.
- Не выносить системы в asmdef и namespace без отдельной задачи: сцены ссылаются на классы без namespace.
- Не редактировать `Assets/StompyRobot`, TextMesh Pro, External Dependency Manager, Google Play пакеты и `Assets/_Assets`, кроме случая, когда баг точно внутри вендора.
- Не чинить опечатку в имени сцены, ключе или методе «заодно».

## Проверка

Игра — Unity Editor, не веб. После правки скрипта достаточно, чтобы проект компилировался. Поведение сейва и UI проверяется в Play Mode на затронутой сцене: вход в локацию, сохранение, выход и повторный вход. Если менялся ввод или камера — и мышь, и тап (`PrimaryPointerInput` кормит оба пути).
