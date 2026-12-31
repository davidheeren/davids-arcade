using Godot;
using System;
using System.Linq;

public partial class BananasPlayer : CharacterBody2D
{
    [Export] int speed = 100;
    [Export] int jumpSpeed = 100;
    [Export] int springSpeed = 100;
    [Export] int pushForce = 80;
    [Export] float coyoteTime = 0.1f;
    [Export] float jumpBufferTime = 0.1f;
    [Export] float springBufferTime = 0.2f;
    [Export] float springLateTime = 0.1f;

    [Export] AnimatedSprite2D sprite;
    [Export] Area2D hitbox;
    [Export] AudioStreamPlayer impactPlayer;
    [Export] AudioStreamPlayer doorPlayer;
    [Export] AudioStreamPlayer jumpPlayer;
    [Export] AudioStreamPlayer springPlayer;
    [Export] AudioStreamPlayer bananaPlayer;
    [Export] AudioStreamPlayer keyPlayer;
    [Export] AudioStreamPlayer teleportPlayer;
    [Export] AudioStreamPlayer checkpointPlayer;

    // Per scene
    [Export] int currentLevelIdx;
    [Export(PropertyHint.File, "*.tscn")]
    string nextLevelPath;
    // Level 1+2 dependencies
    [Export] Node2D portalLocation;
    // Level 3 dependencies
    [Export] StaticBody2D[] bars = new StaticBody2D[0];
    // Level 4 dependencies
    [Export] float timeLimit;
    [Export] Label timeLimitLabel;
    [Export] Sprite2D backgroundGradient;
    // Level 5 dependencies
    [Export] int maxLives;

    bool disabled;
    bool gotBanana;

    Timer jumpTimer;
    Timer groundedTimer;
    Timer springBufferTimer;
    Timer springLateTimer;
    bool flashing;
    bool jumping;

    int keyCount;
    int bananaCount;
    ulong startTime;
    int lives;

    // Debug level keys 0-5: last frame's pressed state
    bool[] levelKeysHeld = new bool[6];

    public override void _EnterTree()
    {
        Vector2 spawn = SaveManager.Data.BananasData.Levels[currentLevelIdx].Spawn;
        if (spawn != Vector2.Zero)
            GlobalPosition = spawn;
    }

    public override void _Ready()
    {
        hitbox.BodyEntered += OnHitboxBodyEntered;
        hitbox.AreaEntered += OnHitboxAreaEntered;

        jumpTimer = new Timer { OneShot = true, WaitTime = jumpBufferTime };
        AddChild(jumpTimer);
        groundedTimer = new Timer { OneShot = true, WaitTime = coyoteTime };
        AddChild(groundedTimer);
        springBufferTimer = new Timer { OneShot = true, WaitTime = springBufferTime };
        AddChild(springBufferTimer);
        springLateTimer = new Timer { OneShot = true, WaitTime = springLateTime };
        AddChild(springLateTimer);

        startTime = Time.GetTicksMsec();

        int saveLives = SaveManager.Data.BananasData.Levels[currentLevelIdx].Lives;
        if (maxLives != 0)
        {
            if (saveLives != 0)
                lives = saveLives;
            else
                lives = maxLives;
        }
    }

