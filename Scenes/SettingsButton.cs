using Godot;

public partial class SettingsButton : TextureButton
{
	private float _fadeDuration = 0.15f;

	private TextureRect _hoverOverlay;
	private Tween _hoverTween;
	private Tween _floatTween;
	private bool _isOpening;
	private float _baseY;

	[Export] public float FloatAmplitudePx = 6.0f;     // How many pixels up/down it floats
	[Export] public float FloatHalfPeriodSec = 0.95f; // Slightly faster than StartButton (1.15s)

	public override void _Ready()
	{
		_hoverOverlay = GetNodeOrNull<TextureRect>("HoverOverlay2")
			?? GetNodeOrNull<TextureRect>("HoverOverlay");

		MenuTransitionState.MenuFrozen += OnMenuFrozen;
		MouseEntered += OnMouseEntered;
		MouseExited += OnMouseExited;
		Pressed += OnSettingsPressed;

		CallDeferred(nameof(StartFloatLoop));
	}

	public override void _ExitTree()
	{
		MenuTransitionState.MenuFrozen -= OnMenuFrozen;
	}

	private void StartFloatLoop()
	{
		if (MenuTransitionState.IsFrozen || _isOpening)
			return;

		_floatTween?.Kill();

		_baseY = Position.Y;
		float downY = _baseY + FloatAmplitudePx;
		float upY = _baseY - FloatAmplitudePx;

		// Opposite of StartButton: ease DOWN first, then ease UP
		_floatTween = CreateTween();
		_floatTween.SetLoops();
		_floatTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.InOut);

		_floatTween.TweenProperty(this, "position:y", downY, FloatHalfPeriodSec);
		_floatTween.TweenProperty(this, "position:y", upY, FloatHalfPeriodSec);
	}

	private void OnMenuFrozen()
	{
		Disabled = true;
		_floatTween?.Kill();
		_hoverTween?.Kill();
	}

	private void OnMouseEntered()
	{
		if (Disabled || MenuTransitionState.IsFrozen)
			return;

		AnimateHoverAlpha(1.0f);
	}

	private void OnMouseExited()
	{
		if (MenuTransitionState.IsFrozen)
			return;

		AnimateHoverAlpha(0.0f);
	}

	private void AnimateHoverAlpha(float targetAlpha)
	{
		if (_hoverOverlay == null)
			return;

		_hoverTween?.Kill();
		_hoverTween = CreateTween();
		_hoverTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.Out);
		_hoverTween.TweenProperty(_hoverOverlay, "modulate:a", targetAlpha, _fadeDuration);
	}

	private void OnSettingsPressed()
	{
		if (_isOpening || Disabled || MenuTransitionState.IsFrozen)
			return;

		_isOpening = true;
		MenuTransitionState.TriggerFreeze();

		// Put your settings animation or menu open logic here; everything else stays frozen.
	}
}
