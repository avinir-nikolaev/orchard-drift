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
    RenderTexture target;
    Texture2D probe;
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
        target = new RenderTexture(Screen.width, Screen.height, 24);
        island.view.enabled = false;
        island.view.targetTexture = target;
        probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
        Application.targetFrameRate = -1;
    }

    void LateUpdate()
    {
        int i = step++ - Warmup;
        island.Pose(step / 60f, step * .4f);
        island.view.Render();
        RenderTexture.active = target;
        probe.ReadPixels(new Rect(target.width / 2, target.height / 2, 1, 1), 0, 0);
        RenderTexture.active = null;
        double now = Time.realtimeSinceStartupAsDouble;
        if (i >= 0 && i < Frames)
        {
            dt[i] = (now - last) * 1000;
            bytes[i] = Profiler.GetTotalAllocatedMemoryLong();
        }
        last = now;
        if (i < Frames) return;
        var proof = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        RenderTexture.active = target;
        proof.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        File.WriteAllBytes(output + ".png", proof.EncodeToPNG());
        RenderTexture.active = null;
        using (var writer = new StreamWriter(output))
        {
            writer.WriteLine("frame,ms,unity_allocated_bytes");
            for (int k = 0; k < Frames; k++)
                writer.WriteLine($"{k},{dt[k].ToString("F6",CultureInfo.InvariantCulture)},{bytes[k]}");
        }
        File.WriteAllLines(output + ".txt", new[] {SystemInfo.graphicsDeviceName,
            SystemInfo.processorType, target.width + "x" + target.height, Application.unityVersion});
        enabled = false;
        Application.Quit();
    }
#else
    public Island island;
#endif
}

