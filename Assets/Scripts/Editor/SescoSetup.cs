#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상단 메뉴 Sesco 에서 실행.
/// 1) 샘플 데이터 만들기(갱신): 기획서 웨이브 1~8 + WaveSet + 강화 아이템 8종 + 임시 몬스터 7종(대왕 2종 포함) 프리팹 (다시 실행하면 기획 수치로 덮어씀)
/// 2) 현재 씬에 게임 시스템 세팅: 매니저/플레이영역/카드/캔버스/카메라 + 해상도 1920x1080
/// 씬 오브젝트는 이미 있으면 재사용함. 샘플 데이터는 1번을 다시 누르면 기획 수치로 갱신됨.
/// </summary>
public static class SescoSetup
{
    const string DataDir = "Assets/Data";
    const string WaveDir = "Assets/Data/Waves";
    const string UpgradeDir = "Assets/Data/Upgrades";
    const string PrefabDir = "Assets/Prefabs";

    [MenuItem("Sesco/1. 샘플 데이터 만들기 (갱신)")]
    public static void CreateSampleData()
    {
        EnsureDir(DataDir); EnsureDir(WaveDir); EnsureDir(UpgradeDir); EnsureDir(PrefabDir);

        // 임시 몬스터 5종 (기획서 수치, 100PPU). 이미 있으면 수치만 갱신
        CreateMonsterPrefab(MonsterType.Mosquito, "Placeholder_Mosquito", 1, 1.8f, 100, 1.5f, 0.6f, new Color(0.35f, 0.35f, 0.4f));
        CreateMonsterPrefab(MonsterType.FruitFly, "Placeholder_FruitFly", 1, 1.5f, 100, 1.0f, 0.5f, new Color(0.8f, 0.5f, 0.2f));
        CreateMonsterPrefab(MonsterType.Beetle, "Placeholder_Beetle", 2, 1.2f, 200, 2.0f, 0.8f, new Color(0.2f, 0.5f, 0.25f));
        CreateMonsterPrefab(MonsterType.Cockroach, "Placeholder_Cockroach", 1, 1.6f, 200, 1.5f, 0.7f, new Color(0.45f, 0.25f, 0.1f));
        CreateMonsterPrefab(MonsterType.Wasp, "Placeholder_Wasp", 1, 2.4f, 300, 1.0f, 0.7f, new Color(0.95f, 0.8f, 0.1f));
        // 특수 웨이브 보스 (일반보다 3배 크기). 분열/무제한 번식/빠른 돌진 같은 특성은 진짜 프리팹(조혜민)에서
        CreateMonsterPrefab(MonsterType.GiantFruitFly, "Placeholder_GiantFruitFly", 4, 1.5f, 600, 1.5f, 1.5f, new Color(0.65f, 0.35f, 0.1f));
        CreateMonsterPrefab(MonsterType.GiantWasp, "Placeholder_GiantWasp", 5, 2.4f, 700, 1.0f, 2.1f, new Color(0.85f, 0.6f, 0.05f));

        // 기획서 웨이브 표 (노션 12/19 수정본). 1웨이브는 전부 즉시, 2웨이브부터 60% / 10초 후 나머지.
        // 4, 8 웨이브는 특수 웨이브 (대왕 1 + 일반 3, 전부 즉시). 9웨이브부터는 WaveSet 이 자동 계산.
        //                       모기 초파리 딱정 바퀴 말벌
        var waves = new List<WaveData>
        {
            MakeWave("Wave_01", false, 5, 0, 0, 0, 0, 1f),
            MakeWave("Wave_02", false, 5, 2, 0, 0, 0, 0.6f),
            MakeWave("Wave_03", false, 5, 2, 0, 0, 1, 0.6f),
            MakeWave("Wave_04", true,  0, 3, 0, 0, 0, 1f, giantFruitFly: 1),
            MakeWave("Wave_05", false, 5, 3, 1, 0, 2, 0.6f),
            MakeWave("Wave_06", false, 5, 3, 1, 1, 3, 0.6f),
            MakeWave("Wave_07", false, 5, 3, 2, 2, 3, 0.6f),
            MakeWave("Wave_08", true,  0, 0, 0, 0, 3, 1f, giantWasp: 1),
        };

        var set = LoadOrCreate<WaveSet>($"{DataDir}/WaveSet.asset");
        set.waves.Clear();
        set.waves.AddRange(waves);
        set.extraPerWave = 2;
        set.addOrder = new[] { MonsterType.Mosquito, MonsterType.FruitFly, MonsterType.Beetle, MonsterType.Wasp, MonsterType.Cockroach };
        set.specialEvery = 4;
        set.fruitFlySwarmStart = 3; set.fruitFlySwarmStep = 4;
        set.waspSwarmStart = 3; set.waspSwarmStep = 3;
        set.bossHpStep = 1; // 기획: 재등장마다 보스 체력 증가 (수치 미정, 임시)
        EditorUtility.SetDirty(set);

        // 기획에서 빠진 아이템 정리
        AssetDatabase.DeleteAsset($"{UpgradeDir}/Upgrade_Trophy.asset");
        AssetDatabase.DeleteAsset($"{UpgradeDir}/Upgrade_HandDistance.asset");

        // 능력치 강화형
        MakeStat("Upgrade_BigGlove", "왕장갑", "손 크기, 박수 반경 +15px, 두 손 최대 거리 +40px\n최대: 3번째 박수마다 거대 박수(반경 180px, 피해 2)", StatType.ClapRange, 0.15f, 3,
            new StatEffect(StatType.MaxHandDistance, 0.4f), new StatEffect(StatType.HandScale, 0.3f)); // 2차 플테: 손이 더 커 보이게 +15% → +30%
        MakeStat("Upgrade_EnergyDrink", "에너지 드링크", "박수 쿨타임 -0.15초\n최대: 3번째 박수마다 3초간 쿨타임 0.15초", StatType.ClapCooldown, -0.15f, 3);
        MakeStat("Upgrade_CoupleRing", "우정 팔찌", "동시 입력 허용 시간 +0.05초\n최대: 3번째 박수마다 십자 레이저", StatType.TimingWindow, 0.05f, 3);
        MakeStat("Upgrade_Sneakers", "운동화", "손 이동 속도 +50px/s\n최대: 3번째 박수마다 3초간 질주(속도 +50%, 스턴 무시)", StatType.HandSpeed, 0.5f, 3);
        MakeStat("Upgrade_PowerGlove", "파워 장갑", "박수 공격력 +1\n최대: 처치한 몬스터가 폭발(반경 100px, 피해 1, 박수당 최대 3번)", StatType.ClapDamage, 1f, 2);
        // 오브젝트 생성형 (다음 웨이브 첫 박수 때 자동 생성)
        MakeConsumable("Upgrade_Trap", "트랩", "다음 웨이브 첫 박수 때 생성. 8초간 450px 안 몬스터를 끌어당김", ConsumableType.Trap);
        MakeConsumable("Upgrade_Web", "거미줄", "다음 웨이브 첫 박수 때 생성. 8초간 300px 안 몬스터 이동 정지", ConsumableType.Web);
        MakeConsumable("Upgrade_Bomb", "폭탄", "다음 웨이브 첫 박수 때 생성. 2초 후 폭발, 350px 안 몬스터에 피해 2", ConsumableType.Bomb);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Sesco] 샘플 데이터 생성/갱신 완료 (Assets/Data, Assets/Prefabs)");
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
        EnsureMonsterEntries(so.FindProperty("monsterPrefabs"));
        so.FindProperty("playArea").objectReferenceValue = box;
        so.FindProperty("monsterParent").objectReferenceValue = inGameRoot.transform;
        so.ApplyModifiedProperties();

