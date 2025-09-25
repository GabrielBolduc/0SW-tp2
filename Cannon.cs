using Godot;

public partial class Cannon : CharacterBody2D
{
    [Export] public float MaxSpeed { get; set; } = 350f;      // Vitesse max en px/s
    [Export] public float Acceleration { get; set; } = 1400f; // Accélération quand on appuie
    [Export] public float Deceleration { get; set; } = 1800f; // Friction quand on relâche

    [Export] public NodePath CameraPath { get; set; } = "../Camera2D";
    [Export] public float LeftMargin  { get; set; } = 0f;
    [Export] public float RightMargin { get; set; } = 0f;

    private Camera2D _cam;
    private float _startY;

    //Tir 
    private PackedScene bullet_scene = GD.Load<PackedScene>("res://bullet.tscn");
    [Export] public NodePath MuzzlePath { get; set; } = "Muzzle";
    private Node2D _muzzle;

    [Export] public int MaxBullets { get; set; } = 10; 

    public override void _Ready()
    {
        _cam = GetNodeOrNull<Camera2D>(CameraPath);
        _startY = GlobalPosition.Y;

        _muzzle = GetNodeOrNull<Node2D>(MuzzlePath);
        if (_muzzle == null) GD.PushWarning("Muzzle manquant (Marker2D/Node2D).");
    }

    public override void _PhysicsProcess(double delta)
    {
        // ---- Déplacement ----
        int xInput = (Input.IsActionPressed("right") ? 1 : 0) - (Input.IsActionPressed("left") ? 1 : 0);

        float vx = Velocity.X;
        if (xInput != 0)
        {
            float target = xInput * MaxSpeed;
            vx = Mathf.MoveToward(vx, target, Acceleration * (float)delta);
        }
        else
        {
            vx = Mathf.MoveToward(vx, 0f, Deceleration * (float)delta);
        }

        Velocity = new Vector2(vx, 0f);
        MoveAndSlide();

        var (xmin, xmax) = GetVisibleXBounds();
        GlobalPosition = new Vector2(Mathf.Clamp(GlobalPosition.X, xmin, xmax), _startY);

        // ---- Tir ----
        if (Input.IsActionJustPressed("shoot"))
            TryShoot();
    }

    private (float xmin, float xmax) GetVisibleXBounds()
    {
        Vector2 vp = GetViewportRect().Size;

        if (_cam != null)
        {
            Vector2 center = _cam.GetScreenCenterPosition();
            Vector2 half   = vp * 0.5f * _cam.Zoom;
            float xmin = center.X - half.X + LeftMargin;
            float xmax = center.X + half.X - RightMargin;
            return (xmin, xmax);
        }
        else
        {
            float xmin = 0f + LeftMargin;
            float xmax = vp.X - RightMargin;
            return (xmin, xmax);
        }
    }

    // Vérifie la limite avant de tirer
    private void TryShoot()
    {
        var bullets = GetTree().GetNodesInGroup("bullets");
        if (bullets.Count >= MaxBullets)
            return; // trop de bullets fac on tire pas

        ShootUp();
    }

    private void ShootUp()
    {
        if (bullet_scene == null || _muzzle == null) return;

        var b = bullet_scene.Instantiate<Node2D>();
        GetTree().CurrentScene.AddChild(b); // root de la scène (pas enfant du Cannon)

        // Position muzzle
        float rotUp = -Mathf.Pi * 0.5f;
        b.GlobalTransform = new Transform2D(rotUp, _muzzle.GlobalPosition);

    }
}
