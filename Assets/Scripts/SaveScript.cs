using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.AI;
using System.Collections;

public class SaveScript : MonoBehaviour
{
    private const string QualityMigratedToUrp3TiersKey = "Settings_QualityMigratedToUrp3Tiers";
    private const float FallbackInitializeDelaySeconds = 2.5f;

    [SerializeField] private Character character;
    [SerializeField] private int[] skillsLvlPoints;
    [SerializeField] private bool[] perks;
    [SerializeField] private Attributes attributes;

    [SerializeField] private GameObject itemsPrefab;
    [SerializeField] private int[] playerItemsID;
    [SerializeField] private float[] playerItemsNumber;
    [SerializeField] private bool[] playerItemsEquipped;

    [SerializeField] private Inventory carInventory;
    [SerializeField] private int[] carItemsID;
    [SerializeField] private float[] carItemsNumber;

    [SerializeField] private SceneManagerScript sceneManager;

    [SerializeField] private Map map;
    [SerializeField] private bool[] fog;

    [SerializeField] private ExperienceSystem experienceSystem;

    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private QuestSystem questSystem;
    [SerializeField] private bool[] questActive;
    [SerializeField] private bool[] questComplete;
    [SerializeField] private bool[] questPartActive;
    [SerializeField] private bool[] questPartComplete;

    [SerializeField] private Settings settings;

    [SerializeField] private TrainingSystem trainingSystem;

    [SerializeField] private Button saveButton;

    [SerializeField] private LanguageManager languageManager;
    private bool startLanguage;

    [SerializeField] private Animator loadingWindowAnimator;
    [SerializeField] private Animator saveWindowAnimator;

    private int groupedSaveDepth;
    private bool isLoadCompleted;
    private bool isSceneInitialized;

    void FlushPlayerPrefs()
    {
        if (groupedSaveDepth == 0)
            PlayerPrefs.Save();
    }

    void BeginGroupedSave()
    {
        groupedSaveDepth++;
    }

    void EndGroupedSave()
    {
        groupedSaveDepth--;
        if (groupedSaveDepth <= 0)
        {
            groupedSaveDepth = 0;
            FlushPlayerPrefs();
        }
    }

    public void NoteQualityUsesCurrentScale()
    {
        PlayerPrefs.SetInt(QualityMigratedToUrp3TiersKey, 1);
    }

    private bool IsCharacterCreatorScene()
    {
        return sceneManager != null && sceneManager.sceneName == "CharecterCreator";
    }

    private static T[] DeserializeArray<T>(string json)
    {
        if (string.IsNullOrEmpty(json))
            return null;

        SerializationWrapper<T> wrapper = JsonUtility.FromJson<SerializationWrapper<T>>(json);
        return wrapper != null ? wrapper.data : null;
    }

    private void Awake()
    {
        if (sceneManager == null)
        {
            sceneManager = GetComponent<SceneManagerScript>();
        }

        if (character != null)
        {
            attributes = character.Attributes;
        }

        if (IsCharacterCreatorScene())
        {
            if (loadingWindowAnimator != null)
            {
                loadingWindowAnimator.SetBool("Loading", false);
            }

            if (PlayerPrefs.HasKey("StartLanguage"))
            {
                startLanguage = PlayerPrefs.GetInt("StartLanguage") == 1;
                int savedLanguageIndex = PlayerPrefs.HasKey("Language") ? PlayerPrefs.GetInt("Language") : (int)Language.English;
                if (languageManager != null)
                {
                    languageManager.SetLanguage(Localization.ClampIndex(savedLanguageIndex));
                }
            }
            else
            {
                startLanguage = false;
            }

            isLoadCompleted = true;
            isSceneInitialized = true;

            if (PlayerPrefs.HasKey("SceneName"))
            {
                string savedSceneName = PlayerPrefs.GetString("SceneName");
                if (!string.IsNullOrEmpty(savedSceneName))
                {
                    sceneManager.LoadScene(savedSceneName);
                    return;
                }
            }

            if (startLanguage == false)
            {
                startLanguage = true;

                Language detected = Localization.FromSystem(Application.systemLanguage);
                if (languageManager != null)
                {
                    languageManager.SetLanguage(detected);
                }
                SaveLanguage((int)detected);

                PlayerPrefs.SetInt("StartLanguage", 1);
                FlushPlayerPrefs();
            }
            else
            {
                LoadLanguage();
            }

            if (settings != null)
            {
                settings.ShowCurrentLanguage();
            }

            return;
        }

        isLoadCompleted = false;
        isSceneInitialized = false;

        if (PlayerPrefs.HasKey(sceneManager.sceneName + "R"))
        {
            sceneManager.reset = PlayerPrefs.GetInt(sceneManager.sceneName + "R") == 1;
        }

        LoadLanguage();

        if (sceneManager.car && carInventory != null && PlayerPrefs.HasKey("QuestsComplete"))
        {
            bool[] savedQuestsComplete = DeserializeArray<bool>(PlayerPrefs.GetString("QuestsComplete"));
            if (savedQuestsComplete != null && savedQuestsComplete.Length > 13 && savedQuestsComplete[13])
            {
                if (carInventory.transform.parent != null)
                {
                    carInventory.transform.parent.gameObject.SetActive(true);
                }
            }
        }

        if (sceneManager.reset == false)
        {
            Load();
        }
        else
        {
            LoadQuests();
            LoadCharacter();
            LoadStats();
            LoadPerks();
            LoadInventory();
            LoadMap();
            LoadSettings();
            LoadTraining();
        }

        if (sceneManager.sceneName == "Bunker" && trainingSystem != null && trainingSystem.complete == false)
        {
            trainingSystem.gameObject.SetActive(true);
        }

        isLoadCompleted = true;
        SaveLastSceneName();

        if (loadingWindowAnimator != null)
        {
            loadingWindowAnimator.SetBool("Loading", false);
        }

        StartCoroutine(FallbackInitializeScene());
    }

    private IEnumerator FallbackInitializeScene()
    {
        yield return new WaitForSecondsRealtime(FallbackInitializeDelaySeconds);

        if (!isSceneInitialized && isLoadCompleted && !IsCharacterCreatorScene())
        {
            SaveToStart();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && isLoadCompleted)
        {
            PlayerPrefs.Save();
        }
    }

    private void OnApplicationQuit()
    {
        if (isLoadCompleted)
        {
            PlayerPrefs.Save();
        }
    }

    private void Update()
    {
        CheckSave();
    }

    bool saveButtonKnown;
    bool saveButtonAllowed;

    public void CheckSave()
    {
        if (character != null && character.stealthSystem != null && character.combatSystem != null && saveButton != null)
        {
            bool allowed = character.stealthSystem.stealth == false && character.combatSystem.combat == false;
            if (saveButtonKnown && saveButtonAllowed == allowed)
                return;

            saveButtonKnown = true;
            saveButtonAllowed = allowed;
            saveButton.interactable = allowed;
            saveButton.gameObject.transform.GetChild(0).gameObject.SetActive(allowed);
            saveButton.gameObject.transform.GetChild(1).gameObject.SetActive(!allowed);
        }
    }

