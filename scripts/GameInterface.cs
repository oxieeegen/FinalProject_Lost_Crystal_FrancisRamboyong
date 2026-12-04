using Godot;
using System;

public record MenuAction(string Text, Action Invoke);

public partial class GameInterface : CanvasLayer
{
    public Action PauseRequested { get; set; }
    private static readonly Color Ivory = new("ecf2ee");
    private static readonly Color Muted = new("b6c3cf");
    private static readonly Color Ink = new("101a28");
    private Control hud;
    private Control overlay;
    private Label chapter, health, goal, controls, notice, bossName;
    private Label loadoutStatus;
    private BossMeter bossBar;
    private PanelContainer bossPanel;
    private PanelContainer unlockPanel;
    private VBoxContainer unlockRows;
    private Color currentAccent;

    public override void _Ready()
    {
        Layer = 9;
        hud = FullControl();
        AddChild(hud);
        var top = new HBoxContainer();
        top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        top.OffsetLeft = 22;
        top.OffsetRight = -22;
        top.OffsetTop = 19;
        top.AddThemeConstantOverride("separation", 16);
        hud.AddChild(top);

        var left = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", 3);
        top.AddChild(left);
        chapter = Text("", 19, Ivory);
        health = Text("", 18, new Color("ffab91"));
        left.AddChild(chapter);
        left.AddChild(health);

        var right = new VBoxContainer();
        top.AddChild(right);
        goal = Text("", 16, Ivory, HorizontalAlignment.Right);
        right.AddChild(goal);
        var pause = new Button { Text = "Esc   Pause", FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd };
        StyleButton(pause, new Color("86bbcc"));
        pause.Pressed += () => PauseRequested?.Invoke();
        right.AddChild(pause);

        bossPanel = new PanelContainer { CustomMinimumSize = new Vector2(460, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        bossPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        bossPanel.OffsetLeft = -230;
        bossPanel.OffsetRight = 230;
        bossPanel.OffsetTop = 89;
        bossPanel.AddThemeStyleboxOverride("panel", Panel(new Color("101a28e8"), new Color("495669"), 1, 10, 8));
        hud.AddChild(bossPanel);
        var bossRows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bossPanel.AddChild(bossRows);
        bossName = Text("", 15, Ivory, HorizontalAlignment.Center);
        bossRows.AddChild(bossName);
        bossBar = new BossMeter();
        bossRows.AddChild(bossBar);

        unlockPanel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        hud.AddChild(unlockPanel);
        unlockPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        unlockPanel.OffsetLeft = -245;
        unlockPanel.OffsetRight = 245;
        unlockPanel.OffsetTop = 86;
        unlockRows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        unlockRows.AddThemeConstantOverride("separation", 3);
        unlockPanel.AddChild(unlockRows);
        unlockPanel.Hide();

        var footer = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        footer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        footer.OffsetTop = -81;
        footer.OffsetBottom = -14;
        footer.OffsetLeft = 18;
        footer.OffsetRight = -18;
        hud.AddChild(footer);
        notice = Text("", 17, Ivory, HorizontalAlignment.Center);
        controls = Text("", 13, Muted, HorizontalAlignment.Center);
        footer.AddChild(notice);
        footer.AddChild(controls);
        loadoutStatus = Text("", 12, Ivory, HorizontalAlignment.Center);
        footer.AddChild(loadoutStatus);
        notice.CustomMinimumSize = new Vector2(0, 25);
    }

    public void UpdateHud(int stage, string number, string name, Color accent, PlayerController player,
        int shards, int totalShards, string objective, string status, Enemy boss, bool lobby, bool tutorial, bool expedition, int potions)
    {
        chapter.Text = $"{number}   {name}";
        health.Text = new string('♥', player.Health) + new string('♡', player.MaxHealth - player.Health);
        if (!lobby && !tutorial) health.Text += $"   {KeyFor("quick_heal")}  Heal ×{potions}";
        goal.Text = lobby || tutorial || expedition || totalShards == 0 ? objective : $"◆  {shards} / {totalShards}    {objective}";
        notice.Text = status;
        if (currentAccent != accent)
        {
            currentAccent = accent;
            chapter.AddThemeColorOverride("font_color", accent.Lightened(0.24f));
            notice.AddThemeColorOverride("font_color", accent.Lightened(0.29f));
        }
        string keys = $"{KeyFor("move_left")} / {KeyFor("move_right")}  Move     {KeyFor("jump")}  Jump     {KeyFor("crouch")}  Crouch";
        keys += lobby ? $"     {KeyFor("interact")}  Talk or leave" : $"     {KeyFor("strike")}  Strike";
        if (stage >= 1)
        {
            string dash = player.DashReady ? "Dash" : player.DashWait > 0 ? $"Dash {player.DashWait:0.0}s" : "Dash on landing";
            keys += $"     {KeyFor("dash")}  {dash}";
        }
        if (stage >= 2)
        {
            string ability = player.WardSelected ? (player.WardReady ? "Ward" : $"Ward {player.WardWait:0.0}s")
                : (player.PulseReady ? "Pulse" : $"Pulse {player.PulseWait:0.0}s");
            keys += $"     {KeyFor("ability")}  {ability}";
        }
        if (stage >= 3) keys += $"     {KeyFor("jump")} ×2  Step";
        if (stage >= 4) keys += $"     {KeyFor("switch_ability")}  Switch";
        if (!tutorial) keys += $"     {KeyFor("map")}  Map     {KeyFor("inventory")}  Gear";
        controls.Text = keys;
        loadoutStatus.Text = player.Game?.CombatIndicator ?? "";
        bossPanel.Visible = boss != null;
        if (boss == null) return;
        string phase = boss.Shielded ? "WARDED" : boss.ArrowGuard ? "ARROW GUARD" :
            player.Game?.UsesBow == true && boss.Phase == EnemyPhase.Recover ? "OPEN" :
            boss.Enraged ? "ENRAGED" : boss.Spawn.MainBoss ? "CHAPTER BOSS" : "MINIBOSS";
        bossName.Text = $"{boss.Name}   •   {phase}   •   {boss.Health} / {boss.MaxHealth}";
        bossBar.SetBoss(boss);
    }

    public void Backpack(Color accent, BagCell[] cells, string info, Action armory, Action close, MenuAction use)
    {
        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 5);
        grid.AddThemeConstantOverride("v_separation", 5);
        foreach (BagCell cell in cells)
        {
            var button = new Button { Text = cell.Icon, TooltipText = cell.Detail, CustomMinimumSize = new Vector2(70, 49),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            StyleButton(button, accent);
            button.AddThemeFontSizeOverride("font_size", 19);
            var slot = Panel(cell.Selected ? new Color("253c42") : new Color("101b29"),
                cell.Selected ? accent : new Color("43566a"), cell.Selected ? 2 : 1, 3, 3);
            slot.SetCornerRadiusAll(0);
            button.AddThemeStyleboxOverride("normal", slot);
            button.Pressed += cell.Select;
            grid.AddChild(button);
        }
        var actions = new System.Collections.Generic.List<MenuAction>();
        if (use != null) actions.Add(use);
        actions.Add(new("Armory", armory));
        actions.Add(new("Close inventory", close));
        ShowModal(accent,"GEAR AND SUPPLIES","Backpack",info,false,grid,actions.ToArray());
    }

    public void Speech(Color accent, string name, string copy, Func<Vector2> anchor, MenuAction[] actions)
    {
        ClearOverlay();
        var bubble = new VillageBubble { SpeakerPosition = anchor, MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay = bubble;
        AddChild(bubble);
        bubble.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = new PanelContainer { CustomMinimumSize = new Vector2(390, 0) };
        bubble.Card = card;
        card.AddThemeStyleboxOverride("panel", Panel(new Color("172637"), new Color(accent, 0.8f), 2, 14, 10));
        bubble.AddChild(card);
        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 6);
        card.AddChild(lines);
        lines.AddChild(Text(name, 16, accent.Lightened(0.25f)));
        Label dialogue = Text(copy, 15, Ivory);
        dialogue.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        lines.AddChild(dialogue);
        var buttons = new HBoxContainer();
        lines.AddChild(buttons);
        foreach (MenuAction action in actions)
        {
            var button = new Button { Text = action.Text };
            StyleButton(button, accent);
            button.AddThemeFontSizeOverride("font_size", 13);
            button.Pressed += action.Invoke;
            buttons.AddChild(button);
        }
    }

    private static string KeyFor(string id) => ControlBindings.Label(id);

    public void Controls(Color accent, string status, Action<ControlAction> change, Action reset, Action back)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 9);
        grid.AddThemeConstantOverride("v_separation", 5);
        foreach (ControlAction action in ControlBindings.Actions)
        {
            var button = new Button
            {
                Text = $"{action.Label}  •  {KeyFor(action.Id)}", Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 33)
            };
            StyleButton(button, accent);
            button.Pressed += () => change(action);
            grid.AddChild(button);
        }
        grid.AddChild(Text("Pause / back  •  Esc", 15, Muted, HorizontalAlignment.Center));
        ShowModal(accent, "KEYBOARD AND MOUSE", "Controls", status, false, grid,
            new[] { new MenuAction("Restore defaults", reset), new MenuAction("Back", back) });
        grid.GetChild<Button>(0).GrabFocus();
    }

    public void ShowUnlock(Color accent, string stage, AbilityUnlock ability)
    {
        foreach (Node child in unlockRows.GetChildren())
        {
            unlockRows.RemoveChild(child);
            child.QueueFree();
        }
        unlockPanel.AddThemeStyleboxOverride("panel", Panel(new Color("101a28f5"), accent, 1, 16, 11));
        unlockRows.AddChild(Text($"ABILITY UNLOCKED   /   {stage}", 12, accent, HorizontalAlignment.Center));
        unlockRows.AddChild(Text($"{ability.Name}   •   {ability.Binding}", 21, Ivory, HorizontalAlignment.Center));
        unlockRows.AddChild(Text(ability.Description, 14, Muted, HorizontalAlignment.Center));
        SetUnlockTime(7);
    }

    public void SetUnlockTime(float seconds)
    {
        unlockPanel.Visible = seconds > 0;
        unlockPanel.Modulate = new Color(1, 1, 1, Mathf.Clamp(seconds / 0.42f, 0, 1));
    }

    public void ShowHud()
    {
        ClearOverlay();
        hud.Show();
    }

    public void Modal(Color accent, string eyebrow, string title, string copy, bool titleScreen, params MenuAction[] actions)
        => ShowModal(accent, eyebrow, title, copy, titleScreen, null, actions);

    public void Atlas(Color accent, string subtitle, AtlasArt illustration, params MenuAction[] actions) =>
        ShowModal(accent, "ELARION", "World map", subtitle, false, illustration, actions);

    public void Armory(Color accent, string info, InventorySlot[] slots, params MenuAction[] actions)
    {
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 7);
        grid.AddThemeConstantOverride("v_separation", 7);
        foreach (InventorySlot slot in slots)
        {
            var button = new Button { CustomMinimumSize = new Vector2(132, 103), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                TooltipText = slot.Effect, Disabled = slot.Use == null };
            StyleButton(button, slot.Color);
            Color tint = slot.Color;
            var border = Panel(slot.Equipped ? new Color(tint.Darkened(0.72f), 1) : new Color("142132"),
                slot.Equipped ? tint : tint.Darkened(0.18f), slot.Equipped ? 3 : 2, 0, 0);
            border.SetCornerRadiusAll(0);
            button.AddThemeStyleboxOverride("normal", border);
            var disabled = Panel(new Color("111b29"), tint.Darkened(0.45f), 2, 0, 0);
            disabled.SetCornerRadiusAll(0);
            button.AddThemeStyleboxOverride("disabled", disabled);
            if (slot.Use != null) button.Pressed += slot.Use;
            grid.AddChild(button);
            var card = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            button.AddChild(card);
            card.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            card.OffsetTop = 8;
            card.AddChild(new ItemIcon { Kind = slot.Icon, Tint = slot.Color, Sword = slot.Sword });
            card.AddChild(Text(slot.Name, 13, slot.Use == null && !slot.Equipped ? Muted : Ivory, HorizontalAlignment.Center));
            card.AddChild(Text(slot.Detail, 11, tint, HorizontalAlignment.Center));
        }
        ShowModal(accent, "EQUIPPED GEAR", "Armory", info, false, grid, actions);
    }

    public void Title(string copy, params MenuAction[] actions)
    {
        ClearOverlay();
        hud.Hide();
        overlay = FullControl();
        AddChild(overlay);
        var art = new TitleArt();
        overlay.AddChild(art);
        art.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var left = new CenterContainer();
        overlay.AddChild(left);
        left.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        left.AnchorRight = 0.52f;
        var body = new VBoxContainer { CustomMinimumSize = new Vector2(395, 0) };
        left.AddChild(body);
        body.AddThemeConstantOverride("separation", 10);
        Color accent = new("90e9ce");
        body.AddChild(Text("ELARION", 15, accent));
        var name = Text("The Lost\nCrystal", 68, Ivory);
        name.AddThemeConstantOverride("line_spacing", -9);
        body.AddChild(name);
        var subtitle = Text(copy, 17, Muted);
        subtitle.CustomMinimumSize = new Vector2(395, 0);
        subtitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddChild(subtitle);
        var buttons = new VBoxContainer();
        body.AddChild(buttons);
        AddButtons(buttons, accent, actions);
    }

    public void Flashback(Color accent, int chapter, int beat, string title, string copy, MenuAction action)
        => ShowModal(accent, $"FLASHBACK {chapter + 1}  /  {beat + 1} OF 2", title, copy, false,
            new MemoryArt { Accent = accent, Chapter = chapter, Beat = beat }, new[] { action });

    private void ShowModal(Color accent, string eyebrow, string title, string copy, bool titleScreen,
        Control illustration, MenuAction[] actions)
    {
        ClearOverlay();
        hud.Hide();
        overlay = FullControl();
        AddChild(overlay);
        var scrim = new ColorRect { Color = new Color(0.025f, 0.048f, 0.087f, titleScreen ? 0.35f : 0.52f) };
        overlay.AddChild(scrim);
        scrim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer();
        overlay.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var frame = new PanelContainer { CustomMinimumSize = new Vector2(titleScreen ? 545 : 605, 0) };
        frame.AddThemeStyleboxOverride("panel", Panel(new Color("101b2bed"), new Color(accent, 0.45f), 1, 32, 25));
        center.AddChild(frame);

        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", titleScreen ? 11 : 9);
        frame.AddChild(body);
        var line = new ColorRect { Color = accent, CustomMinimumSize = new Vector2(43, 2),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Ignore };
        body.AddChild(line);
        body.AddChild(Text(eyebrow, 14, accent));
        body.AddChild(Text(title, titleScreen ? 51 : 38, Ivory));
        if (illustration != null) body.AddChild(illustration);
        var paragraph = Text(copy, 17, Muted);
        paragraph.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        paragraph.CustomMinimumSize = new Vector2(titleScreen ? 480 : 538, 0);
        body.AddChild(paragraph);

        var buttons = new VBoxContainer();
        body.AddChild(buttons);
        AddButtons(buttons, accent, actions);
        overlay.Modulate = new Color(1, 1, 1, 0.5f);
        overlay.CreateTween().TweenProperty(overlay, "modulate", Colors.White, 0.19);
    }

    private static void AddButtons(VBoxContainer buttons, Color accent, MenuAction[] actions)
    {
        buttons.AddThemeConstantOverride("separation", 5);
        Button first = null;
        foreach (MenuAction action in actions)
        {
            var button = new Button { Text = action.Text, Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(0, 35) };
            StyleButton(button, accent);
            button.Pressed += action.Invoke;
            buttons.AddChild(button);
            first ??= button;
        }
        if (first != null) first.GrabFocus();
    }

    private void ClearOverlay()
    {
        if (overlay == null) return;
        RemoveChild(overlay);
        overlay.QueueFree();
        overlay = null;
    }

    private static Control FullControl()
    {
        var control = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return control;
    }

    private static Label Text(string value, int size, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = new Label { Text = value, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color("0c1222"));
        label.AddThemeConstantOverride("outline_size", 4);
        return label;
    }

    private static StyleBoxFlat Panel(Color fill, Color edge, int border, float x, float y)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge, ContentMarginLeft = x,
            ContentMarginRight = x, ContentMarginTop = y, ContentMarginBottom = y };
        box.SetBorderWidthAll(border);
        box.SetCornerRadiusAll(4);
        return box;
    }

    private static void StyleButton(Button button, Color accent)
    {
        button.AddThemeStyleboxOverride("normal", Panel(Ink.Lightened(0.055f), new Color("36495c"), 1, 14, 4));
        button.AddThemeStyleboxOverride("hover", Panel(Ink.Lightened(0.14f), accent, 1, 14, 4));
        button.AddThemeStyleboxOverride("pressed", Panel(new Color("2d4752"), accent, 1, 14, 4));
        var focus = Panel(Colors.Transparent, accent, 2, 14, 4);
        focus.DrawCenter = false;
        button.AddThemeStyleboxOverride("focus", focus);
        button.AddThemeColorOverride("font_color", Ivory);
        button.AddThemeColorOverride("font_hover_color", accent.Lightened(0.33f));
        button.AddThemeFontSizeOverride("font_size", 16);
    }
}

