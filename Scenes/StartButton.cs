using Godot;

public static class MenuTransitionState
{
	public static bool IsFrozen { get; private set; }

	public static event System.Action MenuFrozen;

	public static void TriggerFreeze()
	{
		if (IsFrozen)
			return;

		IsFrozen = true;
		MenuFrozen?.Invoke();
	}
}

public partial class StartButton : TextureButton
{
	private float _fadeDuration = 0.15f;

	private TextureRect _hoverOverlay;
	private TextureRect _clickAnim;
	private AtlasTexture _clickAtlas;
	private Tween _hoverTween;
	private Tween _appearTween;
	private Tween _floatTween;
	private bool _isStarting;
	private float _baseY;

	[Export] public float FloatAmplitudePx = 6.0f;      // How many pixels up/down it floats
	[Export] public float FloatHalfPeriodSec = 1.15f;  // Slightly slower than SettingsButton

	private int _columns = 12;               // Number of columns in 1G.png
	private int _totalFrames = 150;          // Max frames available in 1G.png
	private int _frameWidth = 300;           // Width of 1 sprite frame (px, without gap)
	private int _frameHeight = 300;          // Height of 1 sprite frame (px, without gap)
	private int _spacing = 1;                // 1 px spacing between frames
	private double _fps = 150.0;             // 150 frames in 1 second
	private double _maxPlayDuration = 1.0;   // Total animation duration in seconds
	private float _snapAfterSec = 0.5f;      // Time before instant center, full-screen scale, & -7.6 deg rotation
	private float _targetRotationDeg = -7.6f; // Instant rotation angle in degrees

	public override void _Ready()
	{
		_hoverOverlay = GetNode<TextureRect>("HoverOverlay");
		_clickAnim = GetNodeOrNull<TextureRect>("../../ClickAnim");

		if (_clickAnim != null)
		{
			_clickAnim.Visible = false;
			_clickAnim.CustomMinimumSize = Vector2.Zero;
			_clickAnim.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
			_clickAnim.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
			_clickAtlas = _clickAnim.Texture as AtlasTexture;
		}

		MenuTransitionState.MenuFrozen += OnMenuFrozen;
		MouseEntered += OnMouseEntered;
		MouseExited += OnMouseExited;
		Pressed += OnStartPressed;

		CallDeferred(nameof(StartFloatLoop));
	}

	public override void _ExitTree()
	{
		MenuTransitionState.MenuFrozen -= OnMenuFrozen;
	}

	private void StartFloatLoop()
	{
		if (MenuTransitionState.IsFrozen || _isStarting)
			return;

		_floatTween?.Kill();

		_baseY = Position.Y;
		float upY = _baseY - FloatAmplitudePx;
		float downY = _baseY + FloatAmplitudePx;

		// Ease UP first, then ease DOWN in a continuous loop
		_floatTween = CreateTween();
		_floatTween.SetLoops();
		_floatTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.InOut);