    public void SaveCharacter()
    {
        if (!isLoadCompleted || character == null)
            return;

        PlayerPrefs.SetString("CharacterName", character.characterName);
        PlayerPrefs.SetInt("CharacterMale", character.male ? 1 : 0);

        PlayerPrefs.SetInt("HairIndex", character.currentHairIndex);
        PlayerPrefs.SetInt("BeardIndex", character.currentBeardIndex);
        PlayerPrefs.SetInt("AccessoriesIndex", character.currentAccessoriesIndex);
        PlayerPrefs.SetInt("SkinIndex", character.currentSkinIndex);

        if (character.Attributes != null)
        {
            PlayerPrefs.SetInt("Attributes_Strength", character.Attributes.Strength);
            PlayerPrefs.SetInt("Attributes_Agility", character.Attributes.Agility);
            PlayerPrefs.SetInt("Attributes_Intelligence", character.Attributes.Intelligence);
            PlayerPrefs.SetInt("Attributes_Charisma", character.Attributes.Charisma);
            PlayerPrefs.SetInt("Attributes_Points", character.Attributes.points);
        }

        FlushPlayerPrefs();
    }

    public void LoadCharacter()
    {
        if (character == null)
            return;

        if (PlayerPrefs.HasKey("CharacterName"))
        {
            character.characterName = PlayerPrefs.GetString("CharacterName");
        }

        if (PlayerPrefs.HasKey("CharacterMale"))
        {
            character.male = PlayerPrefs.GetInt("CharacterMale") == 1;
        }

        if (PlayerPrefs.HasKey("HairIndex"))
        {
            character.currentHairIndex = PlayerPrefs.GetInt("HairIndex");
        }
        if (PlayerPrefs.HasKey("BeardIndex"))
        {
            character.currentBeardIndex = PlayerPrefs.GetInt("BeardIndex");
        }
        if (PlayerPrefs.HasKey("AccessoriesIndex"))
        {
            character.currentAccessoriesIndex = PlayerPrefs.GetInt("AccessoriesIndex");
        }
        if (PlayerPrefs.HasKey("SkinIndex"))
        {
            character.currentSkinIndex = PlayerPrefs.GetInt("SkinIndex");
        }

        if (character.Attributes != null && PlayerPrefs.HasKey("Attributes_Strength"))
        {
            character.Attributes.Strength = PlayerPrefs.GetInt("Attributes_Strength");
            character.Attributes.Agility = PlayerPrefs.GetInt("Attributes_Agility");
            character.Attributes.Intelligence = PlayerPrefs.GetInt("Attributes_Intelligence");
            character.Attributes.Charisma = PlayerPrefs.GetInt("Attributes_Charisma");
            character.Attributes.points = PlayerPrefs.GetInt("Attributes_Points");
        }
    }

    public void SaveStats()
    {
        if (!isLoadCompleted || character == null)
            return;

        if (skillsLvlPoints != null && character.CharacterSkills != null)
        {
            int count = Mathf.Min(skillsLvlPoints.Length, character.CharacterSkills.Length);
            for (int i = 0; i < count; i++)
            {
                if (character.CharacterSkills[i] != null)
                {
                    skillsLvlPoints[i] = character.CharacterSkills[i].lvlPoints;
                }
            }

            string skillsLvlPointsJson = JsonUtility.ToJson(new SerializationWrapper<int>(skillsLvlPoints));
            PlayerPrefs.SetString("SkillsLvlPoints", skillsLvlPointsJson);
        }

        HealthSystem healthSystem = character.GetComponent<HealthSystem>();
        if (healthSystem != null)
        {
            PlayerPrefs.SetFloat("CurrentHP", healthSystem.health);
        }

        if (experienceSystem != null)
        {
            PlayerPrefs.SetFloat("XP", experienceSystem.GetCurrentXP);
            PlayerPrefs.SetInt("LVL", experienceSystem.GetCurrentLVL);
        }

        Radiation radiation = character.GetComponent<Radiation>();
        if (radiation != null)
        {
            PlayerPrefs.SetFloat("CurrentRadiation", radiation.currentRad);
        }

        FlushPlayerPrefs();
    }

    public void LoadStats()
    {
        if (character == null)
            return;

        if (PlayerPrefs.HasKey("SkillsLvlPoints") && character.CharacterSkills != null)
        {
            int[] savedSkillsLvlPoints = DeserializeArray<int>(PlayerPrefs.GetString("SkillsLvlPoints"));
            if (savedSkillsLvlPoints != null)
            {
                int count = Mathf.Min(character.CharacterSkills.Length, savedSkillsLvlPoints.Length);
                for (int i = 0; i < count; i++)
                {
                    if (character.CharacterSkills[i] != null)
                    {
                        character.CharacterSkills[i].lvlPoints = savedSkillsLvlPoints[i];
                    }
                }
            }
        }

        HealthSystem healthSystem = character.GetComponent<HealthSystem>();
        if (healthSystem != null && PlayerPrefs.HasKey("CurrentHP"))
        {
            healthSystem.health = PlayerPrefs.GetFloat("CurrentHP");
        }

        if (experienceSystem != null && PlayerPrefs.HasKey("XP") && PlayerPrefs.HasKey("LVL"))
        {
            float xp = PlayerPrefs.GetFloat("XP");
            int lvl = PlayerPrefs.GetInt("LVL");
            experienceSystem.SetXP_LVL(xp, lvl);
        }

        Radiation radiation = character.GetComponent<Radiation>();
        if (radiation != null)
        {
            if (PlayerPrefs.HasKey("CurrentRadiation"))
            {
                radiation.currentRad = PlayerPrefs.GetFloat("CurrentRadiation");
            }
            radiation.StartRad();
        }
    }

    public void SavePerks()
    {
        if (!isLoadCompleted || character == null || character.PerkSystem == null)
            return;

        PlayerPrefs.SetInt("PerksPoints", character.PerkSystem.points);

        if (perks != null && character.PerkSystem.perks != null)
        {
            int count = Mathf.Min(perks.Length, character.PerkSystem.perks.Length);
            for (int i = 0; i < count; i++)
            {
                if (character.PerkSystem.perks[i] != null)
                {
                    perks[i] = character.PerkSystem.perks[i].Active;
                }
            }

            string perksJson = JsonUtility.ToJson(new SerializationWrapper<bool>(perks));
            PlayerPrefs.SetString("Perks", perksJson);
        }

        FlushPlayerPrefs();
    }

    public void LoadPerks()
    {
        if (character == null || character.PerkSystem == null)
            return;

        if (PlayerPrefs.HasKey("PerksPoints"))
        {
            character.PerkSystem.points = PlayerPrefs.GetInt("PerksPoints");
        }

        if (PlayerPrefs.HasKey("Perks") && character.PerkSystem.perks != null)
        {
            bool[] savedPerks = DeserializeArray<bool>(PlayerPrefs.GetString("Perks"));
            if (savedPerks != null)
            {
                int count = Mathf.Min(savedPerks.Length, character.PerkSystem.perks.Length);
                for (int i = 0; i < count; i++)
                {
                    if (character.PerkSystem.perks[i] != null)
                    {
                        character.PerkSystem.perks[i].Active = savedPerks[i];
                    }
                }
            }
        }
    }

