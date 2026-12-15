using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterInfo : MonoBehaviour
{
    [SerializeField] Character character;

    [SerializeField] private TMP_Text strengthText;
    [SerializeField] private TMP_Text agilityText;
    [SerializeField] private TMP_Text intelligenceText;
    [SerializeField] private TMP_Text charismaText;

    [SerializeField] private TMP_Text pointsText;

    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider xpSlider;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text xpText;
    [SerializeField] private TMP_Text lvlText;

    [SerializeField] private Button closeButton;

    [SerializeField] private TMP_Text[] skillsTexts;

    [SerializeField] private LanguageManager languageManager;

    HealthSystem health;
    bool statsReady;
    int shownStrength = int.MinValue;
    int shownAgility = int.MinValue;
    int shownIntelligence = int.MinValue;
    int shownCharisma = int.MinValue;
    int shownPoints = int.MinValue;
    int shownLevel = int.MinValue;
    float shownXp = float.NaN;
    float shownNextXp = float.NaN;
    float shownHealth = float.NaN;
    float shownMaxHealth = float.NaN;
    Language shownLanguage;
    bool closeLockedKnown;
    bool closeLocked;
    int[] shownSkills;

    void Awake()
    {
        if (character != null)
            health = character.GetComponent<HealthSystem>();
        if (skillsTexts != null)
            shownSkills = new int[skillsTexts.Length];
    }

    private void Update()
    {
        Attributes attributes = character.Attributes;
        bool languageChanged = !statsReady || languageManager.currentLanguage != shownLanguage;
        if (languageChanged)
            shownLanguage = languageManager.currentLanguage;

        WriteStat(strengthText, attributes.Strength, 10, ref shownStrength);
        WriteStat(agilityText, attributes.Agility, 10, ref shownAgility);
        WriteStat(intelligenceText, attributes.Intelligence, 10, ref shownIntelligence);
        WriteStat(charismaText, attributes.Charisma, 10, ref shownCharisma);

        if (languageChanged || attributes.points != shownPoints)
        {
            shownPoints = attributes.points;
            pointsText.text = Localization.Format(languageManager.currentLanguage,
                "Нераспределенные очки: {0}",
                "Unallocated points: {0}",
                "Poin yang belum dialokasikan: {0}",
                shownPoints);
        }

        if (shownSkills != null)
        {
            for (int i = 0; i < skillsTexts.Length; i++)
            {
                int points = character.CharacterSkills[i].points;
                if (statsReady && !languageChanged && shownSkills[i] == points)
                    continue;
                shownSkills[i] = points;
                skillsTexts[i].text = points.ToString() + "/100";
                skillsTexts[i].color = SelectColor(points, 100);
            }
        }

        if (hpSlider != null && health != null)
        {
            if (shownHealth != health.health || shownMaxHealth != health.maxHealth)
            {
                shownHealth = health.health;
                shownMaxHealth = health.maxHealth;
                hpText.text = shownHealth + "/" + shownMaxHealth;
                hpSlider.value = shownHealth;
                hpSlider.maxValue = shownMaxHealth;
            }
        }
        if (xpSlider != null)
        {
            if (languageChanged || shownXp != ExperienceSystem.currentXP || shownNextXp != ExperienceSystem.nextLvlXP)
            {
                shownXp = ExperienceSystem.currentXP;
                shownNextXp = ExperienceSystem.nextLvlXP;
                xpText.text = shownXp + "/" + shownNextXp;
                xpSlider.value = shownXp;
                xpSlider.maxValue = shownNextXp;
            }

            if (languageChanged || shownLevel != ExperienceSystem.lvl)
            {
                shownLevel = ExperienceSystem.lvl;
                lvlText.text = Localization.Format(languageManager.currentLanguage,
                    "Текущий уровень\n{0}",
                    "Current level\n{0}",
                    "Tingkat saat ini\n{0}",
                    shownLevel);
            }
        }

        if (closeButton != null)
        {
            bool locked = attributes.points > 0;
            if (!closeLockedKnown || closeLocked != locked)
            {
                closeLockedKnown = true;
                closeLocked = locked;
                closeButton.interactable = !locked;
            }
        }

        statsReady = true;
    }

    void WriteStat(TMP_Text label, int value, int max, ref int shown)
    {
        if (statsReady && shown == value)
            return;
        shown = value;
        label.text = value.ToString() + "/" + max.ToString();
        label.color = SelectColor(value, max);
    }
    private Color32 SelectColor(int value, int maxvalue)
    {
        if(maxvalue == 100)
        {
            if (value < 26)
            {
                return Color.red;
            }
            else if (value > 25 && value < 51)
            {
                return new Color32(255, 165, 0, 255);
            }
            else if (value > 50 && value < 76)
            {
                return Color.yellow;
            }
            else if (value > 75)
            {
                return Color.green;
            }
            else
            {
                return Color.white;
            }
        }
        else if(maxvalue == 10)
        {
            if (value < 3)
            {
                return Color.red;
            }
            else if (value > 2 && value < 5)
            {
                return new Color32(255, 165, 0, 255);
            }
            else if (value > 4 && value < 7)
            {
                return Color.yellow;
            }
            else if (value > 6)
            {
                return Color.green;
            }
            else
            {
                return Color.white;
            }
        }
        else
        {
            return Color.white;
        }
    }
}