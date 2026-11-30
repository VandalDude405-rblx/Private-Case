using Godot;
using System;

public partial class AnimatedSprite2d : AnimatedSprite2D
{
	private Player _player;
	private bool _wasDashing = false;
	private float _airborneGraceTimer = 0.0f;

	public override void _Ready()
	{
		_player = GetParent<Player>();
		Play("idle");
	}

	public override void _Process(double delta)
	{
		float direction = Input.GetAxis("left", "right");

		// 1. Flip the sprite left or right based on input direction
		if (direction > 0)
		{
			FlipH = false;
		}
		else if (direction < 0)
		{
			FlipH = true;
		}

		// 2. Switch animations based on player state
		if (_player != null)
		{
			// Dash animation takes top priority
			if (_player.IsDashing)
			{
				if (!_wasDashing)
				{
					Frame = 0;
					Play("dash");
					_wasDashing = true;
				}
				return;
			}

			_wasDashing = false;

			// Ignore 1-frame floor flickers caused by hitbox resizing while running
			if (_player.IsOnFloor())
			{
				_airborneGraceTimer = 0.0f;
			}
			else
			{
				_airborneGraceTimer += (float)delta;
			}

			if (!_player.IsOnFloor() && (_airborneGraceTimer > 0.08f || _player.Velocity.Y < -10.0f))
			{
				if (_player.Velocity.Y > 0)
				{
					PlayIfChanged("falling");
				}
				else
				{
					PlayIfChanged("jump");
				}
			}
			else if (direction != 0)
			{
				PlayIfChanged("run");
			}
			else
			{
				PlayIfChanged("idle");
			}
		}
	}

	private void PlayIfChanged(string animName)
	{
		if (Animation != animName || !IsPlaying())
		{
			Play(animName);
		}
	}
}
