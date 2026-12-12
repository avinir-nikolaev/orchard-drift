using UnityEngine;
using UnityEngine.Profiling;
using System;
using System.IO;
using System.Globalization;

public sealed class Trial : MonoBehaviour
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    const int Warmup = 180;
    const int Frames = 900;
    readonly double[] dt = new double[Frames];
    readonly long[] bytes = new long[Frames];
    int step;
    double last;
    string output;
    public Island island;

    void Awake()
    {
        if (!Array.Exists(Environment.GetCommandLineArgs(), s => s == "-orchardBenchmark"))
        {
            enabled = false;
            return;
        }
        output = Path.Combine(Application.dataPath, "..", "trial.csv");
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
    }

    void LateUpdate()
    {
        int i = step++ - Warmup;
        double now = Time.realtimeSinceStartupAsDouble;
        if (i >= 0 && i < Frames)
        {
            dt[i] = (now - last) * 1000;
            bytes[i] = Profiler.GetTotalAllocatedMemoryLong();
        }
        last = now;
        if (i < Frames)
        {
            island.Pose(step / 60f, step * .4f);
            return;
        }
        using (var writer = new StreamWriter(output))
        {
            writer.WriteLine("frame,ms,unity_allocated_bytes");
            for (int k = 0; k < Frames; k++)
                writer.WriteLine($"{k},{dt[k].ToString("F6",CultureInfo.InvariantCulture)},{bytes[k]}");
        }
        File.WriteAllLines(output + ".txt", new[] {SystemInfo.graphicsDeviceName,
            SystemInfo.processorType, Screen.width + "x" + Screen.height, Application.unityVersion});
        enabled = false;
        Application.Quit();
    }
#else
    public Island island;
#endif
}
