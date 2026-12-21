using Godot;
using System;

public partial class BananasTeleportingDoor : Area2D
{
    [Export] Node2D teleportLocation;
    [Export] Area2D door;
    [Export] Label sikeLabel;

    Timer sikeTimer;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        sikeTimer = new Timer { OneShot = true, WaitTime = 1f };
        AddChild(sikeTimer);
        sikeTimer.Timeout += () =>
        {
            sikeLabel.Visible = false;
        };
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body.IsInGroup("player"))
        {
            door.GlobalPosition = teleportLocation.GlobalPosition;
            sikeLabel.Visible = true;
            sikeTimer.Start();
        }
    }
}
