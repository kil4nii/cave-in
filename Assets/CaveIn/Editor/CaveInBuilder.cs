using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

// EDITOR TOOL: menu "Cave-In > Rebuild Project Assets".
// Generates every material, sound, animation, prefab and scene of the final project and
// registers the scenes in Build Settings. Running it again rebuilds everything from scratch.
// "Cave-In > Build Windows Game" makes the .exe in the Build folder.
public static class CaveInBuilder
{
    const string Root = "Assets/CaveIn";
    const string MatDir = Root + "/Materials";
    const string PrefabDir = Root + "/Prefabs";
    const string FxDir = Root + "/Prefabs/Effects";
    const string AudioDir = Root + "/Audio";
    const string AnimDir = Root + "/Animations";
    const string SceneDir = Root + "/Scenes";

    static readonly string[] SceneNames = { "MainMenu", "Level1", "Level2", "Level3", "GameOver", "Victory" };

    // shared assets made during the build
    static Font font;
    static Sprite uiSprite, bgSprite, knobSprite;
    static Material particleMat;
    static Material floorMat, wallMat, rockMat, boulderMat, woodMat, goldMat, heartMat, whiteMat, playerMat, helmetMat, lampMat, markerMat, packMat;
    static GameObject markerPrefab, playerPrefab, rockPrefab, goldPrefab, heartPrefab, boulderPrefab, pillarPrefab, torchPrefab, caveDustPrefab;
    static GameObject gameManagerPrefab, audioManagerPrefab;
    static ParticleSystem dustFx, hitFx, goldFx, heartFx, celebrationFx;
    static RuntimeAnimatorController playerController, pickupController;
    static Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    [MenuItem("Cave-In/Rebuild Project Assets")]
    public static void BuildAll()
    {
        foreach (string d in new[] { MatDir, PrefabDir, FxDir, AudioDir, AnimDir, SceneDir }) Directory.CreateDirectory(d);
        AssetDatabase.Refresh();

        EnsureTag("Ground");
        EnsureTag("Wall");

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        MakeMaterials();
        MakeAudio();
        MakeAnimations();
        MakePrefabs();
        AssetDatabase.SaveAssets();

        MakeMenuScene();
        MakeLevelScene(1, "Level 1", "The Upper Tunnels", 30f, 0.55f, 6f, 0.4f, 0f, 0f, new Vector3[0]);
        MakeLevelScene(2, "Level 2", "The Deep Shaft", 40f, 0.45f, 6.5f, 0.4f, 0.05f, 0f,
            new[] { new Vector3(-4.5f, 0f, 1.5f), new Vector3(4.5f, 0f, -1.5f) });
        MakeLevelScene(3, "Level 3", "The Great Collapse", 45f, 0.4f, 7f, 0.45f, 0.06f, 3.5f,
            new[] { new Vector3(-5f, 0f, -2f), new Vector3(0f, 0f, 2.5f), new Vector3(5f, 0f, -2f) });
        MakeEndScene(false);
        MakeEndScene(true);

        // Build Settings: scene order = index used by SceneManager
        var list = new List<EditorBuildSettingsScene>();
        foreach (string n in SceneNames) list.Add(new EditorBuildSettingsScene(SceneDir + "/" + n + ".unity", true));
        EditorBuildSettings.scenes = list.ToArray();

        PlayerSettings.productName = "Cave-In";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(SceneDir + "/MainMenu.unity");
        Debug.Log("[CaveIn] Project assets rebuilt.");
    }

