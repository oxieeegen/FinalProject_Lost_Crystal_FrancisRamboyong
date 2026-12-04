using Godot;

public partial class PlayerController : CharacterBody2D
{
    public DifficultyRules Rules { get; set; } = DifficultyRules.For(Difficulty.Normal);
    public Sword Sword { get; private set; }
    public Charm Charm { get; private set; }
    public Armor Armor { get; set; }
    public int MaxHealth => Rules.PlayerHealth + (Charm == Charm.AmberHeart ? 2 : 0);
    public int Health { get; private set; }
    public int Stage { get; set; }
    public bool DashReady => dashCooldown <= 0 && (!airDashUsed || IsOnFloor());
    public bool PulseReady => pulseCooldown <= 0;
    public bool WardReady => wardCooldown <= 0;
    public float DashWait => Mathf.Max(0, dashCooldown);
    public float PulseWait => Mathf.Max(0, pulseCooldown);
    public float WardWait => Mathf.Max(0, wardCooldown);
    public bool WardActive => ward > 0;
    public bool WardSelected => Stage >= 4 && Game?.WardSelected == true;
    public bool Crouching { get; private set; }
    public Vector2 HurtCenter => Position + body.Position;
    public int Facing { get; private set; } = 1;
    public Game Game { get; set; }

    private AnimatedSprite2D sprite;
    private CollisionShape2D body;
    private RectangleShape2D standingShape;
    private RectangleShape2D crouchingShape;
    private const float CrouchHeightLoss = 21;
    private bool strikeRequested, abilityRequested;
    private float coyote, jumpBuffer, dash, dashCooldown, pulseCooldown, ward, wardCooldown;
    private float invulnerable, hurt, attack, attackWindup, comboWindow, cast;
    private bool airJumpUsed, airDashUsed, heavy;
    private bool waking;
    private float hitStop;
    private bool descending;
    private float descentRecoil;

    public override void _Ready()
    {
        if (Game == null && !InputMap.HasAction("jump")) ControlBindings.Load();
        Refill();
        sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        body = GetNode<CollisionShape2D>("CollisionShape2D");
        standingShape = (RectangleShape2D)body.Shape;
        crouchingShape = new RectangleShape2D { Size = standingShape.Size - new Vector2(0, CrouchHeightLoss) };
        var frames = new SpriteFrames();
        AddAnimation(frames, "idle", "Idle/Idle", 8, true);
        AddAnimation(frames, "run", "Run/Run", 13, true);
        AddAnimation(frames, "rising", "Jump/Rising", 10, true);
        AddAnimation(frames, "falling", "Jump/Falling", 10, true);
        AddAnimation(frames, "step", "Jump/DoubleJump", 22);
        AddAnimation(frames, "strike", "Attack/Attack1", 29);
        AddAnimation(frames, "follow", "Attack/Attack2", 24);
        AddAnimation(frames, "dash", "Dash/Dash", 12);
        AddAnimation(frames, "cast", "Cast/Cast", 24);
        AddAnimation(frames, "ward", "Parry/Parry", 44);
        AddAnimation(frames, "hurt", "Hurt/Hurt", 14);
        AddAnimation(frames, "death", "Death/Death", 11);
        sprite.SpriteFrames = frames;
        sprite.Play("idle");
    }

