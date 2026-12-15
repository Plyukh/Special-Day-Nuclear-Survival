using UnityEngine;

public class EffectsUI : MonoBehaviour
{
    static GameObject encumberedEffect;
    static GameObject notEnoughPowerEffect;
    static GameObject radiationEffect;
    static GameObject goodSteathEffect;
    static GameObject badSteathEffect;
    static GameObject accuracySteathEffect;

    private void Start()
    {
        encumberedEffect = transform.GetChild(0).gameObject;
        notEnoughPowerEffect = transform.GetChild(1).gameObject;
        radiationEffect = transform.GetChild(2).gameObject;
        goodSteathEffect = transform.GetChild(3).gameObject;
        badSteathEffect = transform.GetChild(4).gameObject;
        accuracySteathEffect = transform.GetChild(5).gameObject;
    }

    public static void EncumberedEffect(bool value)
    {
        SetEffectActive(encumberedEffect, value);
    }
    public static void NotEnoughPowerEffect(bool value)
    {
        SetEffectActive(notEnoughPowerEffect, value);
    }
    public static void RadiationEffect(bool value)
    {
        SetEffectActive(radiationEffect, value);
    }
    public static void SteathEffect(bool value, bool good = true)
    {
        if (value)
        {
            if (good)
            {
                SetEffectActive(goodSteathEffect, true);
                SetEffectActive(badSteathEffect, false);
            }
            else
            {
                SetEffectActive(goodSteathEffect, false);
                SetEffectActive(badSteathEffect, true);
            }
        }
        else
        {
            SetEffectActive(goodSteathEffect, false);
            SetEffectActive(badSteathEffect, false);
        }
    }
    public static void AccuracySteathEffect(bool value)
    {
        SetEffectActive(accuracySteathEffect, value);
    }

    static void SetEffectActive(GameObject effect, bool value)
    {
        if (effect == null || effect.activeSelf == value)
            return;
        effect.SetActive(value);
    }
}