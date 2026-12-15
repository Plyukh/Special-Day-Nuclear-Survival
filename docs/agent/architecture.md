# Архитектура

Мобильный (и ПК) survival от первого/третьего лица с кликом по полу: изометрическая камера, NavMesh, инвентарь, диалоги, квесты, карта локаций. Один игрок, без сети. Каждая локация — отдельная сцена.

## Движок и папки

- Unity `6000.7.0f1`, URP `17.7.0`. Три ассета пайплайна: `Assets/Resources/RenderPipeline/URP_Low.asset`, `URP_Medium.asset`, `URP_High.asset`. `Settings` подставляет их по уровню качества.
- Игровые скрипты: `Assets/Scripts`. Сцены: `Assets/Scenes`. Префабы: `Assets/Prefabs`. Иконки: `Assets/Icons`. Звуки: `Assets/Sounds`. Аниматоры: `Assets/Animators`.
- Вендоры в `Assets/_Assets`: PolygonApocalypse (окружение), HONETi (UI), QuickOutline, Kevin Iglesias, Martial_Arts_Fight_Game, Harpia Icon Creator. Отладчик: `Assets/StompyRobot` (SRDebugger). Android App Bundle: `Assets/Plugins/play-appbundle-unity-main`.
- `Assets/Editor/BuildAssetBundles.cs` — сборка бандлов. Игровые сцены в бандлы не вынесены, они в Build Settings.
- Вход: старый Input Manager. Мышь и первый палец — `PrimaryPointerInput`.
- AI Navigation `2.0.17`. Игрок ходит через `NavMeshAgent` в `CharacterMovement` (`DefaultExecutionOrder(50)`).

## Теги и слои

Теги: `Player`, `NPC`, `Room Point`, `Dialogue Camera`, `Player Point Map`, `Blood`, `Car`, `Sphere`.

Слои: `NPC`, `Floor`, `Interactable`, `Invisible to the camera`, `Player`. Клик по полу и объектам завязан на эти слои. Новый интерактив без слоя `Interactable` не попадёт в существующий луч.

## Персонаж

`Character` на игроке и NPC. Поля внешности (`characterName` / `engCharacterName` / `indonesianCharacterName`, `male`, индексы волос, бороды, аксессуаров, скина) сериализуются в `PlayerPrefs`.

Ссылки с персонажа:

| Компонент | Роль |
|---|---|
| `CharacterMovement` | NavMesh, выбор цели, подход к `Interactable`, скорости idle/crouch/walk/run |
| `StealthSystem` | Режим кражи. Пока `stealth == true`, кнопка сохранения выключена |
| `CombatSystem` | Цели, атака, выстрел, граната, перезарядка. Пока `combat == true`, сохранение выключено |
| `HealthSystem` | HP, урон по частям тела, лечение, смерть, перки Unarmed/Doctor |
| `Radiation` | Накопление радиации. Стартует, если текущая `Room.radiactive` |
| `Inventory` | Слоты, вес, деньги |
| `Attributes` | Strength, Agility, Intelligence, Charisma и свободные очки |
| `Skill[]` | Десять навыков, см. enum `Skills` |
| `PerkSystem` | Перки по навыку и `id`. Поиск: `FindPerk(Skills, id)` |

`Character.FindSkill` ищет навык по enum. Очки навыка: `attributePoints + lvlPoints + newPoints` (пересчёт в `Skill.Update`).

Навыки (`Skills`): Guns, Unarmed, MeleeWeapons, Steal, Lockpick, Repair, Science, Doctor, Speech, Barter.

Создание персонажа: `CharacterCreator` в сцене `CharecterCreator` (имя сцены с опечаткой, так и должно остаться).

## Предметы

`Item` — базовый компонент на префабе предмета. `ID` стабилен: сохранения пишут массив ID, не имена.

`ItemType`: Weapon, Ammo, Armor, Grenade, Medkit, Backpack, Other, Craft.

Наследники:

- `WeaponItem` + `WeaponType` (OneHandMeleeWeapon, TwoHandsMeleeWeapon, Pistol, AssaultRifle, SniperRifle, Shotgun, RocketLauncher, Grenade). Урон `minDamage`..`maxDamage`, `ammoName`, префаб `Bullet`. Шанс попадания считается в `SpawnBullet`.
- `ArmorItem`. Защита по `DamageType`: Blunt, Bullet, Explosion, Ignite, Radiation.
- `MedkitItem.UseMedTik` — лечение и снятие радиации.
- `BackpackItem.dopSlots` — дополнительные ячейки.

`Inventory` держит `items[]`, общие `slots[]` и отдельные слоты брони, оружия, гранаты, аптечки, рюкзака. Вес: `CheckCarryWeight` / `Encumbered` (иконка через `EffectsUI.EncumberedEffect`). Деньги: `AddMoney`. Добавление: `AddItem`, `CanAdd`. NPC-инвентарь открывается как бартер (`ShowInventory(true)`).

