using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
public class OptionsMenu : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Imagem")]
    [SerializeField] private Volume postProcessVolume;
    [SerializeField] private Slider brightnessSlider;
    [SerializeField] private Slider gammaSlider;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    [Header("Controlos")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private InputActionAsset inputActions;

    [Header("Objetos de troca de secção")]
    [SerializeField] private GameObject audioSection;
    [SerializeField] private GameObject imageSection;
    [SerializeField] private GameObject controlsSection;
    [SerializeField] private GameObject cheatsSection;

    [SerializeField] private GameObject OptionsCanva;

    private ColorAdjustments colorAdjustments;
    private LiftGammaGain liftGammaGain;
    private List<Resolution> resolutions = new List<Resolution>();

    // outros scripts (ex: camara) leem daqui
    public static float Sensitivity { get; private set; } = 1f;

    private void Awake()
    {
        postProcessVolume.profile.TryGet(out colorAdjustments);
        postProcessVolume.profile.TryGet(out liftGammaGain);
    }

    private void Start()
    {
        FillResolutions();
        LoadSettings();

        masterSlider.onValueChanged.AddListener(SetMasterVolume);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        brightnessSlider.onValueChanged.AddListener(SetBrightness);
        gammaSlider.onValueChanged.AddListener(SetGamma);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        resolutionDropdown.onValueChanged.AddListener(SetResolution);

       
    }

    private void FillResolutions()
    {
        resolutionDropdown.ClearOptions();
        List<string> options = new List<string>();

        foreach (Resolution r in Screen.resolutions)
        {
            // evitar repetidos com refresh rates diferentes
            bool exists = resolutions.Exists(x => x.width == r.width && x.height == r.height);
            if (exists) continue;

            resolutions.Add(r);
            options.Add(r.width + " x " + r.height);
        }

        resolutionDropdown.AddOptions(options);
    }

    private void LoadSettings()
    {
        masterSlider.value = PlayerPrefs.GetFloat("MasterVol", 1f);
        musicSlider.value = PlayerPrefs.GetFloat("MusicVol", 1f);
        sfxSlider.value = PlayerPrefs.GetFloat("SFXVol", 1f);
        brightnessSlider.value = PlayerPrefs.GetFloat("Brightness", 0f);
        gammaSlider.value = PlayerPrefs.GetFloat("Gamma", 0f);
        sensitivitySlider.value = PlayerPrefs.GetFloat("Sensitivity", 1f);

        // resolucao atual como valor por defeito
        int currentIndex = resolutions.FindIndex(r =>
            r.width == Screen.currentResolution.width &&
            r.height == Screen.currentResolution.height);
        int savedIndex = PlayerPrefs.GetInt("Resolution", currentIndex);
        resolutionDropdown.value = Mathf.Clamp(savedIndex, 0, resolutions.Count - 1);
        resolutionDropdown.RefreshShownValue();

        // aplicar tudo (os listeners ainda nao estao ligados)
        SetMasterVolume(masterSlider.value);
        SetMusicVolume(musicSlider.value);
        SetSfxVolume(sfxSlider.value);
        SetBrightness(brightnessSlider.value);
        SetGamma(gammaSlider.value);
        SetSensitivity(sensitivitySlider.value);
        SetResolution(resolutionDropdown.value);

        // bindings guardados
        string overrides = PlayerPrefs.GetString("Bindings", "");
        if (!string.IsNullOrEmpty(overrides))
            inputActions.LoadBindingOverridesFromJson(overrides);
    }

    private float ToDecibels(float value)
    {
        return Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
    }

    public void SetMasterVolume(float value)
    {
        mixer.SetFloat("MasterVol", ToDecibels(value));
        PlayerPrefs.SetFloat("MasterVol", value);
    }

    public void SetMusicVolume(float value)
    {
        mixer.SetFloat("MusicVol", ToDecibels(value));
        PlayerPrefs.SetFloat("MusicVol", value);
    }

    public void SetSfxVolume(float value)
    {
        mixer.SetFloat("SFXVol", ToDecibels(value));
        PlayerPrefs.SetFloat("SFXVol", value);
    }

    public void SetBrightness(float value)
    {
        if (colorAdjustments != null)
            colorAdjustments.postExposure.value = value;
        PlayerPrefs.SetFloat("Brightness", value);
    }

    public void SetGamma(float value)
    {
        if (liftGammaGain != null)
            liftGammaGain.gamma.value = new Vector4(1f, 1f, 1f, value);
        PlayerPrefs.SetFloat("Gamma", value);
    }

    public void SetSensitivity(float value)
    {
        Sensitivity = value;
        PlayerPrefs.SetFloat("Sensitivity", value);
    }

    public void SetResolution(int index)
    {
        Resolution r = resolutions[index];
        Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
        PlayerPrefs.SetInt("Resolution", index);
    }

    public void SaveBindings()
    {
        PlayerPrefs.SetString("Bindings", inputActions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    public void ResetBindings()
    {
        inputActions.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey("Bindings");
    }

    public void ChooseAudio() { ShowSection(audioSection); }
    public void ChooseImage() { ShowSection(imageSection); }
    public void ChooseControls() { ShowSection(controlsSection); }
    public void ChooseCheats() { ShowSection(cheatsSection); }

    private void ShowSection(GameObject section)
    {
        audioSection.SetActive(section == audioSection);
        imageSection.SetActive(section == imageSection);
        controlsSection.SetActive(section == controlsSection);
        cheatsSection.SetActive(section == cheatsSection);
    }

    public void CloseOptionsMenu()
    {
        OptionsCanva.SetActive(false);
    }

    private void OnDisable()
    {
        PlayerPrefs.Save();
    }
}

