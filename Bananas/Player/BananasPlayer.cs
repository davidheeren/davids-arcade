using Godot;
using System;
using System.Linq;

public partial class BananasPlayer : CharacterBody2D
{
    [Export] int speed = 100;
    [Export] int jumpSpeed = 100;
    [Export] int pushForce = 80;
    [Export] float coyoteTime = 0.1f;
    [Export] float jumpBufferTime = 0.1f;

    [Export] AnimatedSprite2D sprite;
    [Export] Area2D hitbox;
    [Export] AudioStreamPlayer impactPlayer;
    [Export] AudioStreamPlayer doorPlayer;
    [Export] AudioStreamPlayer jumpPlayer;
    [Export] AudioStreamPlayer springPlayer;
    [Export] AudioStreamPlayer bananaPlayer;
    [Export] AudioStreamPlayer keyPlayer;

    // Per scene
    [Export] int currentLevelIdx;
    [Export(PropertyHint.File, "*.tscn")]
    string nextLevelPath;
    [Export] Node2D portalLocation;
    [Export] StaticBody2D[] bars = new StaticBody2D[0];

    bool disabled;
    bool gotBanana;

    Timer jumpTimer;
    Timer groundedTimer;
    int keyCount;

    public override void _Ready()
    {
        hitbox.BodyEntered += OnHitboxBodyEntered;
        hitbox.AreaEntered += OnHitboxAreaEntered;

        // WaitTime must be > 0 or Godot keeps the 1s default
        jumpTimer = new Timer { OneShot = true, WaitTime = jumpBufferTime };
        AddChild(jumpTimer);
        groundedTimer = new Timer { OneShot = true, WaitTime = coyoteTime };
        AddChild(groundedTimer);
    }

    private void OnHitboxAreaEntered(Area2D area)
    {
        if (disabled)
            return;
        if (area.IsInGroup("banana"))
        {
            bananaPlayer.Play();
            gotBanana = true;
            area.QueueFree();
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
            SaveManager.Data.BananasData.Levels[currentLevelIdx].Finished = true;
            SaveManager.Data.BananasData.CurrentLevel = currentLevelIdx + 1;
            SaveManager.Data.BananasData.Levels[currentLevelIdx].GotBanana = gotBanana;
            SaveManager.Save();
            doorSprite.Play();
            doorSprite.AnimationFinished += () =>
            {
                if (nextLevelPath != "")
                    GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, nextLevelPath);
            };
        }
        else if (area.IsInGroup("spring"))
        {
            if (Velocity.Y > 50)
            {
                if (Input.IsActionPressed("action_1"))
                    Velocity = new Vector2(Velocity.X, -Velocity.Y - (jumpSpeed / 2));
                else
                    Velocity = new Vector2(Velocity.X, -Velocity.Y - (jumpSpeed / 4));
                springPlayer.Play();
            }
        }
        else if (area.IsInGroup("portal"))
        {
            Velocity = Vector2.Zero;
            GlobalPosition = portalLocation.GlobalPosition;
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
        if (disabled)
            return;

        // source: https://kidscancode.org/godot_recipes/4.x/physics/character_vs_rigid
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            KinematicCollision2D c = GetSlideCollision(i);
            // Push rigidbodies
            if (c.GetCollider() is RigidBody2D r)
                r.ApplyCentralImpulse(-c.GetNormal() * pushForce);
        }

        if (IsOnFloor())
            groundedTimer.Start();
        if (Input.IsActionJustPressed("action_1"))
            jumpTimer.Start();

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
            jumpTimer.Stop();
            groundedTimer.Stop();
            jumpPlayer.Play();
            this.sprite.Play("jump");
        }

        // Cancel jump
        if (Input.IsActionJustReleased("action_1") && Velocity.Y < 0)
        {
            // Velocity = new Vector2(Velocity.X, Velocity.Y / 2);
            float newSpeed = Velocity.Y + jumpSpeed / 2;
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
        }

        MoveAndSlide();
    }

    private void Die()
    {
        Velocity = Vector2.Zero;
        disabled = true;
        sprite.Play("die");
        impactPlayer.Play();
        sprite.AnimationFinished += () =>
        {
            GetTree().ReloadCurrentScene();
        };
    }
}
