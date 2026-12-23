using Godot;
using System;

public partial class BananasOrb : Area2D
{
    [Export] int speed = 50;
    [Export] RayCast2D rayUp;
    [Export] RayCast2D rayDown;

    int dir = 1;

    public override void _Process(double delta)
    {
        if (RayCollide(rayUp))
            dir = -1;
        if (RayCollide(rayDown))
            dir = 1;
        Position += Vector2.Up * speed * dir * (float)delta;
    }

	private bool RayCollide(RayCast2D ray)
    {
        if (!ray.IsColliding())
            return false;
        return ray.GetCollider() is not BananasPlayer;
	}
}
