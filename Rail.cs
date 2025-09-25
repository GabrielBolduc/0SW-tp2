using Godot;

public partial class Rail : Node2D
{
    [Export] public NodePath APath { get; set; } = "A";
    [Export] public NodePath BPath { get; set; } = "B";
    [Export] public Color LineColor { get; set; } = new Color("7f8cff");
    [Export] public float LineWidth { get; set; } = 4f;

    private Marker2D _a;
    private Marker2D _b;
    private Line2D _line;

    public override void _Ready()
    {
        _a = GetNode<Marker2D>(APath);
        _b = GetNode<Marker2D>(BPath);
        _line = GetNodeOrNull<Line2D>("Line2D");
        if (_line == null)
        {
            _line = new Line2D();
            AddChild(_line);
        }
        _line.DefaultColor = LineColor;
        _line.Width = LineWidth;
        UpdateLine();
    }

    public override void _Process(double delta) => UpdateLine();

    private void UpdateLine()
    {
        if (_a == null || _b == null || _line == null) return;
        // Points en LOCAL car Line2D est enfant de Rail
        _line.Points = new Vector2[] { _a.Position, _b.Position };
    }

    public float GetY()     => _a != null ? _a.GlobalPosition.Y : GlobalPosition.Y;
    public float GetXMin()  => Mathf.Min(_a.GlobalPosition.X, _b.GlobalPosition.X);
    public float GetXMax()  => Mathf.Max(_a.GlobalPosition.X, _b.GlobalPosition.X);
}
