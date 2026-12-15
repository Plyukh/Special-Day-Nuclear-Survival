using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LanguageComponent : MonoBehaviour
{
    TMP_Text LanguageText;
    [SerializeField] string ruText;
    [SerializeField] string engText;
    [SerializeField] string indonesianText;

    public void SetLanguageText(Language language)
    {
        if(LanguageText == null)
        {
            LanguageText = GetComponent<TMP_Text>();
        }

        string value = Localization.T(language, ruText, engText, indonesianText);
        if (LanguageText != null)
            LanguageText.text = value;
    }
}
