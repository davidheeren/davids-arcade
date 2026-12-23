using Godot;
using System;

public partial class BananasGroundEnemy : Area2D
{
    [Export] int speed = 50;
    [Export] RayCast2D rayRight;
    [Export] RayCast2D rayLeft;
    [Export] Sprite2D sprite;

    [Export] int dir = 1;

    public override void _Process(double delta)
    {
        GD.Print("ground");
        if (RayCollide(rayRight))
            dir = -1;
        if (RayCollide(rayLeft))
            dir = 1;
        sprite.FlipH = dir != 1;
        Position += Vector2.Right * speed * dir * (float)delta;
    }

    private bool RayCollide(RayCast2D ray)
    {
        if (!ray.IsColliding())
            return false;
        return ray.GetCollider() is not BananasPlayer;
    }
}
