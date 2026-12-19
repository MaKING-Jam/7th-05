#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상단 메뉴 Sesco 에서 실행.
/// 1) 샘플 데이터 만들기: 기획서 웨이브 1~6 + WaveSet + 강화 아이템 7종 + 임시 몬스터 4종 프리팹
/// 2) 현재 씬에 게임 시스템 세팅: 매니저/플레이영역/카드/캔버스/카메라 + 해상도 1920x1080
/// 이미 있는 에셋/오브젝트는 덮어쓰지 않고 재사용함.
/// </summary>
public static class SescoSetup
{
    const string DataDir = "Assets/Data";
    const string WaveDir = "Assets/Data/Waves";
    const string UpgradeDir = "Assets/Data/Upgrades";
    const string PrefabDir = "Assets/Prefabs";

    [MenuItem("Sesco/1. 샘플 데이터 만들기")]
    public static void CreateSampleData()
    {
        EnsureDir(DataDir); EnsureDir(WaveDir); EnsureDir(UpgradeDir); EnsureDir(PrefabDir);

        // 임시 몬스터 4종 (기획서 수치, 100PPU)
        CreateMonsterPrefab(MonsterType.Mosquito, "Placeholder_Mosquito", 1, 1.8f, 100, 1.5f, 0.6f, new Color(0.35f, 0.35f, 0.4f));
        CreateMonsterPrefab(MonsterType.FruitFly, "Placeholder_FruitFly", 1, 1.5f, 100, 1.0f, 0.5f, new Color(0.8f, 0.5f, 0.2f));
        CreateMonsterPrefab(MonsterType.Beetle, "Placeholder_Beetle", 2, 1.2f, 200, 2.0f, 0.8f, new Color(0.2f, 0.5f, 0.25f));
        CreateMonsterPrefab(MonsterType.Wasp, "Placeholder_Wasp", 2, 2.4f, 300, 1.0f, 0.7f, new Color(0.95f, 0.8f, 0.1f));

        // 기획서 웨이브 표 (1웨이브는 전부 즉시 등장, 2웨이브부터 60% / 10초 후 나머지)
        var waves = new[]
        {
            MakeWave("Wave_01", 5, 0, 0, 0, 1f),
            MakeWave("Wave_02", 5, 2, 0, 0, 0.6f),
            MakeWave("Wave_03", 5, 3, 0, 0, 0.6f),
            MakeWave("Wave_04", 6, 3, 1, 0, 0.6f),
            MakeWave("Wave_05", 7, 3, 2, 0, 0.6f),
            MakeWave("Wave_06", 7, 4, 2, 1, 0.6f),
        };

        var set = LoadOrCreate<WaveSet>($"{DataDir}/WaveSet.asset");
        if (set.waves.Count == 0) { set.waves.AddRange(waves); EditorUtility.SetDirty(set); }

        // 능력치 강화형
        MakeStat("Upgrade_EnergyDrink", "에너지 드링크", "박수 쿨타임 -0.15초", StatType.ClapCooldown, -0.15f, 3);
        MakeStat("Upgrade_CoupleRing", "커플링", "동시 입력 허용 시간 +0.05초", StatType.TimingWindow, 0.05f, 3);
        MakeStat("Upgrade_Trophy", "트로피", "몬스터 처치 점수 +20%", StatType.ScoreMultiplier, 0.2f, 5);
        MakeStat("Upgrade_HandDistance", "(이름 미정)", "박수 가능한 두 손 최대 거리 +40px", StatType.MaxHandDistance, 0.4f, 3);
        // 오브젝트 생성형
        MakeConsumable("Upgrade_Trap", "트랩", "5초간 주변 몬스터를 끌어당김 (1번 키)", ConsumableType.Trap);
        MakeConsumable("Upgrade_Web", "거미줄", "5초간 주변 몬스터 이동 정지 (2번 키)", ConsumableType.Web);
        MakeConsumable("Upgrade_Bomb", "폭탄", "2초 후 폭발, 범위 내 몬스터에 피해 1 (3번 키)", ConsumableType.Bomb);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Sesco] 샘플 데이터 생성 완료 (Assets/Data, Assets/Prefabs)");
    }

    [MenuItem("Sesco/2. 현재 씬에 게임 시스템 세팅")]
    public static void SetupScene()
    {
        if (AssetDatabase.LoadAssetAtPath<WaveSet>($"{DataDir}/WaveSet.asset") == null) CreateSampleData();

        // 해상도
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

        // 카메라: 1080px / 100PPU / 2 = 5.4
        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            EditorUtility.SetDirty(cam);
        }

        var managers = FindOrCreate("Managers");
        var gm = GetOrAdd<GameManager>(managers);
        var stats = GetOrAdd<PlayerStats>(managers);
        var wm = GetOrAdd<WaveManager>(managers);
        var um = GetOrAdd<UpgradeManager>(managers);
        var inv = GetOrAdd<ItemInventory>(managers);
        GetOrAdd<DebugHUD>(managers);
        GetOrAdd<DebugClapInput>(managers);

        // 플레이 영역 (몬스터 스폰/이동 범위). 화면은 19.2 x 10.8 유닛
        var spawnGo = FindOrCreate("PlayArea");
        var box = GetOrAdd<BoxCollider2D>(spawnGo);
        box.isTrigger = true;
        if (box.size == Vector2.one) box.size = new Vector2(17f, 9f);

        // 상태 루트
        var mainRoot = FindOrCreate("MainRoot");
        var inGameRoot = FindOrCreate("InGameRoot");
        var itemRoot = FindOrCreate("ItemSelectRoot");
        var resultRoot = FindOrCreate("ResultRoot");

        // 카드 3장
        var cardSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var cards = new List<UpgradeCard>();
        for (int i = 0; i < 3; i++)
        {
            string name = $"UpgradeCard_{i + 1}";
            var t = itemRoot.transform.Find(name);
            GameObject card;
            if (t == null)
            {
                card = new GameObject(name);
                card.transform.SetParent(itemRoot.transform, false);
                card.transform.localPosition = new Vector3(-5f + 5f * i, 0f, 0f);
                var sr = card.AddComponent<SpriteRenderer>();
                sr.sprite = cardSprite;
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = new Vector2(3f, 4f);
                sr.color = new Color(1f, 0.95f, 0.8f);
                var col = card.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(3f, 4f);
                card.AddComponent<UpgradeCard>();
                Undo.RegisterCreatedObjectUndo(card, "Create card");
            }
            else card = t.gameObject;
            cards.Add(card.GetComponent<UpgradeCard>());
        }

        // UI 캔버스 (조혜민 UI 용, 1920x1080 기준)
        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null)
        {
            canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create canvas");
        }
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = GetOrAdd<CanvasScaler>(canvasGo);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // 참조 연결
        var waveSet = AssetDatabase.LoadAssetAtPath<WaveSet>($"{DataDir}/WaveSet.asset");

        var so = new SerializedObject(gm);
        so.FindProperty("waveManager").objectReferenceValue = wm;
        so.FindProperty("upgradeManager").objectReferenceValue = um;
        so.FindProperty("playerStats").objectReferenceValue = stats;
        so.FindProperty("itemInventory").objectReferenceValue = inv;
        so.FindProperty("mainRoot").objectReferenceValue = mainRoot;
        so.FindProperty("inGameRoot").objectReferenceValue = inGameRoot;
        so.FindProperty("itemSelectRoot").objectReferenceValue = itemRoot;
        so.FindProperty("resultRoot").objectReferenceValue = resultRoot;
        so.ApplyModifiedProperties();

        so = new SerializedObject(wm);
        if (so.FindProperty("waveSet").objectReferenceValue == null) so.FindProperty("waveSet").objectReferenceValue = waveSet;
        if (so.FindProperty("defaultMonsterPrefab").objectReferenceValue == null)
            so.FindProperty("defaultMonsterPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Placeholder_Mosquito.prefab");
        var mp = so.FindProperty("monsterPrefabs");
        if (mp.arraySize == 0)
        {
            var names = new[] { "Placeholder_Mosquito", "Placeholder_FruitFly", "Placeholder_Beetle", "Placeholder_Wasp" };
            mp.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                var e = mp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("type").enumValueIndex = i;
                e.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{names[i]}.prefab");
            }
        }
        so.FindProperty("playArea").objectReferenceValue = box;
        so.FindProperty("monsterParent").objectReferenceValue = inGameRoot.transform;
        so.ApplyModifiedProperties();

        so = new SerializedObject(um);
        so.FindProperty("playerStats").objectReferenceValue = stats;
        so.FindProperty("itemInventory").objectReferenceValue = inv;
        var poolProp = so.FindProperty("pool");
        if (poolProp.arraySize == 0)
        {
            var guids = AssetDatabase.FindAssets("t:UpgradeData", new[] { UpgradeDir });
            poolProp.arraySize = guids.Length;
            for (int i = 0; i < guids.Length; i++)
                poolProp.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guids[i]));
        }
        var cardsProp = so.FindProperty("cards");
        cardsProp.arraySize = cards.Count;
        for (int i = 0; i < cards.Count; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = managers;
        Debug.Log("[Sesco] 씬 세팅 완료. Ctrl+S 로 씬 저장하고, Game 뷰 해상도를 1920x1080 으로 맞추세요.");
    }

    // ───────── helpers ─────────

    static WaveData MakeWave(string name, int mosquito, int fruitFly, int beetle, int wasp, float initialRatio)
    {
        string path = $"{WaveDir}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<WaveData>(path);
        if (existing != null) return existing;
        var w = ScriptableObject.CreateInstance<WaveData>();
        w.timeLimit = 60f;
        w.mosquito = mosquito; w.fruitFly = fruitFly; w.beetle = beetle; w.wasp = wasp;
        w.initialRatio = initialRatio;
        w.delayedSpawnTime = 10f;
        AssetDatabase.CreateAsset(w, path);
        return w;
    }

    static void MakeStat(string file, string title, string desc, StatType stat, float value, int maxStacks)
    {
        string path = $"{UpgradeDir}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<UpgradeData>(path) != null) return;
        var u = ScriptableObject.CreateInstance<UpgradeData>();
        u.displayName = title;
        u.description = desc;
        u.kind = UpgradeKind.Stat;
        u.stat = stat;
        u.modifier = ModifierType.Add;
        u.value = value;
        u.maxStacks = maxStacks;
        AssetDatabase.CreateAsset(u, path);
    }

    static void MakeConsumable(string file, string title, string desc, ConsumableType type)
    {
        string path = $"{UpgradeDir}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<UpgradeData>(path) != null) return;
        var u = ScriptableObject.CreateInstance<UpgradeData>();
        u.displayName = title;
        u.description = desc;
        u.kind = UpgradeKind.Consumable;
        u.consumable = type;
        u.charges = 1;
        u.maxStacks = 99;
        AssetDatabase.CreateAsset(u, path);
    }

    static void CreateMonsterPrefab(MonsterType type, string name, int hp, float speed, int score, float turn, float size, Color color)
    {
        string path = $"{PrefabDir}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        sr.color = color;
        sr.sortingOrder = 5;
        if (sr.sprite != null)
        {
            float s = size / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
            go.transform.localScale = new Vector3(s, s, 1f);
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        var m = go.AddComponent<PlaceholderMonster>();
        var so = new SerializedObject(m);
        so.FindProperty("type").enumValueIndex = (int)type;
        so.FindProperty("maxHp").intValue = hp;
        so.FindProperty("moveSpeed").floatValue = speed;
        so.FindProperty("score").intValue = score;
        so.FindProperty("turnInterval").floatValue = turn;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a != null) return a;
        a = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(a, path);
        return a;
    }

    static void EnsureDir(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static GameObject FindOrCreate(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) return go;
        go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        return go;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }
}
#endif
