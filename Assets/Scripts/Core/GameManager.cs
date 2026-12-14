
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        Victory,
        Defeat
    }

    public static GameManager Instance { get; private set; }

    public GameState CurrentState { get; private set; }

    public int CurrentWave { get; private set; }
    public int AliveEnemies => aliveEnemies;

    private readonly List<Team> registeredTeams = new();
    private readonly Dictionary<Health, Action> deathHandlers = new();

    private int alivePlayers;
    private int aliveEnemies;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Multiple GameManagers found!");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Time.timeScale = 1f;
        CurrentState = GameState.Playing;
        CurrentWave = 0;
    }

    private void Start()
    {
        RegisterExistingEntities();
    }

    private void Update()
    {
        if (CurrentState == GameState.Playing)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.anyKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().name
            );
        }
    }

    private void RegisterExistingEntities()
    {
        Team[] teams = FindObjectsByType<Team>(
            FindObjectsSortMode.None
        );

        foreach (Team team in teams)
        {
            RegisterEntity(team);
        }
    }

    public void RegisterEntity(Team team)
    {
        if (team == null || registeredTeams.Contains(team))
            return;

        Health health = team.GetComponent<Health>();

        if (health == null || health.IsDead)
            return;

        registeredTeams.Add(team);

        Action deathHandler = () => HandleEntityDeath(team, health);

        deathHandlers.Add(health, deathHandler);
        health.Died += deathHandler;

        switch (team.Type)
        {
            case TeamType.Player:
                alivePlayers++;
                break;

            case TeamType.Enemy:
                aliveEnemies++;
                break;
        }

        Debug.Log(
            $"Registered {team.name}. " +
            $"Player faction: {alivePlayers}. " +
            $"Enemy faction: {aliveEnemies}."
        );
    }

    private void HandleEntityDeath(Team team, Health health)
    {
        if (deathHandlers.TryGetValue(health, out Action handler))
        {
            health.Died -= handler;
            deathHandlers.Remove(health);
        }

        registeredTeams.Remove(team);

        if (CurrentState != GameState.Playing)
            return;

        switch (team.Type)
        {
            case TeamType.Player:
                alivePlayers--;
                break;

            case TeamType.Enemy:
                aliveEnemies--;
                break;
        }

        Debug.Log(
            $"Player faction: {alivePlayers} alive. " +
            $"Enemy faction: {aliveEnemies} alive."
        );

        if (alivePlayers <= 0)
        {
            EndGame(GameState.Defeat);
        }
    }

    public void SetCurrentWave(int wave)
    {
        CurrentWave = wave;
        Debug.Log($"Starting wave {wave}!");
    }

    private void EndGame(GameState result)
    {
        CurrentState = result;

        Debug.Log($"ИГРА ОКОНЧЕНА: {result}");

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 0f;
    }

    private void OnGUI()
    {
        if (CurrentState == GameState.Playing)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 42;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;

        string message =
            $"ИГРА ОКОНЧЕНА!\nВолн пройдено: {CurrentWave-1}\n\nНажмите любую клавишу";

        GUI.Label(
            new Rect(0, Screen.height / 2 - 100,
                Screen.width, 200),
            message,
            style
        );
    }

    private void OnDestroy()
    {
        foreach (var pair in deathHandlers)
        {
            if (pair.Key != null)
                pair.Key.Died -= pair.Value;
        }

        deathHandlers.Clear();

        if (Instance == this)
            Instance = null;
    }
}
