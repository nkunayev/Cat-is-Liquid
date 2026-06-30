using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class PauseManager : MonoBehaviour
{
    public GameObject pauseMenuUI;
    public GameObject PausePanel;
    public GameObject SettingsPanel;

    public static bool isPaused = false;

    public Slider volumeSlider;
    public TextMeshProUGUI volumeText;

    public AudioSource uiSource;
    public AudioClip clickSound;
    public AudioClip backSound;
    public GameObject gameHUDCanvas;

    [Header("Pause Button Typography")]
    public TMP_FontAsset fontOverride;
    public float buttonFontSize = 20f;
    public float buttonCharacterSpacing = 1.2f;
    public Color buttonTextColor = Color.black;
    public float buttonVerticalGap = 36f;

    //Start
    void Start()
    {
        float savedVolume = PlayerPrefs.GetFloat("GameVolume", 1.0f);
        
        AudioListener.volume = savedVolume;
        
        if (volumeSlider != null) 
            volumeSlider.value = savedVolume;
            
        if (volumeText != null) 
            volumeText.text = (savedVolume * 100).ToString("0") + "%";
        
        pauseMenuUI.SetActive(false);
        isPaused = false;
        Time.timeScale = 1f;
        SetGameplayCursorState();
        ApplyPauseButtonTextStyle();
        ApplyPauseButtonSpacing();

        if (gameHUDCanvas != null)
        gameHUDCanvas.SetActive(true);
    }
    
    //button sound
    public void PlayClickSound()
    {
        if (uiSource != null && clickSound != null)
        {
            uiSource.PlayOneShot(clickSound);
        }
    }

    public void PlayBackSound()
    {
        if (uiSource != null && backSound != null)
        {
            uiSource.PlayOneShot(backSound);
        }
    }

    //Pause game
    void Update()
    {
        if (MapInteractable.IsAnyMapOpen)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused) 
            {
                Resume();
            }
            else 
            {
                Pause();
            }
        }
    }

    void Pause()
    {
        Debug.Log("Game Paused!");
        PlayClickSound();

        pauseMenuUI.SetActive(true);
        PausePanel.SetActive(true);
        SettingsPanel.SetActive(false); 
        
        Time.timeScale = 0f;
        isPaused = true;
        SetMenuCursorState();
    }

    //Resume
    public void Resume()
    {
        Debug.Log("Game Resumed!"); 
        PlayBackSound();
        pauseMenuUI.SetActive(false);
        
        Time.timeScale = 1f;
        isPaused = false;
        SetGameplayCursorState();
    }

    //Setting
    public void OpenSettings()
    {
        PlayClickSound();
        PausePanel.SetActive(false);
        SettingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        PlayBackSound();
        SettingsPanel.SetActive(false);
        PausePanel.SetActive(true);
    }

    public void OnSliderChanged(float value)
    {
        PlayerPrefs.SetFloat("GameVolume", value);
        AudioListener.volume = value;
        volumeText.text = (value * 100).ToString("0") + "%";
    }

    //MainMenu
    public void LoadMenu()
    {
        PlayBackSound();
        Time.timeScale = 1f;
        SetMenuCursorState();
        SceneManager.LoadScene(0);
    }

    void SetMenuCursorState()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void SetGameplayCursorState()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void ApplyPauseButtonTextStyle()
    {
        TMP_FontAsset chosenFont = fontOverride != null ? fontOverride : TMP_Settings.defaultFontAsset;
        TextMeshProUGUI[] texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI tmp = texts[i];
            if (tmp == null || tmp.gameObject.scene != gameObject.scene)
            {
                continue;
            }

            string label = tmp.text != null ? tmp.text.Trim().ToLowerInvariant() : string.Empty;
            if (label != "resume" && label != "settings" && label != "main menu")
            {
                continue;
            }

            if (chosenFont != null)
            {
                tmp.font = chosenFont;
            }

            tmp.fontSize = buttonFontSize;
            tmp.color = buttonTextColor;
            tmp.characterSpacing = buttonCharacterSpacing;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
        }
    }

    void ApplyPauseButtonSpacing()
    {
        RectTransform resumeRect = null;
        RectTransform settingsRect = null;
        RectTransform mainMenuRect = null;

        TextMeshProUGUI[] texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI tmp = texts[i];
            if (tmp == null || tmp.gameObject.scene != gameObject.scene)
            {
                continue;
            }

            string label = tmp.text != null ? tmp.text.Trim().ToLowerInvariant() : string.Empty;
            RectTransform r = GetButtonRectFromText(tmp);
            if (r == null)
            {
                continue;
            }

            if (label == "resume")
            {
                resumeRect = r;
            }
            else if (label == "settings")
            {
                settingsRect = r;
            }
            else if (label == "main menu")
            {
                mainMenuRect = r;
            }
        }

        if (resumeRect == null || settingsRect == null || mainMenuRect == null)
        {
            return;
        }

        RectTransform container = resumeRect.parent as RectTransform;
        if (container != null)
        {
            VerticalLayoutGroup vlg = container.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.enabled = false;
            }

            LayoutGroup anyLayout = container.GetComponent<LayoutGroup>();
            if (anyLayout != null)
            {
                anyLayout.enabled = false;
            }
        }

        float baseX = 0f;
        float baseY = resumeRect.anchoredPosition.y;
        ForceButtonRect(resumeRect, baseX, baseY);
        ForceButtonRect(settingsRect, baseX, baseY - buttonVerticalGap);
        ForceButtonRect(mainMenuRect, baseX, baseY - (buttonVerticalGap * 2f));
    }

    RectTransform GetButtonRectFromText(TextMeshProUGUI label)
    {
        if (label == null)
        {
            return null;
        }

        RectTransform labelRect = label.rectTransform;
        if (labelRect == null)
        {
            return null;
        }

        if (labelRect.parent is RectTransform parentRect)
        {
            return parentRect;
        }

        return labelRect;
    }

    void ForceButtonRect(RectTransform rect, float x, float y)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
    }
}
