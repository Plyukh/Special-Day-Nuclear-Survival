using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InfoPanel : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;

    [SerializeField] private LanguageManager languageManager;

    public void ShowInfo(IconInfo iconInfo)
    {
        if(iconInfo.icon != null)
        {
            icon.sprite = iconInfo.icon;
        }
        if(iconInfo.nameIcon != "" || iconInfo.engNameIcon != "")
        {
            nameText.text = iconInfo.LocalizedName(languageManager.currentLanguage);
        }
        if(iconInfo.descriptionIcon != "" || iconInfo.engDescriptionIcon != "")
        {
            descriptionText.text = iconInfo.LocalizedDescription(languageManager.currentLanguage);
        }
    }
}