    private void OnHitboxAreaEntered(Area2D area)
    {
        if (disabled)
            return;
        if (area.IsInGroup("banana"))
        {
            bananaCount++;
            bananaPlayer.Play();
            gotBanana = true;
            area.QueueFree();
            if (bananaCount >= 5)
            {
                doorPlayer.Play();
                disabled = true;
                Velocity = Vector2.Zero;
                sprite.Stop();
                Timer nextTimer = new Timer { OneShot = true, WaitTime = 0.5f };
                AddChild(nextTimer);
                nextTimer.Start();
                nextTimer.Timeout += NextLevel;
            }
        }
        else if (area.IsInGroup("key"))
        {
            keyPlayer.Play();
            area.QueueFree();
            if (keyCount < bars.Length)
            {
                StaticBody2D bar = bars[keyCount];
                Vector2 startPos = bar.Position;
                Tween tween = bar.CreateTween();
                for (int i = 0; i < 6; i++)
                {
                    tween.TweenProperty(bar, "modulate", new Color(2, 2, 1), 0.1);
                    tween.Parallel().TweenProperty(bar, "position", startPos + new Vector2(0, 2), 0.1);
                    tween.TweenProperty(bar, "modulate", Colors.White, 0.1);
                    tween.Parallel().TweenProperty(bar, "position", startPos - new Vector2(0, 2), 0.1);
                }
                tween.TweenCallback(Callable.From(bar.QueueFree));
            }
            keyCount++;
        }
        else if (area.IsInGroup("door"))
        {
            if (area.GetChildren().OfType<AnimatedSprite2D>().FirstOrDefault() is not AnimatedSprite2D doorSprite)
                return;
            disabled = true;
            Velocity = Vector2.Zero;
            sprite.Stop();
            doorPlayer.Play();
            doorSprite.Play();
            doorSprite.AnimationFinished += NextLevel;
        }
        else if (area.IsInGroup("spring"))
        {
            if (Velocity.Y > 50)
            {
                SpringJump();
                springPlayer.Play();
            }
        }
        else if (area.IsInGroup("portal"))
        {
            Velocity = Vector2.Zero;
            teleportPlayer.Play();
            GlobalPosition = portalLocation.GlobalPosition;
        }
        else if (area.IsInGroup("checkpoint"))
        {
            // Skip if this checkpoint is already the saved spawn (walking back through it)
            if (SaveManager.Data.BananasData.Levels[currentLevelIdx].Spawn == area.GlobalPosition)
                return;
            SaveManager.Data.BananasData.Levels[currentLevelIdx].Spawn = area.GlobalPosition;
            SaveManager.Save();

            if (area.GetChildren().OfType<Sprite2D>().FirstOrDefault() is Sprite2D flag)
            {
                Vector2 startPos = flag.Position;
                Tween tween = flag.CreateTween();
                // pop up and glow
                tween.TweenProperty(flag, "modulate", new Color(2, 2, 1), 0.1);
                tween.Parallel().TweenProperty(flag, "position", startPos - new Vector2(0, 4), 0.1);
                tween.Parallel().TweenProperty(flag, "scale", new Vector2(1.3f, 1.3f), 0.1);
                // settle back
                tween.TweenProperty(flag, "modulate", Colors.White, 0.3);
                tween.Parallel().TweenProperty(flag, "position", startPos, 0.3)
                    .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
                tween.Parallel().TweenProperty(flag, "scale", Vector2.One, 0.3);
            }
            checkpointPlayer.Play();
        }
        else if (area.IsInGroup("hurt"))
        {
            if (area.IsInGroup("enemy-bounce") && Velocity.Y > 10)
            {
                SpringJump();
            }
            else
                Die();
        }
    }

    private void OnHitboxBodyEntered(Node2D body)
    {
        if (disabled)
            return;
        Die();
    }

    public override void _PhysicsProcess(double delta)
    {
        // Debug: 0 restarts the level, 1-5 jump to that level
        for (int i = 0; i <= 5; i++)
        {
            bool pressed = Input.IsKeyPressed(Key.Key0 + i);
            bool justPressed = pressed && !levelKeysHeld[i];
            levelKeysHeld[i] = pressed;
            if (!justPressed)
                continue;
            if (i == 0)
                GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
            else
                GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, $"res://Bananas/Levels/BananasLevel{i}.tscn");
            return;
        }

        if (disabled)
            return;

        // Flashing background for Level 4
        if (timeLimit != 0)
        {
            ulong dif = Time.GetTicksMsec() - startTime;
            timeLimitLabel.Text = Mathf.Max((timeLimit - dif / 1000), 0).ToString();
            float remaining = timeLimit - dif / 1000f;
            if (remaining <= 5 && !flashing)
            {
                flashing = true;
                Tween tween = backgroundGradient.CreateTween().SetLoops();
                tween.TweenProperty(backgroundGradient, "self_modulate", new Color(1, 0.55f, 0.55f), 0.35);
                tween.TweenProperty(backgroundGradient, "self_modulate", Colors.White, 0.35);
            }
            if (dif > timeLimit * 1000)
            {
                Die();
                return;
            }
        }