    public void SaveInventory()
    {
        if (!isLoadCompleted || character == null || character.Inventory == null)
            return;

        PlayerPrefs.SetInt("Money", character.Inventory.money);

        if (playerItemsID != null && playerItemsNumber != null && playerItemsEquipped != null && character.Inventory.items != null)
        {
            int playerCount = Mathf.Min(character.Inventory.items.Length,
                Mathf.Min(playerItemsID.Length, Mathf.Min(playerItemsNumber.Length, playerItemsEquipped.Length)));

            for (int i = 0; i < playerCount; i++)
            {
                if (character.Inventory.items[i] != null)
                {
                    playerItemsID[i] = character.Inventory.items[i].ID;
                    playerItemsNumber[i] = character.Inventory.items[i].number;
                    playerItemsEquipped[i] = character.Inventory.items[i].equipped;
                }
                else
                {
                    playerItemsID[i] = -1;
                    playerItemsNumber[i] = 0;
                    playerItemsEquipped[i] = false;
                }
            }

            string itemsIDJson = JsonUtility.ToJson(new SerializationWrapper<int>(playerItemsID));
            string itemsNumberJson = JsonUtility.ToJson(new SerializationWrapper<float>(playerItemsNumber));
            string itemsEquippedJson = JsonUtility.ToJson(new SerializationWrapper<bool>(playerItemsEquipped));

            PlayerPrefs.SetString("PlayerItemsID", itemsIDJson);
            PlayerPrefs.SetString("PlayerItemsNumber", itemsNumberJson);
            PlayerPrefs.SetString("PlayerItemsEquipped", itemsEquippedJson);
        }

        if (carInventory != null && carInventory.items != null && carItemsID != null && carItemsNumber != null)
        {
            int carCount = Mathf.Min(carInventory.items.Length, Mathf.Min(carItemsID.Length, carItemsNumber.Length));
            for (int i = 0; i < carCount; i++)
            {
                if (carInventory.items[i] != null)
                {
                    carItemsID[i] = carInventory.items[i].ID;
                    carItemsNumber[i] = carInventory.items[i].number;
                }
                else
                {
                    carItemsID[i] = -1;
                    carItemsNumber[i] = 0;
                }
            }

            string carItemsIDJson = JsonUtility.ToJson(new SerializationWrapper<int>(carItemsID));
            string carItemsNumberJson = JsonUtility.ToJson(new SerializationWrapper<float>(carItemsNumber));

            PlayerPrefs.SetString("CarItemsID", carItemsIDJson);
            PlayerPrefs.SetString("CarItemsNumber", carItemsNumberJson);
        }

        FlushPlayerPrefs();
    }

    public void LoadInventory()
    {
        if (character == null || character.Inventory == null)
            return;

        if (PlayerPrefs.HasKey("Money"))
        {
            character.Inventory.money = PlayerPrefs.GetInt("Money");
        }

        int prefabChildCount = itemsPrefab != null ? itemsPrefab.transform.childCount : 0;

        if (PlayerPrefs.HasKey("PlayerItemsID") && character.Inventory.items != null && prefabChildCount > 0)
        {
            int[] savedItemsID = DeserializeArray<int>(PlayerPrefs.GetString("PlayerItemsID"));
            float[] savedItemsNumber = DeserializeArray<float>(PlayerPrefs.GetString("PlayerItemsNumber"));
            bool[] savedItemsEquipped = DeserializeArray<bool>(PlayerPrefs.GetString("PlayerItemsEquipped"));

            if (savedItemsID != null && savedItemsNumber != null && savedItemsEquipped != null)
            {
                int count = Mathf.Min(character.Inventory.items.Length,
                    Mathf.Min(savedItemsID.Length, Mathf.Min(savedItemsNumber.Length, savedItemsEquipped.Length)));

                for (int i = 0; i < count; i++)
                {
                    int itemId = savedItemsID[i];
                    if (itemId >= 0 && itemId < prefabChildCount)
                    {
                        Item prefabItem = itemsPrefab.transform.GetChild(itemId).GetComponent<Item>();
                        if (prefabItem != null)
                        {
                            Item newItem = Instantiate(prefabItem, character.Inventory.transform);
                            newItem.ID = itemId;
                            newItem.number = savedItemsNumber[i];
                            newItem.equipped = savedItemsEquipped[i];
                            character.Inventory.items[i] = newItem;
                        }
                        else
                        {
                            character.Inventory.items[i] = null;
                        }
                    }
                    else
                    {
                        character.Inventory.items[i] = null;
                    }
                }
            }
        }

        if (carInventory != null && carInventory.items != null && PlayerPrefs.HasKey("CarItemsID") && prefabChildCount > 0)
        {
            int[] savedCarItemsID = DeserializeArray<int>(PlayerPrefs.GetString("CarItemsID"));
            float[] savedCarItemsNumber = DeserializeArray<float>(PlayerPrefs.GetString("CarItemsNumber"));

            if (savedCarItemsID != null && savedCarItemsNumber != null)
            {
                int count = Mathf.Min(carInventory.items.Length, Mathf.Min(savedCarItemsID.Length, savedCarItemsNumber.Length));
                for (int i = 0; i < count; i++)
                {
                    int itemId = savedCarItemsID[i];
                    if (itemId >= 0 && itemId < prefabChildCount)
                    {
                        Item prefabItem = itemsPrefab.transform.GetChild(itemId).GetComponent<Item>();
                        if (prefabItem != null)
                        {
                            Item newItem = Instantiate(prefabItem, carInventory.transform);
                            newItem.ID = itemId;
                            newItem.number = savedCarItemsNumber[i];
                            carInventory.items[i] = newItem;
                        }
                        else
                        {
                            carInventory.items[i] = null;
                        }
                    }
                    else
                    {
                        carInventory.items[i] = null;
                    }
                }
            }
        }
    }

    public void SaveQuests()
    {
        if (!isLoadCompleted || questSystem == null || questSystem.quests == null)
            return;

        int questCount = Mathf.Min(questSystem.quests.Length, Mathf.Min(questActive.Length, questComplete.Length));
        for (int i = 0; i < questCount; i++)
        {
            questComplete[i] = questSystem.quests[i].Complete;
            questActive[i] = questSystem.quests[i].Active;

            if (questSystem.quests[i].QuestParts != null)
            {
                for (int j = 0; j < questSystem.quests[i].QuestParts.Length; j++)
                {
                    int partIdx = j + i * 4;
                    if (partIdx < questPartActive.Length && partIdx < questPartComplete.Length)
                    {
                        questPartActive[partIdx] = questSystem.quests[i].QuestParts[j].Active;
                        questPartComplete[partIdx] = questSystem.quests[i].QuestParts[j].Complete;
                    }
                }
            }
        }

        string questActiveJson = JsonUtility.ToJson(new SerializationWrapper<bool>(questActive));
        string questCompleteJson = JsonUtility.ToJson(new SerializationWrapper<bool>(questComplete));
        string questPartActiveJson = JsonUtility.ToJson(new SerializationWrapper<bool>(questPartActive));
        string questPartCompleteJson = JsonUtility.ToJson(new SerializationWrapper<bool>(questPartComplete));
        PlayerPrefs.SetString("QuestsActive", questActiveJson);
        PlayerPrefs.SetString("QuestsComplete", questCompleteJson);
        PlayerPrefs.SetString("QuestsPartActive", questPartActiveJson);
        PlayerPrefs.SetString("QuestsPartComplete", questPartCompleteJson);

        FlushPlayerPrefs();
    }

