using UnityEngine;
using UnityEngine.Profiling;
using System;
using System.IO;
using System.Globalization;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

// One executable, a fixed camera and identical seeded entities. Alternate the
// order so the first variant does not always pay the cost of warming the GPU.
public sealed class ShoalTrial : MonoBehaviour
{
    const int Warm = 40, Frames = 240, Runs = 6;
    public bool Running { get; private set; }
    Tidebound game;
    RenderTexture target;
    Texture2D pixel;
    readonly long[] total = new long[Frames * Runs];
    readonly long[] simulation = new long[Frames * Runs];
    readonly long[] memory = new long[Frames * Runs];
    readonly int[] expected = new int[Shoal.Count * (Warm + Frames)];
    int frame, run;
    string result;

    public void Begin(Tidebound view)
    {
        game=view;
        Application.targetFrameRate=-1;
        QualitySettings.vSyncCount=0;
        target=new RenderTexture(1280,720,24);
        game.island.view.targetTexture=target;
        game.island.view.enabled=false;
        pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
        result=Path.Combine(Application.dataPath,"..","comparison.csv");
        Running=true;
    }

    static bool Grid(int r) => r==1 || r==2 || r==5;

    void LateUpdate()
    {
        if (!Running) return;
        var school=game.School;
        if (frame==0)
        {
            school.ResetSchool();
            school.Indexed=Grid(run);
        }
        long start=Stopwatch.GetTimestamp();
        school.Update();
        long mid=Stopwatch.GetTimestamp();
        game.Present(frame/60f);
        game.island.view.Render();
        RenderTexture.active=target;
        pixel.ReadPixels(new Rect(640,360,1,1),0,0);
        RenderTexture.active=null;
        long stop=Stopwatch.GetTimestamp();
        if (frame>=Warm)
        {
            int k=run*Frames+frame-Warm;
            total[k]=stop-start;
            simulation[k]=mid-start;
            memory[k]=Profiler.GetTotalAllocatedMemoryLong();
        }
        // Compare every neighbour count, including warmup, outside the timer.
        for (int i=0;i<Shoal.Count;i++)
        {
            int index=frame*Shoal.Count+i;
            int n=school.At(i).neighbours;
            if (run==0) expected[index]=n;
            else if (expected[index]!=n)
            {
                Debug.LogError($"Mismatch at {run}/{frame}/{i}");
                Running=false;
                Application.Quit(3);
                return;
            }
        }
        if (++frame < Warm+Frames) return;
        frame=0;
        Debug.Log("PASS RUN "+run);
        if (++run<Runs) return;
        var screen=new Texture2D(1280,720,TextureFormat.RGB24,false);
        RenderTexture.active=target;
        screen.ReadPixels(new Rect(0,0,1280,720),0,0);
        RenderTexture.active=null;
        File.WriteAllBytes(result+".png",screen.EncodeToPNG());
        string Millis(long ticks) => (ticks*1000.0/Stopwatch.Frequency).ToString("F6",CultureInfo.InvariantCulture);
        using (var file=new StreamWriter(result))
        {
            file.WriteLine("run,variant,frame,ecs_ms,render_inclusive_ms,allocated_bytes");
            for(int k=0;k<total.Length;k++)
                file.WriteLine($"{k/Frames+1},{(Grid(k/Frames)?"grid":"pairs")},{k%Frames},{Millis(simulation[k])},{Millis(total[k])},{memory[k]}");
        }
        Debug.Log($"EQUIVALENCE OK {expected.Length*(Runs-1)}");
        Running=false;
        Application.Quit();
    }
}
