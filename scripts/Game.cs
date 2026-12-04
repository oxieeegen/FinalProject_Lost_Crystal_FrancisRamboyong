using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Game : Node2D
{
    private enum Screen { Title, Controls, Difficulty, Confirm, Opening, Play, Paused, Defeated, Dialogue, Flashback, Memory, Ending, Map, Inventory }
    private Screen screen;
    private ControlAction bindingAction;
    private bool controlsFromPause;
    private Action advanceBubble;
    private StageArt world;
    private PlayerController player;
    private Scenery backdrop;
    private CrystalAudio audio;
    private GameInterface ui;
    private RunSave disk;
    private RunSave checkpoint;
    private RunSave returnPoint;
    private Expedition expedition;
    private RouteVisit pastRoute;
    private int secrets, mapMarks;
    private bool lampReturned, parryCharge, dummyVulnerable;
    private int loot;
    private int bossChests, potions;
    private int smallKills;
    private int restStop, forgeShards, swordRanks;
    private Refuge Refuge => restStop > 0 && Side == null ? ChapterRest.Stops[restStop - 1] : null;
    private Villager[] LobbyPeople => Refuge?.People ?? (expedition == Expedition.LanternRest && stage >= 2 ?
        ChapterRest.StartingPeople.Append(ChapterRest.Stops[1].People[0] with { X = 455 }).ToArray() : ChapterRest.StartingPeople);
    private int supplyCaches;
    private bool relayLit, portalSeen;
    private int farthestStep, insaneBest;
    private AnimatableBody2D routePlatform;
    private CollisionShape2D routeShape;
    private float crumbleTimer;
    private int stage;
    private int section;
    private Difficulty difficulty = Difficulty.Normal;
    private int shards;
    private bool bossDefeated;
    private bool atCheckpoint;
    private bool inLobby;
    private bool inTutorial;
    private bool replayingTutorial;
    private bool unlockPending;
    private Practice practiceSteps;
    private float unlockSeconds;
    private bool memoryPending;
    private bool saveFailed;
    private Tween cinematic;
    private float messageTimer;
    private string message = "";
    private SideArea Side => expedition == Expedition.PastRoute ? pastRoute?.Area : Adventure.Area(expedition);
    private Level Level => activeMine?.Level ?? Side?.Level ?? Refuge?.Level ??
        (inTutorial ? Training.Course : inLobby ? Story.Lobby : Campaign.Chapters[stage][section]);
    private string StageNumber => BossArenas.Number(stage, section);
    private int ChestFlag => BossArenas.ChestFlag(stage, section);
    private Vector2 ChestFeet => Level.Exit - new Vector2(105, 0);
    private bool RewardAvailable => Side == null && BossArenas.IsBossStage(section) && bossDefeated;
    private bool RewardClaimed => (bossChests & ChestFlag) != 0;
    private Color Accent => new(Level.Color);
    private int ShardCount => System.Numerics.BitOperations.PopCount((uint)shards);
    private int CacheFlag => Level.Feature == null ? 0 : 1 << ((pastRoute?.Chapter ?? stage) * 4 + (pastRoute?.Section ?? section));
    private bool CacheOpened => (supplyCaches & CacheFlag) != 0;
    private bool SecretFound => Level.Feature?.Secret is RouteSecret secret && (secrets & secret.Flag) != 0;
    private bool RouteReady => (Level.Feature?.Lock ?? PortalLock.Shards) switch
    {
        PortalLock.Open => true,
        PortalLock.Relay or PortalLock.Pulse => relayLit,
        _ => ShardCount == Level.Shards.Length
    };
    private bool GateReady => Side != null || (inTutorial ? practiceSteps == Practice.All :
        RouteReady && (bossDefeated || !Level.Enemies.Any(spawn => Enemy.IsBoss(spawn.Kind))) &&
        (!RewardAvailable || RewardClaimed));
    public bool Playing => screen == Screen.Play;
    public bool WardSelected { get; set; }
    private string Status => saveFailed ? "Autosave unavailable  •  Progress is held for this session" :
        messageTimer > 0 ? message : atCheckpoint ? "Checkpoint active" : "";

    public override void _Ready()
    {
        ControlBindings.Load();
        GetWindow().MinSize = new Vector2I(730, 420);

        var backLayer = new CanvasLayer { Layer = -5 };
        AddChild(backLayer);
        backdrop = new Scenery();
        backLayer.AddChild(backdrop);
        audio = new CrystalAudio();
        AddChild(audio);
        audio.Muted = Godot.FileAccess.FileExists("user://muted");
        ui = new GameInterface { PauseRequested = Pause };
        AddChild(ui);
        disk = SaveStore.Read();
        insaneBest = SaveStore.ReadInsaneBest();
        ShowTitle();
    }

    public override void _Input(InputEvent input)
    {
        if (bindingAction != null)
        {
            ControlTrigger trigger = ControlTrigger.From(input);
            if (trigger == null) return;
            GetViewport().SetInputAsHandled();
            if (!trigger.Mouse && (Key)trigger.Code == Key.Escape)
                ShowControls("Binding unchanged.");
            else if (ControlBindings.Rebind(bindingAction.Id, trigger, out string message))
                ShowControls(message);
            else
                ShowBindingPrompt(bindingAction, message);
            return;
        }

        if (advanceBubble != null && screen == Screen.Dialogue)
        {
            if (input.IsActionPressed("interact"))
            {
                GetViewport().SetInputAsHandled();
                advanceBubble();
                return;
            }
            if (input.IsActionPressed("move_left") || input.IsActionPressed("move_right"))
                Resume();
        }
        if (input is InputEventKey { Echo: false }) HandleMenuShortcut(input);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventMouseButton && Playing) HandleMenuShortcut(input);
        if (input.IsActionPressed("pause") && input is InputEventKey { Echo: false })
        {
            if (Playing) Pause();
            else if (screen is Screen.Paused or Screen.Dialogue or Screen.Map or Screen.Inventory) Resume();
            else if (screen == Screen.Controls) CloseControls();
            else if (screen is Screen.Difficulty or Screen.Confirm) ShowTitle();
            GetViewport().SetInputAsHandled();
        }
    }

    private void HandleMenuShortcut(InputEvent input)
    {
        if (input.IsActionPressed("map") && (Playing || screen == Screen.Map))
        {
            if (screen == Screen.Map) Resume();
            else if (!inTutorial) ShowMap();
            GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("inventory") && (Playing || screen == Screen.Inventory))
        {
            if (screen == Screen.Inventory) Resume();
            else if (!inTutorial) ShowInventory();
            GetViewport().SetInputAsHandled();
        }
    }

    private void LoadLevel(RunSave save, bool opening)
    {
        ClearWorld();
        stage = save.Level;
        section = save.Section;
        difficulty = save.Difficulty;
        DifficultyRules rules = DifficultyRules.For(difficulty);
        checkpoint = save;
        ReadLoadout(save);
        shards = save.Shards;
        bossDefeated = save.BossDefeated;
        atCheckpoint = Side == null && save.AtCheckpoint;
        restStop = save.RestStop;
        forgeShards = save.ForgeShards;
        swordRanks = save.SwordRanks;
        inLobby = expedition == Expedition.LanternRest || (Side == null && (save.InLobby || restStop > 0));
        inTutorial = Side == null && save.InTutorial;
        unlockPending = Side == null && save.UnlockPending;
        loot = save.Loot;
        secrets = save.Secrets;
        mapMarks = save.MapMarks;
        lampReturned = save.LampReturned;
        parryCharge = false;
        dummyVulnerable = false;
        bossChests = save.BossChests;
        potions = save.Potions;
        smallKills = 0;
        supplyCaches = save.SupplyCaches;
        relayLit = save.RelayLit;
        portalSeen = false;
        crumbleTimer = 0;
        if (difficulty == Difficulty.Insane && Side == null && !inLobby && !inTutorial)
        {
            farthestStep = Mathf.Max(farthestStep, stage * 6 + section);
            if (farthestStep > insaneBest)
            {
                insaneBest = farthestStep;
                SaveStore.WriteInsaneBest(insaneBest);
            }
        }
        practiceSteps = Practice.None;
        unlockSeconds = 0;
        ui.SetUnlockTime(0);
        memoryPending = save.MemoryPending;
        messageTimer = 0;
        int biome = activeMine != null ? 3 : Side?.Biome ?? Refuge?.Biome ?? stage;
        backdrop.Stage = biome;
        backdrop.Meadow = expedition == Expedition.Meadow;
        backdrop.Travel = 0;
        audio.PlayMusic(biome);
        player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        player.Stage = stage;
        player.Rules = rules;
        player.Equip(save.Sword, save.Charm);
        player.Armor = save.Armor;
        player.Game = this;
        player.ZIndex = 2;
        world = new StageArt { Name = "Level", Level = Level, Stage = biome, Accent = Accent, Player = player,
            InLobby = inLobby, InTutorial = inTutorial, Expedition = expedition, Loot = loot,
            LobbyPeople = inLobby ? LobbyPeople : null, Refuge = Refuge, LampReturned = lampReturned,
            SecretFound = SecretFound, Mine = activeMine };
        AddChild(world);

        foreach (Rect2 rect in Level.Ground)
        {
            var solid = new StaticBody2D { Position = rect.GetCenter() };
            solid.AddChild(new CollisionShape2D
            {
                Shape = new RectangleShape2D { Size = rect.Size },
                OneWayCollision = rect.Size.Y == 16,
                OneWayCollisionMargin = 3
            });
            world.AddChild(solid);
        }

        int pressure = Loadout.Pressure(ActiveWeaponRank, bow == Bow.None ? (int)player.Sword :
            bow == Bow.Longbow ? 2 : bow == Bow.Bramble ? 1 : 0, difficulty);
        var roster = ReinforcedRoster(Level, pressure).ToArray();
        foreach (var spawn in roster.Concat(InsaneReinforcements(roster, biome)).Concat(EliteRoster()))
        {
            var enemy = new Enemy(spawn, rules, pressure, BowEquipped);
            if (!enemy.Boss || !bossDefeated) world.Enemies.Add(enemy);
        }
        if (Level.Feature is { Terrain: not TerrainFeature.None } route)
        {
            routePlatform = new AnimatableBody2D { Position = route.Platform.GetCenter(), SyncToPhysics = false };
            routeShape = new CollisionShape2D
            {
                Shape = new RectangleShape2D { Size = route.Platform.Size },
                OneWayCollision = true,
                OneWayCollisionMargin = 3
            };
            routePlatform.AddChild(routeShape);
            world.AddChild(routePlatform);
        }

        player.Position = RecoveryPoint;
        world.AddChild(player);
        player.GetNode<AnimatedSprite2D>("AnimatedSprite2D").Position = new Vector2(0, -8);
        var camera = player.GetNode<Camera2D>("Camera2D");
        camera.Zoom = new Vector2(1.62f, 1.62f);
        camera.Offset = new Vector2(43, -41);
        camera.LimitLeft = 0;
        camera.LimitTop = -120;
        camera.LimitRight = (int)Level.Ground.Max(rect => rect.End.X) + 65;
        camera.LimitBottom = Level.Feature?.Terrain == TerrainFeature.Lift ? 548 : 472;
        camera.PositionSmoothingEnabled = true;
        camera.PositionSmoothingSpeed = 7;
        camera.ResetSmoothing();
        UpdateWorld();
        if (activeMine != null)
            Resume();
        else if (Side != null && opening)
        {
            screen = Screen.Opening;
            string openingText = inLobby ? "The outpost lanterns are still lit. The villagers can tell you what changed while you were away." : Side.Level.Opening;
            ui.Modal(Accent, Side.Level.Region, Side.Level.Name, openingText, false,
                new MenuAction("Explore", Resume));
        }
        else if (memoryPending)
        {
            ShowFlashback(0);
        }
        else if (opening)
        {
            screen = Screen.Opening;
            camera.Offset = new Vector2(12, -63);
            PanCamera(new Vector2(72, -41), 2.6);
            if (Refuge != null)
                ui.Modal(Accent, Level.Region, Level.Name, Level.Opening + "\n\nVisit the forge or rest before leaving.",
                    false, new MenuAction("Enter refuge", Resume));
            else if (inLobby)
            {
                player.LieDown();
                ui.Modal(Accent, "THE FOREST OUTPOST", "Lantern Rest", Level.Opening, false,
                    new MenuAction("Wake up", () => { player.WakeUp(); Resume(); }));
            }
            else if (inTutorial)
                ui.Modal(Accent, "MOVEMENT AND COMBAT", Level.Name, Level.Opening, false,
                    new MenuAction("Start training", Resume));
            else
                ui.Modal(Accent, $"STAGE {StageNumber}  /  {Level.Region}", Level.Name,
                    Level.Opening + "\n\n" + Instructions(), false, new MenuAction("Enter", Resume));
        }
        else Resume();
    }

    private void ClearWorld()
    {
        if (world == null) return;
        cinematic?.Kill();
        cinematic = null;
        RemoveChild(world);
        world.QueueFree();
        world = null;
        player = null;
        routePlatform = null;
        routeShape = null;
    }

    private void NewGame(Difficulty chosen)
    {
        farthestStep = 0;
        WardSelected = false;
        var start = RunSave.Start(0, 0, chosen) with { InLobby = true };
        Persist(start);
        LoadLevel(start, true);
    }

    private void ContinueGame()
    {
        if (disk == null) return;
        if (disk.Completed && disk.RestStop == 0)
        {
            Ending();
            return;
        }
        LoadLevel(disk, !disk.AtCheckpoint && disk.Shards == 0);
    }

    private void ShowTitle()
    {
        screen = Screen.Title;
        replayingTutorial = false;
        expedition = Expedition.None;
        pastRoute = null;
        activeMine = null;
        mineOrigin = null;
        returnPoint = null;
        ClearWorld();
        backdrop.Stage = 0;
        backdrop.Meadow = false;
        backdrop.Travel = 0;
        audio.PlayMusic(0);
        var buttons = new List<MenuAction>();
        if (disk != null)
            buttons.Add(new(disk.Completed ? "View ending" : "Continue", ContinueGame));
        buttons.Add(new("New game", PickDifficulty));
        buttons.Add(new("Practice tutorial", StartTutorialReplay));
        buttons.Add(new("Controls", () => OpenControls(false)));
        buttons.Add(new("Quit", () => GetTree().Quit()));
        string subtitle = disk switch
        {
            { RestStop: > 0 } => $"Continue at {ChapterRest.Stops[disk.RestStop - 1].Level.Name}  •  {disk.Difficulty}",
            { Completed: true } => "Campaign complete  •  Continue to revisit cleared routes",
            { InLobby: true } => $"Continue at Lantern Rest  •  {disk.Difficulty}",
            { InTutorial: true } => $"Continue at the Watch Yard  •  {disk.Difficulty}",
            { MemoryPending: true } => $"Continue the flashback from stage {disk.StageNumber}",
            { AtCheckpoint: true } => $"Continue at the beacon in stage {disk.StageNumber}  •  {disk.Difficulty}",
            not null => $"Continue from the start of stage {disk.StageNumber}  •  {disk.Difficulty}",
            _ => "Recover the shards of Elarion. Remember what broke the seal."
        };
        ui.Title(subtitle, buttons.ToArray());
    }

    private void StartTutorialReplay()
    {
        replayingTutorial = true;
        LoadLevel(RunSave.Start(0, 0, Difficulty.Normal) with { InTutorial = true }, true);
    }

    private void PickDifficulty()
    {
        screen = Screen.Difficulty;
        ui.Modal(new Color("73dec2"), "NEW CAMPAIGN", "Choose difficulty",
            "Easy gives you eight hearts and slower, weaker enemies.\n" +
            "Normal gives you six hearts. Enemies attack more often and bosses have more health than before.\n" +
            "Hard gives you five hearts and faster, tougher enemies.\n" +
            "Insane adds more enemies. Enemy hits and falls cost one heart. Lose your last heart and start over at 1-1.", false,
            new MenuAction("Normal", () => ConfirmNewGame(Difficulty.Normal)),
            new MenuAction("Easy", () => ConfirmNewGame(Difficulty.Easy)),
            new MenuAction("Hard", () => ConfirmNewGame(Difficulty.Hard)),
            new MenuAction("Insane", () => ConfirmNewGame(Difficulty.Insane)),
            new MenuAction("Back", ShowTitle));
    }

    private void ConfirmNewGame(Difficulty chosen)
    {
        if (disk == null)
        {
            NewGame(chosen);
            return;
        }

        screen = Screen.Confirm;
        ui.Modal(new Color("73dec2"), "NEW CAMPAIGN", $"Start over on {chosen}?",
            "Starting a new campaign replaces the current autosave.", false,
            new MenuAction("Back", PickDifficulty), new("Start new campaign", () => NewGame(chosen)));
    }

    private void OpenControls(bool fromPause)
    {
        controlsFromPause = fromPause;
        ShowControls("Select an action to change its key or mouse button.");
    }

    private void ShowControls(string status)
    {
        bindingAction = null;
        screen = Screen.Controls;
        ui.Controls(new Color("73dec2"), status, action => ShowBindingPrompt(action, null),
            () => ShowControls(ControlBindings.Reset() ? "Default controls restored." : "Could not save defaults."),
            CloseControls);
    }

    private void ShowBindingPrompt(ControlAction action, string status)
    {
        bindingAction = action;
        ui.Modal(new Color("73dec2"), "CHANGE BINDING", action.Label,
            status ?? $"Current binding: {ControlBindings.Label(action.Id)}\nPress a new key or mouse button. Esc cancels.", false);
    }

    private void CloseControls()
    {
        bindingAction = null;
        if (controlsFromPause) Pause();
        else ShowTitle();
    }

    private static string KeyFor(string id) => ControlBindings.Label(id);

    private string Instructions()
    {
        if (inLobby) return $"{KeyFor("interact")} talks to villagers or opens the gate.";
        if (Side != null) return $"{KeyFor("interact")} opens a chest or returns at the far gate.";
        if (!inTutorial && stage >= 1)
        {
            AbilityUnlock unlock = Training.UnlockFor(stage);
            return $"{unlock.Name}  •  {unlock.Binding}";
        }
        return $"{KeyFor("move_left")} / {KeyFor("move_right")} move   •   {KeyFor("jump")} jumps   •   " +
            $"{KeyFor("crouch")} crouches   •   {KeyFor("strike")} strikes";
    }

    private void Pause()
    {
        screen = Screen.Paused;
        string location = Side?.Level.Name ?? Refuge?.Level.Name ?? (inTutorial ? "WATCH YARD" : inLobby ? "LANTERN REST" : $"STAGE {StageNumber}");
        ui.Modal(Accent, $"{location}  /  {difficulty.ToString().ToUpperInvariant()}", "Paused",
            Instructions() + "\n\n" + (saveFailed ? "Autosave unavailable." :
                Side != null ? "Use the far gate or the world map to return. Loot saves immediately." :
                inLobby ? "Talk to the villagers or take the road east." :
                inTutorial ? "Finish the four drills to open the east gate." :
                atCheckpoint ? "The lit beacon is your respawn point." : "Reach the beacon to set your respawn point."), false,
            new("Resume", Resume), new("Restart from save", Respawn),
            new(audio.Muted ? "Sound off" : "Sound on", ToggleSound),
            new("Controls", () => OpenControls(true)), new("Title screen", ShowTitle));
    }

    private void ShowMap()
    {
        screen = Screen.Map;
        if (activeMine != null)
        {
            ui.Modal(Accent, "HIDDEN UNDERGROUND", activeMine.Name,
                "The return lamp leads back to this stage's healing beacon.", false, new MenuAction("Close map", Resume));
            return;
        }
        RunSave origin = returnPoint ?? (Refuge != null ? WithGear(checkpoint) : CurrentProgress(false));
        var atlas = new AtlasArt { Chapter = origin.Level, Section = origin.Section, BeforeCampaign = origin.InLobby,
            Completed = origin.Completed,
            SupplyCaches = supplyCaches, BossChests = bossChests, MapMarks = mapMarks, Secrets = secrets };
        if (Refuge != null)
            ui.Atlas(Accent, $"Resting at {Level.Name}. The east gate continues your journey.", atlas,
                new MenuAction("Revisit a cleared route", ShowRouteChapters), new("Close map", Resume));
        else if (Side != null)
            ui.Atlas(Accent, $"Exploring {Side.Level.Name}. Return to your saved campaign position.",
                atlas, new MenuAction("Return to campaign", ReturnFromExpedition),
                pastRoute != null ? new MenuAction("Toggle route marker", ToggleMapMark) : new("Keep exploring", Resume));
        else
        {
            var actions = new List<MenuAction>
            {
                new("Explore Sunbreak Meadow", () => BeginExpedition(Expedition.Meadow)),
                new("Explore Echo Undercroft", () => BeginExpedition(Expedition.Undercroft))
            };
            if (!origin.InLobby)
            {
                actions.Add(new("Visit Lantern Rest", () => BeginExpedition(Expedition.LanternRest)));
                actions.Add(new("Toggle marker for this stage", ToggleMapMark));
                if (origin.Level > 0 || origin.Section > 0) actions.Add(new("Revisit a cleared route", ShowRouteChapters));
            }
            actions.Add(new("Close map", Resume));
            ui.Atlas(Accent, origin.InLobby ? "At Lantern Rest. The campaign begins after Watch Yard." :
                $"Current stage {StageNumber}  •  Gold ticks mark routes you saved", atlas, actions.ToArray());
        }
    }

    private void ToggleMapMark()
    {
        int chapter = pastRoute?.Chapter ?? stage;
        int part = pastRoute?.Section ?? section;
        mapMarks ^= 1 << (chapter * 6 + part);
        SaveGear();
        ShowMap();
    }

    private bool RouteCleared(int chapter, int part) =>
        checkpoint.Completed || chapter < stage || (chapter == stage && Refuge == null && part < section);

    private void ShowRouteChapters()
    {
        var actions = new List<MenuAction>();
        for (int chapter = 0; chapter < Campaign.Chapters.Length; chapter++)
        {
            if (!RouteCleared(chapter, 0)) continue;
            int index = chapter;
            actions.Add(new(Campaign.Chapters[chapter][4].Name, () => ShowChapterRoutes(index)));
        }
        actions.Add(new("Back to map", ShowMap));
        ui.Modal(Accent, "WORLD MAP", "Revisit a chapter", "Cleared routes remain open for exploring and collecting missed items.",
            false, actions.ToArray());
    }

    private void ShowChapterRoutes(int chapter)
    {
        var actions = new List<MenuAction>();
        for (int part = 0; part < BossArenas.MiniStage && RouteCleared(chapter, part); part++)
        {
            int index = part;
            bool marked = (mapMarks & (1 << (chapter * 6 + part))) != 0;
            actions.Add(new($"{BossArenas.Number(chapter, part)}  {Campaign.Chapters[chapter][part].Name}{(marked ? "  ✓" : "")}",
                () => RevisitRoute(chapter, index)));
        }
        actions.Add(new("Back", ShowRouteChapters));
        ui.Modal(Accent, "WORLD MAP", "Cleared routes", "Use the route's portal to return to your saved campaign location.",
            false, actions.ToArray());
    }

    private void RevisitRoute(int chapter, int part)
    {
        if (!RouteCleared(chapter, part)) return;
        Level route = Campaign.Chapters[chapter][part];
        pastRoute = new RouteVisit(chapter, part, new SideArea(route, Array.Empty<Treasure>(), chapter));
        BeginExpedition(Expedition.PastRoute);
    }

    private void ShowInventory() => ShowBackpack();

    private string DrinkPotion()
    {
        if (potionWait > 0) return $"Potion ready in {potionWait:0.0}s.";
        if (potions <= 0) return "No healing potions left.";
        if (!player.Heal(3)) return "Your hearts are already full.";
        potions--;
        if (difficulty != Difficulty.Easy) potionWait = 5;
        SaveGear();
        audio.Play(1);
        return $"Potion used. {player.Health} / {player.MaxHealth} hearts.";
    }

    private void BeginExpedition(Expedition destination)
    {
        returnPoint = Refuge != null ? WithGear(checkpoint) : CurrentProgress(false);
        Persist(returnPoint);
        expedition = destination;
        LoadLevel(returnPoint, true);
    }

    private void ReturnFromExpedition()
    {
        RunSave returning = returnPoint;
        returnPoint = null;
        expedition = Expedition.None;
        pastRoute = null;
        LoadLevel(returning, false);
    }

    private RunSave WithGear(RunSave save) =>
        SaveLoadout(save with { Loot = loot, Sword = player.Sword, Charm = player.Charm, BossChests = bossChests,
            Potions = potions, SupplyCaches = supplyCaches, ForgeShards = forgeShards, SwordRanks = swordRanks,
            Secrets = secrets, MapMarks = mapMarks, LampReturned = lampReturned });

    private void SaveGear()
    {
        checkpoint = WithGear(checkpoint);
        if (returnPoint != null) returnPoint = WithGear(returnPoint);
        if (mineOrigin != null) mineOrigin = WithGear(mineOrigin);
        Persist(WithGear(disk ?? checkpoint));
    }

    private void ToggleSound()
    {
        audio.Muted = !audio.Muted;
        string setting = ProjectSettings.GlobalizePath("user://muted");
        try
        {
            if (audio.Muted) System.IO.File.WriteAllText(setting, "");
            else System.IO.File.Delete(setting);
        }
        catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save audio setting: {error.Message}");
        }
        Pause();
    }

    private void Resume()
    {
        advanceBubble = null;
        PanCamera(new Vector2(43, -41), 0.31);
        screen = Screen.Play;
        ui.ShowHud();
        if (unlockPending && !inLobby)
        {
            unlockPending = false;
            SaveBeacon();
            AbilityUnlock ability = Training.UnlockFor(stage);
            unlockSeconds = 7;
            ui.ShowUnlock(Accent, StageNumber, ability);
            audio.Play(4);
        }
        else if (unlockSeconds > 0)
        {
            ui.ShowUnlock(Accent, StageNumber, Training.UnlockFor(stage));
            ui.SetUnlockTime(unlockSeconds);
        }
    }

    private void PanCamera(Vector2 offset, double seconds)
    {
        cinematic?.Kill();
        Camera2D camera = player.GetNode<Camera2D>("Camera2D");
        cinematic = camera.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        cinematic.TweenProperty(camera, "offset", offset, seconds);
    }

    public void Fall(string reason)
    {
        if (!Playing) return;
        screen = Screen.Defeated;
        if (activeMine != null)
        {
            checkpoint = mineOrigin;
            activeMine = null;
            mineOrigin = null;
        }
        if (difficulty == Difficulty.Insane)
        {
            string farthest = BossArenas.Number(farthestStep / 6, farthestStep % 6);
            string best = BossArenas.Number(insaneBest / 6, insaneBest % 6);
            farthestStep = 0;
            checkpoint = RunSave.Start(0, 0, Difficulty.Insane);
            expedition = Expedition.None;
            pastRoute = null;
            returnPoint = null;
            WardSelected = false;
            Persist(checkpoint);
            ui.Modal(Accent, "INSANE RUN ENDED", "The Wanderer fell",
                reason + $"\nThis run: {farthest}   •   Personal best: {best}\nYour next run starts at 1-1 with starter gear.",
                false, new("Restart at 1-1", Respawn), new("Title screen", ShowTitle));
            return;
        }
        ui.Modal(Accent, "THE LIGHT FADES", "The Wanderer fell", reason + "\n\n" +
            (atCheckpoint ? "Return to the last lit beacon." : "Return to the entrance of this chapter."),
            false, new("Try again", Respawn), new("Title screen", ShowTitle));
    }

    private void Respawn() => LoadLevel(checkpoint, false);

    private bool RecoverAtBeacon => activeMine == null && Side == null && atCheckpoint && Level.Checkpoint != Vector2.Zero;
    private Vector2 RecoveryPoint => activeMine != null ? new Vector2(83, 333) :
        inTutorial ? Training.Spawn : inLobby ? new Vector2(170, 334) :
        RecoverAtBeacon ? Level.Checkpoint - new Vector2(0, 26) : new Vector2(83, 333);

    private void FallIntoPit()
    {
        if (difficulty != Difficulty.Insane || !player.RecoverFromPit(RecoveryPoint))
        {
            Fall("You lost your footing above the abyss.");
            return;
        }
        HitFeedback();
        Message(RecoverAtBeacon ? "Back at the beacon  •  Lost one heart" : "Back at the entrance  •  Lost one heart");
        world.QueueRedraw();
    }

    private void FinishLevel()
    {
        bool finale = section == Campaign.Chapters[stage].Length - 1;
        bool last = finale && stage == Campaign.Chapters.Length - 1;
        var next = last ? CurrentProgress(true) : WithGear(
            finale ? RunSave.Start(stage + 1, 0, difficulty) : RunSave.Start(stage, section + 1, difficulty));
        if (finale) next = next with { RestStop = stage + 1 };
        Persist(next);
        screen = Screen.Memory;
        PanCamera(new Vector2(64, -77), 2.3);
        audio.Play(4);
        string heading = $"STAGE {StageNumber} COMPLETE";
        string destination = finale ? ChapterRest.Stops[stage].Level.Name : next.StageNumber;
        string copy = $"The path to {destination} is open.";
        ui.Modal(Accent, heading, Level.Name, copy, false, new MenuAction($"Continue to {destination}", () => LoadLevel(next, true)));
    }

    private void Ending()
    {
        screen = Screen.Ending;
        backdrop.Stage = 4;
        audio.PlayMusic(4);
        ui.Modal(new Color("ffa389"), "ELARION  /  CAMPAIGN COMPLETE", "Dawn below",
            "The shards rise from your hands and settle into the broken pillar. Below the throne, the abyss falls quiet.\n\nIn the first steady light Elarion has seen in years, you leave the crown on the stone and open the gates.",
            false, new MenuAction("Explore cleared routes", ExploreAfterEnding), new("Title screen", ShowTitle));
    }

    private void ExploreAfterEnding()
    {
        if (disk is not { Completed: true }) return;
        var refuge = disk with { Section = BossArenas.BossStage, RestStop = Campaign.Chapters.Length };
        LoadLevel(refuge, false);
        checkpoint = refuge;
        ShowMap();
    }

    public override void _Process(double delta)
    {
        if (world == null || screen is not (Screen.Opening or Screen.Dialogue or Screen.Flashback or Screen.Memory or Screen.Ending)) return;
        world.Time += (float)delta;
        world.QueueRedraw();
    }

    private void Persist(RunSave progress)
    {
        disk = progress;
        saveFailed = !SaveStore.Write(progress);
    }

    private void SaveBeacon()
    {
        checkpoint = CurrentProgress(false);
        Persist(checkpoint);
    }

    private RunSave CurrentProgress(bool completed) =>
        SaveLoadout(new(2, stage, atCheckpoint, shards, bossDefeated, completed, section, difficulty,
            inLobby && restStop == 0, memoryPending, inTutorial, unlockPending, loot, player.Sword, player.Charm, bossChests, potions,
            relayLit, supplyCaches, restStop, forgeShards, swordRanks, secrets, lampReturned, mapMarks));

    public override void _PhysicsProcess(double delta)
    {
        if (!Playing || world == null) return;
        float dt = (float)delta;
        TickLoadout(dt);
        world.Time += dt;
        messageTimer -= dt;
        AgeSparks(dt);
        if (unlockSeconds > 0)
        {
            unlockSeconds = Mathf.Max(0, unlockSeconds - dt);
            ui.SetUnlockTime(unlockSeconds);
        }
        if (TryEnterMine()) return;
        if (player.Position.Y > 518)
        {
            FallIntoPit();
            return;
        }
        if (player.Position.X < 13 || player.Position.X > Level.Ground.Max(rect => rect.End.X) - 14)
            player.Position = new Vector2(Mathf.Clamp(player.Position.X, 13, Level.Ground.Max(rect => rect.End.X) - 14), player.Position.Y);

        if (inLobby)
        {
            TickBolts(dt);
            TickLobby();
            return;
        }
        if (inTutorial)
        {
            TickTutorial();
            return;
        }

        if (Input.IsActionJustPressed("quick_heal")) Message(DrinkPotion());

        TickTerrain(dt);
        foreach (Enemy enemy in world.Enemies)
        {
            if (enemy.Alive) enemy.Tick(dt, player, FireEnemyBolt, ShieldCoverPosition(enemy));
            if (!Playing) return;
        }
        TickBolts(dt);
        if (!Playing) return;
        CollectMonsterDrops(dt);

        if (activeMine != null)
        {
            TickMine();
            return;
        }

        if (Side != null && !inLobby)
        {
            TickExpedition();
            return;
        }

        CollectShards();
        if (!atCheckpoint && player.Position.DistanceTo(Level.Checkpoint - new Vector2(0, 24)) < 31)
        {
            atCheckpoint = true;
            player.Refill();
            SaveBeacon();
            audio.Play(4);
            Effect(Level.Checkpoint - new Vector2(0, 32), Accent, 46);
            Message("Beacon lit  •  Health restored");
        }

        Vector2 toGate = player.Position - (Level.Exit - new Vector2(0, 24));
        bool nearGate = toGate.LengthSquared() < 2500;
        if (!portalSeen && Level.Feature != null && toGate.LengthSquared() < 235 * 235)
        {
            portalSeen = true;
            Message("Portal discovered");
            audio.Play(1);
        }
        if (nearGate && Input.IsActionJustPressed("interact"))
        {
            if (GateReady) FinishLevel();
            else Message(PortalHint());
        }
        else if (RewardAvailable && !RewardClaimed && NearBossChest() && Input.IsActionJustPressed("interact"))
        {
            bossChests |= ChestFlag;
            int reward = section == BossArenas.BossStage ? 2 : 1;
            potions = Mathf.Min(BossArenas.MaxPotions, potions + reward);
            if (stage == 0 && section == BossArenas.MiniStage)
                armors |= Loadout.Armors[(int)Armor.TrailCoat].Flag;
            int forgeReward = section == BossArenas.BossStage ? 6 : 4;
            forgeShards = Mathf.Min(Smithing.MaxShards, forgeShards + forgeReward);
            SaveBeacon();
            audio.Play(4);
            Effect(ChestFeet - new Vector2(0, 20), Accent, 42);
            Message($"Boss reward  •  +{forgeReward} forge shards and {reward} healing" +
                (section == BossArenas.BossStage ? "  •  +1 fletching shard" : ""));
        }
        else if (Input.IsActionJustPressed("interact") && Level.Feature != null)
            ExploreRoute();
        UpdateWorld(nearGate);
    }

    private string PortalHint()
    {
        if (RewardAvailable && !RewardClaimed) return "Open the boss reward chest to unlock the portal";
        if (!RouteReady)
            return Level.Feature?.Lock switch
            {
                PortalLock.Relay => "Find and activate the relay",
                PortalLock.Pulse => "Hit the blue shrine relay with Crystal Pulse",
                _ => "Recover all three shards to open the portal"
            };
        return "Defeat the guardian to open the portal";
    }

    private bool NearFeature(Vector2 feet) => player.Position.DistanceTo(feet - new Vector2(0, 23)) < 48;

    private void ExploreRoute()
    {
        RouteFeature path = Level.Feature;
        if (EliteCacheNearby)
        {
            OpenEliteCache();
            return;
        }
        if (path.Secret is RouteSecret secret && !SecretFound && NearFeature(secret.Feet))
        {
            FindSecret(secret);
            return;
        }
        if (pastRoute == null && (path.Lock is PortalLock.Relay or PortalLock.Pulse) && NearFeature(path.Relay))
        {
            if (!relayLit && path.Lock == PortalLock.Relay) LightRelay();
            else if (!relayLit) Message($"{KeyFor("ability")}  •  Cast Pulse at the relay");
            else if (path.LinkedShaft != Vector2.Zero)
            {
                player.Position = path.LinkedShaft - new Vector2(0, 26);
                player.Velocity = Vector2.Zero;
                player.GetNode<Camera2D>("Camera2D").ResetSmoothing();
                Message("Shortcut opened beneath the portal");
            }
            return;
        }
        if (!CacheOpened && NearFeature(path.Cache))
        {
            supplyCaches |= CacheFlag;
            potions = Mathf.Min(BossArenas.MaxPotions, potions + 1);
            SaveGear();
            audio.Play(4);
            Effect(path.Cache - new Vector2(0, 15), Accent, 33);
            Message("Supply cache opened  •  Healing Potion acquired");
        }
        else if (NearFeature(path.Lore))
        {
            screen = Screen.Dialogue;
            ui.Modal(Accent, "ELARION  /  FIELD NOTES", "Weathered marker", path.LoreText, false,
                new MenuAction("Continue exploring", Resume));
        }
    }

    private void FindSecret(RouteSecret secret)
    {
        secrets |= secret.Flag;
        if (secret.Chapter == 3) loot |= GearInfo.Swords[(int)Sword.Deepglass].Flag;
        else forgeShards = Mathf.Min(Smithing.MaxShards, forgeShards + 2);
        SaveGear();
        audio.Play(4);
        Effect(secret.Feet - new Vector2(0, 16), new Color("e5c8ff"), 35);
        screen = Screen.Dialogue;
        ui.Modal(Accent, "SECRET FOUND", secret.Name, secret.Note, false, new MenuAction("Continue exploring", Resume));
    }

    private void LightRelay()
    {
        if (relayLit) return;
        relayLit = true;
        SaveBeacon();
        audio.Play(4);
        Effect(Level.Feature.Relay - new Vector2(0, 22), Accent, 44);
        Message(Level.Feature.LinkedShaft == Vector2.Zero ? "Relay lit  •  Portal unlocked" :
            $"Relay lit  •  {KeyFor("interact")} uses the return shaft");
    }

    private void TickTerrain(float dt)
    {
        if (routePlatform == null) return;
        RouteFeature route = Level.Feature;
        if (route.Terrain == TerrainFeature.Lift)
        {
            routePlatform.Position = route.Platform.GetCenter() + new Vector2(0, -52 * (0.5f - 0.5f * Mathf.Cos(world.Time * 1.55f)));
            return;
        }
        float top = route.Platform.Position.Y;
        if (crumbleTimer <= 0 && player.IsOnFloor() && Mathf.Abs(player.Position.Y + 24 - top) < 4 &&
            Mathf.Abs(player.Position.X - route.Platform.GetCenter().X) < route.Platform.Size.X * 0.5f + 9)
            crumbleTimer = 0.48f;
        if (crumbleTimer <= 0) return;
        crumbleTimer -= dt;
        if (crumbleTimer <= 0)
        {
            routeShape.Disabled = !routeShape.Disabled;
            if (routeShape.Disabled) crumbleTimer = 2.4f;
        }
    }

    private bool NearBossChest() => player.Position.DistanceTo(ChestFeet - new Vector2(0, 20)) < 49;

    private void AgeSparks(float dt)
    {
        for (int i = world.HitLabels.Count - 1; i >= 0; i--)
        {
            world.HitLabels[i].Age += dt;
            if (world.HitLabels[i].Age >= 0.6f) world.HitLabels.RemoveAt(i);
        }
        for (int i = world.Sparks.Count - 1; i >= 0; i--)
        {
            Spark spark = world.Sparks[i];
            float age = spark.Age + dt;
            if (age >= spark.Life) world.Sparks.RemoveAt(i);
            else world.Sparks[i] = spark with { Age = age };
        }
    }

    private void UpdateWorld(bool nearGate = false)
    {
        world.Shards = shards;
        world.Checkpoint = atCheckpoint;
        world.GateReady = GateReady;
        world.BossChest = RewardAvailable ? ChestFeet : null;
        world.BossChestOpen = RewardClaimed;
        world.RelayLit = relayLit;
        world.CacheOpened = CacheOpened;
        world.EliteCacheOpen = EliteCacheClaimed;
        world.SecretFound = SecretFound;
        world.LampReturned = lampReturned;
        world.DummyVulnerable = dummyVulnerable;
        world.EchoActive = echoActive > 0;
        world.FeaturePlatform = routePlatform == null || routeShape.Disabled ? null :
            new Rect2(routePlatform.Position - Level.Feature.Platform.Size / 2, Level.Feature.Platform.Size);
        world.Loot = loot;
        world.QueueRedraw();
        backdrop.Travel = player.Position.X;
        Enemy boss = world.Enemies.Find(enemy => enemy.Boss && enemy.Alive &&
            Mathf.Abs(enemy.Spawn.X - player.Position.X) < 360);
        string interact = KeyFor("interact");
        string objective = RewardAvailable && !RewardClaimed && NearBossChest() ? $"{interact}  •  Open boss reward chest" :
            nearGate && GateReady ? $"{interact}  •  Enter the portal" :
            Level.Feature != null ? RouteObjective(interact) :
            ShardCount < Level.Shards.Length ? "Recover the three memory shards" :
            RewardAvailable && !RewardClaimed ? "Claim the boss reward" :
            GateReady ? "Reach the seal" : section == BossArenas.MiniStage ? "Defeat the miniboss" : "Defeat the guardian";
        if (Side != null && !inLobby)
        {
            Treasure nearby = NearbyTreasure();
            objective = nearGate ? $"{interact}  •  Return to campaign" :
                pastRoute != null ? RouteObjective(interact) : nearby != null ? $"{interact}  •  Open treasure chest" :
                    "Find the chests along the route";
        }
        else if (inTutorial)
        {
            world.PracticeSteps = practiceSteps;
            objective = $"{Training.Completed(practiceSteps)}/4   •   {Training.Objective(practiceSteps)}";
        }
        else if (inLobby)
        {
            Villager nearby = NearbyVillager();
            objective = nearGate ? Refuge != null ? $"{interact}  •  {(restStop == 5 ? "Restore the seal" : $"Continue to {StageNumber}")}" :
                expedition == Expedition.LanternRest ? $"{interact}  •  Return to campaign" :
                $"{interact}  •  Take the road to Watch Yard" :
                nearby != null ? $"{interact}  •  Talk to {nearby.Name}" :
                NearFeature(new Vector2(DummyPosition, 360)) ? $"{interact}  •  {(player.WardSelected ? "Practice parry" : "Change dummy mode")}" :
                "Talk to the villagers or take the road east";
        }
        string number = Side?.Level.Region ?? (inTutorial ? "TUTORIAL" : inLobby ? "OUTPOST" : StageNumber);
        int requiredShards = Level.Feature == null || Level.Feature.Lock == PortalLock.Shards ? Level.Shards.Length : 0;
        ui.UpdateHud(stage, number, Level.Name, Accent, player, ShardCount, requiredShards, objective, Status, boss, inLobby, inTutorial, Side != null, potions);
    }

    private void CollectMonsterDrops(float dt)
    {
        for (int i = world.Drops.Count - 1; i >= 0; i--)
        {
            MonsterDrop drop = world.Drops[i];
            drop.Life -= dt;
            Vector2 before = drop.Position;
            Vector2 after = before + new Vector2(0, 125 * dt);
            float impact = 1;
            bool landed = ProjectileImpact.WallBefore(before, after, Level.Ground, ref impact);
            if (world.FeaturePlatform is Rect2 platform)
                landed |= ProjectileImpact.WallBefore(before, after, platform, ref impact);
            drop.Position = landed ? before.Lerp(after, impact) - new Vector2(0, 0.05f) : after;
            if (drop.Life <= 0 || drop.Position.Y > 510)
            {
                world.Drops.RemoveAt(i);
                continue;
            }
            if (player.HurtCenter.DistanceTo(drop.Position) >= 36) continue;
            if (drop.Potion)
            {
                if (potions >= BossArenas.MaxPotions) continue;
                potions++;
                SaveGear();
                Message($"Healing potion collected  •  {KeyFor("quick_heal")} to drink");
            }
            else
            {
                if (!player.Heal(1)) continue;
                Message("Vital spark collected  •  +1 heart");
            }
            world.Drops.RemoveAt(i);
            audio.Play(1);
            Effect(drop.Position, new Color("ffa2a0"), 22);
        }
    }

    private string RouteObjective(string interact)
    {
        RouteFeature route = Level.Feature;
        if (EliteCacheNearby)
            return EliteGuardAlive ? $"Optional  •  Defeat the {EliteBranch.Spawn.Title}" : $"{interact}  •  Open elite cache";
        if (!EliteCacheClaimed && route.Elite is EliteSite elite && NearFeature(elite.Marker))
            return $"Optional climb  •  {elite.Spawn.Title} and a reward cache";
        if (route.Secret is RouteSecret secret && !SecretFound && NearFeature(secret.Feet))
            return $"{interact}  •  Investigate the hidden cache";
        if (pastRoute == null && (route.Lock is PortalLock.Relay or PortalLock.Pulse) && NearFeature(route.Relay))
            return !relayLit ? route.Lock == PortalLock.Pulse ? $"{KeyFor("ability")}  •  Shoot the relay" :
                $"{interact}  •  Activate the relay" : route.LinkedShaft != Vector2.Zero ? $"{interact}  •  Take the return shaft" : "Relay lit";
        if (!CacheOpened && NearFeature(route.Cache)) return $"{interact}  •  Open supply cache";
        if (NearFeature(route.Lore)) return $"{interact}  •  Read the marker";
        return pastRoute != null ? "Explore or return via the portal" :
            !portalSeen ? "Find the crystal portal" : GateReady ? "Reach the portal" : PortalHint();
    }

    private Treasure NearbyTreasure() => Array.Find(Side.Treasures,
        treasure => !GearInfo.Owns(loot, treasure.Item) &&
            player.Position.DistanceTo(treasure.Feet - new Vector2(0, 17)) < 43);

    private void TickExpedition()
    {
        bool nearGate = player.Position.DistanceTo(Level.Exit - new Vector2(0, 24)) < 50;
        if (Input.IsActionJustPressed("interact"))
        {
            if (nearGate)
            {
                screen = Screen.Opening;
                Callable.From(ReturnFromExpedition).CallDeferred();
                return;
            }
            if (pastRoute != null)
            {
                ExploreRoute();
                UpdateWorld(nearGate);
                return;
            }
            Treasure treasure = NearbyTreasure();
            if (treasure != null)
            {
                loot |= treasure.Item.Flag;
                SaveGear();
                audio.Play(4);
                Effect(treasure.Feet - new Vector2(0, 18), Accent, 43);
                Message($"{treasure.Item.Name} acquired  •  {KeyFor("inventory")} opens inventory");
            }
        }
        UpdateWorld(nearGate);
    }

    private Villager NearbyVillager() => Array.Find(LobbyPeople,
        villager => player.Position.DistanceTo(new Vector2(villager.X, 336)) < 47);

    private void TickLobby()
    {
        bool nearGate = player.Position.DistanceTo(Level.Exit - new Vector2(0, 24)) < 55;
        if (Input.IsActionJustPressed("interact"))
        {
            if (nearGate)
            {
                screen = Screen.Opening;
                Callable.From(expedition == Expedition.LanternRest ? ReturnFromExpedition : LeaveLobby).CallDeferred();
                return;
            }
            Villager villager = NearbyVillager();
            if (villager != null) Talk(villager, false);
            else if (NearFeature(new Vector2(DummyPosition, 360))) PracticeParry();
        }
        UpdateWorld(nearGate);
    }

    private void LeaveLobby()
    {
        if (Refuge != null)
        {
            RunSave nextStop = WithGear(checkpoint) with { RestStop = 0 };
            Persist(nextStop);
            if (nextStop.Completed) Ending();
            else LoadLevel(nextStop, true);
            return;
        }
        var next = WithGear(RunSave.Start(0, 0, difficulty) with { InTutorial = true });
        Persist(next);
        LoadLevel(next, true);
    }

    private void TickTutorial()
    {
        if (player.Position.X > 195 && Mathf.Abs(player.Velocity.X) > 30)
            CompleteDrill(Practice.Move, "Movement practiced");
        if (player.IsOnFloor() && player.Position.X >= Training.FirstLanding + 12)
            CompleteDrill(Practice.Jump, "Gap cleared");
        if (player.IsOnFloor() && player.Crouching &&
            Training.CrawlBeam.HasPoint(new Vector2(player.Position.X, Training.CrawlBeam.GetCenter().Y)))
            CompleteDrill(Practice.Crouch, "Crouch practiced");

        bool nearGate = player.Position.DistanceTo(Level.Exit - new Vector2(0, 24)) < 55;
        if (nearGate && Input.IsActionJustPressed("interact"))
        {
            if (GateReady)
            {
                screen = Screen.Opening;
                Callable.From(FinishTutorial).CallDeferred();
                return;
            }
            Message("Finish the four drills to open the gate");
        }
        UpdateWorld(nearGate);
    }

    private void CompleteDrill(Practice step, string text)
    {
        if ((practiceSteps & step) != 0) return;
        practiceSteps |= step;
        audio.Play(1);
        Message(text);
    }

    private void FinishTutorial()
    {
        if (replayingTutorial)
        {
            ShowTitle();
            return;
        }
        var next = WithGear(RunSave.Start(0, 0, difficulty));
        Persist(next);
        LoadLevel(next, true);
    }

    private void Talk(Villager villager, bool reply)
    {
        if (villager.Name == ChapterRest.Smith.Name)
        {
            TalkBubble(villager, villager.Greeting, new MenuAction("Use forge", () => ShowForge(villager.Greeting)),
                new("Leave", Resume));
            return;
        }
        if (villager.Name == "Sela" || villager.Name == "Vessa")
        {
            ShowQuest(villager);
            return;
        }
        if (Refuge != null && restStop == 5 && lampReturned)
        {
            screen = Screen.Dialogue;
            TalkBubble(villager, "Sela sent the rider's lamp ahead. We hung it at the gate so everyone knows the road is open.",
                new MenuAction("Leave", Resume));
            return;
        }
        if (Refuge != null)
        {
            screen = Screen.Dialogue;
            TalkBubble(villager, villager.Greeting,
                new MenuAction("Leave", Resume));
            return;
        }
        screen = Screen.Dialogue;
        int memories = Mathf.Max(stage, System.Numerics.BitOperations.PopCount((uint)bossChests) / 2);
        if (reply)
            TalkBubble(villager, memories == 0 ? villager.Reply :
                Exploration.VillagerMemory(villager.Name, memories), new MenuAction("Leave", Resume));
        else
            TalkBubble(villager, villager.Greeting,
                new MenuAction(memories == 0 ? villager.Question : "What has changed since I left?", () => Talk(villager, true)),
                new MenuAction("Leave", Resume));
    }

    private void TalkBubble(Villager villager, string text, params MenuAction[] actions)
    {
        screen = Screen.Dialogue;
        MenuAction[] wrapped = actions.Select(action => new MenuAction(action.Text, () =>
        {
            advanceBubble = null;
            action.Invoke();
        })).ToArray();
        advanceBubble = wrapped.FirstOrDefault()?.Invoke;
        ui.Speech(new Color(villager.Color), villager.Name, text,
            () => world.GetGlobalTransformWithCanvas() * new Vector2(villager.X, 296), wrapped);
    }

    private void ShowQuest(Villager villager)
    {
        screen = Screen.Dialogue;
        var actions = new List<MenuAction>();
        string text = villager.Name == "Sela" && !lampReturned ?
            "The rider's lamp was lost in Lantern Thicket (2-2). Look above the route near the old ledges." : villager.Greeting;
        if (villager.Name == "Sela" && !lampReturned && (secrets & Discoveries.RiderLamp) != 0)
            actions.Add(new("Return the rider's lamp", () =>
            {
                lampReturned = true;
                forgeShards = Mathf.Min(Smithing.MaxShards, forgeShards + 4);
                SaveGear();
                audio.Play(4);
                ShowQuest(villager);
            }));
        if (lampReturned && villager.Name == "Sela") text = "The lamp burns at the archive again. The rider carried the warning to the outposts.";
        if (stage >= 4 && !GearInfo.Owns(loot, GearInfo.Swords[(int)Sword.Crownshard]))
        {
            text += "\n\nTo claim Crownshard, return the rider's lamp and find the miner's journal in 4-1.";
            if (lampReturned && (secrets & (1 << 3)) != 0)
                actions.Add(new("Claim Crownshard", () =>
                {
                    loot |= GearInfo.Swords[(int)Sword.Crownshard].Flag;
                    SaveGear();
                    audio.Play(4);
                    TalkBubble(villager, "Crownshard is yours. It will be waiting at the Lantern Rest weapon stash.",
                        new MenuAction("Leave", Resume));
                }));
        }
        actions.Add(new("Leave", Resume));
        TalkBubble(villager, text, actions.ToArray());
    }

    private void ShowForge(string message)
    {
        advanceBubble = null;
        screen = Screen.Dialogue;
        var actions = new List<MenuAction>();
        if (VillageLoadout)
            actions.Add(new("Bows", () => ShowBowForge()));
        else if (BowEquipped && ActiveWeaponRank < Smithing.MaxRank)
            actions.Add(BowUpgradeAction(bow, ActiveWeaponRank, ShowForge));
        for (int i = 0; i < GearInfo.Swords.Length; i++)
        {
            Sword sword = (Sword)i;
            Equipment item = GearInfo.Swords[i];
            if (!VillageLoadout && (BowEquipped || sword != player.Sword)) continue;
            if (!GearInfo.Owns(loot, item))
            {
                if (sword >= Sword.Deepglass) continue;
                int price = sword == Sword.Thornblade ? 8 : 14;
                actions.Add(new($"Craft {item.Name}  •  {price} shards", () => CraftSword(sword, price)));
                continue;
            }
            int rank = Smithing.Rank(swordRanks, sword);
            if (rank < Smithing.MaxRank)
                actions.Add(new($"{item.Name}  +{rank + 1}  •  {Smithing.Cost(rank)} shards", () => Forge(sword)));
        }
        actions.Add(new("Leave forge", Resume));
        ui.Modal(Accent, $"RIVEN'S FORGE  /  {forgeShards} SHARDS", "Craft and upgrade",
            message + "\nEach rank adds 1 damage, up to +3.", false, actions.ToArray());
    }

    private void CraftSword(Sword sword, int price)
    {
        Equipment item = GearInfo.Swords[(int)sword];
        if (GearInfo.Owns(loot, item)) return;
        if (forgeShards < price)
        {
            ShowForge($"You need {price - forgeShards} more forge shards.");
            return;
        }
        forgeShards -= price;
        loot |= item.Flag;
        SaveGear();
        audio.Play(4);
        ShowForge($"{item.Name} crafted. Equip it from your inventory.");
    }

    private void Forge(Sword sword)
    {
        int rank = Smithing.Rank(swordRanks, sword);
        int cost = Smithing.Cost(rank);
        if (rank >= Smithing.MaxRank || !GearInfo.Owns(loot, GearInfo.Swords[(int)sword])) return;
        if (forgeShards < cost)
        {
            ShowForge($"You need {cost - forgeShards} more forge shards.");
            return;
        }
        forgeShards -= cost;
        swordRanks = Smithing.Advance(swordRanks, sword);
        SaveGear();
        audio.Play(4);
        ShowForge($"{GearInfo.Swords[(int)sword].Name} strengthened to +{rank + 1}.");
    }

    private void CollectShards()
    {
        for (int i = 0; i < Level.Shards.Length; i++)
        {
            int mask = 1 << i;
            if ((shards & mask) != 0) continue;
            var shard = Level.Shards[i];
            Vector2 point = new(shard.X, shard.Y);
            if (player.Position.DistanceTo(point) >= 34) continue;
            shards |= mask;
            audio.Play(1);
            Effect(point, Accent, 38);
            Message($"Memory shard recovered  •  {ShardCount} / {Level.Shards.Length}");
            if (atCheckpoint) SaveBeacon();
        }
    }

    private void Message(string text)
    {
        message = text;
        messageTimer = 3.2f;
    }

    private void FireEnemyBolt(Enemy source, Vector2 point, Vector2 velocity, int damage) =>
        world.Bolts.Add(new Bolt(point, velocity, damage, false) { Source = source.Name + "'s projectile" });

    private void TickBolts(float dt)
    {
        for (int i = world.Bolts.Count - 1; i >= 0; i--)
        {
            Bolt bolt = world.Bolts[i];
            bolt.Life -= dt;
            if (bolt.Life <= 0)
            {
                world.Bolts.RemoveAt(i);
                continue;
            }

            Vector2 from = bolt.Position;
            Vector2 to = from + bolt.Velocity * dt;
            float impact = 1;
            bool wall = ProjectileImpact.WallBefore(from, to, Level.Ground, ref impact);
            if (world.FeaturePlatform is Rect2 platform)
                wall |= ProjectileImpact.WallBefore(from, to, platform, ref impact);
            Enemy target = null;
            if (bolt.Friendly)
            {
                foreach (Enemy enemy in world.Enemies)
                {
                    if (!enemy.Targetable || !ProjectileImpact.CircleBefore(from, to, enemy.Center, enemy.Radius + 4, out float entry) ||
                        entry > impact || (entry == impact && (wall || target != null)))
                        continue;
                    impact = entry;
                    target = enemy;
                }
            }
            if (bolt.Friendly && !bolt.Arrow && pastRoute == null && !relayLit && Level.Feature is { Lock: PortalLock.Pulse } route &&
                ProjectileImpact.CircleBefore(from, to, route.Relay - new Vector2(0, 25), 15, out float relayEntry) &&
                (relayEntry < impact || (relayEntry == impact && !wall && target == null)))
            {
                world.Bolts.RemoveAt(i);
                LightRelay();
                continue;
            }

            bool hitPlayer = !bolt.Friendly && ProjectileImpact.CircleBefore(from, to, player.HurtCenter,
                player.Crouching ? 13 : 19, out float playerEntry) && (wall ? playerEntry < impact : playerEntry <= impact);
            if (hitPlayer)
            {
                if ((bolt.Damage > 0 || player.WardActive) && player.TakeHit(bolt.Damage, from.X, bolt.Source) && Playing)
                {
                    bolt.Friendly = true;
                    bolt.Life = 0.9f;
                    bolt.Damage = 3;
                    bolt.Velocity = -bolt.Velocity.Normalized() * 455;
                    bolt.Position = from;
                }
                else world.Bolts.RemoveAt(i);
                if (!Playing) return;
                continue;
            }

            if (target != null || wall)
            {
                world.Bolts.RemoveAt(i);
                Effect(from.Lerp(to, impact), bolt.Friendly ? Accent : new Color("ff9a73"), 18);
                if (target != null) Damage(target, bolt.Damage, !bolt.Arrow, bolt.Arrow, from.X);
                if (!Playing) return;
            }
            else bolt.Position = to;
        }
    }

    private void Damage(Enemy enemy, int damage, bool breakWard, bool arrow = false, float? sourceX = null)
    {
        int before = enemy.Health;
        if (arrow && !enemy.Boss && enemy.Elite == EliteKind.None)
            damage = Mathf.Min(damage, Mathf.Max(1, enemy.MaxHealth - 1));
        bool hit = enemy.Hit(damage, breakWard, arrow, sourceX);
        Effect(enemy.Center, hit ? Accent.Lightened(0.28f) : new Color("8293ae"), hit ? 27 : 19);
        if (!hit)
        {
            world.HitLabels.Add(new HitLabel(enemy.Center, "BLOCKED", new Color("82c9ff")));
            audio.Play(6);
            Message(arrow && enemy.ArrowGuard || enemy.CaptainGuard ?
                "Guard caught the hit  •  Flank or wait for an opening" :
                "Ward blocking strikes  •  Use Crystal Pulse or wait for recovery");
            return;
        }
        world.HitLabels.Add(new HitLabel(enemy.Center, (before - enemy.Health).ToString(), new Color("fff2c7")));
        if (!breakWard)
        {
            player.FreezeOnHit();
            audio.Play(5);
        }
        if (!enemy.Alive && !enemy.Boss)
        {
            bool potion = smallKills++ % 3 == 0;
            world.Drops.Add(new MonsterDrop(enemy.Center, potion));
            if (potion && forgeShards < Smithing.MaxShards)
            {
                forgeShards++;
                SaveGear();
                Message("+1 forge shard");
            }
        }
        if (enemy.Boss && !enemy.Alive)
        {
            bossDefeated = true;
            memoryPending = true;
            player.Refill();
            SaveBeacon();
            foreach (Bolt bolt in world.Bolts)
                if (!bolt.Friendly) bolt.Life = 0;
            audio.Play(4);
            Effect(enemy.Center, Accent, 87);
            Message($"{enemy.Name} defeated  •  A reward chest appeared near the exit");
            ShowFlashback(0);
        }
    }

    private void ShowFlashback(int beat)
    {
        screen = Screen.Flashback;
        if (beat == 0) PanCamera(new Vector2(67, -72), 1.8);
        bool arena = section == BossArenas.BossStage;
        ui.Flashback(Accent, stage, beat, arena ? Level.Name : Story.MemoryTitles[stage],
            beat == 0 ? (arena ? "The guardian falls. The light around you fades as another memory returns." :
                Story.MemoryFirst[stage]) : Level.Memory,
            beat == 0 ? new MenuAction("Continue memory", () => ShowFlashback(1)) :
                new MenuAction("Return to the present", FinishFlashback));
    }

    private void FinishFlashback()
    {
        memoryPending = false;
        SaveBeacon();
        Resume();
    }

    public void Strike(Vector2 point, int direction, int damage)
    {
        audio.Play(0);
        Color trail = BladeDesign.ColorFor(player.Sword);
        bool followUp = damage - BladeDesign.BaseBonus(player.Sword) == 2;
        world.Sparks.Add(new Spark(point, trail, 0, 0.19f, followUp ? 55 : 43, direction, true));
        Vector2 dummy = new(Training.DummyX, Training.GroundY - 31);
        Vector2 toDummy = dummy - point;
        if (inTutorial && toDummy.X * direction >= -7 && Mathf.Abs(toDummy.X) < 56 && Mathf.Abs(toDummy.Y) < 34)
        {
            CompleteDrill(Practice.Strike, "Practice strike landed");
            Effect(dummy, Accent, 26);
        }
        int rank = Smithing.Rank(swordRanks, player.Sword);
        float reach = BladeDesign.Reach(player.Sword);
        Vector2 forgeDummy = new(DummyPosition, 330);
        if (inLobby && Mathf.Abs((point - forgeDummy).Y) < 29 &&
            (forgeDummy.X - point.X) * direction >= -5 && Mathf.Abs(forgeDummy.X - point.X) < reach + 15)
        {
            int practiceDamage = BladeDesign.StrikeDamage(player.Sword, rank, damage, followUp,
                dummyVulnerable, dummyVulnerable, parryCharge);
            string kind = parryCharge ? "Parry boost" : followUp ? "Follow-up" : "Basic hit";
            parryCharge = false;
            world.HitLabels.Add(new HitLabel(forgeDummy, practiceDamage.ToString(), trail));
            Effect(forgeDummy, trail, 23);
            Message($"{kind}: {practiceDamage} damage  •  {(dummyVulnerable ? "Vulnerable target" : "Standard target")}");
        }
        foreach (Enemy enemy in world.Enemies)
        {
            Vector2 offset = enemy.Center - point;
            if (enemy.Targetable && offset.X * direction > -enemy.Radius * 0.45f &&
                Mathf.Abs(offset.X) < reach + enemy.Radius && Mathf.Abs(offset.Y) < 24 + enemy.Radius * 0.7f)
            {
                bool empowered = parryCharge && !enemy.Shielded;
                int result = BladeDesign.StrikeDamage(player.Sword, rank, damage, followUp,
                    enemy.Boss && enemy.Phase == EnemyPhase.Recover, enemy.Broken > 0, empowered);
                if (empowered) parryCharge = false;
                Damage(enemy, result, false, sourceX: point.X);
            }
        }
    }

    public void Cast(Vector2 point, int direction)
    {
        audio.Play(3);
        world.Bolts.Add(new Bolt(point + new Vector2(direction * 16, -2), new Vector2(direction * 460, 0), 2, true));
        Effect(point + new Vector2(direction * 18, 0), Accent, 21);
    }

    public void StepEffect(Vector2 point) { audio.Play(1); Effect(point + new Vector2(0, 15), Accent, 29); }
    public void DashEffect(Vector2 point) { audio.Play(3); Effect(point, Accent, 30); }
    public void HitFeedback() { audio.Play(2); Effect(player.Position, new Color("ff806d"), 27); }
    public void Parry(Vector2 point)
    {
        if (player.Sword == Sword.Crownshard) parryCharge = true;
        audio.Play(5);
        Effect(point, Accent.Lightened(0.45f), 52);
        Message("Crystal Ward  •  Counter");
        foreach (Enemy enemy in world.Enemies)
            if (enemy.Targetable && enemy.Center.DistanceTo(point) < enemy.Radius + 38)
                Damage(enemy, 3, true);
    }

    private float DummyPosition => Refuge == null ? 980 : Discoveries.DummyX;

    private void PracticeParry()
    {
        if (!player.WardSelected)
        {
            dummyVulnerable = !dummyVulnerable;
            Message(dummyVulnerable ? "Dummy: vulnerable target with broken ward" : "Dummy: standard target");
            return;
        }
        Message($"{KeyFor("ability")} with Ward selected parries the practice bolt");
        float direction = player.Position.X < DummyPosition ? -1 : 1;
        world.Bolts.Add(new Bolt(new Vector2(DummyPosition - 68 * direction, player.HurtCenter.Y),
            new Vector2(direction * 135, 0), 0, false));
    }

    private void Effect(Vector2 point, Color color, float size) =>
        world.Sparks.Add(new Spark(point, color, 0, 0.37f, size, 0, false));
}