    public void LoadQuests()
    {
        if (questSystem == null || questSystem.quests == null || !PlayerPrefs.HasKey("QuestsActive"))
            return;

        bool[] savedQuestsActive = DeserializeArray<bool>(PlayerPrefs.GetString("QuestsActive"));
        bool[] savedQuestsComplete = DeserializeArray<bool>(PlayerPrefs.GetString("QuestsComplete"));
        bool[] savedQuestsPartActive = DeserializeArray<bool>(PlayerPrefs.GetString("QuestsPartActive"));
        bool[] savedQuestsPartComplete = DeserializeArray<bool>(PlayerPrefs.GetString("QuestsPartComplete"));

        if (savedQuestsActive == null || savedQuestsComplete == null)
            return;

        int questCount = Mathf.Min(questSystem.quests.Length, Mathf.Min(savedQuestsActive.Length, savedQuestsComplete.Length));
        for (int i = 0; i < questCount; i++)
        {
            questSystem.quests[i].Active = savedQuestsActive[i];
            questSystem.quests[i].Complete = savedQuestsComplete[i];

            if (questSystem.quests[i].QuestParts != null && savedQuestsPartActive != null && savedQuestsPartComplete != null)
            {
                for (int j = 0; j < questSystem.quests[i].QuestParts.Length; j++)
                {
                    int partIdx = j + i * 4;
                    if (partIdx < savedQuestsPartActive.Length && partIdx < savedQuestsPartComplete.Length)
                    {
                        questSystem.quests[i].QuestParts[j].Active = savedQuestsPartActive[partIdx];
                        questSystem.quests[i].QuestParts[j].Complete = savedQuestsPartComplete[partIdx];
                    }
                }
            }
        }
    }

    public void SaveMap()
    {
        if (!isLoadCompleted || map == null)
            return;

        if (fog != null && map.Fog != null)
        {
            int fogCount = Mathf.Min(fog.Length, map.Fog.Length);
            for (int i = 0; i < fogCount; i++)
            {
                if (map.Fog[i] != null)
                {
                    fog[i] = map.Fog[i].find;
                }
            }

            string fogJson = JsonUtility.ToJson(new SerializationWrapper<bool>(fog));
            PlayerPrefs.SetString("Fog", fogJson);
        }

        if (map.attendedRandomEncounter != null)
        {
            string encountersJson = JsonUtility.ToJson(new SerializationWrapper<bool>(map.attendedRandomEncounter));
            PlayerPrefs.SetString("RandomEncounters", encountersJson);
        }

        if (map.lastCell != null && map.Fog != null)
        {
            for (int i = 0; i < map.Fog.Length; i++)
            {
                if (map.Fog[i] != null && map.Fog[i].name == map.lastCell.name)
                {
                    PlayerPrefs.SetInt("PlayerMapPotionIndex", i);
                    break;
                }
            }
        }

        FlushPlayerPrefs();
    }

    public void LoadMap()
    {
        if (map == null)
            return;

        if (PlayerPrefs.HasKey("Fog") && map.Fog != null)
        {
            bool[] savedFog = DeserializeArray<bool>(PlayerPrefs.GetString("Fog"));
            if (savedFog != null)
            {
                int fogCount = Mathf.Min(map.Fog.Length, savedFog.Length);
                if (fog != null)
                {
                    fogCount = Mathf.Min(fogCount, fog.Length);
                }

                for (int i = 0; i < fogCount; i++)
                {
                    if (map.Fog[i] != null)
                    {
                        map.Fog[i].find = savedFog[i];
                    }
                }
            }
        }

        if (PlayerPrefs.HasKey("RandomEncounters") && map.attendedRandomEncounter != null)
        {
            bool[] savedEncounters = DeserializeArray<bool>(PlayerPrefs.GetString("RandomEncounters"));
            if (savedEncounters != null)
            {
                int count = Mathf.Min(map.attendedRandomEncounter.Length, savedEncounters.Length);
                for (int i = 0; i < count; i++)
                {
                    map.attendedRandomEncounter[i] = savedEncounters[i];
                }
            }
        }

        if (PlayerPrefs.HasKey("PlayerMapPotionIndex") && map.Fog != null && map.PlayerMapPoint != null)
        {
            int playerMapPointIndex = PlayerPrefs.GetInt("PlayerMapPotionIndex");
            if (playerMapPointIndex >= 0 && playerMapPointIndex < map.Fog.Length && map.Fog[playerMapPointIndex] != null)
            {
                map.PlayerMapPoint.transform.position = map.Fog[playerMapPointIndex].transform.position;
            }
        }
    }

    public void SaveSettings()
    {
        if (!isLoadCompleted || settings == null)
            return;

        PlayerPrefs.SetInt("Settings_QualityLevel", settings.qualityLevel);
        PlayerPrefs.SetInt("Settings_Shadows", settings.shadows ? 1 : 0);
        PlayerPrefs.SetInt("Settings_FPSTarget", settings.fpsTarget);
        PlayerPrefs.SetInt("Settings_FPS", settings.fps ? 1 : 0);
        PlayerPrefs.SetFloat("Settings_MusicValue", settings.musicValue);
        PlayerPrefs.SetFloat("Settings_SoundsValue", settings.soundsValue);
        PlayerPrefs.SetInt("Language", settings.languageIndex);

        FlushPlayerPrefs();
    }

    public void LoadSettings()
    {
        if (settings == null)
            return;

        if (PlayerPrefs.HasKey("Settings_QualityLevel"))
        {
            int raw = PlayerPrefs.GetInt("Settings_QualityLevel");
            if (!PlayerPrefs.HasKey(QualityMigratedToUrp3TiersKey))
            {
                settings.qualityLevel = Mathf.Clamp(raw / 2, 0, 2);
                PlayerPrefs.SetInt("Settings_QualityLevel", settings.qualityLevel);
                PlayerPrefs.SetInt(QualityMigratedToUrp3TiersKey, 1);
            }
            else
            {
                settings.qualityLevel = Mathf.Clamp(raw, 0, 2);
            }
        }

        if (PlayerPrefs.HasKey("Settings_Shadows"))
        {
            settings.shadows = PlayerPrefs.GetInt("Settings_Shadows") == 1;
        }

        if (PlayerPrefs.HasKey("Settings_FPSTarget"))
        {
            settings.fpsTarget = PlayerPrefs.GetInt("Settings_FPSTarget");
        }

        if (PlayerPrefs.HasKey("Settings_FPS"))
        {
            settings.fps = PlayerPrefs.GetInt("Settings_FPS") == 1;
        }

        if (PlayerPrefs.HasKey("Settings_MusicValue"))
        {
            settings.musicValue = PlayerPrefs.GetFloat("Settings_MusicValue");
        }

        if (PlayerPrefs.HasKey("Settings_SoundsValue"))
        {
            settings.soundsValue = PlayerPrefs.GetFloat("Settings_SoundsValue");
        }

        if (PlayerPrefs.HasKey("Language"))
        {
            settings.languageIndex = PlayerPrefs.GetInt("Language");
        }

        settings.UpdateSettings();
    }

    public void SaveLastSceneName()
    {
        if (sceneManager == null)
            return;

        PlayerPrefs.SetString("SceneName", sceneManager.sceneName);
        FlushPlayerPrefs();
    }

    public void SaveTraining()
    {
        if (!isLoadCompleted || trainingSystem == null)
            return;

        PlayerPrefs.SetInt("Training", trainingSystem.complete ? 1 : 0);
        FlushPlayerPrefs();
    }

    public void LoadTraining()
    {
        if (trainingSystem != null && PlayerPrefs.HasKey("Training"))
        {
            trainingSystem.complete = PlayerPrefs.GetInt("Training") == 1;
        }
    }

