using System;
using System.Collections;
using Survive.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ZombieMovementRegression
{
    private const string RunningKey = "Survive.ZombieMovementRegression.Running";
    private static IEnumerator _checks;
    private static int _lastFrame = -1;
    private static double _deadline;

    static ZombieMovementRegression()
    {
        if (SessionState.GetBool(RunningKey, false))
        {
            EditorApplication.update += CheckFrame;
            _deadline = EditorApplication.timeSinceStartup + 20;
        }
    }

    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        SessionState.SetBool(RunningKey, true);
        EditorApplication.EnterPlaymode();
    }

    private static void CheckFrame()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup < _deadline, "Timed out waiting for zombie movement.");
            if (!EditorApplication.isPlaying || _lastFrame == Time.frameCount)
            {
                return;
            }

            _lastFrame = Time.frameCount;
            _checks ??= CheckMovement();
            if (!_checks.MoveNext())
            {
                Debug.Log("Zombie movement regressions passed");
                Finish(0);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(1);
        }
    }

    private static IEnumerator CheckMovement()
    {
        var start = new Vector3(3f, 0f, 4f);
        var expectedStop = new Vector3(0f, 0f, 4f);
        var zombie = new GameObject("Zombie").AddComponent<ZombieMovement>();
        zombie.transform.position = start;

        int arrivals = 0;
        bool eventReportedArrival = false;
        zombie.Arrived += sender =>
        {
            ++arrivals;
            eventReportedArrival = sender == zombie && sender.HasArrived;
        };

        yield return null;
        yield return null;
        Require(zombie.transform.position.Equals(start) && !zombie.HasArrived && arrivals == 0,
            "An unassigned zombie must remain idle.");

        Transform stop = new GameObject("Barricade stop").transform;
        stop.position = new Vector3(expectedStop.x, expectedStop.y, 9f);
        zombie.SetStopPoint(stop);
        bool movedBeforeArrival = false;
        float previousX = start.x;
        while (!zombie.HasArrived)
        {
            Vector3 position = zombie.transform.position;
            Require(position.x >= expectedStop.x && position.x <= previousX && position.z == start.z,
                "The zombie must advance toward the stop without overshooting or changing Z.");
            Require(arrivals == 0, "Arrival must wait until the stop point is reached.");
            movedBeforeArrival |= position.x < start.x;
            previousX = position.x;
            yield return null;
        }

        Require(movedBeforeArrival && zombie.transform.position.Equals(expectedStop),
            "The zombie must travel and stop exactly at the assigned XY position.");
        Require(arrivals == 1 && eventReportedArrival, "The arrival event must report the arrived zombie once.");

        stop.position += Vector3.left;
        yield return null;
        yield return null;
        Require(zombie.HasArrived && arrivals == 1 && zombie.transform.position.Equals(expectedStop),
            "Moving the stop point after arrival must leave the zombie stopped.");

        stop.position = new Vector3(expectedStop.x, expectedStop.y, 12f);
        zombie.SetStopPoint(stop);
        Require(!zombie.HasArrived && arrivals == 1, "Assigning a stop point must reset arrival without raising the event.");
        yield return null;
        yield return null;
        Require(zombie.HasArrived && arrivals == 2 && eventReportedArrival && zombie.transform.position.Equals(expectedStop),
            "Reassignment at the zombie's current XY must trigger exactly one new arrival and preserve Z.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void Finish(int exitCode)
    {
        SessionState.EraseBool(RunningKey);
        EditorApplication.update -= CheckFrame;
        EditorApplication.Exit(exitCode);
    }
}
