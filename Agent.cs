using Godot;
using System.Collections.Generic;

public partial class Agent : CharacterBody2D
{
    // --- Paramètres de mouvement
    [Export] public float TopSpeed { get; set; } = 150f;
    [Export] public float TopSteer { get; set; } = 2f;
    [Export] public float Mass { get; set; } = 1f;

    [Export] public float RadiusSeparation { get; set; } = 50f;
    [Export] public float WeightSeparation { get; set; } = 2.0f;
    [Export] public float MinSeparation { get; set; } = 32f;

    [Export] public float RadiusAlignment { get; set; } = 100f;
    [Export] public float WeightAlignment { get; set; } = 1.0f;
    [Export] public float RadiusCohesion { get; set; } = 150f;
    [Export] public float WeightCohesion { get; set; } = 1.0f;

    [Export(PropertyHint.Layers2DPhysics)] public uint GroundMask { get; set; } = 1u << 2;
    [Export] public float FloorNormalDot { get; set; } = 0.6f;
    [Export] public float LiftAfterHit { get; set; } = 1.5f;
    [Export] public float UpwardMinSpeed { get; set; } = 140f;
    [Export] public float UpwardSpread { get; set; } = 0.25f;

    [Export] public Color AgentColor { get; set; } = new Color(1, 1, 1);

    [Export] public bool UseCameraBounds { get; set; } = true;
    private Camera2D _cam;
    private Vector2 _vel = Vector2.Zero;
    private Vector2 _acc = Vector2.Zero;
    private readonly RandomNumberGenerator _rng = new();

    public override void _Ready()
    {
        AddToGroup("mobs");

        _rng.Randomize();
        _vel = new Vector2(
            _rng.RandfRange(-TopSpeed, TopSpeed),
            _rng.RandfRange(-TopSpeed, TopSpeed)
        ).LimitLength(TopSpeed * 0.6f);

        // Couleur aléatoire
        var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (sprite != null)
        {
            sprite.Modulate = (AgentColor == new Color(1, 1, 1))
                ? new Color(_rng.Randf(), _rng.Randf(), _rng.Randf())
                : AgentColor;
        }

        // Détection de collisions via Area2D 
        var area = GetNodeOrNull<Area2D>("Area2D");
        if (area != null)
            area.BodyEntered += OnArea2DBodyEntered;

        _cam = ResolveCamera();
    }

    public override void _Process(double delta)
    {
        // gestion cam toujours dispo
        if (_cam == null || !_cam.IsInsideTree())
            _cam = ResolveCamera();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Forces boids
        var neighbors = GetNeighbors();
        Vector2 sep   = Separation(neighbors) * WeightSeparation;
        Vector2 align = Alignment(neighbors)   * WeightAlignment;
        Vector2 coh   = Cohesion(neighbors)    * WeightCohesion;

        ApplyForce(sep);
        ApplyForce(align);
        ApplyForce(coh);

        if (_rng.Randf() < 0.01f)
            ApplyForce(Vector2.Up * TopSteer * 2f);

        // Intégration vitesse / position
        _vel += (_acc / Mathf.Max(0.0001f, Mass)) * dt;
        _vel = _vel.LimitLength(TopSpeed);

        Velocity = _vel;
        MoveAndSlide();
        _acc = Vector2.Zero;

        // Rebond avec le sol
        ForceUpOnFloorHit();

        ClampToCameraBounds();

        // Orientation visuelle
        if (_vel.LengthSquared() > 0.0001f)
            Rotation = _vel.Angle();
    }

    // Logique Boids 
    private Vector2 Separation(List<Agent> others)
    {
        Vector2 steer = Vector2.Zero; int total = 0;
        foreach (var o in others)
        {
            if (o == this) continue;
            float d = GlobalPosition.DistanceTo(o.GlobalPosition);
            if (d <= 0.0001f) continue;

            if (d < RadiusSeparation)
            {
                Vector2 diff = (GlobalPosition - o.GlobalPosition).Normalized() / d;
                steer += diff; total++;
                if (d < MinSeparation)
                    steer += (GlobalPosition - o.GlobalPosition).Normalized() * (MinSeparation - d);
            }
        }
        if (total > 0)
        {
            steer /= total;
            Vector2 desired = steer.Normalized() * TopSpeed;
            return (desired - _vel).LimitLength(TopSteer);
        }
        return Vector2.Zero;
    }

    private Vector2 Alignment(List<Agent> others)
    {
        Vector2 avgVel = Vector2.Zero; int total = 0;
        foreach (var o in others)
        {
            if (o == this) continue;
            float d = GlobalPosition.DistanceTo(o.GlobalPosition);
            if (d < RadiusAlignment)
            {
                avgVel += o._vel;
                total++;
            }
        }
        if (total > 0)
        {
            avgVel /= total;
            avgVel = avgVel.Normalized() * TopSpeed;
            Vector2 steer = avgVel - _vel;
            return steer.LimitLength(TopSteer);
        }
        return Vector2.Zero;
    }

