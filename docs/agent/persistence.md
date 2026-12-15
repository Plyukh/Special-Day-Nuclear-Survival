# Сцены и сохранения

Всё сохранение — `PlayerPrefs` в `SaveScript`. Массивы пакуются в JSON через `SerializationWrapper<T>` (`JsonUtility`). Отдельной базы и файла сейва нет.

Один слот на устройство. `RestartGame` сбрасывает прогресс, не заводя второй слот.

## Порядок сцен в Build Settings

Индекс 0, стартовая сцена: `Assets/Scenes/CharecterCreator.unity`. Имя с опечаткой используется в коде (`== "CharecterCreator"`). Переименование сломает загрузку.

Дальше, все включены:

`Bunker`, `PrivateHouse`, `LifelessBunker`, `Forest`, `Hospital`, `Motel`, `Dump`, `Factory`, `Mine`, `Ship`, `Lighthouse`, `Church`, `ChurchShelter`, `Park`, `ScienceCenter`, `Bar`, `Roadblock`, `Random Encounter 1` … `Random Encounter 7`.

`SceneManagerScript.sceneName` должен совпадать с именем сцены в пути. От этого имени строятся ключи `PlayerPrefs`.

Новая локация: сцена в Build Settings, свой `SceneManagerScript` + `SaveScript`, клетка `Fog` на карте с тем же `sceneName`. Имя после релиза не менять: старые ключи останутся сиротами.

## Как стартует игра

`SaveScript.Awake`:

- Сцена `CharecterCreator`. Если в `PlayerPrefs` есть непустой `SceneName`, сразу `LoadScene` в неё. Иначе определяется язык устройства: русский / беларусский / украинский → Russian (0), индонезийский → Indonesian (2), остальное → English (1). Флаг `StartLanguage` ставится один раз.
- Любая другая сцена. Пишется `SceneName`. Если ключ `{sceneName}R` равен 1, сцена считается reset: подгружаются только квесты, персонаж, статы, перки, инвентарь, карта и настройки, без локального состояния сцены. Иначе полный `Load()`.
- На `Bunker`, если `Training` не завершён, включается объект `TrainingSystem`.

Кнопка сохранения активна только когда игрок не в `stealth` и не в `combat`.

## Что пишет `Save()`

`SaveCharacter`, `SaveStats`, `SavePerks`, `SaveInventory`, `SaveQuests`, `SaveMap`, `SaveSettings`, `SaveScene`, `SaveTraining`, затем `{sceneName}R`. Диск (`PlayerPrefs.Save`) в этой цепочке один раз в конце. То же для `SaveToSettings`, записи при `reset` и `RestartGame`. Одиночные вызовы (`SaveSettings` из меню, `SaveMap` с карты, `SaveLanguage`, `SaveLastSceneName`) по-прежнему пишут диск сами.

`SaveToStart` после загрузки дергает `StartCharacter`, `StartHealth`, инвентарь, двери, электричество и ремонт по уже загруженным массивам. Это не запись, а применение загруженного состояния к объектам сцены.

## Глобальные ключи

Не переименовывать. Новое поле — новый ключ и ветка «ключа нет» в `Load*`, чтобы старые сохранения не падали.

| Ключ | Содержимое |
|---|---|
| `SceneName` | Последняя игровая сцена. Пустая строка после рестарта |
| `StartLanguage` | 1, если язык уже выбран автоматически |
| `Language` | 0 Russian, 1 English, 2 Indonesian |
| `CharacterName` | Имя игрока |
| `CharacterMale` | 1 мужчина, 0 женщина |
| `HairIndex`, `BeardIndex`, `AccessoriesIndex`, `SkinIndex` | Внешность |
| `Attributes_Strength`, `Attributes_Agility`, `Attributes_Intelligence`, `Attributes_Charisma`, `Attributes_Points` | Атрибуты |
| `SkillsLvlPoints` | JSON `int[]` очков навыков от уровня |
| `CurrentHP`, `XP`, `LVL`, `CurrentRadiation` | Здоровье, опыт, уровень, радиация |
| `PerksPoints`, `Perks` | Очки перков и JSON `bool[]` взятых перков |
| `Money` | Деньги игрока |
| `PlayerItemsID`, `PlayerItemsNumber`, `PlayerItemsEquipped` | Инвентарь игрока |
| `CarItemsID`, `CarItemsNumber` | Инвентарь машины |
| `QuestsActive`, `QuestsComplete`, `QuestsPartActive`, `QuestsPartComplete` | JSON `bool[]`. Индекс = индекс в `QuestSystem.quests` и во вложенных частях |
| `Fog` | JSON открытых клеток карты |
| `RandomEncounters` | JSON `bool[]` уже случившихся встреч |
| `PlayerMapPotionIndex` | Индекс клетки маркера. Опечатка в ключе намеренная |
| `Settings_QualityLevel` | 0, 1 или 2 |
| `Settings_QualityMigratedToUrp3Tiers` | Миграция со старой шкалы качества |
| `Settings_Shadows`, `Settings_FPSTarget`, `Settings_FPS` | Тени, лимит кадров (`-1` = без лимита), показ счётчика |
| `Settings_MusicValue`, `Settings_SoundsValue` | Громкость |
| `Training` | 1, если обучение пройдено |

`QuestsComplete[13] == true` включает машину. Индекс зашит в `SaveScript.Awake`.

Длина массивов квестов, перков, тумана и встреч должна совпадать с тем, что было при записи. Удлинение массива в данных без защиты в `Load*` обрежет или сломает старый JSON. При добавлении квеста в конец проверять, что загрузка переживает более короткий массив.

## Ключи текущей сцены

Префикс — `sceneManager.sceneName`.

| Суффикс | Смысл |
|---|---|
| `R` | 1 = при входе не читать локальное состояние (`reset`) |
| `_PlayerPositionX/Y/Z` | Позиция игрока |
| `_CurrentRoomName` | Имя объекта комнаты |
| `_Find` | Какие комнаты открыты |
| `_CurrentNodes` | Текущий узел каждого `Dialogue` |
| `_Health`, `_DeathHair`, `_Aggressive`, `_CanDialogue`, `_HasLeft` | Состояние NPC. Индекс = индекс в `characters[]` |
| `_Works` | `PowerBoxes` |
| `_OpenDoors` | Двери |
| `_LastRepairObject` | Имя последнего шага ремонта |
| `_Skills` | Проверки навыков на объектах |
| `_Money`, `_ItemsID`, `_ItemsNumber`, `_ItemsEquipped`, `_ItemsSell` | Инвентари контейнеров и NPC |

Массивы в `SceneManagerScript` заполнены в инспекторе в фиксированном порядке. Новый элемент добавлять в конец. Удаление или перестановка элемента сдвигает индексы и портит уже записанные сейвы.

`reset == true` используется, когда локацию нужно собрать заново из префабов сцены, но глобальный персонаж сохранить. Флаг пишется в `{sceneName}R`.

## Рестарт

`RestartGame` вызывает сбросы инвентаря, статов, карты, квестов, настроек, имени сцены и обучения. `ResetStats` выставляет `CurrentHP` в 1000 и радиацию в 0. После рестарта `SceneName` пустой, создатель персонажа не уводит в старую локацию.