        so = new SerializedObject(um);
        so.FindProperty("playerStats").objectReferenceValue = stats;
        so.FindProperty("itemInventory").objectReferenceValue = inv;
        RefreshUpgradePool(so.FindProperty("pool"));
        var cardsProp = so.FindProperty("cards");
        cardsProp.arraySize = cards.Count;
        for (int i = 0; i < cards.Count; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = managers;
        Debug.Log("[Sesco] 씬 세팅 완료. Ctrl+S 로 씬 저장하고, Game 뷰 해상도를 1920x1080 으로 맞추세요.");
    }

    // ───────── helpers ─────────

    /// WaveManager.monsterPrefabs 에 없는 종류만 임시 몬스터로 추가 (연결된 항목은 건드리지 않음)
    static void EnsureMonsterEntries(SerializedProperty mp)
    {
        foreach (MonsterType type in System.Enum.GetValues(typeof(MonsterType)))
        {
            bool found = false;
            for (int i = 0; i < mp.arraySize; i++)
            {
                var entry = mp.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("type").intValue != (int)type) continue;
                found = true;
                // 임시 몬스터가 연결돼 있으면 진짜 몬스터로 교체
                var prefabProp = entry.FindPropertyRelative("prefab");
                var real = RealMonsterPrefab(type);
                if (real != null && (prefabProp.objectReferenceValue == null || prefabProp.objectReferenceValue.name.StartsWith("Placeholder_")))
                    prefabProp.objectReferenceValue = real;
                break;
            }
            if (found) continue;
            mp.arraySize++;
            var e = mp.GetArrayElementAtIndex(mp.arraySize - 1);
            e.FindPropertyRelative("type").intValue = (int)type;
            e.FindPropertyRelative("prefab").objectReferenceValue = RealMonsterPrefab(type) ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Placeholder_{type}.prefab");
        }
    }

    /// 혜민 몬스터 프리팹 (Assets/Prefabs/Monsters). 없으면 null
    static GameObject RealMonsterPrefab(MonsterType type)
    {
        string name = type == MonsterType.GiantFruitFly ? "BigFruitFly" : type == MonsterType.GiantWasp ? "BigWasp" : type.ToString();
        return AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Monsters/{name}.prefab");
    }

    /// 강화 아이템 풀은 Assets/Data/Upgrades 폴더 기준으로 매번 다시 채움 (새 아이템 추가, 지워진 아이템 정리)
    static void RefreshUpgradePool(SerializedProperty poolProp)
    {
        var guids = AssetDatabase.FindAssets("t:UpgradeData", new[] { UpgradeDir });
        poolProp.arraySize = guids.Length;
        for (int i = 0; i < guids.Length; i++)
            poolProp.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guids[i]));
    }

    static WaveData MakeWave(string name, bool special, int mosquito, int fruitFly, int beetle, int cockroach, int wasp, float initialRatio,
        int giantFruitFly = 0, int giantWasp = 0)
    {
        string path = $"{WaveDir}/{name}.asset";
        var w = LoadOrCreate<WaveData>(path);
        w.isSpecial = special;
        w.timeLimit = 60f;
        w.mosquito = mosquito; w.fruitFly = fruitFly; w.beetle = beetle; w.cockroach = cockroach; w.wasp = wasp;
        w.giantFruitFly = giantFruitFly; w.giantWasp = giantWasp;
        w.initialRatio = initialRatio;
        w.delayedSpawnTime = 10f;
        EditorUtility.SetDirty(w);
        return w;
    }

    static void MakeStat(string file, string title, string desc, StatType stat, float value, int maxStacks, params StatEffect[] extra)
    {
        var u = LoadOrCreate<UpgradeData>($"{UpgradeDir}/{file}.asset");
        u.displayName = title;
        u.description = desc;
        u.kind = UpgradeKind.Stat;
        u.stat = stat;
        u.modifier = ModifierType.Add;
        u.value = value;
        u.extraEffects = extra;
        u.maxStacks = maxStacks;
        EditorUtility.SetDirty(u);
    }

    static void MakeConsumable(string file, string title, string desc, ConsumableType type)
    {
        var u = LoadOrCreate<UpgradeData>($"{UpgradeDir}/{file}.asset");
        u.displayName = title;
        u.description = desc;
        u.kind = UpgradeKind.Consumable;
        u.consumable = type;
        u.charges = 1;
        u.maxStacks = 999; // 기획: 강화 단계 없음 → 계속 등장
        EditorUtility.SetDirty(u);
    }

    static void CreateMonsterPrefab(MonsterType type, string name, int hp, float speed, int score, float turn, float size, Color color)
    {
        string path = $"{PrefabDir}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            // 이미 있으면 수치만 갱신
            var root = PrefabUtility.LoadPrefabContents(path);
            var existing = root.GetComponent<PlaceholderMonster>();
            if (existing != null) SetMonsterValues(existing, type, hp, speed, score, turn);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }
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
        SetMonsterValues(m, type, hp, speed, score, turn);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static void SetMonsterValues(PlaceholderMonster m, MonsterType type, int hp, float speed, int score, float turn)
    {
        var so = new SerializedObject(m);
        so.FindProperty("type").intValue = (int)type;
        so.FindProperty("maxHealth").intValue = hp;
        so.FindProperty("moveSpeed").floatValue = speed;
        so.FindProperty("scoreValue").intValue = score;
        so.FindProperty("directionChangeInterval").floatValue = turn;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ───────── 팀원 작업 연결 ─────────

    [MenuItem("Sesco/4. 팀원 손·박수·몬스터 연결")]
    public static void ConnectTeamWork()
    {
        // 손 P1(왼손), P2(오른손) + 박수 판정(ClapSystem)
        var p1 = PlacePrefab($"{PrefabDir}/P1.prefab", "P1", new Vector3(-1.5f, 0f, 0f));
        var p2 = PlacePrefab($"{PrefabDir}/P2.prefab", "P2", new Vector3(1.5f, 0f, 0f));
        var clap = PlacePrefab($"{PrefabDir}/ClapSystem.prefab", "ClapSystem", Vector3.zero);
        if (p1 == null || p2 == null || clap == null)
        {
            Debug.LogError("[Sesco] P1/P2/ClapSystem 프리팹을 Assets/Prefabs 에서 찾지 못함");
            return;
        }

        SetHandSide(p1, true);
        SetHandSide(p2, false);

        var cc = clap.GetComponent<ClapController>();
        var so = new SerializedObject(cc);
        so.FindProperty("p1").objectReferenceValue = p1.GetComponent<PlayerController>();
        so.FindProperty("p2").objectReferenceValue = p2.GetComponent<PlayerController>();
        so.ApplyModifiedProperties();

        // 혜민 몬스터 프리팹(Prefabs/Monsters/<종류>.prefab)을 웨이브에 연결. 없는 종류는 임시 몬스터 유지
        var wm = Object.FindObjectOfType<WaveManager>();
        int linked = 0;
        if (wm != null)
        {
            var wso = new SerializedObject(wm);
            var mp = wso.FindProperty("monsterPrefabs");
            EnsureMonsterEntries(mp); // 새로 생긴 종류(대왕 몬스터 등)도 목록에 넣기
            for (int i = 0; i < mp.arraySize; i++)
            {
                var e = mp.GetArrayElementAtIndex(i);
                var type = (MonsterType)e.FindPropertyRelative("type").intValue;
                var real = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Monsters/{type}.prefab");
                if (real == null) continue;
                e.FindPropertyRelative("prefab").objectReferenceValue = real;
                linked++;
            }
            wso.ApplyModifiedProperties();
        }

        // 새 강화 아이템(파워 장갑 등)도 풀에 넣기
        var um = Object.FindObjectOfType<UpgradeManager>();
        if (um != null)
        {
            var uso = new SerializedObject(um);
            RefreshUpgradePool(uso.FindProperty("pool"));
            uso.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[Sesco] 팀원 작업 연결 완료: P1/P2/ClapSystem 배치, 진짜 몬스터 프리팹 {linked}종 연결. Ctrl+S 로 저장하세요.");
    }

    static GameObject PlacePrefab(string path, string name, Vector3 pos)
    {
        var existing = GameObject.Find(name);
        if (existing != null) return existing;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.position = pos;
        Undo.RegisterCreatedObjectUndo(go, "Place " + name);
        return go;
    }

    static void SetHandSide(GameObject hand, bool left)
    {
        var pc = hand.GetComponent<PlayerController>();
        if (pc == null) return;
        var so = new SerializedObject(pc);
        so.FindProperty("isLeft").boolValue = left;
        so.ApplyModifiedProperties();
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