    [MenuItem("Cave-In/Build Windows Game")]
    public static void BuildGame()
    {
        var scenes = new List<string>();
        foreach (string n in SceneNames) scenes.Add(SceneDir + "/" + n + ".unity");
        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = "Build/CaveIn.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[CaveIn] Build result: " + report.summary.result + " size " + report.summary.totalSize + " errors " + report.summary.totalErrors);
    }

    // =====================================================================================
    // Tags
    // =====================================================================================
    static void EnsureTag(string tag)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        var so = new SerializedObject(asset);
        var tags = so.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // =====================================================================================
    // Materials
    // =====================================================================================
    static void MakeMaterials()
    {
        floorMat = Mat("CaveFloor", new Color(0.42f, 0.31f, 0.21f), 0.1f);
        wallMat = Mat("CaveWall", new Color(0.30f, 0.23f, 0.18f), 0.05f);
        rockMat = Mat("Rock", new Color(0.52f, 0.47f, 0.42f), 0.15f);
        boulderMat = Mat("Boulder", new Color(0.36f, 0.30f, 0.27f), 0.1f);
        woodMat = Mat("Wood", new Color(0.40f, 0.24f, 0.12f), 0.2f);
        goldMat = Mat("Gold", new Color(1f, 0.78f, 0.15f), 0.85f, 0.9f, new Color(0.5f, 0.35f, 0f));
        heartMat = Mat("Heart", new Color(0.9f, 0.12f, 0.2f), 0.6f, 0f, new Color(0.4f, 0f, 0.05f));
        whiteMat = Mat("White", Color.white, 0.4f);
        playerMat = Mat("Player", new Color(0.2f, 0.45f, 0.9f), 0.4f);
        helmetMat = Mat("Helmet", new Color(0.95f, 0.75f, 0.1f), 0.6f);
        packMat = Mat("Backpack", new Color(0.35f, 0.25f, 0.15f), 0.2f);
        lampMat = Mat("Lamp", Color.white, 0.9f, 0f, new Color(2f, 1.8f, 1.2f));
        markerMat = Mat("Marker", Color.white, 0f, 0f, null, true);

        var rp = GraphicsSettings.defaultRenderPipeline;
        particleMat = rp != null ? rp.defaultParticleMaterial : null;
        if (particleMat == null) particleMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
    }

    static Material Mat(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null, bool unlit = false)
    {
        string path = MatDir + "/" + name + ".mat";
        Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        m.SetColor("_BaseColor", color);
        if (!unlit)
        {
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================================
    // Audio: every sound is synthesized here and saved as a .wav file (no downloads needed)
    // =====================================================================================
    const int SR = 22050;

    static void MakeAudio()
    {
        float[] b;

        b = new float[(int)(0.4f * SR)];
        Note(b, 0f, 0.08f, 988, 988, 0.5f, 0, 10f);
        Note(b, 0.07f, 0.3f, 1319, 1319, 0.5f, 0, 8f);
        SaveWav("Gold", b);

        b = new float[(int)(0.6f * SR)];
        float[] up = { 523, 659, 784, 1047 };
        for (int i = 0; i < 4; i++) Note(b, i * 0.07f, i == 3 ? 0.35f : 0.15f, up[i], up[i], 0.45f, 2, 4f);
        SaveWav("Heart", b);

        b = new float[(int)(0.45f * SR)];
        Noise(b, 0f, 0.3f, 0.8f, 12f, 0.5f);
        Note(b, 0f, 0.4f, 180, 60, 0.8f, 1, 8f);
        SaveWav("Hit", b);

        b = new float[(int)(0.4f * SR)];
        Noise(b, 0f, 0.35f, 1f, 10f, 0.08f);
        Note(b, 0f, 0.3f, 90, 40, 0.7f, 0, 12f);
        SaveWav("RockLand", b);

        b = new float[(int)(1.4f * SR)];
        Noise(b, 0f, 1.4f, 1f, 1.5f, 0.04f);
        Note(b, 0f, 1.4f, 55, 45, 0.5f, 0, 1.5f);
        SaveWav("Boulder", b);

        b = new float[(int)(0.07f * SR)];
        Note(b, 0f, 0.06f, 700, 500, 0.5f, 1, 30f);
        SaveWav("Click", b);

        b = new float[(int)(1f * SR)];
        float[] win = { 523, 659, 784, 1047 };
        for (int i = 0; i < 4; i++) Note(b, i * 0.1f, i == 3 ? 0.55f : 0.18f, win[i], win[i], 0.35f, 1, 3f);
        SaveWav("LevelComplete", b);

        b = new float[(int)(1.9f * SR)];
        Note(b, 0f, 0.3f, 392, 392, 0.4f, 1, 3f);
        Note(b, 0.3f, 0.3f, 311, 311, 0.4f, 1, 3f);
        Note(b, 0.6f, 0.3f, 262, 262, 0.4f, 1, 3f);
        Note(b, 0.9f, 0.95f, 131, 98, 0.5f, 1, 2f);
        SaveWav("GameOver", b);

        b = new float[(int)(1.5f * SR)];
        float[] fan = { 392, 523, 659, 784 };
        for (int i = 0; i < 4; i++) Note(b, i * 0.12f, 0.2f, fan[i], fan[i], 0.35f, 1, 3f);
        Note(b, 0.5f, 0.9f, 1047, 1047, 0.35f, 2, 2f);
        Note(b, 0.5f, 0.9f, 659, 659, 0.25f, 2, 2f);
        Note(b, 0.5f, 0.9f, 784, 784, 0.25f, 2, 2f);
        SaveWav("Victory", b);

        // Level music: 120 BPM, 4 bars (Am - F - G - E), seamless loop
        b = new float[8 * SR];
        float[] roots = { 110f, 87.31f, 98f, 82.41f };
        float[][] chords =
        {
            new[] { 440f, 523.3f, 659.3f }, new[] { 349.2f, 440f, 523.3f },
            new[] { 392f, 493.9f, 587.3f }, new[] { 329.6f, 415.3f, 493.9f }
        };
        for (int bar = 0; bar < 4; bar++)
        {
            for (int e = 0; e < 8; e++)
            {
                float t = bar * 2f + e * 0.25f;
                float f = roots[bar] * (e % 2 == 0 ? 1f : 2f);
                Note(b, t, 0.22f, f, f, 0.35f, 1, 4f, true);                          // bass
                Note(b, t, 0.2f, chords[bar][e % 3], chords[bar][e % 3], 0.07f, 2, 6f, true); // arpeggio
                if (e % 2 == 1) Noise(b, t, 0.04f, 0.12f, 60f, 0.9f, true);           // hi-hat
            }
            for (int beat = 0; beat < 4; beat++)
                Note(b, bar * 2f + beat * 0.5f, 0.15f, 150, 45, 0.6f, 0, 18f, true); // kick
        }
        SaveWav("LevelMusic", b);

        // Menu music: slow, dark pads + bell arpeggio, 16 second loop
        b = new float[16 * SR];
        float[][] pads =
        {
            new[] { 220f, 261.6f, 329.6f }, new[] { 174.6f, 220f, 261.6f },
            new[] { 130.8f, 196f, 329.6f }, new[] { 196f, 246.9f, 293.7f }
        };
        for (int c = 0; c < 4; c++)
        {
            foreach (float f in pads[c]) Note(b, c * 4f, 4.6f, f, f, 0.12f, 0, 0f, true, 1f);
            for (int q = 0; q < 8; q++)
            {
                float f = pads[c][q % 3] * 2f;
                Note(b, c * 4f + q * 0.5f, 0.5f, f, f, 0.1f, 0, 5f, true);
            }
        }
        SaveWav("MenuMusic", b);

        AssetDatabase.Refresh();
        foreach (string n in new[] { "Gold", "Heart", "Hit", "RockLand", "Boulder", "Click", "LevelComplete", "GameOver", "Victory", "LevelMusic", "MenuMusic" })
            clips[n] = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + n + ".wav");
    }

    // wave: 0 = sine, 1 = soft square, 2 = triangle
    static void Note(float[] buf, float start, float dur, float f0, float f1, float vol, int wave, float decay, bool wrap = false, float attack = 0.005f)
    {
        int s0 = (int)(start * SR);
        int n = (int)(dur * SR);
        float release = Mathf.Min(wrap && attack > 0.1f ? 1f : 0.05f, dur * 0.3f);
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = Mathf.Lerp(f0, f1, i / (float)n);
            phase += 2.0 * Mathf.PI * f / SR;
            float s = Mathf.Sin((float)phase);
            float w = wave == 1 ? (float)System.Math.Tanh(3f * s) * 0.6f : wave == 2 ? Mathf.Asin(s) * 0.6366f : s;
            float env = Mathf.Min(1f, t / attack) * Mathf.Clamp01((dur - t) / release) * (decay > 0f ? Mathf.Exp(-t * decay) : 1f);
            int idx = s0 + i;
            if (wrap) idx %= buf.Length;
            else if (idx >= buf.Length) break;
            buf[idx] += w * env * vol;
        }
    }

    static void Noise(float[] buf, float start, float dur, float vol, float decay, float lowpass, bool wrap = false)
    {
        var rnd = new System.Random(1234 + (int)(start * 1000));
        int s0 = (int)(start * SR);
        int n = (int)(dur * SR);
        float y = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float x = (float)(rnd.NextDouble() * 2.0 - 1.0);
            y += lowpass * (x - y);
            float env = Mathf.Exp(-t * decay) * Mathf.Clamp01((dur - t) / 0.01f);
            int idx = s0 + i;
            if (wrap) idx %= buf.Length;
            else if (idx >= buf.Length) break;
            buf[idx] += y * env * vol * (lowpass < 0.2f ? 3f : 1f);
        }
    }

    static void SaveWav(string name, float[] samples)
    {
        float peak = 0.0001f;
        foreach (float s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
        float gain = 0.85f / peak;

        using (var w = new BinaryWriter(File.Create(AudioDir + "/" + name + ".wav")))
        {
            int dataSize = samples.Length * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataSize);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);          // PCM
            w.Write((short)1);          // mono
            w.Write(SR);
            w.Write(SR * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(dataSize);
            foreach (float s in samples) w.Write((short)Mathf.Clamp(s * gain * 32767f, -32768f, 32767f));
        }
    }

    // =====================================================================================
    // Animations + Animator Controllers
    // =====================================================================================
    static void MakeAnimations()
    {
        // Player Idle: gentle breathing
        AnimationClip idle = Clip("Player_Idle", c =>
        {
            Curve(c, "m_LocalPosition.y", 0f, 0f, 0.6f, 0.04f, 1.2f, 0f);
            Curve(c, "m_LocalScale.x", 0f, 1f, 0.6f, 0.985f, 1.2f, 1f);
            Curve(c, "m_LocalScale.y", 0f, 1f, 0.6f, 1.03f, 1.2f, 1f);
            Curve(c, "m_LocalScale.z", 0f, 1f, 0.6f, 0.985f, 1.2f, 1f);
            Curve(c, "localEulerAnglesRaw.x", 0f, 0f, 1.2f, 0f);
            Curve(c, "localEulerAnglesRaw.y", 0f, 0f, 1.2f, 0f);
            Curve(c, "localEulerAnglesRaw.z", 0f, 0f, 1.2f, 0f);
        });

        // Player Run: bouncing steps, leaning forward, swaying side to side
        AnimationClip run = Clip("Player_Run", c =>
        {
            Curve(c, "m_LocalPosition.y", 0f, 0f, 0.09f, 0.14f, 0.18f, 0f, 0.27f, 0.14f, 0.36f, 0f);
            Curve(c, "m_LocalScale.x", 0f, 1f, 0.36f, 1f);
            Curve(c, "m_LocalScale.y", 0f, 0.95f, 0.09f, 1.03f, 0.18f, 0.95f, 0.27f, 1.03f, 0.36f, 0.95f);
            Curve(c, "m_LocalScale.z", 0f, 1f, 0.36f, 1f);
            Curve(c, "localEulerAnglesRaw.x", 0f, 12f, 0.36f, 12f);
            Curve(c, "localEulerAnglesRaw.y", 0f, 0f, 0.36f, 0f);
            Curve(c, "localEulerAnglesRaw.z", 0f, -5f, 0.18f, 5f, 0.36f, -5f);
        });

        // Gold / Heart: spin and float
        AnimationClip spin = Clip("Pickup_Spin", c =>
        {
            AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y"), AnimationCurve.Linear(0f, 0f, 1.6f, 360f));
            Curve(c, "localEulerAnglesRaw.x", 0f, 0f, 1.6f, 0f);
            Curve(c, "localEulerAnglesRaw.z", 0f, 0f, 1.6f, 0f);
            Curve(c, "m_LocalPosition.y", 0f, 0f, 0.8f, 0.15f, 1.6f, 0f);
        });

        // Player controller: Idle <-> Run using the float parameter "Speed"
        string playerPath = AnimDir + "/Player.controller";
        AssetDatabase.DeleteAsset(playerPath);
        var pc = AnimatorController.CreateAnimatorControllerAtPath(playerPath);
        pc.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var sm = pc.layers[0].stateMachine;
        var idleState = sm.AddState("Idle");
        idleState.motion = idle;
        var runState = sm.AddState("Run");
        runState.motion = run;
        sm.defaultState = idleState;
        var toRun = idleState.AddTransition(runState);
        toRun.hasExitTime = false;
        toRun.duration = 0.1f;
        toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        var toIdle = runState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        playerController = pc;

        string pickupPath = AnimDir + "/Pickup.controller";
        AssetDatabase.DeleteAsset(pickupPath);
        var kc = AnimatorController.CreateAnimatorControllerAtPath(pickupPath);
        var spinState = kc.layers[0].stateMachine.AddState("Spin");
        spinState.motion = spin;
        pickupController = kc;
    }

    static AnimationClip Clip(string name, System.Action<AnimationClip> setup)
    {
        string path = AnimDir + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        var clip = new AnimationClip { frameRate = 30 };
        setup(clip);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // keys given as time, value, time, value...
    static void Curve(AnimationClip clip, string property, params float[] tv)
    {
        var curve = new AnimationCurve();
        for (int i = 0; i < tv.Length; i += 2) curve.AddKey(tv[i], tv[i + 1]);
        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), property), curve);
    }

    // =====================================================================================
    // Prefabs
    // =====================================================================================
    static void MakePrefabs()
    {
        // ---- Particle effects ----
        dustFx = SaveFx(Particles("RockDust", new Color(0.55f, 0.45f, 0.35f), new Color(0.35f, 0.28f, 0.2f), 30, 0, false,
            0.5f, 1f, 1.5f, 4f, 0.2f, 0.55f, 0.6f, ParticleSystemShapeType.Hemisphere, 0.4f, new Vector3(-90f, 0f, 0f)));
        hitFx = SaveFx(Particles("HitSparks", new Color(1f, 0.25f, 0.1f), new Color(1f, 0.7f, 0.2f), 45, 0, false,
            0.3f, 0.6f, 4f, 8f, 0.08f, 0.22f, 1f, ParticleSystemShapeType.Sphere, 0.3f, Vector3.zero));
        goldFx = SaveFx(Particles("GoldSparkle", new Color(1f, 0.9f, 0.3f), new Color(1f, 0.65f, 0f), 35, 0, false,
            0.4f, 0.8f, 2f, 4.5f, 0.08f, 0.22f, -0.3f, ParticleSystemShapeType.Sphere, 0.25f, Vector3.zero));
        heartFx = SaveFx(Particles("HeartSparkle", new Color(1f, 0.3f, 0.4f), new Color(0.4f, 1f, 0.4f), 35, 0, false,
            0.5f, 0.9f, 1.5f, 3.5f, 0.1f, 0.25f, -0.4f, ParticleSystemShapeType.Sphere, 0.25f, Vector3.zero));
        celebrationFx = SaveFx(Particles("Celebration", new Color(1f, 0.85f, 0.2f), new Color(1f, 1f, 0.7f), 0, 40, true,
            1.5f, 2.5f, 4f, 7f, 0.1f, 0.25f, 0.8f, ParticleSystemShapeType.Cone, 0.5f, new Vector3(-90f, 0f, 0f)));

        var dust = Particles("CaveDust", new Color(0.7f, 0.6f, 0.5f, 0.5f), new Color(0.5f, 0.42f, 0.35f, 0.3f), 0, 18, true,
            5f, 7f, 0.05f, 0.2f, 0.04f, 0.1f, 0.03f, ParticleSystemShapeType.Box, 0f, Vector3.zero);
        var dustShape = dust.shape;
        dustShape.scale = new Vector3(19f, 1f, 13f);
        var dustMain = dust.main;
        dustMain.prewarm = true;
        caveDustPrefab = SavePrefab(dust.gameObject, PrefabDir + "/CaveDust.prefab");

        // ---- Landing marker ----
        markerPrefab = SavePrefab(Prim(PrimitiveType.Cylinder, "LandingMarker", null, Vector3.zero, new Vector3(0.3f, 0.01f, 0.3f), markerMat), PrefabDir + "/LandingMarker.prefab");

        // ---- Player ----
        var player = new GameObject("Player");
        player.tag = "Player";
        var cap = player.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 1f, 0f);
        cap.height = 2f;
        cap.radius = 0.45f;
        string pmPath = MatDir + "/PlayerNoFriction.physicMaterial";
        var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
        if (noFriction == null)
        {
            noFriction = new PhysicsMaterial("PlayerNoFriction");
            AssetDatabase.CreateAsset(noFriction, pmPath);
        }
        noFriction.dynamicFriction = 0f;
        noFriction.staticFriction = 0f;
        noFriction.frictionCombine = PhysicsMaterialCombine.Minimum;
        cap.sharedMaterial = noFriction;
        var prb = player.AddComponent<Rigidbody>();
        prb.mass = 2f;
        prb.constraints = RigidbodyConstraints.FreezeRotation;
        prb.interpolation = RigidbodyInterpolation.Interpolate;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(player.transform, false);
        var anim = visual.AddComponent<Animator>();
        anim.runtimeAnimatorController = playerController;
        var body = Prim(PrimitiveType.Capsule, "Body", visual.transform, new Vector3(0f, 1f, 0f), new Vector3(0.9f, 0.95f, 0.9f), playerMat);
        Prim(PrimitiveType.Sphere, "Helmet", visual.transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.85f, 0.45f, 0.85f), helmetMat);
        var lamp = Prim(PrimitiveType.Sphere, "Lamp", visual.transform, new Vector3(0f, 1.75f, 0.4f), Vector3.one * 0.18f, lampMat);
        Prim(PrimitiveType.Cube, "Backpack", visual.transform, new Vector3(0f, 1.1f, -0.42f), new Vector3(0.6f, 0.7f, 0.25f), packMat);
        var lampLight = new GameObject("LampLight").AddComponent<Light>();
        lampLight.transform.SetParent(visual.transform, false);
        lampLight.transform.localPosition = new Vector3(0f, 1.75f, 0.5f);
        lampLight.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
        lampLight.type = LightType.Spot;
        lampLight.range = 7f;
        lampLight.spotAngle = 70f;
        lampLight.intensity = 8f;
        lampLight.color = new Color(1f, 0.92f, 0.75f);
        lamp.name = "Lamp";

        var p = player.AddComponent<Player>();
        p.animator = anim;
        p.bodyRenderer = body.GetComponent<Renderer>();
        playerPrefab = SavePrefab(player, PrefabDir + "/Player.prefab");

        // ---- Rock ----
        var rock = Prim(PrimitiveType.Sphere, "Rock", null, Vector3.zero, Vector3.one * 1.2f, rockMat, true);
        var rrb = rock.AddComponent<Rigidbody>();
        rrb.useGravity = false;
        rrb.interpolation = RigidbodyInterpolation.Interpolate;
        rrb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var rockScript = rock.AddComponent<Rock>();
        rockScript.dustEffectPrefab = dustFx;
        rockScript.hitEffectPrefab = hitFx;
        AddMarker(rock, Color.red, 0.3f, 1.4f, 0.6f);
        rockPrefab = SavePrefab(rock, PrefabDir + "/Rock.prefab");

        // ---- Gold and Heart pickups (same script, different settings) ----
        goldPrefab = MakePickup("Gold", PickupType.Gold, goldFx, new Color(1f, 0.85f, 0.1f), v =>
        {
            Prim(PrimitiveType.Cube, "Bar", v, Vector3.zero, new Vector3(0.6f, 0.22f, 0.32f), goldMat);
            Prim(PrimitiveType.Cube, "TopBar", v, new Vector3(0f, 0.2f, 0f), new Vector3(0.45f, 0.18f, 0.26f), goldMat);
        });
        heartPrefab = MakePickup("Heart", PickupType.Heart, heartFx, new Color(0.3f, 1f, 0.4f), v =>
        {
            Prim(PrimitiveType.Cube, "Box", v, Vector3.zero, new Vector3(0.5f, 0.5f, 0.2f), heartMat);
            Prim(PrimitiveType.Cube, "CrossH", v, Vector3.zero, new Vector3(0.32f, 0.1f, 0.22f), whiteMat);
            Prim(PrimitiveType.Cube, "CrossV", v, Vector3.zero, new Vector3(0.1f, 0.32f, 0.22f), whiteMat);
        });

        // ---- Boulder (real physics: gravity + rolling) ----
        var boulder = Prim(PrimitiveType.Sphere, "Boulder", null, Vector3.zero, Vector3.one * 1.3f, boulderMat, true);
        var brb = boulder.AddComponent<Rigidbody>();
        brb.mass = 4f;
        brb.angularDamping = 0.05f;
        brb.interpolation = RigidbodyInterpolation.Interpolate;
        var boulderScript = boulder.AddComponent<Boulder>();
        boulderScript.breakEffectPrefab = dustFx;
        boulderScript.hitEffectPrefab = hitFx;
        boulderPrefab = SavePrefab(boulder, PrefabDir + "/Boulder.prefab");

        // ---- Pillar (static obstacle) ----
        var pillar = new GameObject("Pillar");
        pillar.tag = "Wall";
        var pillarBox = pillar.AddComponent<BoxCollider>();
        pillarBox.center = new Vector3(0f, 1.25f, 0f);
        pillarBox.size = new Vector3(1f, 2.5f, 1f);
        Prim(PrimitiveType.Cube, "Stone", pillar.transform, new Vector3(0f, 1.25f, 0f), new Vector3(1f, 2.5f, 1f), wallMat);
        Prim(PrimitiveType.Cube, "Beam", pillar.transform, new Vector3(0f, 2.55f, 0f), new Vector3(1.3f, 0.15f, 1.3f), woodMat);
        pillarPrefab = SavePrefab(pillar, PrefabDir + "/Pillar.prefab");

        // ---- Torch (prop + flame particles + flickering light) ----
        var torch = new GameObject("Torch");
        Prim(PrimitiveType.Cylinder, "Stick", torch.transform, Vector3.zero, new Vector3(0.08f, 0.3f, 0.08f), woodMat);
        var flame = Particles("Flame", new Color(1f, 0.6f, 0.1f), new Color(1f, 0.3f, 0.05f), 0, 30, true,
            0.3f, 0.6f, 0.6f, 1.2f, 0.15f, 0.3f, -0.2f, ParticleSystemShapeType.Cone, 0.05f, new Vector3(-90f, 0f, 0f));
        var flameMain = flame.main;
        flameMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        flameMain.prewarm = true;
        flame.transform.SetParent(torch.transform, false);
        flame.transform.localPosition = new Vector3(0f, 0.32f, 0f);
        var torchLight = new GameObject("Light").AddComponent<Light>();
        torchLight.transform.SetParent(torch.transform, false);
        torchLight.transform.localPosition = new Vector3(0f, 0.6f, -0.3f);
        torchLight.type = LightType.Point;
        torchLight.range = 7f;
        torchLight.color = new Color(1f, 0.6f, 0.25f);
        torchLight.intensity = 3f;
        torchLight.gameObject.AddComponent<TorchFlicker>();
        torchPrefab = SavePrefab(torch, PrefabDir + "/Torch.prefab");

        // ---- Managers ----
        var gmObj = new GameObject("GameManager");
        gmObj.AddComponent<GameManager>();
        gameManagerPrefab = SavePrefab(gmObj, PrefabDir + "/GameManager.prefab");

        var amObj = new GameObject("AudioManager");
        var am = amObj.AddComponent<AudioManager>();
        am.musicSource = amObj.AddComponent<AudioSource>();
        am.musicSource.playOnAwake = false;
        am.musicSource.loop = true;
        am.sfxSource = amObj.AddComponent<AudioSource>();
        am.sfxSource.playOnAwake = false;
        am.menuMusic = clips["MenuMusic"];
        am.levelMusic = clips["LevelMusic"];
        am.sounds = new[]
        {
            Snd("Gold", 0.7f), Snd("Heart", 0.8f), Snd("Hit", 0.9f), Snd("RockLand", 0.25f), Snd("Boulder", 0.8f),
            Snd("Click", 0.5f), Snd("LevelComplete", 0.8f), Snd("GameOver", 0.9f), Snd("Victory", 0.9f)
        };
        audioManagerPrefab = SavePrefab(amObj, PrefabDir + "/AudioManager.prefab");
    }

    static Sound Snd(string name, float volume)
    {
        return new Sound { name = name, clip = clips[name], volume = volume, randomPitch = name == "RockLand" ? 0.15f : 0.05f };
    }

    static GameObject MakePickup(string name, PickupType type, ParticleSystem fx, Color markerColor, System.Action<Transform> buildVisual)
    {
        var root = new GameObject(name);
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(0.9f, 0.9f, 0.9f);
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.AddComponent<Animator>().runtimeAnimatorController = pickupController;
        buildVisual(visual.transform);
        var pickup = root.AddComponent<Pickup>();
        pickup.type = type;
        pickup.collectEffectPrefab = fx;
        AddMarker(root, markerColor, 0.2f, 0.8f, 0.4f);
        return SavePrefab(root, PrefabDir + "/" + name + ".prefab");
    }

    static void AddMarker(GameObject go, Color color, float min, float max, float groundY)
    {
        var m = go.AddComponent<FallMarker>();
        m.markerPrefab = markerPrefab;
        m.color = color;
        m.minSize = min;
        m.maxSize = max;
        m.groundY = groundY;
    }

    static ParticleSystem Particles(string name, Color c1, Color c2, int burst, float rate, bool loop,
        float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity,
        ParticleSystemShapeType shapeType, float radius, Vector3 shapeRotation)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = loop ? 5f : 1f;
        main.loop = loop;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = rate;
        if (burst > 0) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });

        var shape = ps.shape;
        shape.shapeType = shapeType;
        shape.radius = Mathf.Max(0.01f, radius);
        shape.rotation = shapeRotation;
        if (shapeType == ParticleSystemShapeType.Cone) shape.angle = 15f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = particleMat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    static ParticleSystem SaveFx(ParticleSystem ps)
    {
        return SavePrefab(ps.gameObject, FxDir + "/" + ps.name + ".prefab").GetComponent<ParticleSystem>();
    }

    static GameObject SavePrefab(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        if (parent != null) g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = localScale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static GameObject Place(GameObject prefab, Vector3 position, Transform parent = null, float yRotation = 0f)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent != null) g.transform.SetParent(parent, true);
        g.transform.position = position;
        g.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
        return g;
    }

    // =====================================================================================
    // Scenes
    // =====================================================================================
    static void NewScene(Color lightColor, float lightIntensity)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.28f, 0.23f, 0.2f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.08f, 0.06f, 0.05f);
        RenderSettings.fogStartDistance = 16f;
        RenderSettings.fogEndDistance = 32f;

        var cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        var c = cam.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.06f, 0.05f);
        c.fieldOfView = 50f;
        cam.AddComponent<AudioListener>();
        cam.AddComponent<CameraShake>();
        c.fieldOfView = 44f;
        cam.transform.position = new Vector3(0f, 14f, -12.5f);
        cam.transform.LookAt(new Vector3(0f, 0f, -0.2f));

        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = lightColor;
        sun.intensity = lightIntensity;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

        PrefabUtility.InstantiatePrefab(gameManagerPrefab);
        PrefabUtility.InstantiatePrefab(audioManagerPrefab);
    }

    // Cave size: inside faces of the walls. The player's area is 0.5 smaller (its radius).
    const float HX = 8.5f, HZ = 5.5f;

    static void BuildCave(Vector3[] pillars)
    {
        var cave = new GameObject("Cave").transform;

        // HX / HZ = distance from the centre to the inside face of the side / back walls
        float wx = HX * 2f + 2f, wz = HZ * 2f + 2f;
        var floor = Prim(PrimitiveType.Cube, "Floor", cave, new Vector3(0f, -0.5f, 0f), new Vector3(wx, 1f, wz), floorMat, true);
        floor.tag = "Ground";
        Wall(cave, "Wall_Left", new Vector3(-HX - 0.5f, 1.25f, 0f), new Vector3(1f, 2.5f, wz));
        Wall(cave, "Wall_Right", new Vector3(HX + 0.5f, 1.25f, 0f), new Vector3(1f, 2.5f, wz));
        Wall(cave, "Wall_Back", new Vector3(0f, 2.5f, HZ + 0.5f), new Vector3(wx, 5f, 1f));
        Wall(cave, "Wall_Front", new Vector3(0f, 0.3f, -HZ - 0.5f), new Vector3(wx, 0.6f, 1f));

        // wooden mine supports on the back wall
        float backZ = HZ - 0.15f;
        foreach (float x in new[] { -HX + 0.4f, HX - 0.4f })
            Prim(PrimitiveType.Cube, "Support", cave, new Vector3(x, 1.75f, backZ), new Vector3(0.35f, 3.5f, 0.35f), woodMat);
        Prim(PrimitiveType.Cube, "SupportBeam", cave, new Vector3(0f, 3.4f, backZ), new Vector3(HX * 2f - 0.8f, 0.35f, 0.35f), woodMat);

        // torches (prefab instances)
        foreach (float x in new[] { -6f, -2f, 2f, 6f }) Place(torchPrefab, new Vector3(x, 2f, backZ), cave);

        // rubble decoration
        var rnd = new System.Random(7);
        for (int i = 0; i < 14; i++)
        {
            float x = (float)((rnd.NextDouble() * 2 - 1) * (HX - 0.5));
            float s = 0.3f + (float)rnd.NextDouble() * 0.5f;
            Prim(PrimitiveType.Sphere, "Rubble", cave, new Vector3(x, 0.05f, HZ - 0.3f - (float)rnd.NextDouble() * 0.3f), new Vector3(s, s * 0.7f, s), rockMat);
        }

        foreach (var p in pillars) Place(pillarPrefab, p, cave);

        Place(caveDustPrefab, new Vector3(0f, 6f, 0f), cave);
    }

    static void Wall(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        var w = Prim(PrimitiveType.Cube, name, parent, pos, scale, wallMat, true);
        w.tag = "Wall";
    }

    static void Save(string name)
    {
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SceneDir + "/" + name + ".unity");
    }

    static void MakeLevelScene(int number, string levelName, string subtitle, float duration, float rockInterval, float fallSpeed,
        float goldChance, float heartChance, float boulderInterval, Vector3[] pillars)
    {
        NewScene(new Color(1f, 0.85f, 0.7f), 0.55f);
        BuildCave(pillars);

        var settings = new GameObject("LevelSettings").AddComponent<LevelSettings>();
        settings.levelName = levelName;
        settings.subtitle = subtitle;
        settings.duration = duration;
        settings.rockInterval = rockInterval;
        settings.rockFallSpeed = fallSpeed;
        settings.goldChance = goldChance;
        settings.heartChance = heartChance;
        settings.boulderInterval = boulderInterval;
        settings.dangerPerSecond = 0.025f + (number - 1) * 0.005f;
        settings.areaHalfSize = new Vector2(HX - 0.5f, HZ - 0.5f);

        Place(playerPrefab, new Vector3(0f, 0f, -1.5f));

        var spawner = new GameObject("Spawner").AddComponent<Spawner>();
        spawner.rockPrefab = rockPrefab.GetComponent<Rock>();
        spawner.goldPrefab = goldPrefab.GetComponent<Pickup>();
        spawner.heartPrefab = heartPrefab.GetComponent<Pickup>();
        spawner.boulderPrefab = boulderPrefab.GetComponent<Boulder>();

        BuildHud();
        Save("Level" + number);
    }

    static void MakeMenuScene()
    {
        NewScene(new Color(1f, 0.85f, 0.7f), 0.5f);
        BuildCave(new Vector3[0]);
        Place(playerPrefab, new Vector3(-4f, 0f, 0f), null, 160f);
        DecorGold(new[] { new Vector3(4f, 0.4f, -0.5f), new Vector3(4.8f, 0.4f, 0.6f), new Vector3(3.4f, 0.4f, 0.8f) });

        var canvas = MakeCanvas();
        var menu = canvas.gameObject.AddComponent<MenuUI>();

        Label(canvas.transform, "Title", "CAVE-IN", 170, Center, new Vector2(0f, 330f), new Vector2(1200f, 200f), new Color(1f, 0.78f, 0.2f), true);
        Label(canvas.transform, "Subtitle", "Grab the gold. Dodge the rocks. Escape the mine.", 40, Center, new Vector2(0f, 220f), new Vector2(1400f, 60f), Color.white);

        var main = Stretch(canvas.transform, "MainPanel", Color.clear);
        Button(main, "PLAY", new Vector2(0f, 60f), new UnityAction(menu.Play));
        Button(main, "HOW TO PLAY", new Vector2(0f, -50f), new UnityAction(menu.OpenHowToPlay));
        Button(main, "QUIT", new Vector2(0f, -160f), new UnityAction(menu.Quit));
        Label(main, "VolumeLabel", "VOLUME", 30, Center, new Vector2(0f, -265f), new Vector2(400f, 40f), Color.white);
        var volume = Slider(main, new Vector2(0f, -310f), new Vector2(420f, 30f), true);
        var best = Label(main, "HighScore", "", 34, Center, new Vector2(0f, -390f), new Vector2(1000f, 50f), new Color(1f, 0.85f, 0.3f));
        Label(main, "Hint", "Press SPACE to start", 26, Center, new Vector2(0f, -460f), new Vector2(800f, 40f), new Color(1f, 1f, 1f, 0.6f));

        var how = Stretch(canvas.transform, "HowToPlayPanel", new Color(0f, 0f, 0f, 0.85f));
        Label(how, "HowTitle", "HOW TO PLAY", 80, Center, new Vector2(0f, 330f), new Vector2(1200f, 100f), new Color(1f, 0.78f, 0.2f), true);
        Label(how, "HowText",
            "Move with WASD or the Arrow keys.  Pause with ESC.\n\n" +
            "Rocks fall from the ceiling. The RED circle shows where each one will land.\n" +
            "Gold (yellow circle) lands right next to a rock: it gives points,\n" +
            "but every bar you take makes the rocks fall FASTER (watch DANGER).\n" +
            "Green-cross boxes give you an extra life.\n\n" +
            "Survive the timer to clear a level. Clear all 3 levels to escape.\n" +
            "Level 2 adds pillars, Level 3 adds rolling boulders.\n" +
            "Lose all your lives and you are buried, along with your gold.",
            34, Center, new Vector2(0f, 20f), new Vector2(1500f, 520f), Color.white);
        Button(how, "BACK", new Vector2(0f, -360f), new UnityAction(menu.CloseHowToPlay));

        menu.mainPanel = main.gameObject;
        menu.howToPlayPanel = how.gameObject;
        menu.volumeSlider = volume;
        menu.highScoreText = best;
        how.gameObject.SetActive(false);

        Save("MainMenu");
    }

    static void MakeEndScene(bool victory)
    {
        NewScene(victory ? new Color(1f, 0.9f, 0.6f) : new Color(1f, 0.35f, 0.3f), victory ? 0.9f : 0.5f);
        BuildCave(new Vector3[0]);
        if (victory)
        {
            Place(playerPrefab, new Vector3(0f, 0f, 0f), null, 180f);
            DecorGold(new[] { new Vector3(-1.5f, 0.4f, 0.5f), new Vector3(1.5f, 0.4f, 0.5f), new Vector3(-2.3f, 0.4f, -0.6f), new Vector3(2.3f, 0.4f, -0.6f), new Vector3(0f, 0.4f, 1.5f) });
            Place(celebrationFx.gameObject, new Vector3(-3.5f, 0f, 1f));
            Place(celebrationFx.gameObject, new Vector3(3.5f, 0f, 1f));
        }
        else
        {
            // a pile of rocks where the miner was buried
            var pile = new GameObject("RockPile").transform;
            var rnd = new System.Random(3);
            for (int i = 0; i < 14; i++)
            {
                float s = 0.7f + (float)rnd.NextDouble() * 0.7f;
                var pos = new Vector3((float)(rnd.NextDouble() * 3 - 1.5), (float)(rnd.NextDouble() * 1.2), (float)(rnd.NextDouble() * 2 - 1));
                Prim(PrimitiveType.Sphere, "Rock", pile, pos, Vector3.one * s, rockMat);
            }
            Prim(PrimitiveType.Sphere, "Helmet", pile, new Vector3(0.4f, 1.3f, -1.1f), new Vector3(0.85f, 0.45f, 0.85f), helmetMat);
        }

        var canvas = MakeCanvas();
        var ui = canvas.gameObject.AddComponent<EndScreenUI>();
        ui.isVictory = victory;
        Label(canvas.transform, "Title", victory ? "YOU ESCAPED!" : "BURIED!", 160, Center, new Vector2(0f, 300f), new Vector2(1400f, 200f),
            victory ? new Color(1f, 0.8f, 0.2f) : new Color(0.95f, 0.2f, 0.15f), true);
        ui.statsText = Label(canvas.transform, "Stats", "", 44, Center, new Vector2(0f, 150f), new Vector2(1400f, 130f), Color.white);
        Button(canvas.transform, victory ? "PLAY AGAIN" : "TRY AGAIN", new Vector2(0f, -250f), new UnityAction(ui.PlayAgain));
        Button(canvas.transform, "MAIN MENU", new Vector2(0f, -360f), new UnityAction(ui.MainMenu));

        Save(victory ? "Victory" : "GameOver");
    }

    static void DecorGold(Vector3[] positions)
    {
        foreach (var pos in positions)
        {
            var g = Place(goldPrefab, pos, null, Random.Range(0f, 360f));
            Object.DestroyImmediate(g.GetComponent<FallMarker>());
            Object.DestroyImmediate(g.GetComponent<Pickup>());
        }
    }

    // =====================================================================================
    // UI
    // =====================================================================================
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    static readonly Vector2 TopRight = new Vector2(1f, 1f);

    static void BuildHud()
    {
        var canvas = MakeCanvas();
        var ui = canvas.gameObject.AddComponent<UIManager>();

        // red flash behind everything
        ui.damageFlash = Stretch(canvas.transform, "DamageFlash", new Color(1f, 0f, 0f, 0f)).GetComponent<Image>();
        ui.damageFlash.raycastTarget = false;

        // top-left: gold, lives, danger
        ui.goldText = Label(canvas.transform, "GoldText", "GOLD  0", 48, TopLeft, new Vector2(40f, -25f), new Vector2(500f, 60f), new Color(1f, 0.82f, 0.2f), true, TextAnchor.MiddleLeft);
        var hearts = new List<Image>();
        for (int i = 0; i < 5; i++)
        {
            var heart = Box(canvas.transform, "Life" + (i + 1), TopLeft, new Vector2(40f + i * 56f, -95f), new Vector2(46f, 46f), new Color(0.95f, 0.2f, 0.25f), knobSprite);
            hearts.Add(heart);
        }
        ui.heartIcons = hearts.ToArray();
        ui.dangerText = Label(canvas.transform, "DangerText", "DANGER x1.0", 34, TopLeft, new Vector2(40f, -155f), new Vector2(600f, 60f), Color.white, true, TextAnchor.MiddleLeft);

        // top-center: level name + escape progress bar + time
        ui.levelText = Label(canvas.transform, "LevelText", "LEVEL 1", 32, TopCenter, new Vector2(0f, -20f), new Vector2(800f, 45f), Color.white, true);
        ui.timeSlider = Slider(canvas.transform, new Vector2(0f, -75f), new Vector2(600f, 26f), false, TopCenter);
        ui.timeText = Label(canvas.transform, "TimeText", "30s", 32, TopCenter, new Vector2(0f, -110f), new Vector2(300f, 45f), Color.white, true);

        Label(canvas.transform, "PauseHint", "ESC = Pause", 26, TopRight, new Vector2(-40f, -25f), new Vector2(400f, 40f), new Color(1f, 1f, 1f, 0.6f), false, TextAnchor.MiddleRight);

        // banner in the middle (fades out)
        var bannerRect = Rect(canvas.transform, "Banner", Center, new Vector2(0f, 120f), new Vector2(1600f, 300f));
        ui.banner = bannerRect.gameObject.AddComponent<CanvasGroup>();
        ui.banner.blocksRaycasts = false;
        ui.bannerTitle = Label(bannerRect, "BannerTitle", "LEVEL 1", 100, Center, new Vector2(0f, 50f), new Vector2(1600f, 130f), new Color(1f, 0.8f, 0.2f), true);
        ui.bannerSubtitle = Label(bannerRect, "BannerSubtitle", "", 42, Center, new Vector2(0f, -60f), new Vector2(1600f, 110f), Color.white);

        // pause panel
        var pause = Stretch(canvas.transform, "PausePanel", new Color(0f, 0f, 0f, 0.7f));
        Label(pause, "PauseTitle", "PAUSED", 110, Center, new Vector2(0f, 180f), new Vector2(1000f, 140f), Color.white, true);
        Button(pause, "RESUME", new Vector2(0f, 0f), new UnityAction(ui.Resume));
        Button(pause, "MAIN MENU", new Vector2(0f, -110f), new UnityAction(ui.MainMenu));
        ui.pausePanel = pause.gameObject;

        // level complete panel
        var done = Stretch(canvas.transform, "LevelCompletePanel", new Color(0f, 0f, 0f, 0.75f));
        ui.levelCompleteTitle = Label(done, "CompleteTitle", "LEVEL CLEARED!", 90, Center, new Vector2(0f, 250f), new Vector2(1600f, 130f), new Color(1f, 0.8f, 0.2f), true);
        ui.levelCompleteStats = Label(done, "CompleteStats", "", 44, Center, new Vector2(0f, 70f), new Vector2(1200f, 180f), Color.white);
        var cont = Button(done, "NEXT LEVEL", new Vector2(0f, -130f), new UnityAction(ui.Continue));
        ui.continueButtonLabel = cont.GetComponentInChildren<Text>();
        Button(done, "MAIN MENU", new Vector2(0f, -240f), new UnityAction(ui.MainMenu));
        ui.levelCompletePanel = done.gameObject;

        pause.gameObject.SetActive(false);
        done.gameObject.SetActive(false);
    }

    static Canvas MakeCanvas()
    {
        var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var module = es.GetComponent<InputSystemUIInputModule>();
        var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        if (actions != null) module.actionsAsset = actions;
        return canvas;
    }

    static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = color.a > 0.01f;
        return rt;
    }

    static Text Label(Transform parent, string name, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box, Color color,
        bool bold = false, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var rt = Rect(parent, name, anchor, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(3f, -3f);
        return t;
    }

    static Image Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Sprite sprite)
    {
        var rt = Rect(parent, name, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Button Button(Transform parent, string label, Vector2 pos, UnityAction action)
    {
        var rt = Rect(parent, "Button_" + label.Replace(" ", ""), Center, pos, new Vector2(420f, 90f));
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = uiSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        var btn = rt.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.36f, 0.25f, 0.15f);
        colors.highlightedColor = new Color(0.85f, 0.6f, 0.15f);
        colors.pressedColor = new Color(1f, 0.8f, 0.3f);
        colors.selectedColor = new Color(0.36f, 0.25f, 0.15f);
        btn.colors = colors;
        UnityEventTools.AddPersistentListener(btn.onClick, action);
        Label(rt, "Label", label, 40, Center, Vector2.zero, new Vector2(420f, 90f), Color.white, true);
        return btn;
    }

    static Slider Slider(Transform parent, Vector2 pos, Vector2 size, bool interactive, Vector2? anchor = null)
    {
        var res = new DefaultControls.Resources { standard = uiSprite, background = bgSprite, knob = knobSprite };
        var go = DefaultControls.CreateSlider(res);
        go.name = interactive ? "VolumeSlider" : "TimeBar";
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Vector2 a = anchor ?? Center;
        rt.anchorMin = a;
        rt.anchorMax = a;
        rt.pivot = new Vector2(0.5f, a.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = interactive ? 0.8f : 0f;
        go.transform.Find("Background").GetComponent<Image>().color = new Color(0.15f, 0.1f, 0.07f, 0.9f);
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = interactive ? new Color(0.9f, 0.65f, 0.2f) : new Color(1f, 0.8f, 0.2f);
        if (!interactive)
        {
            slider.interactable = false;
            go.transform.Find("Handle Slide Area").gameObject.SetActive(false);
            var colors = slider.colors;
            colors.disabledColor = Color.white;
            slider.colors = colors;
        }
        return slider;
    }
}
