using Godot;
using System;
using System.IO;

public partial class BananasPlayer : CharacterBody2D
{
	[Export] int speed = 100;
	[Export] int jumpSpeed = 100;

	[Export] AnimatedSprite2D sprite;

	public override void _PhysicsProcess(double delta)
	{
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
			Velocity += GetGravity() * (float)delta;

		// Jump
		if (Input.IsActionJustPressed("action_1") && IsOnFloor())
		{
			Velocity = new Vector2(Velocity.X, -jumpSpeed);
			this.sprite.Play("jump");
		}

		// Cancel jump
		if (Input.IsActionJustReleased("action_1") && Velocity.Y < 0)
			Velocity = new Vector2(Velocity.X, Velocity.Y / 2);

		// Flip sprite
		if (Velocity.X > 0)
			sprite.FlipH = false;
		else if (Velocity.X < 0)
			sprite.FlipH = true;

		MoveAndSlide();
	}
}