        // source: https://kidscancode.org/godot_recipes/4.x/physics/character_vs_rigid
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            KinematicCollision2D c = GetSlideCollision(i);
            // Push rigidbodies
            if (c.GetCollider() is RigidBody2D r)
                r.ApplyCentralImpulse(-c.GetNormal() * pushForce);
        }

        if (IsOnFloor())
        {
            groundedTimer.Start();
            jumping = false;
            springLateTimer.Stop();
        }
        if (Input.IsActionJustPressed("action_1"))
        {
            jumpTimer.Start();
            springBufferTimer.Start();

            // Pressed just after an unboosted bounce
            if (!springLateTimer.IsStopped() && Velocity.Y < 0)
            {
                Velocity = new Vector2(Velocity.X, Velocity.Y - springSpeed);
                jumping = true;
                springLateTimer.Stop();
            }
        }

        // Move
        float dir = Input.GetAxis("move_left", "move_right");
        if (dir != 0)
        {
            this.SmoothSpeed(dir * speed, delta);
            if (IsOnFloor())
                this.sprite.Play("run");
        }
        else
        {
            this.SmoothSpeed(0, delta);
            if (IsOnFloor())
                this.sprite.Play("idle");
        }

        // Gravity
        if (!IsOnFloor() && Velocity.Y < 500)
        {
            Vector2 gravity = GetGravity();
            if (Velocity.Y < 0 && -Velocity.Y < jumpSpeed / 3.0f)
                gravity *= 0.75f;
            else if (Velocity.Y > jumpSpeed / 3.0f * 2.0f)
                gravity *= 1.25f;
            Velocity += gravity * (float)delta;
        }

        // Jump
        if (!jumpTimer.IsStopped() && !groundedTimer.IsStopped())
        {
            Velocity = new Vector2(Velocity.X, -jumpSpeed);
            jumping = true;
            jumpTimer.Stop();
            groundedTimer.Stop();
            jumpPlayer.Play();
            this.sprite.Play("jump");
        }

        // Cancel jump
        if (Input.IsActionJustReleased("action_1") && Velocity.Y < 0 && jumping)
        {
            float subSpeed = Velocity.Y + jumpSpeed / 2;
            float divSpeed = Velocity.Y / 2f;
            float newSpeed = Mathf.Max(subSpeed, divSpeed);
            Velocity = new Vector2(Velocity.X, Mathf.Min(newSpeed, 0));
        }

        // Flip sprite
        if (Velocity.X > 0)
            sprite.FlipH = false;
        else if (Velocity.X < 0)
            sprite.FlipH = true;

        if (Position.Y > 0)
        {
            Die();
            return;
        }

        MoveAndSlide();
    }

    private void Die()
    {
        Velocity = Vector2.Zero;
        disabled = true;
        sprite.Play("die");
        impactPlayer.Play();
        if (maxLives != 0)
        {
            BananasLevelData level = SaveManager.Data.BananasData.Levels[currentLevelIdx];
            if (lives <= 1 || level.Spawn == Vector2.Zero)
            {
                // Out of lives: back to level start, lives refill on reload
                level.Lives = 0;
                level.Spawn = Vector2.Zero;
            }
            else
            {
                level.Lives = lives - 1;
            }
            SaveManager.Save();
        }
        sprite.AnimationFinished += () =>
        {
            GetTree().ReloadCurrentScene();
        };
    }

    private void SpringJump()
    {
        if (!springBufferTimer.IsStopped())
        {
            Velocity = new Vector2(Velocity.X, -Velocity.Y - springSpeed);
            jumping = true;
            springBufferTimer.Stop();
            springLateTimer.Stop();
        }
        else
        {
            Velocity = new Vector2(Velocity.X, -Velocity.Y);
            jumping = false;
            springLateTimer.Start();
        }
        jumpTimer.Stop();
        groundedTimer.Stop();
    }

    private void NextLevel()
    {
        SaveManager.Data.BananasData.Levels[currentLevelIdx].Finished = true;
        SaveManager.Data.BananasData.CurrentLevel = currentLevelIdx + 1;
        if (!SaveManager.Data.BananasData.Levels[currentLevelIdx].GotBanana)
            SaveManager.Data.BananasData.Levels[currentLevelIdx].GotBanana = gotBanana;
        // Replaying the level starts fresh
        SaveManager.Data.BananasData.Levels[currentLevelIdx].Spawn = Vector2.Zero;
        SaveManager.Data.BananasData.Levels[currentLevelIdx].Lives = 0;
        SaveManager.Save();
        if (nextLevelPath != "")
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, nextLevelPath);
        GD.PushWarning("no next level path");
    }
}
