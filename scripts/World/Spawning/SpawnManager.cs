using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Systems;
using dot_battle_signal_bus.scripts.Utils;
using Godot;
using Godot.Collections;

public partial class SpawnManager : Node2D
{
    //map
    [Export] public Array<Node2D> GameObjects;

    private GridManager _gridManager;
    private dot_battle_signal_bus.scripts.Homm.AdventureSites Sites => GetNodeOrNull<dot_battle_signal_bus.scripts.Homm.AdventureSites>("../../Objects");
    private AStarGrid2D _grid;
    private bool _hasBeenPlaced;
    private GridPathfinding _pathfinding;


    public override void _Ready()
    {
        // Initialize the game state, load resources, etc.
        GD.Print("SpawnManager is ready.");
        SignalBus.Instance.WorldInitialized += OnWorldInitialized;

        _gridManager = GetNode<GridManager>("/root/Main/GameWorld/Map");
        _grid = _gridManager.GetGrid();
        _pathfinding = GetNode<GridPathfinding>("/root/Main/GameWorld/GridPathfinding");

    }

    private void OnWorldInitialized()
    {
        if (GameObjects == null || GameObjects.Count == 0)
        {
            GD.PrintErr("No game objects assigned to SpawnManager!");
            return;
        }

        GD.Print($"spawnmanager getting objects to spawn, number of nodes: {GameObjects.Count}");
        // Connect signals or set up initial game state
        
        
        foreach (var node in GameObjects)
        {
            var children = node.GetChildren();
            GD.Print($"dealing with node {node.Name}, number of children: {children.Count}");
            foreach (var area in children)
            {
                GD.Print($"dealing with gameObject {area.Name}");

                GD.Print($"Spawn child: {area.GetPath()} | managed type: {area.GetType().FullName} | script: {area.GetScript()}");
                ScalePlayerToCellSize((BaseGameObject)area);
                PlacePlayerRandomly((BaseGameObject)area);
            }

        }
    }

