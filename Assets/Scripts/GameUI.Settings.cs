using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Settings / pause menu: volume sliders, warm filter strength, fullscreen, key rebinding.
// Opens with the gear icon (top right) or Esc, and pauses the game while it is open.
public partial class GameUI
{
    private RectTransform settingsRoot;
    private TextMeshProUGUI[] bindLabels = new TextMeshProUGUI[9];
    private TextMeshProUGUI fullscreenLabel;
    private bool listening;
    private GameAction listeningAction;
    private int resumeFrame = -10;
    private static KeyCode[] allKeys;

    public bool SettingsOpen { get { return settingsRoot != null && settingsRoot.gameObject.activeSelf; } }

    private void BuildSettings(Transform parent)
    {
        settingsRoot = UIKit.NewRect(parent, "Settings");
        UIKit.Stretch(settingsRoot);

        Image dim = UIKit.Img(settingsRoot, "Dim", new Color(0f, 0f, 0f, 0.7f), null, true);
        UIKit.Stretch(dim.rectTransform);

        Image border = UIKit.Img(settingsRoot, "Panel", new Color(1f, 0.8f, 0.5f, 0.9f), null, true);
        UIKit.Place(border.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 880f));
        Image panel = UIKit.Img(border.transform, "Inner", new Color(0.08f, 0.06f, 0.05f, 0.98f));
        UIKit.Stretch(panel.rectTransform, 5f, 5f, 5f, 5f);
        Transform p = panel.transform;
        Vector2 c = new Vector2(0.5f, 0.5f);

        TextMeshProUGUI title = UIKit.Txt(p, "Title", "SETTINGS", 54f, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(600f, 70f));

        // ---- left column: audio + display
        MakeHeader(p, "AUDIO & DISPLAY", new Vector2(-330f, 300f));

        MakeSliderRow(p, "Master Volume", 235f, AudioManager.MasterVolume, v => AudioManager.MasterVolume = v);
        MakeSliderRow(p, "Music", 160f, AudioManager.MusicVolume, v => AudioManager.MusicVolume = v);
        MakeSliderRow(p, "Sound Effects", 85f, AudioManager.SfxVolume, v => { AudioManager.SfxVolume = v; });
        MakeSliderRow(p, "Warm Filter", 10f, WarmIntensity, v => { WarmIntensity = v; ApplyWarmFilter(); });

        Button fs = UIKit.MakeButton(p, "Fullscreen", new Vector2(420f, 56f), () =>
        {
            bool wantFull = !Screen.fullScreen;
            Screen.fullScreen = wantFull;
            fullscreenLabel.text = "Fullscreen: " + (wantFull ? "ON" : "OFF");
        }, 26f);
        UIKit.Place(fs.GetComponent<RectTransform>(), c, new Vector2(-330f, -70f), new Vector2(420f, 56f));
        fullscreenLabel = fs.GetComponentInChildren<TextMeshProUGUI>();

        // ---- right column: controls
        MakeHeader(p, "CONTROLS", new Vector2(330f, 300f));
        TextMeshProUGUI tip = UIKit.Txt(p, "BindTip", "Click a key, then press the new one. Esc cancels.", 20f,
            new Color(0.75f, 0.7f, 0.65f), TextAlignmentOptions.Center);
        UIKit.Place(tip.rectTransform, c, new Vector2(330f, 262f), new Vector2(560f, 28f));

        for (int i = 0; i < 9; i++)
        {
            GameAction action = (GameAction)i;
            float y = 220f - i * 54f;

            TextMeshProUGUI label = UIKit.Txt(p, "Label_" + action, KeyBindings.ActionLabel(action), 26f, Color.white, TextAlignmentOptions.Left);
            UIKit.Place(label.rectTransform, c, new Vector2(150f, y), new Vector2(300f, 44f));

            Button b = UIKit.MakeButton(p, "", new Vector2(220f, 46f), () => BeginRebind(action), 24f);
            UIKit.Place(b.GetComponent<RectTransform>(), c, new Vector2(470f, y), new Vector2(220f, 46f));
            bindLabels[i] = b.GetComponentInChildren<TextMeshProUGUI>();
        }

        Button reset = UIKit.MakeButton(p, "Reset Controls", new Vector2(300f, 50f), () =>
        {
            KeyBindings.ResetToDefaults();
            listening = false;
            RefreshBindLabels();
        }, 24f);
        UIKit.Place(reset.GetComponent<RectTransform>(), c, new Vector2(330f, -290f), new Vector2(300f, 50f));

