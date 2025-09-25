using Godot;

public partial class Bullet : Node2D
{
    [Export] public float Speed { get; set; } = 750f;
    [Export] public float Lifetime { get; set; } = 2f;
    [Export] public NodePath AreaPath { get; set; } = "Area2D";

    private Area2D _area;
    private float _t;

    public override void _Ready()
    {
        _area = GetNode<Area2D>(AreaPath);
        AddToGroup("bullets");
        // Abonnement au signal BodyEntered
        _area.BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        // avance vers l’avant (selon orientation donnée au spawn)
        GlobalPosition += GlobalTransform.X * Speed * (float)delta;

        // s’autodétruit après un temps
        _t += (float)delta;
        if (_t >= Lifetime)
            QueueFree();
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body.IsInGroup("mobs"))
        {
            body.QueueFree(); // détruit l’agent
        }

        QueueFree(); // détruit la bullet
    }
}
