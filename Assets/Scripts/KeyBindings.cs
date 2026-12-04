using UnityEngine;

public enum GameAction { MoveUp, MoveDown, MoveLeft, MoveRight, Attack, Dash, Switch, Interact, Heal }

// All the keys the game uses, rebindable from the Settings menu and saved with PlayerPrefs.
// Arrow keys always work as an extra way to move.
public static class KeyBindings
{
    private static readonly KeyCode[] defaults =
    {
        KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D,
        KeyCode.E, KeyCode.L, KeyCode.V, KeyCode.Space, KeyCode.H
    };

    private static KeyCode[] keys;

    private static void Load()
    {
        if (keys != null) return;
        keys = new KeyCode[defaults.Length];
        for (int i = 0; i < keys.Length; i++)
            keys[i] = (KeyCode)PlayerPrefs.GetInt("key_" + ((GameAction)i).ToString(), (int)defaults[i]);
    }

    public static KeyCode Get(GameAction action)
    {
        Load();
        return keys[(int)action];
    }

    public static void Set(GameAction action, KeyCode key)
    {
        Load();
        keys[(int)action] = key;
        PlayerPrefs.SetInt("key_" + action.ToString(), (int)key);
        PlayerPrefs.Save();
    }

    public static void ResetToDefaults()
    {
        Load();
        for (int i = 0; i < keys.Length; i++) Set((GameAction)i, defaults[i]);
    }

    // True on the frame the key goes down (and the game isn't paused / in a dialogue / fading).
    public static bool Down(GameAction action)
    {
        if (GameState.InputBlocked) return false;
        return Input.GetKeyDown(Get(action));
    }

    // Movement direction (zero length when blocked).
    public static Vector2 Move()
    {
        if (GameState.InputBlocked) return Vector2.zero;
        float x = 0f, y = 0f;
        if (Input.GetKey(Get(GameAction.MoveRight)) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(Get(GameAction.MoveLeft)) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (Input.GetKey(Get(GameAction.MoveUp)) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
        if (Input.GetKey(Get(GameAction.MoveDown)) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
        return new Vector2(x, y);
    }

    public static string ActionLabel(GameAction action)
    {
        switch (action)
        {
            case GameAction.MoveUp: return "Move Up";
            case GameAction.MoveDown: return "Move Down";
            case GameAction.MoveLeft: return "Move Left";
            case GameAction.MoveRight: return "Move Right";
            case GameAction.Attack: return "Attack";
            case GameAction.Dash: return "Dash";
            case GameAction.Switch: return "Switch Character";
            case GameAction.Interact: return "Interact";
            case GameAction.Heal: return "Heal (Essence)";
        }
        return action.ToString();
    }

    public static string KeyLabel(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.Return: return "Enter";
            case KeyCode.Space: return "Space";
            case KeyCode.LeftShift: return "L-Shift";
            case KeyCode.RightShift: return "R-Shift";
            case KeyCode.LeftControl: return "L-Ctrl";
            case KeyCode.RightControl: return "R-Ctrl";
            case KeyCode.UpArrow: return "Up";
            case KeyCode.DownArrow: return "Down";
            case KeyCode.LeftArrow: return "Left";
            case KeyCode.RightArrow: return "Right";
        }
        string s = key.ToString();
        if (s.StartsWith("Alpha")) return s.Substring(5);
        if (s.StartsWith("Keypad")) return "Num " + s.Substring(6);
        return s;
    }

    // Short text like "[E]" for on-screen hints that follow the player's rebinds.
    public static string Tag(GameAction action)
    {
        return "[" + KeyLabel(Get(action)).ToUpper() + "]";
    }
}
