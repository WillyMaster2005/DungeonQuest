using System;
using UnityEngine;

public struct AgentStepData
{
    public Vector3 position;
    public float reward;
    public bool isTraining;
    public bool reachedGoal;
    public bool invalidAction;
}

public struct EpisodeResult
{
    public int episodeNumber;
    public float totalReward;
    public int steps;
    public float explorationRate;
    public bool reachedGoal;
}

public struct LevelResult
{
    public string levelId;
    public bool success;
    public int totalEpisodes;
}

public static class GameEvents
{
    public static event Action<AgentStepData> AgentStepped;
    public static event Action<EpisodeResult> EpisodeEnded;
    public static event Action<LevelResult> LevelCompleted;
    public static event Action<Vector3> InvalidActionAttempted;
    public static event Action<Vector3> TargetReached;

    public static void RaiseAgentStepped(AgentStepData data) => AgentStepped?.Invoke(data);
    public static void RaiseEpisodeEnded(EpisodeResult data) => EpisodeEnded?.Invoke(data);
    public static void RaiseLevelCompleted(LevelResult data) => LevelCompleted?.Invoke(data);
    public static void RaiseInvalidActionAttempted(Vector3 position) => InvalidActionAttempted?.Invoke(position);
    public static void RaiseTargetReached(Vector3 position) => TargetReached?.Invoke(position);
}
