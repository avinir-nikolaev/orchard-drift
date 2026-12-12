using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using Random = UnityEngine.Random;

public static class BuildIsland
{
    const string Scene = "Assets/Drift.unity";
    const string Wood = "774138", Cream = "FFE5AD", Red = "EF5838";
    static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();

    static Transform Node(string name, Transform parent, float x, float y, float z)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = new Vector3(x,y,z);
        return t;
    }

    static Transform Form(Transform parent, string ink, float x, float y, float z,
                          float w, float h, float d, PrimitiveType kind = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(kind);
        go.name = ink;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x,y,z);
        go.transform.localScale = new Vector3(w,h,d);
        if (!paints.TryGetValue(ink, out var mat))
        {
            string file = "Assets/" + ink + ".mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (!mat)
            {
                mat = new Material(Shader.Find("Drift/Coast"));
                ColorUtility.TryParseHtmlString("#" + ink, out var color);
                mat.color = color;
                if (ink == "00AAFF") mat.SetFloat("_Water",1);
                AssetDatabase.CreateAsset(mat,file);
            }
            paints.Add(ink,mat);
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }
    static Transform Ball(Transform p,string c,float x,float y,float z,float s)
        => Form(p,c,x,y,z,s,s,s,PrimitiveType.Sphere);

    static TextMesh Label(Camera cam,string text)
    {
        var m = Node(text,cam.transform,0,0,2).gameObject.AddComponent<TextMesh>();
        m.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        m.GetComponent<Renderer>().sharedMaterial = m.font.material;
        m.fontSize = 84;
        m.anchor = TextAnchor.MiddleCenter;
        m.text = text;
        return m;
    }

    public static void Author()
    {
        paints.Clear();
        Random.InitState(17);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game = Node("Orchard",null,0,0,0).gameObject.AddComponent<Island>();
        game.gameObject.AddComponent<Trial>().island = game;
        var cam = game.view = Node("Harbour camera",null,0,0,0).gameObject.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        game.status = Label(cam,"ORCHARD DRIFT     /     6 RIPE     /     0 PICKED");
        game.hint = Label(cam,"LEFT   Harvest      /      RIGHT   +30s");
        game.labels = new[]{game.status,game.hint};
        var land = Node("Tidal garden",null,0,0,0);
        Form(land,"00AAFF",0,-.1f,0,100,.2f,100);
        Form(land,"FFBF75",0,.06f,0,10.7f,.16f,10.7f,PrimitiveType.Cylinder);
        Form(land,"91C952",0,.26f,0,9.65f,.17f,9.65f,PrimitiveType.Cylinder);
        for(int i=0;i<80;i++)
        {
            float a=i*.785398f/10;
            float r=Random.Range(4.8f,5.3f);
            float s=Random.Range(.28f,.85f);
            Form(land,i%4==0?"D18D65":"FFBF75",r*Mathf.Cos(a),.08f,r*Mathf.Sin(a),s,.42f,s).Rotate(7,i*31,8);
        }
        Form(land,"639B48",-.95f,.44f,1.44f,3.35f,.01f,2.64f,PrimitiveType.Cylinder);
        var tower = Node("Windmill",land,-1.3f,.43f,1.38f);
        Form(tower,Cream,0,1.47f,0,2.25f,1.5f,2.25f,PrimitiveType.Cylinder);
        for(int i=0;i<6;i++)
            Form(tower,i%2==0?Red:"CA3836",0,3.05f+i*.225f,0,2.91f-i*.46f,.13f,2.91f-i*.46f,PrimitiveType.Cylinder);
        Form(tower,Wood,0,.59f,-1.09f,.68f,1.2f,.2f);
        for(int j=0;j<8;j++)
        {
            var post=Node("Window",tower,0,0,0);
            post.Rotate(0,j*45,0);
            Form(post,"28415C",0,1.91f,-1.11f,.36f,.57f,.12f);
            Form(post,Wood,0,1.62f,-1.15f,.5f,.09f,.23f);
        }
        game.blades = Node("Sails",tower,0,2.98f,-1.57f);
        for(int i=0;i<4;i++)
        {
            var sail=Node("Linen",game.blades,0,0,0);
            sail.localRotation=Quaternion.Euler(0,0,90*i+30);
            Form(sail,Wood,0,1.13f,0,.115f,2.32f,.12f);
            Form(sail,"FFF4CF",.285f,1.46f,0,.47f,1.62f,.06f);
            Form(sail,Red,.285f,2.06f,-.04f,.47f,.17f,.035f);
        }
        Ball(game.blades,"FFC347",0,0,-.1f,.45f);
        for(int i=0;i<10;i++)
            Form(land,"FFD289",-1.3f+.08f*Mathf.Sin(i),.44f,-i*.44f,.87f,.035f,.39f).Rotate(0,Random.Range(-7,7),0);
        for(int i=0;i<11;i++)
            Form(land,i%2==0?"AB6842":"CA8853",-1.3f,.38f,-4.6f-i*.28f,1.48f,.18f,.25f);
        foreach(float x in new[]{-2f,-.6f})
        foreach(float z in new[]{-5f,-7.3f}) Form(land,Wood,x,.32f,z,.17f,.42f,.17f,PrimitiveType.Cylinder);
        game.trees=new Transform[6];
        game.apples=new Transform[6];
        float[] xs={-3.23f,-2.94f,.75f,2.76f,1.13f,2.96f};
        float[] zs={-.42f,-2.37f,-2.81f,-1.6f,-.43f,.86f};
        for(int i=0;i<6;i++)
        {
            var tree=game.trees[i]=Node("Apple tree "+i,land,xs[i],.45f,zs[i]);
            Form(tree,"559547",0,0,0,1.66f,.015f,1.55f,PrimitiveType.Cylinder);
            Form(tree,Wood,0,.59f,0,.27f,.62f,.27f,PrimitiveType.Cylinder);
            Ball(tree,"197961",0,1.24f,0,1.52f);
            Ball(tree,"41AB62",-.32f,1.49f,0,1.22f);
            Ball(tree,"80CB50",.16f,1.72f,.07f,1.07f);
            var fruit=game.apples[i]=Node("Ripe",tree,0,0,0);
            for(int j=0;j<9;j++)
            {
                float a=j*2*Mathf.PI/9;
                Ball(fruit,j%3==0?"FFAD27":"FF382D",.73f*Mathf.Sin(a),1.26f+.35f*(j%3),.73f*Mathf.Cos(a),.29f);
            }
        }
        for(int i=0;i<78;i++)
        {
            var p=Random.insideUnitCircle*4.5f;
            if (Mathf.Abs(p.x+1.3f)<.58f && p.y<0) continue;
            Form(land,i%4==0?"FFEB81":"69AF45",p.x,.5f,p.y,.095f,.19f,.095f).Rotate(15,i*31,19);
        }
        for(int i=0;i<14;i++)
        {
            float a=.35f+i*.16f;
            var f=Node("Fence",land,4.3f*Mathf.Cos(a),.43f,4.3f*Mathf.Sin(a));
            f.Rotate(0,-a*Mathf.Rad2Deg,0);
            Form(f,Cream,0,.39f,0,.15f,.74f,.15f);
            Form(f,Cream,0,.46f,0,.09f,.14f,.73f);
        }
        game.boats=new Transform[2];
        for(int i=0;i<2;i++)
        {
            var boat=game.boats[i]=Node("Dinghy",null,i==0?-5:6,.1f,i==0?-5:2);
            Form(boat,Wood,0,0,0,.86f,.28f,1.85f);
            Form(boat,"F59C58",0,.16f,0,.72f,.09f,1.72f);
            Form(boat,Wood,0,.92f,0,.075f,1.85f,.075f);
            for(int j=0;j<9;j++)
                Form(boat,i==0?Red:Cream,-.47f+j*.05f,.46f+j*.15f,0,.94f-j*.1f,.16f,.07f);
        }
        game.Pose(0,24);
        EditorSceneManager.SaveScene(scene,Scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        PlayerSettings.companyName="Avinir Nikolaev";
        PlayerSettings.productName="Orchard Drift";
        AssetDatabase.SaveAssets();
        Capture();
    }

    sealed class PreviewClock : Drift.IClock { public long Seconds { get; set; } }
    sealed class PreviewStore : Drift.IStore
    {
        public Drift.Snapshot Read() => new Drift.Snapshot { age = new int[6] };
        public void Write(Drift.Snapshot value) { }
    }

    public static void Capture()
    {
        EditorSceneManager.OpenScene(Scene);
        var game=Object.FindFirstObjectByType<Island>();
        Directory.CreateDirectory("../frames");
        var rt = new RenderTexture(800,480,24){antiAliasing=4};
        var tex = new Texture2D(800,480,TextureFormat.RGB24,false);
        game.view.targetTexture=rt;
        var clock = new PreviewClock();
        var orchard = new Drift.Orchard(clock, new PreviewStore(), 6);
        for(int i=0;i<60;i++)
        {
            game.Pose(i/12f,24+15*Mathf.Sin(i*Mathf.PI/30));
            for(int j=0;j<6;j++)
            {
                clock.Seconds = Mathf.Min(90,i*2);
                orchard.Tick();
                float progress=orchard.Age(j)/(float)Drift.Orchard.Season;
                game.trees[j].localScale=Vector3.one*(.32f+.68f*progress);
                game.apples[j].gameObject.SetActive(progress>=1);
            }
            game.status.text="ORCHARD DRIFT     /     GROWTH PREVIEW";
            game.hint.text="SEEDLING    /    "+Mathf.Min(90,i*2)+" SECONDS";
            game.view.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,800,480),0,0);
            tex.Apply();
            File.WriteAllBytes($"../frames/{i:00}.png",tex.EncodeToPNG());
        }
        game.view.targetTexture=null;
        RenderTexture.active=null;
        rt.Release();
    }

    public static void Player()
    {
        bool web=EditorUserBuildSettings.activeBuildTarget==BuildTarget.WebGL;
        if(web)
        {
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.template="APPLICATION:Minimal";
        }
        var report=BuildPipeline.BuildPlayer(new[]{Scene},web?"../orchard-web":"../native/Drift.exe",
            web?BuildTarget.WebGL:BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}

