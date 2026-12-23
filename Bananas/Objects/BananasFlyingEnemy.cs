using Godot;
using System;

public partial class BananasFlyingEnemy : RigidBody2D
{
    [Export] int speed = 50;
    [Export] Sprite2D sprite;
    [Export] Area2D detection;
    [Export] RayCast2D ray;

    Node2D potentialTarget;
    Node2D target;

    public override void _Ready()
    {
        detection.BodyEntered += OnBodyEntered;
        detection.BodyExited += OnBodyExited;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body.IsInGroup("player"))
            potentialTarget = body;
    }

    private void OnBodyExited(Node2D body)
    {
        if (!body.IsInGroup("player"))
            return;
        potentialTarget = null;
        target = null;
    }

    private bool HasLineOfSight(Node2D body)
    {
        ray.TargetPosition = ray.ToLocal(body.GlobalPosition);
        ray.ForceRaycastUpdate();
        return ray.IsColliding() && ray.GetCollider() is Node2D hit && hit.IsInGroup("player");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (target == null && potentialTarget != null && HasLineOfSight(potentialTarget))
        {
            target = potentialTarget;
            sprite.FlipV = false;
        }

        LinearVelocity = target == null
            ? Vector2.Zero
            : (target.GlobalPosition - GlobalPosition).Normalized() * speed;
    }
}
