using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

public record ControlAction(string Id, string Label, ControlTrigger Default);

public record ControlTrigger(bool Mouse, long Code)
{
    [JsonIgnore]
    public string Label => Mouse ? (MouseButton)Code switch
    {
        MouseButton.Left => "Left Mouse",
        MouseButton.Right => "Right Mouse",
        MouseButton.Middle => "Middle Mouse",
        MouseButton.Xbutton1 => "Mouse 4",
        MouseButton.Xbutton2 => "Mouse 5",
        _ => "Mouse"
    } : OS.GetKeycodeString((Key)Code);

    [JsonIgnore]
    public bool Valid => Mouse
        ? (MouseButton)Code is MouseButton.Left or MouseButton.Right or MouseButton.Middle or MouseButton.Xbutton1 or MouseButton.Xbutton2
        : (Key)Code is not (Key.None or Key.Escape or Key.Unknown) && Enum.IsDefined((Key)Code);

    public InputEvent ToEvent() => Mouse
        ? new InputEventMouseButton { ButtonIndex = (MouseButton)Code }
        : new InputEventKey { PhysicalKeycode = (Key)Code };

    public static ControlTrigger From(InputEvent input) => input switch
    {
        InputEventKey { Pressed: true, Echo: false } key =>
            new(false, (long)(key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode)),
        InputEventMouseButton { Pressed: true } mouse => new(true, (long)mouse.ButtonIndex),
        _ => null
    };
}

public static class ControlBindings
{
    public static readonly ControlAction[] Actions =
    {
        new("move_left", "Move left", new(false, (long)Key.A)),
        new("move_right", "Move right", new(false, (long)Key.D)),
        new("jump", "Jump / Crystal Step", new(false, (long)Key.W)),
        new("crouch", "Crouch", new(false, (long)Key.S)),
        new("strike", "Strike", new(true, (long)MouseButton.Left)),
        new("dash", "Crystal Dash", new(false, (long)Key.Ctrl)),
        new("ability", "Use crystal ability", new(true, (long)MouseButton.Right)),
        new("switch_ability", "Switch Pulse / Ward", new(false, (long)Key.Q)),
        new("interact", "Interact", new(false, (long)Key.E)),
        new("map", "World map", new(false, (long)Key.M)),
        new("inventory", "Inventory", new(false, (long)Key.Tab)),
        new("quick_heal", "Quick heal", new(false, (long)Key.H)),
        new("echo_lantern", "Echo Lantern", new(false, (long)Key.F))
    };

    private static Dictionary<string, ControlTrigger> current = Defaults();
    private static string SettingsPath => ProjectSettings.GlobalizePath("user://controls.json");
    public static string Label(string id) => current[id].Label;

    public static void Load()
    {
        current = Defaults();
        try
        {
            if (File.Exists(SettingsPath))
            {
                var saved = JsonSerializer.Deserialize<Dictionary<string, ControlTrigger>>(File.ReadAllText(SettingsPath));
                if (saved != null)
                {
                    foreach (string id in new[] { "quick_heal", "echo_lantern" })
                    {
                        if (saved.ContainsKey(id)) continue;
                        var normal = Actions.Single(action => action.Id == id).Default;
                        var trigger = new[] { normal }.Concat(new[] { Key.G, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O,
                            Key.P, Key.Z, Key.X, Key.V, Key.B, Key.N }.Select(key => new ControlTrigger(false, (long)key)))
                            .FirstOrDefault(candidate => !saved.Values.Contains(candidate));
                        if (trigger != null) saved[id] = trigger;
                    }
                }
                if (saved != null && saved.Count == Actions.Length &&
                    Actions.All(action => saved.TryGetValue(action.Id, out var trigger) && trigger is { Valid: true }) &&
                    saved.Values.Distinct().Count() == Actions.Length)
                    current = saved;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            GD.PushWarning($"Could not load controls: {error.Message}");
        }

        Apply();
        Install("pause", new ControlTrigger(false, (long)Key.Escape));
    }

    public static bool Rebind(string id, ControlTrigger trigger, out string message)
    {
        if (trigger is not { Valid: true })
        {
            message = "Choose a keyboard key or a mouse button. Esc cancels.";
            return false;
        }

        var updated = new Dictionary<string, ControlTrigger>(current);
        ControlAction action = Actions.Single(option => option.Id == id);
        var conflict = Actions.FirstOrDefault(option => option.Id != id && current[option.Id] == trigger);
        if (conflict != null) updated[conflict.Id] = current[id];
        updated[id] = trigger;
        if (!Save(updated))
        {
            message = "Controls could not be saved. Try another input or press Esc to cancel.";
            return false;
        }
        message = conflict == null ? $"{action.Label} set to {trigger.Label}." :
            $"{action.Label} and {conflict.Label} swapped bindings.";
        return true;
    }

    public static bool Reset() => Save(Defaults());

    private static Dictionary<string, ControlTrigger> Defaults() =>
        Actions.ToDictionary(action => action.Id, action => action.Default);

    private static bool Save(Dictionary<string, ControlTrigger> updated)
    {
        try
        {
            File.WriteAllText(SettingsPath + ".tmp", JsonSerializer.Serialize(updated));
            File.Move(SettingsPath + ".tmp", SettingsPath, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save controls: {error.Message}");
            return false;
        }
        current = updated;
        Apply();
        return true;
    }

    private static void Apply()
    {
        foreach (var action in Actions) Install(action.Id, current[action.Id]);
    }

    private static void Install(string id, ControlTrigger trigger)
    {
        if (InputMap.HasAction(id))
        {
            Input.ActionRelease(id);
            InputMap.ActionEraseEvents(id);
        }
        else InputMap.AddAction(id);
        InputMap.ActionAddEvent(id, trigger.ToEvent());
    }
}