		_floatTween.TweenProperty(this, "position:y", upY, FloatHalfPeriodSec);
		_floatTween.TweenProperty(this, "position:y", downY, FloatHalfPeriodSec);
	}

	private void OnMenuFrozen()
	{
		Disabled = true;
		_floatTween?.Kill();
		_hoverTween?.Kill();
		_appearTween?.Kill();
	}

	public void PlayAppearAnimation(float appearDuration = 0.35f)
	{
		if (MenuTransitionState.IsFrozen)
			return;

		Disabled = true;
		Modulate = new Color(Modulate.R, Modulate.G, Modulate.B, 0f);
		Visible = true;

		_appearTween?.Kill();
		_appearTween = CreateTween();
		_appearTween.SetTrans(Tween.TransitionType.Sine)
					.SetEase(Tween.EaseType.Out);
		_appearTween.TweenProperty(this, "modulate:a", 1f, appearDuration);
		_appearTween.Finished += OnAppearFinished;
	}

	private void OnAppearFinished()
	{
		if (!_isStarting && !MenuTransitionState.IsFrozen)
			Disabled = false;
	}

	private void OnMouseEntered()
	{
		if (Disabled || MenuTransitionState.IsFrozen)
			return;

		AnimateAlpha(1.0f);
	}

	private void OnMouseExited()
	{
		if (MenuTransitionState.IsFrozen)
			return;

		AnimateAlpha(0.0f);
	}

	private void AnimateAlpha(float targetAlpha)
	{
		_hoverTween?.Kill();
		_hoverTween = CreateTween();
		_hoverTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.Out);
		_hoverTween.TweenProperty(_hoverOverlay, "modulate:a", targetAlpha, _fadeDuration);
	}

	private async void OnStartPressed()
	{
		if (_isStarting || Disabled || MenuTransitionState.IsFrozen)
			return;

		_isStarting = true;
		MenuTransitionState.TriggerFreeze();

		Rect2 buttonRect = GetGlobalRect();

		// 1. Disappear immediately on click
		Visible = false;

		// 2. First 0.5s: play animation only
		//    At 0.5s: instantly center, scale up to whole screen, and set rotation to -7.6 deg
		//    At 1.0s: animation finishes and ClickAnim disappears
		_clickAnim ??= GetNodeOrNull<TextureRect>("../../ClickAnim");
		if (_clickAnim != null)
		{
			_clickAnim.CustomMinimumSize = Vector2.Zero;
			_clickAnim.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;

			Vector2 baseSize = _clickAnim.Size.X > 0 && _clickAnim.Size.Y > 0
				? _clickAnim.Size
				: new Vector2(_frameWidth, _frameHeight);
			_clickAnim.Size = baseSize;

			Vector2 startVisualSize = baseSize * _clickAnim.Scale;
			_clickAnim.Scale = Vector2.One;
			_clickAnim.Rotation = 0f;
			_clickAnim.GlobalPosition = buttonRect.Position + (buttonRect.Size - startVisualSize) * 0.5f;
			_clickAnim.PivotOffset = baseSize * 0.5f;

			Vector2 viewportSize = GetViewportRect().Size;
			Vector2 screenCenterPos = (viewportSize - baseSize) * 0.5f;
			float coverScale = Mathf.Max(
				viewportSize.X / Mathf.Max(baseSize.X, 1f),
				viewportSize.Y / Mathf.Max(baseSize.Y, 1f)
			);
			Vector2 fullScreenScale = new Vector2(coverScale, coverScale);
			float targetRotationRad = Mathf.DegToRad(_targetRotationDeg);

			_clickAtlas ??= _clickAnim.Texture as AtlasTexture;

			if (_clickAtlas != null)
			{
				_clickAnim.Visible = true;

				double frameDelay = 1.0 / _fps;
				ulong startTimeMs = Time.GetTicksMsec();
				ulong snapTimeMs = startTimeMs + (ulong)(_snapAfterSec * 1000.0);
				ulong maxDurationMs = (ulong)(_maxPlayDuration * 1000.0);
				bool hasSnapped = false;

				for (int i = 0; i < _totalFrames; i++)
				{
					ulong nowMs = Time.GetTicksMsec();

					if (i > 0 && nowMs - startTimeMs >= maxDurationMs)
						break;

					if (!hasSnapped && nowMs >= snapTimeMs)
					{
						hasSnapped = true;
						_clickAnim.GlobalPosition = screenCenterPos;
						_clickAnim.Scale = fullScreenScale;
						_clickAnim.Rotation = targetRotationRad;
					}

					int col = i % _columns;
					int row = i / _columns;

					int x = col * (_frameWidth + _spacing);
					int y = row * (_frameHeight + _spacing);

					_clickAtlas.Region = new Rect2(x, y, _frameWidth, _frameHeight);

					await ToSignal(GetTree().CreateTimer(frameDelay), SceneTreeTimer.SignalName.Timeout);
				}

				// Disappear when the 1-second timer is up
				_clickAnim.Visible = false;
				_clickAnim.Scale = Vector2.One;
				_clickAnim.Rotation = 0f;
			}
			else
			{
				GD.PrintErr("StartButton: ClickAnim.Texture is not an AtlasTexture.");
			}
		}
		else
		{
			GD.PrintErr("StartButton: ClickAnim not found at ../../ClickAnim.");
		}

		// Put your next action or scene change here after the 1-second animation finishes.
	}
}