    public bool TryRecruit(Vector2I town, PackedScene scene, dot_battle_signal_bus.scripts.Actors.Units.UnitData data)
    {
        if (scene == null || data == null || !_grid.Region.HasPoint(town)) return false;
        for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            var cell = town + new Vector2I(x, y);
            if (cell == town || !_grid.Region.HasPoint(cell) || _grid.IsPointSolid(cell) || Sites?.IsSite(cell) == true ||
                _gridManager.OccupiedCells.ContainsValue(cell)) continue;

            var recruit = scene.Instantiate<BaseUnit>();
            recruit.UnitTeam = BaseGameObject.Team.Player;
            recruit.UnitName = string.IsNullOrWhiteSpace(data.UnitName) ? "Warrior" : data.UnitName;
            recruit.Data = data;
            recruit.GridPosition = cell;
            recruit.Position = Utils.GridToWorld(cell, _gridManager.CellSize);
            recruit._hasBeenPlaced = true;
            GetNode<Node2D>("../../Units").AddChild(recruit, true);
            ScalePlayerToCellSize(recruit);
            _gridManager.RegisterUnitOnCell(cell, recruit);
            return true;
        }
        return false;
    }

    private void ScalePlayerToCellSize(Area2D area)
    {
        GD.Print($"area {area.Name} is of type  {area.GetType()}");

        BaseGameObject gameObject;


        //check if area is null 
        if (area == null)
        {
            GD.PrintErr("Area2D is null, cannot scale.");
            return;
        }

        GD.Print($"scaling area {area.Name} to cell size { _gridManager.GetCellSize()}");

        gameObject = area as BaseGameObject;

        if (gameObject is BaseUnit unit)
        {
            if (gameObject.Portrait == null && unit.Portrait != null)
                gameObject.Portrait = unit.Portrait;

            gameObject.Portrait.Texture = unit.GetActiveTexture();
        }

        if (gameObject.Portrait?.Texture == null)
        {
            GD.PrintErr($"SpawnManager: '{gameObject.Name}' has no portrait texture " +
                        $"(missing UnitData?). Skipping scale.");
            return;
        }

        GD.Print($"portrait size before scaling: {gameObject.Portrait.Size}, scale: {gameObject.Portrait.Scale}");

        // 1. Setup the TextureRect for scaling (do this once)
        gameObject.Portrait.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        gameObject.Portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;


        //TODO use either race or some other resource to generate from instead of team sprites?
        gameObject.Portrait.PivotOffset = gameObject.Portrait.Texture.GetSize() / 2;

        float scaleFactor = (float)_gridManager.GetCellSize() / gameObject.Portrait.Texture.GetWidth();

        gameObject.Portrait.Scale = new Vector2(scaleFactor, scaleFactor); // Reset scale to ensure CustomMinimumSize is used
        GD.Print($"Scaled portrait for {gameObject.Name} to fit cell size {_gridManager.GetCellSize()}, current scale is {gameObject.Portrait.Scale}, and size {gameObject.Portrait.Size}");

        gameObject.CollisionShape = gameObject.GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
        // Access the actual shape resource (assuming it's a CircleShape2D)
        GD.Print($"gameObject {gameObject.Name} has collision shape {gameObject.CollisionShape.Shape.GetType()}");
        if (gameObject.CollisionShape.Shape is CircleShape2D circle)
        {
            GD.Print($"Scaling collision shape for {gameObject.Name} to fit cell size {_gridManager.GetCellSize()}");
            // Make it unique so we don't scale every object using this resource
            CircleShape2D uniqueShape = (CircleShape2D)circle.Duplicate();
            gameObject.CollisionShape.Shape = uniqueShape;

            // Set radius to half the cell size
            uniqueShape.Radius = _gridManager.GetCellSize() / 2.0f;
        }
        GD.Print($"Finished scaling area {area.Name} to cell size {_gridManager.GetCellSize()}");   


        ////// check for which type and cast it as such
        ////if (area is BaseUnit)
        ////{
        ////    var player = area as BaseUnit;
        ////    gameObject.Portrait = player.Portrait;
        ////    gameObject.CollisionShape = player.CollisionShape;
        ////}
        ////else if (area is Chest)
        ////{
        ////    var chest = area as Chest;
        ////    gameObject.Portrait = chest.Portrait;
        ////    gameObject.CollisionShape = chest.CollisionShape;
        ////}
        ////else
        ////{
        ////    GD.PrintErr($"Area2D {area.Name} is not a BaseUnit or Player, cannot scale.");
        ////    return;
        ////}
        ////gameObject.Portrait = gameObject.GetSprite();

        ////GD.Print($"Scaling player {gameObject.Name} to CellSize: {_gridManager.GetCellSize()}, current size is {gameObject.Portrait.Scale} in game manager");
        ////// Scale sprite (if texture isn't already CellSize x CellSize)
        ////float scaleFactor = (float)_gridManager.GetCellSize() / gameObject.Portrait.Texture.GetWidth();
        ////gameObject.Portrait.Scale = new Vector2(scaleFactor, scaleFactor);
        ////GD.Print($"player {this.Name} scaled to size {gameObject.Portrait.Scale} in game manager");

        // Resize CircleShape2D radius to half of CellSize (for tight fit)
        //var circleShape = (CircleShape2D)gameObject.CollisionShape.Shape;
        //circleShape.Radius = _gridManager.GetCellSize() / 2.0f;
    }

    private void PlacePlayerRandomly(Area2D area)
    {
        BaseGameObject gameObject;

        GD.Print($"placing area {area.Name}");
        //check if area is null 
        if (area == null)
        {
            GD.PrintErr("Area2D is null, cannot scale player.");
            return;
        }

        gameObject = area as BaseGameObject;
        // check for which type and cast it as such

        if (!gameObject._hasBeenPlaced)
        {
            GD.Print($"Placing gameObject {gameObject.Name} randomly on the grid, current position {gameObject.Position}. in spawn manager");
            // Get a random walkable position from the pathfinding system
            gameObject.Position = Vector2.Zero;
            for (int attempt = 0; attempt < 64; attempt++)
            {
                var candidate = _pathfinding.GetRandomWalkablePosition(_gridManager.GetWalkableGrid());
                var cell = Utils.WorldToGrid(candidate, _gridManager.CellSize);
                if (candidate == Vector2.Zero || Sites?.IsSite(cell) == true || _gridManager.OccupiedCells.ContainsValue(cell)) continue;
                gameObject.Position = candidate;
                break;
            }
            if (gameObject.Position == Vector2.Zero)
            {
                GD.PrintErr("No valid walkable position found!");
                return;
            }
            if (_gridManager.IsCellOccupied(gameObject.Position) != null)
                return;
            GD.Print($"gameObject {gameObject.Name} placed at position {gameObject.Position} on the grid.");
            _hasBeenPlaced = true;
            _gridManager.RegisterUnitOnCell(Utils.WorldToGrid(gameObject.Position, _gridManager.GetCellSize()), gameObject);
        }

    }
}