    private static void AddAnimation(SpriteFrames frames, string name, string path, float fps, bool loops = false)
    {
        var sheet = GD.Load<Texture2D>($"res://assets/SpriteSheet/{path}.png");
        frames.AddAnimation(name);
        frames.SetAnimationSpeed(name, fps);
        frames.SetAnimationLoopMode(name, loops ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
        for (int x = 0; x < sheet.GetWidth(); x += 64)
            frames.AddFrame(name, new AtlasTexture { Atlas = sheet, Region = new Rect2(x, 0, 64, 64) });
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (Game?.Playing != true) return;
        if (input.IsActionPressed("strike")) strikeRequested = true;
        if (input.IsActionPressed("ability")) abilityRequested = true;
    }

    private void SetCrouch(bool crouch)
    {
        if (crouch == Crouching) return;
        if (!crouch && TestMove(GlobalTransform, new Vector2(0, -CrouchHeightLoss))) return;
        Crouching = crouch;
        body.Shape = crouch ? crouchingShape : standingShape;
        body.Position = new Vector2(0, crouch ? CrouchHeightLoss * 0.5f : 0);
        sprite.Scale = new Vector2(1, crouch ? 0.67f : 1);
        sprite.Offset = new Vector2(0, crouch ? 16 : 0);
    }

    public void Refill() => Health = MaxHealth;
    public void RestoreHealth(int hearts) => Health = Mathf.Clamp(hearts, 1, MaxHealth);
    public void FreezeOnHit() => hitStop = 0.038f;

    public bool Heal(int hearts)
    {
        if (Health <= 0 || Health >= MaxHealth) return false;
        Health = Mathf.Min(MaxHealth, Health + hearts);
        return true;
    }

    public void Equip(Sword sword, Charm charm)
    {
        Sword = sword;
        Charm = charm;
        if (Health > 0) Health = Mathf.Min(Health, MaxHealth);
    }

    public void LieDown()
    {
        sprite.Animation = "death";
        sprite.Frame = sprite.SpriteFrames.GetFrameCount("death") - 1;
        sprite.Pause();
    }

    public void WakeUp()
    {
        waking = true;
        sprite.PlayBackwards("death");
    }

    public bool RecoverFromPit(Vector2 landing)
    {
        if (--Health <= 0)
        {
            Health = 0;
            sprite.Modulate = Colors.White;
            sprite.Play("death");
            return false;
        }
        Position = landing;
        Velocity = Vector2.Zero;
        invulnerable = 1.25f;
        hurt = attack = attackWindup = cast = dash = ward = hitStop = 0;
        jumpBuffer = coyote = descentRecoil = comboWindow = 0;
        descending = strikeRequested = abilityRequested = airJumpUsed = airDashUsed = false;
        GetNode<Camera2D>("Camera2D").ResetSmoothing();
        return true;
    }

    public bool TakeHit(int damage, float sourceX, string source = "a crystal bolt")
    {
        if (Health == 0 || dash > 0 || invulnerable > 0) return false;
        if (WardActive)
        {
            ward = 0;
            if (Charm == Charm.OwlPendant) wardCooldown -= 0.55f;
            invulnerable = 0.36f;
            Game?.Parry(GlobalPosition);
            return true;
        }

        Health = Mathf.Max(0, Health - Mathf.Max(1, Rules.IncomingDamage(damage) - (Armor == Armor.GuardPlate ? 1 : 0)));
        hurt = 0.23f;
        invulnerable = 0.95f;
        attack = attackWindup = cast = 0;
        descending = false;
        Velocity = new Vector2(sourceX < Position.X ? 156 : -156, -130);
        Game?.HitFeedback();
        if (Health == 0)
        {
            sprite.Modulate = Colors.White;
            sprite.Play("death");
            Game?.Fall($"Final hit from {source}.");
        }
        return false;
    }

    public override void _PhysicsProcess(double delta)
    {
        bool strikePressed = strikeRequested;
        bool abilityPressed = abilityRequested;
        strikeRequested = abilityRequested = false;
        if (Health == 0 || (Game != null && !Game.Playing)) return;
        if (waking)
        {
            if (sprite.IsPlaying()) return;
            waking = false;
        }
        float dt = (float)delta;
        if (hitStop > 0)
        {
            hitStop -= dt;
            return;
        }
        dash = Mathf.Max(0, dash - dt);
        dashCooldown -= dt;
        pulseCooldown -= dt;
        wardCooldown -= dt;
        ward -= dt;
        invulnerable -= dt;
        hurt -= dt;
        attack -= dt;
        comboWindow -= dt;
        cast -= dt;
        descentRecoil -= dt;

        bool floor = IsOnFloor();
        bool wantsDash = Stage >= 1 && DashReady && !descending && descentRecoil <= 0 && Input.IsActionJustPressed("dash");
        bool wantsJump = Input.IsActionJustPressed("jump");
        if (Stage >= 4 && Game != null && Input.IsActionJustPressed("switch_ability"))
            Game.WardSelected = !Game.WardSelected;
        SetCrouch(floor && Input.IsActionPressed("crouch") && !wantsJump && !wantsDash && dash <= 0 && hurt <= 0);
        if (floor)
        {
            coyote = 0.09f;
            airJumpUsed = airDashUsed = false;
        }
        else coyote -= dt;

        jumpBuffer -= dt;
        if (wantsJump) jumpBuffer = 0.12f;
        float move = Input.GetAxis("move_left", "move_right");
        if (move != 0 && dash <= 0 && attack <= 0 && cast <= 0) Facing = move > 0 ? 1 : -1;
        float vertical = floor ? 0 : Mathf.Min(Velocity.Y + 1010 * dt, 670);
        if (vertical < -150 && Input.IsActionJustReleased("jump")) vertical = -150;
        bool airStep = false;
        if (hurt <= 0 && !descending && descentRecoil <= 0)
        {
            if (jumpBuffer > 0 && !Crouching && dash <= 0 && (coyote > 0 || (Stage >= 3 && !airJumpUsed)))
            {
                airStep = coyote <= 0;
                airJumpUsed |= airStep;
                vertical = airStep ? -373 : -420;
                jumpBuffer = coyote = 0;
                if (airStep) Game?.StepEffect(Position);
            }
            if (wantsDash && !Crouching)
            {
                dash = 0.21f;
                dashCooldown = (Charm == Charm.WindKnot ? 0.975f : 1.3f) + (Armor == Armor.GuardPlate ? 0.2f : 0);
                airDashUsed = true;
                attack = attackWindup = cast = 0;
                Game?.DashEffect(Position);
            }
            if (dash <= 0 && attack <= 0 && cast <= 0)
            {
                if (abilityPressed && WardSelected && WardReady)
                {
                    ward = 0.29f;
                    wardCooldown = 2.0f;
                }
                else if (abilityPressed && Stage >= 2 && !WardSelected && PulseReady)
                {
                    cast = 0.3f;
                    pulseCooldown = Charm == Charm.OwlPendant ? 1.35f : 1.8f;
                    Game?.Cast(HurtCenter, Facing);
                }
                else if (strikePressed)
                {
                    if (!floor && Input.IsActionPressed("crouch") && Game?.DescentReady == true)
                        descending = true;
                    else if (Game?.UsesBow == true)
                    {
                        if (Game.ShootBow(HurtCenter, Facing)) cast = 0.13f;
                    }
                    else
                    {
                        heavy = Stage >= 1 && comboWindow > 0 && !heavy;
                        float tempo = Sword == Sword.Thornblade ? 0.80f : Sword == Sword.Dawnsteel ? 1.24f : 1;
                        attack = (heavy ? 0.34f : 0.3f) * tempo;
                        attackWindup = (heavy ? 0.10f : 0.075f) * tempo;
                        comboWindow = 0.72f;
                    }
                }
            }
        }

        if (attackWindup > 0)
        {
            attackWindup -= dt;
            if (attackWindup <= 0) Game?.Strike(HurtCenter, Facing, (heavy ? 2 : 1) + BladeDesign.BaseBonus(Sword));
        }

        float horizontal = move * (attack > 0 || cast > 0 ? 135 : 219) * (Armor == Armor.TrailCoat ? 1.08f : 1);
        if (Crouching) horizontal *= 0.48f;
        if (hurt > 0) horizontal = Velocity.X;
        if (dash > 0)
        {
            horizontal = Facing * 550;
            vertical = 0;
        }
        if (descending || descentRecoil > 0) horizontal = 0;
        if (descending) vertical = 740;
        Velocity = new Vector2(horizontal, vertical);
        MoveAndSlide();
        if (descending && IsOnFloor())
        {
            descending = false;
            descentRecoil = 0.25f;
            Game?.DescentImpact(Position + new Vector2(0, 24));
        }

        sprite.FlipH = Facing < 0;
        sprite.Modulate = invulnerable > 0 && hurt <= 0 && Mathf.PosMod(invulnerable, 0.14f) > 0.07f
            ? new Color(1, 1, 1, 0.45f) : Colors.White;
        string animation = hurt > 0 ? "hurt" : dash > 0 ? "dash" : ward > 0 ? "ward"
            : descending ? "falling" : cast > 0 ? "cast" : attack > 0 ? heavy ? "follow" : "strike"
            : airStep || (!IsOnFloor() && sprite.Animation == "step" && sprite.IsPlaying()) ? "step"
            : !IsOnFloor() ? (Velocity.Y < 0 ? "rising" : "falling") : move == 0 ? "idle" : "run";
        if (sprite.Animation != animation || (airStep && animation == "step")) sprite.Play(animation);
    }
}