    public void SaveScene()
    {
        if (!isLoadCompleted || sceneManager == null)
            return;

        if (sceneManager.rooms != null && sceneManager.find != null)
        {
            int roomCount = Mathf.Min(sceneManager.rooms.Length, sceneManager.find.Length);
            for (int i = 0; i < roomCount; i++)
            {
                if (sceneManager.rooms[i] != null)
                {
                    sceneManager.find[i] = sceneManager.rooms[i].find;
                }
            }
        }

        if (sceneManager.dialogues != null && sceneManager.characters != null)
        {
            int npcCount = Mathf.Min(sceneManager.dialogues.Length, sceneManager.characters.Length);
            for (int i = 0; i < npcCount; i++)
            {
                if (sceneManager.currentNodes != null && i < sceneManager.currentNodes.Length && sceneManager.dialogues[i] != null)
                {
                    sceneManager.currentNodes[i] = sceneManager.dialogues[i].currentNode;
                }

                Character npc = sceneManager.characters[i];
                if (npc != null)
                {
                    HealthSystem npcHealth = npc.GetComponent<HealthSystem>();
                    if (npcHealth != null && sceneManager.health != null && i < sceneManager.health.Length)
                    {
                        sceneManager.health[i] = npcHealth.health;
                    }
                    if (npc.combatSystem != null)
                    {
                        if (sceneManager.aggressive != null && i < sceneManager.aggressive.Length)
                            sceneManager.aggressive[i] = npc.combatSystem.Aggressive;
                        if (sceneManager.canDialogue != null && i < sceneManager.canDialogue.Length)
                            sceneManager.canDialogue[i] = npc.combatSystem.CanDialogue;
                    }
                    if (sceneManager.hasLeft != null && i < sceneManager.hasLeft.Length)
                    {
                        sceneManager.hasLeft[i] = npc.hasLeft;
                    }
                }
            }
        }

        if (sceneManager.inventories != null)
        {
            for (int i = 0; i < sceneManager.inventories.Length; i++)
            {
                Inventory inv = sceneManager.inventories[i];
                if (inv == null)
                    continue;

                if (sceneManager.money != null && i < sceneManager.money.Length)
                {
                    sceneManager.money[i] = inv.money;
                }

                if (inv.items != null && sceneManager.itemsID != null && sceneManager.itemsNumber != null &&
                    sceneManager.itemsEquipped != null && sceneManager.itemsSell != null)
                {
                    for (int j = 0; j < inv.items.Length; j++)
                    {
                        int flatIdx = j + i * 25;
                        if (flatIdx >= sceneManager.itemsID.Length || flatIdx >= sceneManager.itemsNumber.Length ||
                            flatIdx >= sceneManager.itemsEquipped.Length || flatIdx >= sceneManager.itemsSell.Length)
                        {
                            break;
                        }

                        if (inv.items[j] != null)
                        {
                            sceneManager.itemsID[flatIdx] = inv.items[j].ID;
                            sceneManager.itemsNumber[flatIdx] = inv.items[j].number;
                            sceneManager.itemsEquipped[flatIdx] = inv.items[j].equipped;
                            sceneManager.itemsSell[flatIdx] = inv.items[j].sell;
                        }
                        else
                        {
                            sceneManager.itemsID[flatIdx] = -1;
                            sceneManager.itemsNumber[flatIdx] = 0;
                            sceneManager.itemsEquipped[flatIdx] = false;
                            sceneManager.itemsSell[flatIdx] = false;
                        }
                    }
                }
            }
        }

        if (sceneManager.powerBoxes != null && sceneManager.works != null)
        {
            int powerCount = Mathf.Min(sceneManager.powerBoxes.Length, sceneManager.works.Length);
            for (int i = 0; i < powerCount; i++)
            {
                if (sceneManager.powerBoxes[i] != null)
                {
                    sceneManager.works[i] = sceneManager.powerBoxes[i].works;
                }
            }
        }

        if (sceneManager.interactableObjects != null)
        {
            for (int i = 0; i < sceneManager.interactableObjects.Length; i++)
            {
                Interactable interactable = sceneManager.interactableObjects[i];
                if (interactable == null)
                    continue;

                if (sceneManager.openDoors != null && i < sceneManager.openDoors.Length)
                {
                    Door door = interactable.GetComponent<Door>();
                    if (door != null)
                    {
                        sceneManager.openDoors[i] = door.open;
                    }
                }

                if (sceneManager.skills != null && i < sceneManager.skills.Length)
                {
                    if (interactable.needSkill != null)
                    {
                        sceneManager.skills[i] = interactable.needSkill.attributePoints;
                    }
                    else
                    {
                        sceneManager.skills[i] = 0;
                    }
                }
            }
        }

        if (character != null)
        {
            PlayerPrefs.SetFloat(sceneManager.sceneName + "_PlayerPositionX", character.transform.position.x);
            PlayerPrefs.SetFloat(sceneManager.sceneName + "_PlayerPositionY", character.transform.position.y);
            PlayerPrefs.SetFloat(sceneManager.sceneName + "_PlayerPositionZ", character.transform.position.z);

            if (character.characterMovement != null && character.characterMovement.CurrentRoom != null)
            {
                PlayerPrefs.SetString(sceneManager.sceneName + "_CurrentRoomName", character.characterMovement.CurrentRoom.name);
            }
        }

        PlayerPrefs.SetString(sceneManager.sceneName + "_Find", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.find)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_CurrentNodes", JsonUtility.ToJson(new SerializationWrapper<int>(sceneManager.currentNodes)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_Health", JsonUtility.ToJson(new SerializationWrapper<float>(sceneManager.health)));

