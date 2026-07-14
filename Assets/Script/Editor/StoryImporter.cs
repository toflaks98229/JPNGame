using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System;

/// <summary>
/// CSV 파일로부터 대화(StoryData)를 생성하고 데이터베이스에 등록하는 에디터 툴입니다.
/// Situation(상황) 컬럼 파싱 기능이 추가되었습니다.
/// </summary>
public class StoryImporter : EditorWindow
{
    // =================================================================================
    // Private Member Variables
    // =================================================================================

    [Header("Settings")]
    [SerializeField] private TextAsset sourceCSV;
    [SerializeField] private string savePath = "Assets/Data/Stories";
    [SerializeField] private StoryDatabase storyDatabase;
    [SerializeField] private string spriteSearchFolder = "Assets/Data/Image/Characters";

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    private void OnGUI()
    {
        GUILayout.Label("Story Dialogue Importer", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        sourceCSV = (TextAsset)EditorGUILayout.ObjectField("CSV File", sourceCSV, typeof(TextAsset), false);
        savePath = EditorGUILayout.TextField("Save Path", savePath);
        storyDatabase = (StoryDatabase)EditorGUILayout.ObjectField("Target Database", storyDatabase, typeof(StoryDatabase), false);

        EditorGUILayout.Space();
        spriteSearchFolder = EditorGUILayout.TextField("Sprite Folder", spriteSearchFolder);

        EditorGUILayout.Space(20);

        if (GUILayout.Button("Import Stories", GUILayout.Height(40)))
        {
            if (IsValid()) Import();
        }

        EditorGUILayout.HelpBox(
            "CSV Format (7 Columns):\n" +
            "ID, Facility, Situation, Order, Speaker, Text, SpriteName\n\n" +
            "Example:\n" +
            "Gas_01, GasStation, Intro_LackOil, 1, Staff, \"Oil needed?\", npc_01",
            MessageType.Info);
    }

    [MenuItem("Tools/Story Importer")]
    public static void ShowWindow()
    {
        GetWindow<StoryImporter>("Story Importer");
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    private bool IsValid()
    {
        if (sourceCSV == null) { Debug.LogError("CSV 파일이 없습니다."); return false; }
        if (storyDatabase == null) { Debug.LogError("Database가 연결되지 않았습니다."); return false; }
        return true;
    }

    private void Import()
    {
        var rawData = ParseCSV(sourceCSV.text);
        if (rawData == null) return;

        Debug.Log($"총 {rawData.Count}개의 스토리 감지. 생성 시작...");
        AssetDatabase.StartAssetEditing();

        Dictionary<FacilityType, List<StoryData>> dbMap = new Dictionary<FacilityType, List<StoryData>>();

        foreach (var entry in rawData)
        {
            string storyID = entry.Key;
            FacilityType facility = entry.Value.facility;
            string situation = entry.Value.situation;
            var lines = entry.Value.lines;

            // 1. 폴더 생성
            string folderPath = Path.Combine(savePath, facility.ToString());
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            // 2. 에셋 생성/로드
            string assetPath = Path.Combine(folderPath, $"{storyID}.asset");
            StoryData storyAsset = AssetDatabase.LoadAssetAtPath<StoryData>(assetPath);

            if (storyAsset == null)
            {
                storyAsset = ScriptableObject.CreateInstance<StoryData>();
                AssetDatabase.CreateAsset(storyAsset, assetPath);
            }

            // 3. 데이터 채우기
            storyAsset.storyID = storyID;
            storyAsset.facilityType = facility;
            storyAsset.situation = situation;
            storyAsset.dialogues = new List<StoryDialogueData>();

            foreach (var order in lines.Keys.OrderBy(k => k))
            {
                var data = lines[order];
                Sprite foundSprite = FindSprite(data.spriteName);

                storyAsset.dialogues.Add(new StoryDialogueData
                {
                    speakerName = data.speaker,
                    sentence = data.text,
                    speakerSprite = foundSprite
                });
            }

            EditorUtility.SetDirty(storyAsset);

            if (!dbMap.ContainsKey(facility)) dbMap[facility] = new List<StoryData>();
            dbMap[facility].Add(storyAsset);
        }

        // DB 갱신
        UpdateDatabase(dbMap);

        AssetDatabase.StopAssetEditing();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Story Import 완료!");
    }

    /// <summary>
    /// CSV 파싱: ID, Facility, Situation, Order, Speaker, Text, SpriteName
    /// </summary>
    private Dictionary<string, (FacilityType facility, string situation, Dictionary<int, TempLineData> lines)> ParseCSV(string text)
    {
        var result = new Dictionary<string, (FacilityType, string, Dictionary<int, TempLineData>)>();
        string[] rows = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        for (int i = 1; i < rows.Length; i++)
        {
            string[] cols = ParseCsvLine(rows[i]);

            // [오류 수정] 컬럼 개수 부족 체크
            if (cols.Length < 6) continue;

            // [오류 수정] ID(첫 번째 컬럼)가 비어있으면 쉼표만 있는 빈 줄로 간주하고 건너뜀
            if (string.IsNullOrWhiteSpace(cols[0])) continue;

            try
            {
                string id = cols[0].Trim();
                // [오류 수정] 대소문자 무시 옵션(true) 추가하여 파싱 안정성 확보
                FacilityType type = (FacilityType)Enum.Parse(typeof(FacilityType), cols[1].Trim(), true);
                string situation = cols[2].Trim();

                // [오류 수정] 숫자 파싱 실패 시 예외 대신 기본값 처리를 원한다면 TryParse 사용 가능
                // 여기서는 에러 로그를 명확히 보기 위해 Parse 유지하되 위쪽의 빈 값 체크로 예방함
                int order = int.Parse(cols[3].Trim());

                string speaker = cols[4].Trim();
                string content = cols[5].Trim().Replace("\\n", "\n");
                string sprite = (cols.Length > 6) ? cols[6].Trim() : "";

                if (!result.ContainsKey(id))
                {
                    result[id] = (type, situation, new Dictionary<int, TempLineData>());
                }

                result[id].Item3[order] = new TempLineData
                {
                    speaker = speaker,
                    text = content,
                    spriteName = sprite
                };
            }
            catch (Exception e)
            {
                Debug.LogError($"CSV Parse Error (Line {i + 1}, ID: {cols[0]}): {e.Message}");
            }
        }
        return result;
    }

    private string[] ParseCsvLine(string line)
    {
        List<string> list = new List<string>();
        string pattern = "^" +
                         "(?:\"(?<val>[^\"]*)\"|(?<val>[^,]*))" +
                         "(?:,(?:\"(?<val>[^\"]*)\"|(?<val>[^,]*)))*" +
                         "$";

        System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(line, pattern);
        if (match.Success)
        {
            foreach (System.Text.RegularExpressions.Capture capture in match.Groups["val"].Captures)
            {
                list.Add(capture.Value);
            }
        }
        return list.ToArray();
    }

    private Sprite FindSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        string[] guids = AssetDatabase.FindAssets($"{spriteName} t:Sprite", new[] { spriteSearchFolder });
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        return null;
    }

    private void UpdateDatabase(Dictionary<FacilityType, List<StoryData>> newMap)
    {
        if (storyDatabase == null) return;

        storyDatabase.storySets.Clear();

        foreach (var kvp in newMap)
        {
            storyDatabase.storySets.Add(new StoryDialogueSet
            {
                facilityType = kvp.Key,
                stories = kvp.Value
            });
        }
        EditorUtility.SetDirty(storyDatabase);
    }

    private class TempLineData
    {
        public string speaker;
        public string text;
        public string spriteName;
    }
}