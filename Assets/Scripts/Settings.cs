using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Settings : MonoBehaviour
{
    // fpsTarget == -1 in saves means "60+" mode (no low cap). Do not pass -1 to Application.targetFrameRate on mobile:
    // Unity treats -1 as the platform default, which is often 30 FPS, not uncapped.
    public const int FpsTargetUnlimited = -1;

    static readonly int UncappedTargetFrameRate = 9999;

    static readonly Color32 FpsCapOrange = new Color32(255, 165, 0, 255);

    [SerializeField] private UniversalRenderPipelineAsset urpLowOverride;
    [SerializeField] private UniversalRenderPipelineAsset urpMediumOverride;
    [SerializeField] private UniversalRenderPipelineAsset urpHighOverride;
    public bool shadows;
    public TMP_Text shadowsText;
    public Button shadowsButton;

    public int qualityLevel;
    public TMP_Text qualityText;
    public Button qualityButton;

    public int fpsTarget;
    public TMP_Text fpsTargetText;
    public Button fpsTargetButton;

    public bool fps;
    public TMP_Text fpsText;
    public Button fpsButton;

    [SerializeField] private TMP_Text FPSText;

    private int lastFrame;
    private float[] frameDeltaTimeArray = new float[50];

    // Throttled rescan so newly spawned AudioSources pick up sfx volume without FindObjects every frame.
    const int SfxVolumeRescanInterval = 30;
    int sfxVolumeRescanCounter;

    public AudioSource music;
    public float musicValue;
    public TMP_Text musicText;
    public Slider musicSlider;

    public float soundsValue;
    public TMP_Text soundsText;
    public Slider soundsSlider;

    public LanguageManager languageManager;
    public int languageIndex;
    public TMP_Text languageText;
    public Button languageButton;
    public SaveScript saveScript;


    public void UpdateSettings()
    {
        if(saveScript.GetComponent<SceneManagerScript>().sceneName != "CharecterCreator")
        {
            ApplyAndroidQualityDefault(false);
            frameDeltaTimeArray = new float[50];

            musicSlider.value = musicValue;
            soundsSlider.value = soundsValue;

            Quality(true);
            Shadows();
            FPSTarget();
            FPS();
            Music();
            Sounds();
            languageIndex = (int)languageManager.currentLanguage;
            SelectLanguage(true);
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplySfxVolumeToAllAudioSources();
        ApplyAndroidQualityDefault(true);
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySfxVolumeToAllAudioSources();
    }

    // Same logic as the old Update: all AudioSources except the music object get soundsValue volume.
    void ApplySfxVolumeToAllAudioSources()
    {
        if (music == null)
            return;

        float volume = soundsValue / 10f;
        string musicObjectName = music.name;
        AudioSource[] audioSources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < audioSources.Length; i++)
        {
            AudioSource src = audioSources[i];
            if (src.name != musicObjectName)
                src.volume = volume;
        }
    }

    private void Update()
    {
        if (music != null)
        {
            sfxVolumeRescanCounter++;
            if (sfxVolumeRescanCounter >= SfxVolumeRescanInterval)
            {
                sfxVolumeRescanCounter = 0;
                ApplySfxVolumeToAllAudioSources();
            }
        }

        if (fps && FPSText != null)
        {
            frameDeltaTimeArray[lastFrame] = Time.deltaTime;
            lastFrame = (lastFrame + 1) % frameDeltaTimeArray.Length;
            FPSText.text = "FPS: " + Mathf.RoundToInt(CalculateFPS()).ToString();
        }
    }

    void AddSound()
    {
        transform.parent.GetComponent<AudioSource>().Play();
    }

    private float CalculateFPS()
    {
        if (frameDeltaTimeArray == null || frameDeltaTimeArray.Length == 0)
            return 0f;

        float total = 0f;
        foreach (float deltaTime in frameDeltaTimeArray)
        {
            total += deltaTime;
        }

        return total > 0f ? frameDeltaTimeArray.Length / total : 0f;
    }

    public void ApplyCurrentQuality()
    {
        ApplyUrpGraphicsPreset(qualityLevel);
    }

    void ApplyAndroidQualityDefault(bool applyPipeline)
    {
        if (Application.platform != RuntimePlatform.Android)
            return;
        if (PlayerPrefs.HasKey("Settings_QualityLevel"))
            return;

        qualityLevel = 0;
        if (saveScript != null)
            saveScript.NoteQualityUsesCurrentScale();
        if (applyPipeline)
            ApplyUrpGraphicsPreset(qualityLevel);
    }

    public void Quality(bool first = false)
    {
        if (first == false)
        {
            qualityLevel += 1;
        }

        if (qualityLevel > 2)
        {
            qualityLevel = 0;
        }

        qualityLevel = Mathf.Clamp(qualityLevel, 0, 2);
        ApplyUrpGraphicsPreset(qualityLevel);

        if (qualityLevel == 0)
        {
            qualityText.color = Color.red;
        }
        else if (qualityLevel == 1)
        {
            qualityText.color = new Color32(255, 165, 0, 255);
        }
        else
        {
            qualityText.color = Color.green;
        }

        UpdateTexts(languageManager.currentLanguage);

        qualityButton.onClick.RemoveAllListeners();
        qualityButton.onClick.AddListener(() => AddSound());
        qualityButton.onClick.AddListener(() => Quality());

        saveScript.SaveSettings();
    }

    private UniversalRenderPipelineAsset ResolveUrpAsset(int tier)
    {
        return tier switch
        {
            0 => urpLowOverride != null
                ? urpLowOverride
                : Resources.Load<UniversalRenderPipelineAsset>("RenderPipeline/URP_Low"),
            1 => urpMediumOverride != null
                ? urpMediumOverride
                : Resources.Load<UniversalRenderPipelineAsset>("RenderPipeline/URP_Medium"),
            _ => urpHighOverride != null
                ? urpHighOverride
                : Resources.Load<UniversalRenderPipelineAsset>("RenderPipeline/URP_High"),
        };
    }

    private static void ApplyTextureMipmapLimitForTier(int tier)
    {
        QualitySettings.globalTextureMipmapLimit = tier switch
        {
            0 => 2,
            1 => 1,
            _ => 0,
        };
    }

    private void ApplyUrpGraphicsPreset(int tier)
    {
        UniversalRenderPipelineAsset asset = ResolveUrpAsset(tier);
        if (asset != null)
        {
            GraphicsSettings.defaultRenderPipeline = asset;
            // Otherwise URP from Edit > Quality > Render Pipeline overrides default (see QualitySettings.renderPipeline).
            QualitySettings.renderPipeline = asset;
        }

        ApplyTextureMipmapLimitForTier(tier);

        // VSync off: avoids 60↔30Hz halving when a frame misses the display refresh (especially with uncapped / high targetFrameRate).
        QualitySettings.vSyncCount = 0;
    }

    public void ShadowsOn()
    {
        shadows = true;
        shadowsText.color = Color.green;
        UpdateTexts(languageManager.currentLanguage);

        Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var light in lights)
        {
            light.shadows = LightShadows.Hard;
        }

        shadowsButton.onClick.RemoveAllListeners();
        shadowsButton.onClick.AddListener(() => AddSound());
        shadowsButton.onClick.AddListener(() => ShadowsOff());

        saveScript.SaveSettings();
    }
    public void ShadowsOff()
    {
        shadows = false;
        shadowsText.color = Color.red;
        UpdateTexts(languageManager.currentLanguage);

        Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var light in lights)
        {
            light.shadows = LightShadows.None;
        }

        shadowsButton.onClick.RemoveAllListeners();
        shadowsButton.onClick.AddListener(() => AddSound());
        shadowsButton.onClick.AddListener(() => ShadowsOn());

        saveScript.SaveSettings();
    }

    public void Shadows()
    {
        if (shadows)
        {
            ShadowsOn();
        }
        else
        {
            ShadowsOff();
        }
    }

    public void FPS30()
    {
        fpsTarget = 30;
        fpsTargetText.color = Color.red;
        fpsTargetText.text = "30";

        Application.targetFrameRate = 30;

        fpsTargetButton.onClick.RemoveAllListeners();
        fpsTargetButton.onClick.AddListener(() => AddSound());
        fpsTargetButton.onClick.AddListener(() => FPS60());

        saveScript.SaveSettings();
    }
    public void FPS60()
    {
        fpsTarget = 60;
        fpsTargetText.color = FpsCapOrange;
        fpsTargetText.text = "60";

        Application.targetFrameRate = 60;

        fpsTargetButton.onClick.RemoveAllListeners();
        fpsTargetButton.onClick.AddListener(() => AddSound());
        fpsTargetButton.onClick.AddListener(() => FPSUnlimited());

        saveScript.SaveSettings();
    }

    public void FPSUnlimited()
    {
        fpsTarget = FpsTargetUnlimited;
        fpsTargetText.color = Color.green;
        fpsTargetText.text = "60+";

        Application.targetFrameRate = UncappedTargetFrameRate;

        fpsTargetButton.onClick.RemoveAllListeners();
        fpsTargetButton.onClick.AddListener(() => AddSound());
        fpsTargetButton.onClick.AddListener(() => FPS30());

        saveScript.SaveSettings();
    }

    public void FPSTarget()
    {
        if (fpsTarget == 30)
        {
            FPS30();
        }
        else if (fpsTarget == 60)
        {
            FPS60();
        }
        else if (fpsTarget == FpsTargetUnlimited)
        {
            FPSUnlimited();
        }
        else
        {
            FPS60();
        }
    }

    public void FPSOn()
    {
        fpsText.color = Color.green;
        UpdateTexts(languageManager.currentLanguage);

        FPSText.gameObject.SetActive(true);

        fpsButton.onClick.RemoveAllListeners();
        fpsButton.onClick.AddListener(() => AddSound());
        fpsButton.onClick.AddListener(() => FPSOff());

        fps = true;

        saveScript.SaveSettings();
    }
    public void FPSOff()
    {
        fps = false;
        fpsText.color = Color.red;
        UpdateTexts(languageManager.currentLanguage);

        FPSText.gameObject.SetActive(false);

        fpsButton.onClick.RemoveAllListeners();
        fpsButton.onClick.AddListener(() => AddSound());
        fpsButton.onClick.AddListener(() => FPSOn());

        saveScript.SaveSettings();
    }

    public void FPS()
    {
        if (fps)
        {
            FPSOn();
        }
        else
        {
            FPSOff();
        }
    }

    public void Music()
    {
        musicValue = musicSlider.value;
        musicText.text = musicValue.ToString();
        music.volume = musicValue / 10;

        saveScript.SaveSettings();
    }
    public void Sounds()
    {
        soundsValue = soundsSlider.value;
        soundsText.text = soundsValue.ToString();
        ApplySfxVolumeToAllAudioSources();

        saveScript.SaveSettings();
    }
    public void ShowCurrentLanguage()
    {
        if (languageText != null && languageManager != null)
            languageText.text = Localization.NativeName(languageManager.currentLanguage);
    }

    public void SelectLanguage(bool first = false)
    {
        if (first == false)
        {
            languageIndex += 1;
        }

        if (languageIndex >= Enum.GetValues(typeof(Language)).Length)
        {
            languageIndex = 0;
        }
        languageIndex = Localization.ClampIndex(languageIndex);
        languageManager.SetLanguage(languageIndex);
        ShowCurrentLanguage();

        UpdateTexts(languageManager.currentLanguage);

        languageButton.onClick.RemoveAllListeners();
        languageButton.onClick.AddListener(() => AddSound());
        languageButton.onClick.AddListener(() => SelectLanguage());

        saveScript.SaveSettings();
    }

    public void UpdateTexts(Language language)
    {
        string low = Localization.T(language, "\u041d\u0438\u0437\u043a\u043e\u0435", "Low", "Rendah");
        string medium = Localization.T(language, "\u0421\u0440\u0435\u0434\u043d\u0435\u0435", "Medium", "Sedang");
        string high = Localization.T(language, "\u0412\u044b\u0441\u043e\u043a\u043e\u0435", "High", "Tinggi");
        string on = Localization.T(language, "\u0412\u043a\u043b", "On", "Hidup");
        string off = Localization.T(language, "\u0412\u044b\u043a\u043b", "Off", "Mati");

        if (qualityLevel == 0)
            qualityText.text = low;
        else if (qualityLevel == 1)
            qualityText.text = medium;
        else
            qualityText.text = high;

        fpsText.text = fps ? on : off;
        shadowsText.text = shadows ? on : off;
    }
}