        // ---- bottom buttons
        Button resume = UIKit.MakeButton(p, "Resume", new Vector2(300f, 60f), CloseSettings, 30f);
        UIKit.Place(resume.GetComponent<RectTransform>(), c, new Vector2(-380f, -375f), new Vector2(300f, 60f));
        Button restart = UIKit.MakeButton(p, "Restart Game", new Vector2(300f, 60f), RestartGame, 30f);
        UIKit.Place(restart.GetComponent<RectTransform>(), c, new Vector2(0f, -375f), new Vector2(300f, 60f));
        Button quit = UIKit.MakeButton(p, "Quit", new Vector2(300f, 60f), QuitGame, 30f);
        UIKit.Place(quit.GetComponent<RectTransform>(), c, new Vector2(380f, -375f), new Vector2(300f, 60f));

        settingsRoot.gameObject.SetActive(false);
    }

    private void MakeHeader(Transform parent, string text, Vector2 pos)
    {
        TextMeshProUGUI h = UIKit.Txt(parent, "Header_" + text, text, 32f, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        UIKit.Place(h.rectTransform, new Vector2(0.5f, 0.5f), pos, new Vector2(560f, 44f));
    }

    private void MakeSliderRow(Transform parent, string label, float y, float initial, Action<float> onChanged)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        TextMeshProUGUI t = UIKit.Txt(parent, "Label_" + label, label, 26f, Color.white, TextAlignmentOptions.Left);
        UIKit.Place(t.rectTransform, c, new Vector2(-470f, y), new Vector2(220f, 40f));
        SimpleSlider s = UIKit.MakeSlider(parent, new Vector2(330f, 24f), initial, onChanged);
        UIKit.Place(s.GetComponent<RectTransform>(), c, new Vector2(-190f, y), new Vector2(330f, 24f));
    }

    // ------------------------------------------------------------------ open / close

    public void ToggleSettings()
    {
        if (SettingsOpen) CloseSettings();
        else OpenSettings();
    }

    public void OpenSettings()
    {
        if (GameState.Transitioning || SettingsOpen) return;
        settingsRoot.gameObject.SetActive(true);
        GameState.Paused = true;
        Time.timeScale = 0f;
        listening = false;
        RefreshBindLabels();
        fullscreenLabel.text = "Fullscreen: " + (Screen.fullScreen ? "ON" : "OFF");
    }

    public void CloseSettings()
    {
        if (!SettingsOpen) return;
        listening = false;
        settingsRoot.gameObject.SetActive(false);
        GameState.Paused = false;
        Time.timeScale = 1f;
        resumeFrame = Time.frameCount;
        PlayerPrefs.Save();
    }

    private void RestartGame()
    {
        CloseSettings();
        GameState.ResetAll();
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);   // build index 0 = the intro cutscene
    }

    private void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ------------------------------------------------------------------ rebinding

    private void BeginRebind(GameAction action)
    {
        listening = true;
        listeningAction = action;
        RefreshBindLabels();
    }

    private void RefreshBindLabels()
    {
        for (int i = 0; i < bindLabels.Length; i++)
        {
            if (bindLabels[i] == null) continue;
            GameAction a = (GameAction)i;
            bindLabels[i].text = (listening && listeningAction == a) ? "Press a key..." : KeyBindings.KeyLabel(KeyBindings.Get(a));
        }
    }

    private void HandleSettingsInput()
    {
        if (listening)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { listening = false; RefreshBindLabels(); return; }

            if (allKeys == null) allKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
            for (int i = 0; i < allKeys.Length; i++)
            {
                KeyCode k = allKeys[i];
                if (k == KeyCode.None) continue;
                if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) continue;
                if (!Input.GetKeyDown(k)) continue;

                // if another action already uses this key, swap them so nothing ends up unbound
                KeyCode old = KeyBindings.Get(listeningAction);
                for (int j = 0; j < 9; j++)
                {
                    GameAction other = (GameAction)j;
                    if (other != listeningAction && KeyBindings.Get(other) == k) KeyBindings.Set(other, old);
                }
                KeyBindings.Set(listeningAction, k);
                listening = false;
                RefreshBindLabels();
                AudioManager.Click();
                return;
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && !inCutsceneScene && !GameState.Transitioning)
            ToggleSettings();
    }
}
