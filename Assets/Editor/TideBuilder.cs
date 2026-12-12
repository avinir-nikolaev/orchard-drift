using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using System;

public static class TideBuilder
{
    const string Scene = "Assets/Tidebound.unity";

    static Material Paint(string hex)
    {
        var path = "Assets/Tide"+hex+".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m=new Material(Shader.Find("Drift/Coast"));
        ColorUtility.TryParseHtmlString("#"+hex,out Color color);
        m.color=color;
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static Transform Shape(string name, PrimitiveType type, Transform parent,Vector3 pos,Vector3 scale,Material m)
    {
        var go=GameObject.CreatePrimitive(type);
        go.name=name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=m;
        return go.transform;
    }

    static TextMesh Text(Camera view, string label, float height, float size, Color color)
    {
        var text=new GameObject(label).AddComponent<TextMesh>();
        text.transform.SetParent(view.transform,false);
        text.transform.localPosition=new Vector3(0,height,1);
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<Renderer>().sharedMaterial=text.font.material;
        text.anchor=TextAnchor.MiddleCenter;
        text.characterSize=size;
        text.fontSize=88;
        text.color=color;
        text.text=label;
        return text;
    }

    public static void Author()
    {
        var settings=AddressableAssetSettingsDefaultObject.GetSettings(true);
        foreach (var name in new[]{"lagoon","gale"})
        {
            string guid=AssetDatabase.AssetPathToGUID($"Assets/Routes/{name}.json");
            var entry=settings.CreateOrMoveEntry(guid,settings.DefaultGroup);
            entry.address="route/"+name;
        }
        EditorUtility.SetDirty(settings);
        var scene=EditorSceneManager.OpenScene("Assets/Drift.unity");
        var island=UnityEngine.Object.FindFirstObjectByType<Island>();
        island.enabled=false;
        island.status.gameObject.SetActive(false);
        island.hint.gameObject.SetActive(false);
        island.labels=Array.Empty<TextMesh>();
        var game=island.gameObject.AddComponent<Tidebound>();
        game.gameObject.AddComponent<ShoalTrial>();
        game.island=island;
        var cam=island.view;
        cam.orthographicSize=10.2f;
        cam.transform.rotation=Quaternion.Euler(46,25,0);
        cam.transform.position=Vector3.up*.7f-cam.transform.forward*26;
        var gold=new Color32(255,217,118,255);
        foreach (int direction in new[]{-1,1})
        {
            Shape("HUD band",PrimitiveType.Cube,cam.transform,new Vector3(0,direction*9.13f,2),
                  new Vector3(100,2.42f,.1f),Paint("0C2037"));
            Shape("Aqua trim",PrimitiveType.Cube,cam.transform,new Vector3(0,direction*7.92f,1.8f),
                  new Vector3(100,.04f,.1f),Paint("49EAD3"));
        }
        game.score=Text(cam,"TIDEBOUND   /   LOADING",9.57f,.08f,Color.white);
        game.order=Text(cam,"Preparing trade routes",8.55f,.09f,gold);
        game.cargo=Text(cam,"Red and white boats",-8.53f,.075f,gold);
        game.help=Text(cam,"Loading local Addressables",-9.55f,.064f,Color.white);
        game.palette=new[]{Paint("FCF8D4"),Paint("FF4128"),Paint("B5FF29"),Paint("A66AFF"),Paint("2F5366"),Paint("131B32")};
        game.stops=new Transform[8];
        game.signals=new Renderer[8];
        game.loads=new Renderer[2];
        game.pennants=new Transform[2];
        for (int i=0; i<2; i++)
        {
            var boat=island.boats[i];
            var paint=i==0 ? Paint("FF4525") : Paint("FFF9E3");
            game.loads[i]=Shape("Crate",PrimitiveType.Cube,boat,new Vector3(0,.5f,-.57f),
                                 Vector3.one*.54f,paint).GetComponent<Renderer>();
            game.loads[i].enabled=false;
            game.pennants[i]=Shape("Pennant",PrimitiveType.Cube,boat,new Vector3(.39f,1.91f,0),
                                   new Vector3(.86f,.39f,.06f),paint);
            foreach(int edge in new[]{-1,1})
                Shape("Gunwale",PrimitiveType.Cube,boat,new Vector3(edge*.45f,.19f,0),
                      new Vector3(.1f,.24f,1.86f),paint);
        }
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;
            var origin=new Vector3(Mathf.Sin(a)*5.9f,.25f,-Mathf.Cos(a)*5.9f);
            var stop=game.stops[i]=Shape("Station "+i,PrimitiveType.Cylinder,null,origin,new Vector3(1,.23f,1),Paint("6C3825"));
            var marker=Shape("Signal",PrimitiveType.Sphere,stop,new Vector3(0,2.8f,0),new Vector3(.76f,3.3f,.76f),game.palette[i%4]);
            game.signals[i]=marker.GetComponent<Renderer>();
            Shape("Ring",PrimitiveType.Cylinder,stop,new Vector3(0,1,0),new Vector3(.94f,.24f,.94f),Paint("FFCC62"));
        }
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Shoal.mat");
        if (!mat)
        {
            mat=new Material(Shader.Find("Drift/Shoal")){enableInstancing=true};
            AssetDatabase.CreateAsset(mat,"Assets/Shoal.mat");
        }
        var fish=Shape("Fish mesh",PrimitiveType.Cube,null,Vector3.zero,Vector3.one,mat);
        game.fish=fish.GetComponent<Renderer>();
        game.fish.enabled=false;
        game.fishMesh=fish.GetComponent<MeshFilter>().sharedMesh;
        EditorSceneManager.SaveScene(scene,Scene,true);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Drift.unity",true),new EditorBuildSettingsScene(Scene,true)};
        AssetDatabase.SaveAssets();
    }

    public static void Player()
    {
        AddressableAssetSettings.BuildPlayerContent(out var content);
        if (!string.IsNullOrEmpty(content.Error)) throw new Exception(content.Error);
        var report=BuildPipeline.BuildPlayer(new[]{Scene},"../tide-player/Tidebound.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}