`Slot.UpdateStot` обновляет ячейку (опечатка в имени метода). Перетаскивание: `DragAndDrop`. Удержание иконки характеристики оружия или защиты открывает ту же панель, что и предмет: палец на иконке — текст, отпускание — панель скрывается. Подписи берёт `StatText` через `Localization.T`. Порядок иконок оружия: урон, шанс попадания, дальность, патроны, сила. Защита — `DamageType`: Blunt, Bullet, Explosion, Ignite, Radiation.

`needStrength` на предмете. Если сила ниже — штраф к шансу попадания. Перк MeleeWeapons id 1 уменьшает штраф. Перк Steal id 1 даёт +15 к шансу в темноте (или всегда, если активен Steal id 2).

## Мир локации

Комната — `Room`: `find` (комната уже обнаружена, outline интерактивов шириной 2), `light`, `radiactive`, `roomType` (Metal, Grass, Wood, Rock, Dirty — звук шагов), квест `quest` / `questPart` (`-1` значит нет).

Интерактивы наследуют `Interactable` и `IUse`:

| Класс | Поведение |
|---|---|
| `Door` | Дверь в `nextRoom`, флаг `open` |
| `Container` | Лут, `OpenContainer` |
| `Person` | Диалог или бартер |
| `Furniture` | Анимация использования (сон, сидение) |
| `PowerBoxes` | Электричество, `works`, включает лампы |
| `RepairObject` | Починка по навыку, цепочка `NextRepairObject` |
| `CubeObject` | Меш комнаты / клик, связан с `Door` |
| `Travel` | Открывает карту (`Map.CanTravel(true)`) |
| `TravelSearch` | Переход в сцену по `sceneName` |
| `EndTravel` | Завершение перехода |

Outline — компонент QuickOutline. Ширина 0, пока комната не `find`, кроме объекта с родителем `Car`. Пока ширина 0, компонент выключен (`OutlineVisibility`): иначе QuickOutline рисует лишние проходы. Снова включают `Interactable` (комната найдена), обучение, обводка смерти и скрытности. После `Room.MeshDisabled` обводку комнаты обратно не включают.

`InteractableUI.ShowButtons` рисует кнопки действия у объекта. Позиция подхода: `rightUsePosition`, `leftUsePosition`, `usePosition`.

## Бой и здоровье

`CombatSystem.StartCombat` / `Attack` / `Shot` / `UseGrenade` / `Reload`. Цели в `targets`, союзники в `Allies`. `Aggressive` может включиться, если в инвентаре игрока есть предмет с именем `aggressiveItem.name`.

`HealthSystem.ApplyDamage(damage, Body, DamageType, weaponName)`. Части тела — enum `Body` в `BodyPart.cs`. Смерть: `Death`, окно `PlayerDeath` (вложенный класс в `HealthSystem.cs`). Лечение: `UseMedKit`, `ApplyHeal`, `ApplyHealRad`, `SexHeal`.

`Bullet` летит к цели и наносит урон. `GrenadeUIManager` обновляет кнопку гранаты.

`Radiation.currentRad` копится в радиоактивной комнате. Иконка: `EffectsUI.RadiationEffect`.

## Диалоги и квесты

`Dialogue` висит на NPC. Узлы `DialogueNode` (текст NPC на три языка, отдельно male/female) и ответы `Answer`.

`AnswerType`: None, SpeakEnd, Quest, Barter, Aggressive, Sex, Doctor, Unarmed, Steal.

Поля ответа — это действия, не только текст: переход `ToNode`, квест `Quest`/`QuestPart`, проверка навыка `Skill`/`SkillCheck`/`FailNode`, предмет, дверь, контейнер, ремонт, деньги, опыт, `kill`, `hasLeft`, переход в `sceneName`, открытие карты `Fog` или `openFullMap`, изменение атрибута. Менять набор полей ответа — значит менять данные, уже расставленные на префабах.

`DialogueSystem` показывает окно, камера с тегом `Dialogue Camera` садится на якорь NPC.

`QuestSystem.quests[]` — порядок важен, индексы пишутся в диалоги и в сохранения. `QuestType`: Dialogue, Item, Murder. Часть квеста `QuestPart` знает тип, предмет или `characterName`. Завершение: `CompletePart`, `CompleteQuest`. Награда — `XP` и опционально `AchivementID` (Google Play Games, `Assets/GPGSIds.cs`).

Жёсткая связь: если квест с индексом **13** завершён, `SaveScript` включает объект машины (`carInventory.transform.parent`) на сценах, где `SceneManagerScript.car == true`. Не сдвигать этот квест в массиве.

`ExperienceSystem.AddXP` — статический набор опыта. Уровень и XP сохраняются отдельно от квестов.

`TrainingSystem` — обучение только на сцене `Bunker`, пока `complete == false`. Шаги — вложенный `TrainingPart` с флагами, какие кнопки включить. Это длинный линейный сценарий, не общая система туториалов.

## Карта

`Map` + клетки `Fog`. `Fog.find` — локация открыта. `Fog.Location` хранит `sceneName` и тексты на трёх языках.

