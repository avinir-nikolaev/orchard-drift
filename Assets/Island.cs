using UnityEngine;
using System;
using Drift;

public sealed class Island : MonoBehaviour
{
    public Transform blades;
    public Transform[] trees, apples, boats;
    public Camera view;
    public TextMesh status, hint;
    Orchard orchard;
    float angle = 24;
    int previous = -1;
    int readyBefore = -1;
    float noteUntil;
    Vector3 down;

    sealed class UtcClock : IClock
    {
        public long Seconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    sealed class LocalSave : IStore
    {
        const string Key = "orchard.drift.v1";
        public Snapshot Read() => PlayerPrefs.HasKey(Key)
            ? JsonUtility.FromJson<Snapshot>(PlayerPrefs.GetString(Key)) : null;
        public void Write(Snapshot value)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(value));
            PlayerPrefs.Save();
        }
    }

    void Start()
    {
        orchard = new Orchard(new UtcClock(), new LocalSave(), trees.Length);
        if (orchard.Away > 0) Note($"Welcome back   /   +{orchard.Away}s growth");
        Paint();
    }

    void Note(string message)
    {
        hint.text = message;
        noteUntil = Time.unscaledTime + 3;
    }

    void Update()
    {
        if (orchard == null) return;
        orchard.Tick();
        if (Input.GetMouseButtonDown(0)) down = Input.mousePosition;
        if (Input.GetMouseButton(0))
            angle += Input.GetAxisRaw("Mouse X") * 2;
        bool click = Input.GetMouseButtonUp(0) && (Input.mousePosition - down).sqrMagnitude < 100;
        if (Input.GetKeyDown(KeyCode.Space) || (click && Input.mousePosition.x < Screen.width * .5f))
            Note($"Picked   /   {orchard.Harvest()}");
        if (Input.GetKeyDown(KeyCode.T) || (click && Input.mousePosition.x >= Screen.width * .5f))
        {
            orchard.Preview();
            Note("Time preview   /   +30s");
        }
        if (Time.unscaledTime >= noteUntil && noteUntil >= 0)
        {
            hint.text = "LEFT   Harvest      /      RIGHT   +30s";
            noteUntil = -1;
        }
        Paint();
        Pose(Time.time, angle);
    }

    void Paint()
    {
        int ready = 0;
        for (int i = 0; i < trees.Length; i++)
        {
            int age = orchard.Age(i);
            trees[i].localScale = Vector3.one * (.32f + .68f * age / Orchard.Season);
            apples[i].gameObject.SetActive(age == Orchard.Season);
            if (age == Orchard.Season) ready++;
        }
        if (ready == readyBefore && previous == orchard.Fruit) return;
        previous = orchard.Fruit;
        readyBefore = ready;
        status.text = $"ORCHARD DRIFT     /     {ready} RIPE     /     {previous} PICKED";
    }

    public void Pose(float t, float yaw)
    {
        blades.localRotation = Quaternion.Euler(0, 0, t * 36);
        for (int i = 0; i < boats.Length; i++)
        {
            var p = boats[i].position;
            p.y = .14f + .055f * Mathf.Sin(2*t + i);
            boats[i].position = p;
            boats[i].localRotation = Quaternion.Euler(0, 28 + 66*i, 4*Mathf.Sin(2*t+i));
        }
        view.orthographicSize = Mathf.Max(6.1f, 6.7f / view.aspect);
        view.transform.rotation = Quaternion.Euler(30, yaw, 0);
        view.transform.position = Vector3.up * 1.65f - view.transform.forward * 26;
        foreach (var label in labels)
        {
            float side = label == status ? 1 : -1;
            label.transform.localPosition = new Vector3(0, view.orthographicSize * .89f * side, 2);
            label.characterSize = Mathf.Min(view.orthographicSize * .008f, view.orthographicSize * view.aspect * .008f);
        }
    }
    public TextMesh[] labels;
    void OnApplicationPause(bool paused) { if (paused) orchard?.Save(); }
    void OnApplicationQuit() => orchard?.Save();
}

