using Godot;
using System;

public partial class BananasTeleportingDoor : Area2D
{
    [Export] Node2D teleportLocation;
    [Export] Area2D Door;

	public override void _Ready()
	{
    	BodyEntered += OnBodyEntered;
	}

    private void OnBodyEntered(Node2D body)
    {
        if (body.IsInGroup("player"))
            Door.GlobalPosition = teleportLocation.GlobalPosition;
    }
}
