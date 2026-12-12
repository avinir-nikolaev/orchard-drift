using System;
using System.Collections;
using UnityEngine;
using Unity.Entities;
using UnityEngine.AddressableAssets;
using Drift;

public sealed class Tidebound : MonoBehaviour
{
    public Island island;
    public TextMesh score, order, help, cargo;
    public Transform[] stops;
    public Renderer[] signals;
    public Renderer[] loads;
    public Transform[] pennants;
    public Material[] palette;
    public Renderer fish;
    public Mesh fishMesh;
    readonly string[] names = { "Dock", "Apple", "Pear", "Plum" };
    readonly Route[] routes = new Route[2];
    readonly Matrix4x4[] shoalDraw = new Matrix4x4[512];
    World sea;
    public Shoal School { get; private set; }
    public Voyage State { get; private set; }
    HarbourLink link;
    float elapsed, updateAt;
    Move left, right;
    bool ready;
    string notice;
    float until;
    int guestInputs;
    bool smoke;
    float started;
    bool rendered;
    Route Rules => routes[State.season-1];

    public static string Option(string flag, string fallback = null)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, flag);
        return index >= 0 && index+1 < args.Length ? args[index+1] : fallback;
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        Application.targetFrameRate = 60;
        for (int i=0; i<2; i++)
        {
            string key = i == 0 ? "route/lagoon" : "route/gale";
            var handle = Addressables.LoadAssetAsync<TextAsset>(key);
            yield return handle;
            try
            {
                if (handle.Result == null)
                {
                    help.text = "Route bundle missing   /   rebuild Addressables";
                    yield break;
                }
                routes[i] = JsonUtility.FromJson<Route>(handle.Result.text);
                routes[i].Validate();
                Debug.Log("ROUTE OK " + routes[i].title);
            }
            finally { Addressables.Release(handle); }
        }
        sea = new World("Tidebound simulation");
        School = sea.GetOrCreateSystemManaged<Shoal>();
        State = Voyage.Begin(routes[0]);
        ready = true;
        started = Time.realtimeSinceStartup;
        string mode = Option("-crew");
        smoke = Option("-testCrew") == "yes";
        if (mode == "host" || mode == "join") Connect(mode == "host");
        if (Option("-shoalTrial") == "yes") GetComponent<ShoalTrial>().Begin(this);
        Redraw();
    }

    void Connect(bool host)
    {
        link?.Dispose();
        link = null;
        try
        {
            link = new HarbourLink(host, Option("-address","127.0.0.1"));
            if (host) State = Voyage.Begin(Rules, State.season);
        }
        catch (Exception e) { Local(e); }
    }

    void Local(Exception e)
    {
        link?.Dispose();
        link = null;
        notice = e == null ? "Local crew" : "Connection unavailable   /   local crew";
        until = Time.unscaledTime + 3;
        if (e != null) Debug.LogWarning(e.Message);
    }

    Move Controls(KeyCode ccw, KeyCode cw, KeyCode use)
    {
        if (Input.GetKeyDown(ccw)) return Move.Left;
        if (Input.GetKeyDown(cw)) return Move.Right;
        if (Input.GetKeyDown(use)) return Move.Use;
        return Move.None;
    }

    void Update()
    {
        if (!ready || GetComponent<ShoalTrial>().Running) return;
        if (Input.GetKeyDown(KeyCode.H)) Connect(true);
        if (Input.GetKeyDown(KeyCode.J)) Connect(false);
        if (Input.GetKeyDown(KeyCode.L)) Local(null);
        bool guest = link?.Guest == true;
        if (!guest && Input.GetKeyDown(KeyCode.R)) State = Voyage.Begin(Rules,State.season);
        if (!guest && Input.GetKeyDown(KeyCode.Tab))
        {
            int next = 3-State.season;
            State = Voyage.Begin(routes[next-1],next);
        }
        Move a = Controls(KeyCode.A, KeyCode.D, KeyCode.E);
        Move b = Controls(KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Space);
        if (a != 0) left = a;
        if (b != 0) right = b;
        elapsed = Mathf.Min(.25f,elapsed + Time.unscaledDeltaTime);
        try
        {
            while (elapsed >= 1f/Voyage.Hz)
            {
                elapsed -= 1f/Voyage.Hz;
                if (guest)
                {
                    State = link.Receive(State);
                    Move cmd = right != 0 ? right : left;
                    if (smoke && State.tick >= 8*(guestInputs+1) && guestInputs<4)
                    {
                        cmd = TestInput(guestInputs++);
                        Debug.Log("GUEST INPUT " + cmd);
                    }
                    link.Send(cmd);
                }
                else
                {
                    if (link != null)
                    {
                        right = link.PollHost();
                        if (link.Fresh && smoke) State = Voyage.Begin(Rules,State.season);
                    }
                    if (smoke && link?.Connected == true && State.tick % 8 == 0)
                        left = TestInput(State.tick/8);
                    if (link == null || link.Connected) State.Step(Rules,left,right);
                    link?.Publish(State);
                }
                left = right = Move.None;
                School.Update();
                if (smoke && State.tick>=44 && State.actions[0]>=4 && State.actions[1]>=4)
                {
                    Debug.Log($"COOP PASS {State.actions[0]} {State.actions[1]} {State.score} {State.bank[1]}");
                    smoke = false;
                    Invoke(nameof(ExitSmoke), guest ? 1f : .7f);
                }
            }
        }
        catch (Exception e) { Local(e); }
        if (smoke && Time.realtimeSinceStartup-started>35) { Debug.LogError("COOP TIMEOUT"); Application.Quit(2); }
        Present(Time.time);
    }

    void ExitSmoke() => Application.Quit();

    static Move TestInput(int i) => i==0 ? Move.Right : i==1 || i==3 ? Move.Use : i==2 ? Move.Left : Move.None;

    public void Present(float t)
    {
        island.Pose(t, 25);
        var cam = island.view;
        cam.orthographicSize = Mathf.Max(10.2f, 12.8f/cam.aspect);
        cam.transform.rotation = Quaternion.Euler(46,25,0);
        cam.transform.position = Vector3.up * .7f - cam.transform.forward * 26;
        for (int i=0;i<2;i++)
        {
            float angle = State.position[i]*Mathf.PI/4;
            var boat = island.boats[i];
            float distance = i==0 ? 7.6f : 8.95f;
            var target = new Vector3(Mathf.Sin(angle)*distance,.22f+.06f*Mathf.Sin(t*2+i),-Mathf.Cos(angle)*distance);
            boat.position = rendered ? Vector3.Lerp(boat.position,target,.32f) : target;
            boat.rotation = Quaternion.Euler(0,-22,4*Mathf.Sin(t*2+i));
            pennants[i].localRotation = Quaternion.Euler(0,12*Mathf.Sin(t*4+i),0);
            loads[i].enabled = State.cargo[i]!=0;
            loads[i].sharedMaterial = palette[State.cargo[i]];
        }
        rendered = true;
        DrawSchool();
        if (Time.unscaledTime>=updateAt) { Redraw(); updateAt = Time.unscaledTime+.1f; }
    }

    void DrawSchool()
    {
        for(int i=0;i<shoalDraw.Length;i++)
        {
            var f=School.At(i*4);
            float a=f.position.x*(Mathf.PI*2/4096);
            float r=8.8f+f.position.y*.0022f;
            var p=new Vector3(Mathf.Sin(a)*r,.05f,-Mathf.Cos(a)*r);
            float size=.07f+.008f*Mathf.Min(15,f.neighbours);
            shoalDraw[i]=Matrix4x4.TRS(p,Quaternion.Euler(0,-a*Mathf.Rad2Deg,0),new Vector3(size,.04f,.052f));
        }
        Graphics.RenderMeshInstanced(new RenderParams(fish.sharedMaterial),fishMesh,0,shoalDraw);
    }

    void Redraw()
    {
        var s=State;
        for(int i=0;i<8;i++)
        {
            int kind = Rules.ports[i];
            signals[i].sharedMaterial = palette[s.storm==i ? 5 : s.ripeAt[i]>s.tick ? 4 : kind];
        }
        string mode = link == null ? "LOCAL" : link.Guest ? "P2" : link.Connected ? "P1" : "WAITING";
        score.text=$"{Rules.title.ToUpperInvariant()}    /    {mode}    /    {s.delivered} OF {Rules.quota}    /    {s.score} PTS    /    {Rules.duration-s.tick/20}s";
        order.text = s.finished ? (s.won ? "DELIVERED    /    R to replay" : "TIME UP    /    R to retry") :
            $"Deliver {names[s.target]}   /   {(s.expires-s.tick+19)/20}s   /   x{Math.Min(5,s.chain+1)}";
        string hold(int n) => n==0 ? "empty" : names[n];
        cargo.text=$"Red   {hold(s.cargo[0])}      /      White   {hold(s.cargo[1])}      /      Store   {s.bank[1]} · {s.bank[2]} · {s.bank[3]}";
        help.text=Time.unscaledTime<until ? notice : "A D E   /   Arrows Space      H host   J join   L local   Tab route";
    }

    void OnDestroy()
    {
        link?.Dispose();
        if (sea != null && sea.IsCreated) sea.Dispose();
    }
}

