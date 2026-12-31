// TurnManager.cs
using Godot;
using dot_battle_signal_bus.scripts.Utils;
using System.Collections.Generic;


namespace dot_battle_signal_bus.scripts;


public partial class TurnManager : Node
{
    // Turn phases
    public enum GameState { Initializing, PlayerTurn, EnemyTurn, Transitioning }

    [Signal] public delegate void StateChangedEventHandler(GameState newState);
    [Signal] public delegate void TurnChangedEventHandler(int turnNumber);

    private GameState _currentState = GameState.Initializing;
    private int _turnCount = 1;

    public GameState CurrentState => _currentState;
    public int TurnCount => _turnCount;




    private static TurnManager _instance;
    public static TurnManager Instance => _instance;

    public void LoadSaveData(int turnCount, GameState state)
    {
        _turnCount = turnCount;
        ChangeState(state);   // emits StateChanged so listeners resync
        EmitSignal(SignalName.TurnChanged, _turnCount);
    }

    public override void _Ready()
    {

         // To register the singleton in Godot's autoload:
        if (_instance == null)
        {
            _instance = this;
        }
        else
        {
            QueueFree(); // Ensure only one instance exists
        }

        GD.Print("TurnManager ready. Current state: " + _currentState);
        // Give the world time to load units
        CallDeferred(nameof(StartGame));
    }

    private void StartGame()
    {
        GD.Print("Game Starting...");
        ChangeState(GameState.PlayerTurn);
    }

    public void ChangeState(GameState newState)
    {
        _currentState = newState;
        EmitSignal(SignalName.StateChanged, (int)newState);

        switch (newState)
        {
            case GameState.PlayerTurn:
                GD.Print("Player's move!");
                break;
            case GameState.EnemyTurn:
                StartEnemyAI();
                break;
        }
    }

    private async void StartEnemyAI()
    {
        var map = GetNodeOrNull<GridManager>("/root/Main/GameWorld/Map");
        int turn = _turnCount;
        try
        {
            await ToSignal(GetTree().CreateTimer(1.0f), "timeout");
            if (_currentState == GameState.EnemyTurn && turn == _turnCount && IsInstanceValid(map) && map.IsInsideTree())
                new AdventureAi(map).RunTurn();
        }
        finally
        {
            if (_currentState == GameState.EnemyTurn && turn == _turnCount) EndTurn();
        }
    }

    public void EndTurn()
    {
        if (_currentState == GameState.PlayerTurn)
        {
            ChangeState(GameState.EnemyTurn);
        }
        else
        {
            _turnCount++;
            ChangeState(GameState.PlayerTurn);
            EmitSignal(SignalName.TurnChanged, _turnCount);
            
        }
    }
}