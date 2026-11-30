using Godot;

public partial class QuitButton : TextureButton
{
	private float _fadeDuration = 0.15f;

	private TextureRect _hoverOverlay3;
	private Tween _tween;

	public override void _Ready()
	{
		_hoverOverlay3 = GetNode<TextureRect>("HoverOverlay3");
		MouseEntered += OnMouseEntered;
		MouseExited += OnMouseExited;
	}

	private void OnMouseEntered()
	{
		AnimateAlpha(1.0f);
	}

	private void OnMouseExited()
	{
		AnimateAlpha(0.0f);
	}

	private void AnimateAlpha(float targetAlpha)
	{
		_tween?.Kill();
		_tween = CreateTween();
		_tween.SetTrans(Tween.TransitionType.Sine)
			   .SetEase(Tween.EaseType.Out);
		_tween.TweenProperty(_hoverOverlay3, "modulate:a", targetAlpha, _fadeDuration);
	}
}
