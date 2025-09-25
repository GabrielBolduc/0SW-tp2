using Godot;
using System.Collections.Generic;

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

    [Export] public float SpawnMinSeparation { get; set; } = 56f;
    [Export] public int   SpawnMaxTries { get; set; } = 40;        

    private Node2D _mobs;
    private Camera2D _cam;
    private readonly RandomNumberGenerator _rng = new();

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

        _rng.Randomize();

        // entre MinAgents et MaxAgents
        int count = _rng.RandiRange(MinAgents, MaxAgents);
        for (int i = 0; i < count; i++)
            SpawnAgent(avoidOverlap: true, isRespawn:false);
    }

    private void SpawnAgent(bool avoidOverlap, bool isRespawn)
    {
        if (_mobs == null || AgentScene == null) return;

        // Calcule le rectangle visible
        Vector2 vp     = GetViewportRect().Size;
        Vector2 center = _cam != null ? _cam.GetScreenCenterPosition() : vp * 0.5f;
        Vector2 half   = (_cam != null ? _cam.Zoom : Vector2.One) * vp * 0.5f;

        float leftX   = center.X - half.X + XMargin;
        float rightX  = center.X + half.X - XMargin;

        float topInsetInit   = 5f;
        float edgeInsetInit  = 5f;
        float topInsetResp   = 32f;
        float edgeInsetResp  = 32f;

        float topY    = center.Y - half.Y + (isRespawn ? topInsetResp  : topInsetInit);
        float bottomY = center.Y + half.Y - (isRespawn ? edgeInsetResp : edgeInsetInit);

        List<Vector2> existing = new();
        foreach (Node n in _mobs.GetChildren())
            if (n is Node2D n2) existing.Add(n2.GlobalPosition);

        Vector2 chosen;
        bool ok = FindFreeSpawnPoint(leftX, rightX, topY, bottomY, avoidOverlap ? SpawnMinSeparation : 0f, SpawnMaxTries, existing, out chosen);

        if (!ok)
        {
            // Fallback si zone trop dense : on spawn quand même
            chosen = new Vector2(
                _rng.RandfRange(leftX - ExtraRandomX, rightX + ExtraRandomX),
                _rng.RandfRange(topY, bottomY)
            );
        }

        var agent = AgentScene.Instantiate<CharacterBody2D>();
        _mobs.AddChild(agent);
        agent.GlobalPosition = chosen;
    }

    private bool FindFreeSpawnPoint(
        float leftX, float rightX, float topY, float bottomY,
        float minSeparation, int maxTries,
        List<Vector2> occupied, out Vector2 result)
    {
        float min2 = minSeparation * minSeparation;

        for (int t = 0; t < maxTries; t++)
        {
            float x = _rng.RandfRange(leftX - ExtraRandomX, rightX + ExtraRandomX);
            float y = _rng.RandfRange(topY, bottomY);
            Vector2 p = new(x, y);

            bool far = true;
            if (minSeparation > 0f)
            {
                foreach (var q in occupied)
                {
                    if (p.DistanceSquaredTo(q) < min2)
                    {
                        far = false;
                        break;
                    }
                }
            }

            if (far)
            {
                result = p;
                return true;
            }
        }

        result = default;
        return false;
    }

    public void RespawnAgent()
    {
        SpawnAgent(avoidOverlap: true, isRespawn:true);
    }

    /// Reset complet 
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("restart"))
        {
            GetTree().ReloadCurrentScene();
        }
    }
}
