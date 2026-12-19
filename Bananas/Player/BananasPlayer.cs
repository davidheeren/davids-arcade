using Godot;
using System;

public partial class BananasPlayer : CharacterBody2D
{
    [Export] int speed = 100;
    [Export] int jumpSpeed = 100;
    [Export] int pushForce = 80;

    [Export] AnimatedSprite2D sprite;

    bool dead;

    public override void _PhysicsProcess(double delta)
    {
        if (dead)
            return;

        // source: https://kidscancode.org/godot_recipes/4.x/physics/character_vs_rigid
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            KinematicCollision2D c = GetSlideCollision(i);
            // Push rigidbodies
            if (c.GetCollider() is RigidBody2D r)
                r.ApplyCentralImpulse(-c.GetNormal() * pushForce);
            // Detect spikes (collision layer 2 = bit value 2)
            if ((PhysicsServer2D.BodyGetCollisionLayer(c.GetColliderRid()) & 2) != 0)
            {
                Die();
                return;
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
        if (Input.IsActionJustPressed("action_1") && IsOnFloor())
        {
            Velocity = new Vector2(Velocity.X, -jumpSpeed);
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
        dead = true;
        sprite.Play("die");
        sprite.AnimationFinished += () =>
        {
            GetTree().ReloadCurrentScene();
        };
    }
}
