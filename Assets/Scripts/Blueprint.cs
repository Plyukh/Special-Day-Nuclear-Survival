using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Blueprint : MonoBehaviour
{
    [SerializeField] private LanguageManager languageManager;
    public Item blueprintItem;

    public int needScienceSkill;
    public Item[] needItems;

    private void Start()
    {
        transform.GetChild(1).GetComponent<Image>().sprite = blueprintItem.itemSprite;
        transform.GetChild(2).GetComponent<Image>().sprite = blueprintItem.itemTypeSprite;
        transform.GetChild(1).GetChild(0).GetComponent<TMP_Text>().text = blueprintItem.LocalizedName(languageManager.currentLanguage);

        if (blueprintItem.stack)
        {
            transform.GetChild(3).GetComponent<TMP_Text>().text = blueprintItem.number.ToString();
        }
        else
        {
            transform.GetChild(3).GetComponent<TMP_Text>().text = "";
        }
    }

    public void UpdateNumberText()
    {
        int newAmmo = Mathf.RoundToInt(blueprintItem.number / 4 + blueprintItem.number);
        transform.GetChild(3).GetComponent<TMP_Text>().text = newAmmo.ToString();
    }
}