        PlayerPrefs.SetString(sceneManager.sceneName + "_DeathHair", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.deathHair)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_Aggressive", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.aggressive)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_CanDialogue", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.canDialogue)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_HasLeft", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.hasLeft)));

        PlayerPrefs.SetString(sceneManager.sceneName + "_Works", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.works)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_OpenDoors", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.openDoors)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_LastRepairObject", JsonUtility.ToJson(new SerializationWrapper<string>(sceneManager.lastRepairObject)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_Skills", JsonUtility.ToJson(new SerializationWrapper<int>(sceneManager.skills)));

        PlayerPrefs.SetString(sceneManager.sceneName + "_Money", JsonUtility.ToJson(new SerializationWrapper<int>(sceneManager.money)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_ItemsID", JsonUtility.ToJson(new SerializationWrapper<int>(sceneManager.itemsID)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_ItemsNumber", JsonUtility.ToJson(new SerializationWrapper<float>(sceneManager.itemsNumber)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_ItemsEquipped", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.itemsEquipped)));
        PlayerPrefs.SetString(sceneManager.sceneName + "_ItemsSell", JsonUtility.ToJson(new SerializationWrapper<bool>(sceneManager.itemsSell)));

        FlushPlayerPrefs();
    }

    public void LoadScene()
    {
        if (sceneManager == null)
            return;

        if (character != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_PlayerPositionX"))
        {
            NavMeshAgent agent = character.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            character.transform.position = new Vector3(
                PlayerPrefs.GetFloat(sceneManager.sceneName + "_PlayerPositionX"),
                PlayerPrefs.GetFloat(sceneManager.sceneName + "_PlayerPositionY"),
                PlayerPrefs.GetFloat(sceneManager.sceneName + "_PlayerPositionZ"));
            if (agent != null) agent.enabled = true;
        }

        if (character != null && character.characterMovement != null && sceneManager.rooms != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_CurrentRoomName"))
        {
            string currentRoomName = PlayerPrefs.GetString(sceneManager.sceneName + "_CurrentRoomName");
            foreach (var room in sceneManager.rooms)
            {
                if (room != null && room.name == currentRoomName)
                {
                    character.characterMovement.CurrentRoom = room.gameObject;
                    break;
                }
            }
        }

        if (sceneManager.rooms != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_Find"))
        {
            bool[] savedSceneManagerFind = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_Find"));
            if (savedSceneManagerFind != null)
            {
                int count = Mathf.Min(sceneManager.rooms.Length, savedSceneManagerFind.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.rooms[i] == null)
                        continue;

                    sceneManager.rooms[i].find = savedSceneManagerFind[i];
                    if (sceneManager.rooms[i].find && sceneManager.rooms[i].Mesh())
                    {
                        sceneManager.rooms[i].CubeObject.Outline = sceneManager.rooms[i].CubeObject.GetComponent<Outline>();
                        sceneManager.rooms[i].MeshDisabled();
                    }
                }
            }
        }

        if (sceneManager.dialogues != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_CurrentNodes"))
        {
            int[] savedSceneManagerCurrentNodes = DeserializeArray<int>(PlayerPrefs.GetString(sceneManager.sceneName + "_CurrentNodes"));
            if (savedSceneManagerCurrentNodes != null)
            {
                int count = Mathf.Min(sceneManager.dialogues.Length, savedSceneManagerCurrentNodes.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.dialogues[i] != null)
                    {
                        sceneManager.dialogues[i].currentNode = savedSceneManagerCurrentNodes[i];
                    }
                }
            }
        }

        if (sceneManager.characters != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_Health"))
        {
            float[] savedSceneManagerHealth = DeserializeArray<float>(PlayerPrefs.GetString(sceneManager.sceneName + "_Health"));
            if (savedSceneManagerHealth != null)
            {
                int count = Mathf.Min(sceneManager.characters.Length, savedSceneManagerHealth.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.characters[i] != null)
                    {
                        HealthSystem npcHealth = sceneManager.characters[i].GetComponent<HealthSystem>();
                        if (npcHealth != null)
                        {
                            npcHealth.health = savedSceneManagerHealth[i];
                        }
                    }
                }
            }
        }

        if (sceneManager.deathHair != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_DeathHair"))
        {
            bool[] savedSceneManagerDeathHair = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_DeathHair"));
            if (savedSceneManagerDeathHair != null)
            {
                int count = Mathf.Min(sceneManager.deathHair.Length, savedSceneManagerDeathHair.Length);
                for (int i = 0; i < count; i++)
                {
                    sceneManager.deathHair[i] = savedSceneManagerDeathHair[i];
                }
            }
        }

        if (sceneManager.characters != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_Aggressive"))
        {
            bool[] savedSceneManagerAggressive = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_Aggressive"));
            if (savedSceneManagerAggressive != null)
            {
                int count = Mathf.Min(sceneManager.characters.Length, savedSceneManagerAggressive.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.characters[i] != null && sceneManager.characters[i].combatSystem != null)
                    {
                        sceneManager.characters[i].combatSystem.Aggressive = savedSceneManagerAggressive[i];
                    }
                }
            }
        }

        if (sceneManager.characters != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_CanDialogue"))
        {
            bool[] savedSceneManagerCanDialogue = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_CanDialogue"));
            if (savedSceneManagerCanDialogue != null)
            {
                int count = Mathf.Min(sceneManager.characters.Length, savedSceneManagerCanDialogue.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.characters[i] != null && sceneManager.characters[i].combatSystem != null)
                    {
                        sceneManager.characters[i].combatSystem.CanDialogue = savedSceneManagerCanDialogue[i];
                    }
                }
            }
        }

        if (sceneManager.characters != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_HasLeft"))
        {
            bool[] savedSceneManagerHasLeft = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_HasLeft"));
            if (savedSceneManagerHasLeft != null)
            {
                int count = Mathf.Min(sceneManager.characters.Length, savedSceneManagerHasLeft.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.characters[i] != null)
                    {
                        sceneManager.characters[i].hasLeft = savedSceneManagerHasLeft[i];
                    }
                }
            }
        }

        if (sceneManager.powerBoxes != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_Works"))
        {
            bool[] savedSceneManagerWorks = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_Works"));
            if (savedSceneManagerWorks != null)
            {
                int count = Mathf.Min(sceneManager.powerBoxes.Length, savedSceneManagerWorks.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.powerBoxes[i] != null)
                    {
                        sceneManager.powerBoxes[i].works = !savedSceneManagerWorks[i];
                    }
                }
            }
        }

        if (sceneManager.lastRepairObject != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_LastRepairObject"))
        {
            string[] savedSceneManagerLastRepairObject = DeserializeArray<string>(PlayerPrefs.GetString(sceneManager.sceneName + "_LastRepairObject"));
            if (savedSceneManagerLastRepairObject != null)
            {
                int count = Mathf.Min(sceneManager.lastRepairObject.Length, savedSceneManagerLastRepairObject.Length);
                for (int i = 0; i < count; i++)
                {
                    sceneManager.lastRepairObject[i] = savedSceneManagerLastRepairObject[i];
                }
            }
        }

        if (sceneManager.interactableObjects != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_Skills"))
        {
            int[] savedSceneManagerSkills = DeserializeArray<int>(PlayerPrefs.GetString(sceneManager.sceneName + "_Skills"));
            if (savedSceneManagerSkills != null)
            {
                int count = Mathf.Min(sceneManager.interactableObjects.Length, savedSceneManagerSkills.Length);
                for (int i = 0; i < count; i++)
                {
                    if (sceneManager.interactableObjects[i] != null && sceneManager.interactableObjects[i].needSkill != null)
                    {
                        if (savedSceneManagerSkills[i] > 0)
                        {
                            sceneManager.interactableObjects[i].needSkill.attributePoints = savedSceneManagerSkills[i];
                        }
                        else
                        {
                            Skill skillComponent = sceneManager.interactableObjects[i].GetComponent<Skill>();
                            if (skillComponent != null)
                            {
                                Destroy(skillComponent);
                            }
                        }
                    }
                }
            }
        }

        if (sceneManager.openDoors != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_OpenDoors"))
        {
            bool[] savedSceneManagerOpenDoors = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_OpenDoors"));
            if (savedSceneManagerOpenDoors != null)
            {
                int count = Mathf.Min(sceneManager.openDoors.Length, savedSceneManagerOpenDoors.Length);
                for (int i = 0; i < count; i++)
                {
                    sceneManager.openDoors[i] = savedSceneManagerOpenDoors[i];
                }
            }
        }

        int prefabChildCount = itemsPrefab != null ? itemsPrefab.transform.childCount : 0;

        if (sceneManager.inventories != null && PlayerPrefs.HasKey(sceneManager.sceneName + "_Money"))
        {
            int[] savedSceneManagerMoney = DeserializeArray<int>(PlayerPrefs.GetString(sceneManager.sceneName + "_Money"));
            int[] savedSceneManagerItemsID = DeserializeArray<int>(PlayerPrefs.GetString(sceneManager.sceneName + "_ItemsID"));
            float[] savedSceneManagerItemsNumber = DeserializeArray<float>(PlayerPrefs.GetString(sceneManager.sceneName + "_ItemsNumber"));
            bool[] savedSceneManagerItemsEquipped = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_ItemsEquipped"));
            bool[] savedSceneManagerItemsSell = DeserializeArray<bool>(PlayerPrefs.GetString(sceneManager.sceneName + "_ItemsSell"));

            if (savedSceneManagerMoney != null && savedSceneManagerItemsID != null &&
                savedSceneManagerItemsNumber != null && savedSceneManagerItemsEquipped != null &&
                savedSceneManagerItemsSell != null)
            {
                int invCount = Mathf.Min(sceneManager.inventories.Length, savedSceneManagerMoney.Length);
                for (int i = 0; i < invCount; i++)
                {
                    Inventory inv = sceneManager.inventories[i];
                    if (inv == null)
                        continue;

                    inv.money = savedSceneManagerMoney[i];

                    if (inv.items != null && prefabChildCount > 0)
                    {
                        for (int j = 0; j < inv.items.Length; j++)
                        {
                            int flatIdx = j + i * 25;
                            if (flatIdx >= savedSceneManagerItemsID.Length || flatIdx >= savedSceneManagerItemsNumber.Length ||
                                flatIdx >= savedSceneManagerItemsEquipped.Length || flatIdx >= savedSceneManagerItemsSell.Length)
                            {
                                inv.items[j] = null;
                                continue;
                            }

                            int itemId = savedSceneManagerItemsID[flatIdx];
                            if (itemId >= 0 && itemId < prefabChildCount)
                            {
                                Item prefabItem = itemsPrefab.transform.GetChild(itemId).GetComponent<Item>();
                                if (prefabItem != null)
                                {
                                    Item newItem = Instantiate(prefabItem, inv.transform);
                                    newItem.ID = itemId;
                                    newItem.number = savedSceneManagerItemsNumber[flatIdx];
                                    newItem.equipped = savedSceneManagerItemsEquipped[flatIdx];
                                    newItem.sell = savedSceneManagerItemsSell[flatIdx];
                                    inv.items[j] = newItem;
                                }
                                else
                                {
                                    inv.items[j] = null;
                                }
                            }
                            else
                            {
                                inv.items[j] = null;
                            }
                        }
                    }
                }
            }
        }
    }

    public void SaveLanguage(int LanguageIndex = -1)
    {
        if (LanguageIndex >= 0)
        {
            PlayerPrefs.SetInt("Language", LanguageIndex);
        }
        else if (languageManager != null)
        {
            PlayerPrefs.SetInt("Language", (int)languageManager.currentLanguage);
        }

        FlushPlayerPrefs();
    }

    public void LoadLanguage()
    {
        if (languageManager != null && PlayerPrefs.HasKey("Language"))
        {
            int savedLanguageIndex = Localization.ClampIndex(PlayerPrefs.GetInt("Language"));
            languageManager.SetLanguage(savedLanguageIndex);
        }
    }

    public void LoadLanguageAsync()
    {
        LoadLanguage();
    }

    private void EnsureSceneInitializedBeforeSave()
    {
        if (!isSceneInitialized && isLoadCompleted && !IsCharacterCreatorScene())
        {
            SaveToStart();
        }
    }

    public void Save()
    {
        if (!isLoadCompleted)
            return;

        EnsureSceneInitializedBeforeSave();

        if (saveWindowAnimator != null)
        {
            saveWindowAnimator.gameObject.SetActive(false);
            saveWindowAnimator.gameObject.SetActive(true);
        }

        BeginGroupedSave();
        try
        {
            SaveCharacter();
            SaveStats();
            SavePerks();
            SaveInventory();
            SaveQuests();
            SaveMap();
            SaveSettings();
            SaveScene();
            SaveTraining();

            if (sceneManager != null)
            {
                sceneManager.reset = false;
                PlayerPrefs.SetInt(sceneManager.sceneName + "R", 0);
                PlayerPrefs.SetString("SceneName", sceneManager.sceneName);
            }
        }
        finally
        {
            EndGroupedSave();
        }
    }

    public void SaveToStart()
    {
        if (!isLoadCompleted || isSceneInitialized || IsCharacterCreatorScene())
            return;

        isSceneInitialized = true;

        if (sceneManager != null)
        {
            if (sceneManager.characters != null)
            {
                for (int i = 0; i < sceneManager.characters.Length; i++)
                {
                    Character npc = sceneManager.characters[i];
                    if (npc == null)
                        continue;

                    npc.StartCharacter();
                    HealthSystem npcHealth = npc.GetComponent<HealthSystem>();
                    if (npcHealth != null)
                    {
                        npcHealth.StartHealth();

                        if (sceneManager.deathHair != null && i < sceneManager.deathHair.Length && sceneManager.deathHair[i])
                        {
                            npcHealth.RemoveHair();
                        }
                    }

                    if (npc.hasLeft)
                    {
                        npc.gameObject.SetActive(false);
                    }
                }
            }

            if (sceneManager.inventories != null)
            {
                for (int i = 0; i < sceneManager.inventories.Length; i++)
                {
                    if (sceneManager.inventories[i] != null)
                    {
                        sceneManager.inventories[i].StartInventory();
                    }
                }
            }

            if (sceneManager.powerBoxes != null && sceneManager.works != null)
            {
                int powerCount = Mathf.Min(sceneManager.works.Length, sceneManager.powerBoxes.Length);
                for (int i = 0; i < powerCount; i++)
                {
                    if (sceneManager.powerBoxes[i] != null)
                    {
                        sceneManager.powerBoxes[i].StartPowerBoxes();
                    }
                }
            }

            if (sceneManager.openDoors != null && sceneManager.interactableObjects != null)
            {
                int doorCount = Mathf.Min(sceneManager.openDoors.Length, sceneManager.interactableObjects.Length);
                for (int i = 0; i < doorCount; i++)
                {
                    if (sceneManager.openDoors[i] && sceneManager.interactableObjects[i] != null)
                    {
                        Door door = sceneManager.interactableObjects[i].GetComponent<Door>();
                        if (door != null)
                        {
                            door.Use();
                        }
                    }
                }
            }

            if (sceneManager.skills != null && sceneManager.interactableObjects != null)
            {
                int skillCount = Mathf.Min(sceneManager.skills.Length, sceneManager.interactableObjects.Length);
                for (int i = 0; i < skillCount; i++)
                {
                    if (sceneManager.interactableObjects[i] != null)
                    {
                        Container container = sceneManager.interactableObjects[i].GetComponent<Container>();
                        if (container != null)
                        {
                            container.StartContainer();
                        }
                    }
                }
            }

            if (sceneManager.repairObjects != null && sceneManager.lastRepairObject != null)
            {
                int repairCount = Mathf.Min(sceneManager.repairObjects.Length, sceneManager.lastRepairObject.Length);
                if (SceneManager.GetActiveScene().name == "Dump")
                {
                    for (int i = 0; i < repairCount; i++)
                    {
                        if (sceneManager.repairObjects[i] != null)
                        {
                            sceneManager.repairObjects[i].LoadObject(sceneManager.lastRepairObject[i], questSystem);
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < repairCount; i++)
                    {
                        if (sceneManager.repairObjects[i] != null)
                        {
                            sceneManager.repairObjects[i].LoadObject(sceneManager.lastRepairObject[i]);
                        }
                    }
                }
            }
        }

        if (character != null)
        {
            character.UpdateHair();
            character.StartCharacter();

            HealthSystem playerHealth = character.GetComponent<HealthSystem>();
            if (playerHealth != null)
            {
                playerHealth.StartHealth();
            }

            if (character.Inventory != null)
            {
                character.Inventory.StartInventory();
            }

            if (character.combatSystem != null)
            {
                character.combatSystem.targets.Clear();
                character.combatSystem.combat = false;
            }

            if (character.characterMovement != null)
            {
                character.characterMovement.canMove = true;
            }
        }

        if (carInventory != null)
        {
            carInventory.StartInventory();
        }

        if (Camera.main != null)
        {
            CameraZoom cameraZoom = Camera.main.GetComponent<CameraZoom>();
            if (cameraZoom != null)
            {
                cameraZoom.OnExitObject();
            }
        }

        if (dialogueSystem != null)
        {
            dialogueSystem.StartDialogue();
            if (dialogueSystem.transform.childCount > 0 && dialogueSystem.transform.GetChild(0).gameObject.activeInHierarchy)
            {
                dialogueSystem.CloseDialogueWindow();
            }
        }

        ExperienceSystem.UpdateSlider();

        if (sceneManager != null && sceneManager.reset)
        {
            BeginGroupedSave();
            try
            {
                SaveCharacter();
                SaveStats();
                SavePerks();
                SaveInventory();
                SaveQuests();
                SaveMap();
                SaveSettings();
                SaveScene();
                SaveTraining();

                sceneManager.reset = false;
                PlayerPrefs.SetInt(sceneManager.sceneName + "R", 0);
                PlayerPrefs.SetString("SceneName", sceneManager.sceneName);
            }
            finally
            {
                EndGroupedSave();
            }
        }
    }

    public void SaveToSettings()
    {
        if (!isLoadCompleted)
            return;

        EnsureSceneInitializedBeforeSave();

        BeginGroupedSave();
        try
        {
            SaveCharacter();
            SaveStats();
            SavePerks();
            SaveInventory();
            SaveQuests();
            SaveMap();
            SaveSettings();
            SaveScene();
            SaveTraining();

            if (sceneManager != null)
            {
                sceneManager.reset = false;
                PlayerPrefs.SetInt(sceneManager.sceneName + "R", 0);
                PlayerPrefs.SetString("SceneName", sceneManager.sceneName);
            }
        }
        finally
        {
            EndGroupedSave();
        }
    }

    public void Load()
    {
        LoadQuests();
        LoadScene();
        LoadCharacter();
        LoadStats();
        LoadPerks();
        LoadInventory();
        LoadMap();
        LoadSettings();
        LoadTraining();
    }

    public void ResetInventory()
    {
        if (character != null && character.Inventory != null)
        {
            character.Inventory.money = 0;

            for (int i = 0; i < character.Inventory.items.Length; i++)
            {
                character.Inventory.items[i] = null;
            }
        }

        if (carInventory != null && carInventory.items != null)
        {
            for (int i = 0; i < carInventory.items.Length; i++)
            {
                carInventory.items[i] = null;
            }
        }

        SaveInventory();
    }

    public void ResetStats()
    {
        PlayerPrefs.SetFloat("CurrentHP", 1000);
        if (experienceSystem != null)
        {
            experienceSystem.SetXP_LVL(0, 1);
            PlayerPrefs.SetFloat("XP", experienceSystem.GetCurrentXP);
            PlayerPrefs.SetInt("LVL", experienceSystem.GetCurrentLVL);
        }
        PlayerPrefs.SetFloat("CurrentRadiation", 0);

        if (character != null)
        {
            if (character.PerkSystem != null)
            {
                character.PerkSystem.points = 0;
                for (int i = 0; i < character.PerkSystem.perks.Length; i++)
                {
                    character.PerkSystem.perks[i].Active = false;
                }
            }

            if (character.CharacterSkills != null)
            {
                for (int i = 0; i < character.CharacterSkills.Length; i++)
                {
                    character.CharacterSkills[i].lvlPoints = 0;
                }
            }
        }

        if (skillsLvlPoints != null)
        {
            for (int i = 0; i < skillsLvlPoints.Length; i++)
            {
                skillsLvlPoints[i] = 0;
            }

            string skillsLvlPointsJson = JsonUtility.ToJson(new SerializationWrapper<int>(skillsLvlPoints));
            PlayerPrefs.SetString("SkillsLvlPoints", skillsLvlPointsJson);
        }

        SavePerks();
    }

    public void ResetMap()
    {
        if (map == null || map.Fog == null)
            return;

        if (map.Fog.Length > 83 && map.Fog[83] != null)
        {
            map.lastCell = map.Fog[83].GetComponent<Button>();
        }

        int fogCount = fog != null ? Mathf.Min(fog.Length, map.Fog.Length) : map.Fog.Length;
        for (int i = 0; i < fogCount; i++)
        {
            if (map.Fog[i] == null)
                continue;

            if (i == 82 || i == 83 || i == 84 || i == 67 || i == 68 || i == 69)
            {
                map.Fog[i].find = true;
            }
            else
            {
                map.Fog[i].find = false;
            }
        }

        if (map.attendedRandomEncounter != null)
        {
            for (int i = 0; i < map.attendedRandomEncounter.Length; i++)
            {
                map.attendedRandomEncounter[i] = false;
            }
        }

        SaveMap();
    }

    public void ResetQuests()
    {
        if (questSystem == null || questSystem.quests == null)
            return;

        for (int i = 0; i < questSystem.quests.Length; i++)
        {
            questSystem.quests[i].Active = false;
            questSystem.quests[i].Complete = false;
            for (int j = 0; j < questSystem.quests[i].QuestParts.Length; j++)
            {
                questSystem.quests[i].QuestParts[j].Active = false;
                questSystem.quests[i].QuestParts[j].Complete = false;
            }
        }

        if (questSystem.quests.Length > 11)
        {
            questSystem.quests[11].Active = true;
            if (questSystem.quests[11].QuestParts != null && questSystem.quests[11].QuestParts.Length > 0)
            {
                questSystem.quests[11].QuestParts[0].Active = true;
            }
        }

        SaveQuests();
    }

    public void ResetSettings()
    {
        if (settings == null)
            return;

        if (Application.platform == RuntimePlatform.Android)
        {
            settings.qualityLevel = 0;
            NoteQualityUsesCurrentScale();
        }
        else
        {
            settings.qualityLevel = 2;
        }
        settings.shadows = true;
        settings.musicValue = 5;
        settings.soundsValue = 10;
        QualitySettings.SetQualityLevel(settings.qualityLevel);
        settings.ApplyCurrentQuality();
        SaveSettings();
    }

    public void ResetLastSceneName()
    {
        PlayerPrefs.SetString("SceneName", "");
        FlushPlayerPrefs();
    }

    public void ResetTraining()
    {
        if (trainingSystem != null)
        {
            trainingSystem.complete = false;
            SaveTraining();
        }
    }

    public void RestartGame()
    {
        BeginGroupedSave();
        try
        {
            ResetInventory();
            ResetStats();
            ResetLastSceneName();
            ResetMap();
            ResetQuests();
            ResetTraining();

            string str = "";
            for (int i = 1; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
                for (int j = 14; j < scenePath.Length; j++)
                {
                    if (scenePath[j] == '.')
                    {
                        PlayerPrefs.SetInt(str + "R", 1);
                        str = "";
                        break;
                    }
                    str += scenePath[j];
                }
            }
        }
        finally
        {
            EndGroupedSave();
        }

        if (sceneManager != null)
        {
            sceneManager.LoadScene("CharecterCreator");
        }
    }
}

[System.Serializable]
public class SerializationWrapper<T>
{
    public T[] data;

    public SerializationWrapper(T[] data)
    {
        this.data = data;
    }
}