    private Vector2 Cohesion(List<Agent> others)
    {
        Vector2 avgPos = Vector2.Zero; int total = 0;
        foreach (var o in others)
        {
            if (o == this) continue;
            float d = GlobalPosition.DistanceTo(o.GlobalPosition);
            if (d < RadiusCohesion)
            {
                avgPos += o.GlobalPosition;
                total++;
            }
        }
        if (total > 0)
        {
            avgPos /= total;
            return Seek(avgPos);
        }
        return Vector2.Zero;
    }

    private Vector2 Seek(Vector2 target)
    {
        Vector2 desired = (target - GlobalPosition).Normalized() * TopSpeed;
        Vector2 steer = desired - _vel;
        return steer.LimitLength(TopSteer);
    }

    private List<Agent> GetNeighbors()
    {
        var list = new List<Agent>();
        foreach (Node n in GetParent().GetChildren())
            if (n is Agent a && a != this) list.Add(a);
        return list;
    }

    private void ApplyForce(Vector2 f) => _acc += f;

    // touche le sol 
    private void ForceUpOnFloorHit()
    {
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var col = GetSlideCollision(i);
            Vector2 n = col.GetNormal();
            bool isFloor = n.Y < -FloorNormalDot;

            if (col.GetCollider() is CollisionObject2D co)
            {
                if ((co.CollisionLayer & GroundMask) == 0) continue;
            }

            if (isFloor)
            {
                float xJitter = Mathf.Clamp(_rng.RandfRange(-UpwardSpread, UpwardSpread), -1f, 1f);
                Vector2 dirUp = new Vector2(xJitter, -1f).Normalized();
                float speed = Mathf.Max(_vel.Length(), UpwardMinSpeed);

                if (_rng.Randf() < 0.5f)
                    dirUp.X = -dirUp.X;

                _vel = (dirUp * speed).LimitLength(TopSpeed);
                Velocity = _vel;

                GlobalPosition += Vector2.Up * LiftAfterHit;
                MoveAndSlide();
                break;
            }
        }
    }

    //Limites camera
    private void ClampToCameraBounds()
    {
        Vector2 vp = GetViewportRect().Size;
        Vector2 center;
        Vector2 half;

        if (UseCameraBounds && (_cam != null))
        {
            center = _cam.GetScreenCenterPosition();
            half   = _cam.Zoom * vp * 0.5f;
        }
        else
        {
            // fallback : viewport brut
            center = vp * 0.5f;
            half   = vp * 0.5f;
        }

        float left   = center.X - half.X;
        float right  = center.X + half.X;
        float top    = center.Y - half.Y;
        float bottom = center.Y + half.Y;

        Vector2 p = GlobalPosition;

        // GAUCHE/DROITE : inverser X
        if (p.X < left)
        {
            p.X = left;
            if (_vel.X < 0f) _vel.X = Mathf.Abs(_vel.X);   // vers la droite
        }
        else if (p.X > right)
        {
            p.X = right;
            if (_vel.X > 0f) _vel.X = -Mathf.Abs(_vel.X);  // vers la gauche
        }

        // HAUT/BAS : inverser Y
        if (p.Y < top)
        {
            p.Y = top;
            if (_vel.Y < 0f) _vel.Y = Mathf.Abs(_vel.Y);   // vers le bas
        }
        else if (p.Y > bottom)
        {
            p.Y = bottom;
            if (_vel.Y > 0f) _vel.Y = -Mathf.Abs(_vel.Y);  // vers le haut
        }

        GlobalPosition = p;
        Velocity = _vel;
    }

    // Camera
    private Camera2D ResolveCamera()
    {
        var vcam = GetViewport().GetCamera2D();
        if (vcam != null) return vcam;

        return GetTree().Root.FindChild("Camera2D", recursive: true, owned: false) as Camera2D;
    }

    // Collisions : bullet / canon
    private void OnArea2DBodyEntered(Node2D body)
    {
        if (body.IsInGroup("bullets"))
        {
            // La bullet détruit cet agent ; _ExitTree() s’occupera du respawn
            QueueFree();
        }
        else if (body is Cannon)
        {
            QueueFree();
        }
    }

    // Respawn 1-pour-1 à la mort 
    public override void _ExitTree()
    {
        var tree = GetTree();
        if (tree == null || tree.Root == null) return;

        var gm = GameManager.Instance;
        if (gm != null && GodotObject.IsInstanceValid(gm))
            gm.CallDeferred("RespawnAgent"); // safe
    }
}
