using Godot;

public partial class GameManager : Node2D
{
    public static GameManager Instance { get; private set; }

    [Export] public PackedScene AgentScene { get; set; }
    [Export] public NodePath MobsPath { get; set; } = "Mobs";
    [Export] public NodePath CameraPath { get; set; } = "../Camera2D";

    [Export] public int MinAgents { get; set; } = 10;
    [Export] public int MaxAgents { get; set; } = 20;

    [Export] public float XMargin { get; set; } = 3f;
    [Export] public float ExtraRandomX { get; set; } = 100f;

    private Node2D _mobs;
    private Camera2D _cam;

    public override void _Ready()
    {
        Instance = this;
        _mobs = GetNodeOrNull<Node2D>(MobsPath);
        _cam  = GetNodeOrNull<Camera2D>(CameraPath);

        if (_mobs == null || AgentScene == null)
        {
            GD.PushError("[GM] Assigne AgentScene et MobsPath correctement.");
            return;
        }

        // Spawn initial : entre MinAgents et MaxAgents
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        int count = rng.RandiRange(MinAgents, MaxAgents);

        for (int i = 0; i < count; i++)
            SpawnAgent();
    }

    /// <summary>
    /// Crée un agent à une position aléatoire dans la zone visible de la caméra
    /// </summary>
    private void SpawnAgent()
    {
        if (_mobs == null || AgentScene == null) return;

        var rng = new RandomNumberGenerator();
        rng.Randomize();

        Vector2 vp     = GetViewportRect().Size;
        Vector2 center = _cam != null ? _cam.GetScreenCenterPosition() : vp * 0.5f;
        Vector2 half   = (_cam != null ? _cam.Zoom : Vector2.One) * vp * 0.5f;

        float leftX   = center.X - half.X + XMargin;
        float rightX  = center.X + half.X - XMargin;
        float topY    = center.Y - half.Y + 32f;   // un peu plus bas que le bord haut
        float bottomY = center.Y + half.Y - 32f;   // un peu plus haut que le bord bas

        var agent = AgentScene.Instantiate<CharacterBody2D>();
        _mobs.AddChild(agent);

        float x = rng.RandfRange(leftX - ExtraRandomX, rightX + ExtraRandomX);
        float y = rng.RandfRange(topY, bottomY);

        agent.GlobalPosition = new Vector2(x, y);
    }

    /// <summary>
    /// Appelé par Agent._ExitTree() pour respawn un seul agent après une mort
    /// </summary>
    public void RespawnAgent()
    {
        SpawnAgent();
    }

    /// <summary>
    /// Reset complet avec la touche "restart"
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("restart"))
        {
            GetTree().ReloadCurrentScene();
        }
    }
}