Радиус открытия тумана: 175. После таймера путешествия `Map` может начать случайную встречу из `randomEncounters`, если она ещё не в `attendedRandomEncounter`. Сцены встреч: `Random Encounter 1` … `Random Encounter 7`.

Ключ позиции маркера игрока на карте — `PlayerMapPotionIndex` (опечатка Potion, не Position).

## Крафт, перки, журнал

`Blueprint` требует `needScienceSkill` и `needItems`. `CraftSystem.ShowBlueprint` / `CraftItem`.

`Perk` привязан к `Skills` и `id`, тексты на трёх языках, порог `needPoints`. `PerkSystem.TakePerk` тратит `points`.

`EventLog.Print(text, color)` — строка журнала. `EffectsUI` — статическое включение иконок эффектов (имена методов со Steath, не Stealth).

`LanguageManager` проходит по списку `LanguageComponent` и подставляет текст в `TMP_Text` на том же объекте. Индекс языка в сохранении: 0 русский, 1 английский, 2 индонезийский, дальше языки пула td-tanks. Базовые три строки остаются в полях объектов. `Localization.T` для остальных языков читает `Resources/Localization`. Подписи рисует динамический TMP-атлас Mustica Pro. Буквы, которые в нём есть, остаются его. Иероглифы, хангыль и вьетнамские знаки, которых в Mustica нет, добираются из четырёх динамических атласов Source Han Sans в `Assets/Fonts/Fallback`. Они стоят в `m_FallbackFontAssetTable` у Mustica. `LanguageManager` при смене языка ставит первым атлас нужного региона: японский, корейский, упрощённый или традиционный китайский.

## Камера и настройки

На экран мир рисует только камера с тегом `MainCamera`. `CameraZoom` на ней: зум, перетаскивание, режим инвентаря (`InventoryCamera`), фокус на игроке (`OnPlayerPosition`). Системы берут её через `Camera.main`.

`CameraScript` держит пропорции под `DefaultResolution`.

Портреты — отдельные камеры в RenderTexture, не второй вид на локацию. `PortraitCameras` на загрузке каждой сцены их выключает. `DialogueSystem` включает камеру NPC (`NPC Render Texture`, тег `Dialogue Camera`, только слой NPC, far 1.5) и камеру игрока (`Player Render Texture`) на время диалога и сажает камеру NPC на якорь говорящего. `Inventory.ShowInventory` включает `Inventory Camera` (`Inventory Player`) и выключает её в `CloseInventory` / `CloseInventoryButton`. Пока окно закрыто, эти камеры не рендерят. Текстуры 1024×1024: портреты в UI 250 и 700 пикселей. Не оставлять эти камеры включёнными в сцене и не поднимать размер текстур обратно к 4096.

`Settings`: качество 0–2 (три URP-тира), тени, лимит FPS 30 / 60 / без лимита (`FpsTargetUnlimited = -1`, в рантайме ставится 9999), счётчик FPS, громкость музыки и звуков, язык. Консоль SRDebugger открывается только кнопкой `Debug Console Button` в левом нижнем углу этого окна (иконка терминала). Невидимый тройной тап сверху слева и горячие клавиши выключены в `Assets/StompyRobot/SRDebugger/usr/Resources/SRDebugger/Settings.asset`. Миграция старого качества: ключ `Settings_QualityMigratedToUrp3Tiers`. На Android, если `Settings_QualityLevel` ещё нет, старт с тира 0 (Low), не с High из префаба `Canvas`. Масштаб кадра: Low 0.8, Medium 0.9, High 1. Уже сохранённый уровень качества не перезаписывается.

## UI, который легко сломать

Подписи интерфейса — TextMesh Pro (`TMP_Text`) с Auto Size. Верх кегля — размер, который задан в префабе. Низ — 36% от него, как у кнопки ответа (50 → 18), чтобы длинный перевод ужимался в рамку и не схлопывался в точку. Код пишет перевод в `TMP_Text.text` и `.color`. Старый `UnityEngine.UI.Text` для подписей не используется.

`Inventory.StartInventory` делает `GameObject.Find("Canvas").transform.GetChild(11)` и дальше берёт панели по дочерним индексам. Порядок детей `Canvas` на игровых сценах менять нельзя, пока этот код не переведён на сериализованные ссылки.

Часть окон уже на `[SerializeField]` (`DialogueSystem`, `QuestSystem`, `Settings`, `Map`). Новые ссылки делать сериализованными полями, не новыми `GetChild`.

## Поток кадра взаимодействия

1. Игрок тапает пол или объект (`PrimaryPointerInput` → `CharacterMovement`).
2. Агент идёт к точке или к `usePosition`.
3. По прибытии `Interactable.Use` / `UseSkill`, либо `Person` открывает `DialogueSystem` или инвентарь NPC.
4. Диалог дергает квест, предмет, дверь, сцену или карту.
5. Бой и скрытность блокируют `SaveScript.CheckSave`.
6. `Save()` пишет глобальное состояние и состояние текущей сцены.
