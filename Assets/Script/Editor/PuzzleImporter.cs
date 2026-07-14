using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System;

/// <summary>
/// CSV 파일로부터 대화형 퍼즐 데이터(DialogueData, PuzzleData)를 생성하고
/// 데이터베이스에 자동으로 등록하는 에디터 툴입니다.
/// </summary>
public class PuzzleImporter : EditorWindow
{
    // =================================================================================
    // Private Member Variables (Serialized)
    // =================================================================================

    [Tooltip("읽어올 원본 CSV 파일 (Assets 폴더 내 위치)")]
    [SerializeField]
    private TextAsset sourceCSV;

    [Tooltip("생성된 애셋을 저장할 기본 경로 (예: Assets/Data/Puzzles)")]
    [SerializeField]
    private string puzzleDataSavePath = "Assets/Data/Puzzles";

    [Tooltip("연결할 메인 PuzzleDatabase 애셋")]
    [SerializeField]
    private PuzzleDatabase puzzleDatabase;

    // =================================================================================
    // Unity Event Functions (Editor)
    // =================================================================================

    /// <summary>
    /// 에디터 툴의 GUI를 그립니다.
    /// </summary>
    private void OnGUI()
    {
        GUILayout.Label("Dialogue Puzzle Importer", EditorStyles.boldLabel);

        // --- 입력 필드 ---
        sourceCSV = (TextAsset)EditorGUILayout.ObjectField("Source CSV File", sourceCSV, typeof(TextAsset), false);
        puzzleDataSavePath = EditorGUILayout.TextField("Save Path", puzzleDataSavePath);
        puzzleDatabase = (PuzzleDatabase)EditorGUILayout.ObjectField("Database", puzzleDatabase, typeof(PuzzleDatabase), false);

        EditorGUILayout.Space(10);

        // --- 실행 버튼 ---
        if (GUILayout.Button("Import Dialogues"))
        {
            if (IsValidSettings())
            {
                ImportDialogues();
            }
        }

        EditorGUILayout.Space(10);

        // --- 도움말 ---
        EditorGUILayout.HelpBox(
            "CSV Format (8 Columns):\n" +
            "DialogueID, FacilityType, SentenceIndex, SegmentIndex, Text, IsSlot, Furigana, Translation\n\n" +
            "Example:\n" +
            "Gas_Ep1, GasStation, 1, 1, \"안녕하세요\", FALSE, , \"Hello\"\n" +
            "Gas_Ep1, GasStation, 1, 2, \"기름\", TRUE, \"きろ\", \"Oil\"\n" +
            "Gas_Ep1, GasStation, 2, 1, \"감사합니다\", FALSE, , \"Thanks\"",
            MessageType.Info);
    }

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 메뉴 아이템을 통해 윈도우를 엽니다.
    /// </summary>
    [MenuItem("Tools/Puzzle Importer")]
    public static void ShowWindow()
    {
        GetWindow<PuzzleImporter>("Puzzle Importer");
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    /// <summary>
    /// 설정이 유효한지 검사하고, 필요한 경우 자동 수정(DB 검색)을 시도합니다.
    /// </summary>
    private bool IsValidSettings()
    {
        if (sourceCSV == null)
        {
            Debug.LogError("CSV 파일이 없습니다.");
            return false;
        }
        if (string.IsNullOrEmpty(puzzleDataSavePath))
        {
            Debug.LogError("저장 경로가 비어있습니다.");
            return false;
        }
        if (puzzleDatabase == null)
        {
            puzzleDatabase = FindPuzzleDatabase();
            if (puzzleDatabase == null)
            {
                Debug.LogError("PuzzleDatabase를 찾을 수 없습니다.");
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 프로젝트 내에서 PuzzleDatabase 애셋을 검색합니다.
    /// </summary>
    private PuzzleDatabase FindPuzzleDatabase()
    {
        string[] guids = AssetDatabase.FindAssets("t:PuzzleDatabase");
        if (guids.Length == 0) return null;
        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<PuzzleDatabase>(path);
    }

    /// <summary>
    /// CSV를 파싱하고 데이터를 생성하는 메인 로직입니다.
    /// </summary>
    private void ImportDialogues()
    {
        // 1. CSV 파싱 및 구조화
        var dialogueMap = ParseCSV(sourceCSV.text);

        if (dialogueMap == null || dialogueMap.Count == 0) return;

        Debug.Log($"총 {dialogueMap.Count}개의 대화 세트를 감지했습니다. 생성 시작...");

        AssetDatabase.StartAssetEditing();

        var dialoguesByFacility = new Dictionary<FacilityType, List<DialogueData>>();

        try
        {
            foreach (var dialogueEntry in dialogueMap)
            {
                string dialogueID = dialogueEntry.Key;
                // ParseCSV의 반환값에는 이름이 지정되어 있으므로 .facility, .sentences 접근 가능
                FacilityType facility = dialogueEntry.Value.facility;
                var sentencesMap = dialogueEntry.Value.sentences;

                // 2. 저장 경로 생성 (Facility/DialogueID 별 폴더)
                string folderPath = Path.Combine(puzzleDataSavePath, facility.ToString(), dialogueID);
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                List<PuzzleData> generatedPuzzles = new List<PuzzleData>();

                // 3. 각 문장(Sentence)별 PuzzleData 생성
                // SentenceIndex 순서대로 정렬
                foreach (var sentenceIndex in sentencesMap.Keys.OrderBy(k => k))
                {
                    List<SentenceSegment> segments = sentencesMap[sentenceIndex];

                    // PuzzleData 애셋 생성
                    string puzzleAssetName = $"Sentence_{sentenceIndex:D2}.asset";
                    string puzzlePath = Path.Combine(folderPath, puzzleAssetName);

                    PuzzleData puzzleData = CreateOrUpdateAsset<PuzzleData>(puzzlePath);
                    puzzleData.segments = new List<SentenceSegment>(segments);
                    EditorUtility.SetDirty(puzzleData);

                    generatedPuzzles.Add(puzzleData);
                }

                // 4. DialogueData 생성 및 퍼즐 연결
                string dialoguePath = Path.Combine(folderPath, $"{dialogueID}.asset");
                DialogueData dialogueData = CreateOrUpdateAsset<DialogueData>(dialoguePath);

                dialogueData.dialogueID = dialogueID;
                dialogueData.sentences = generatedPuzzles;
                EditorUtility.SetDirty(dialogueData);

                // DB 업데이트용 리스트에 추가
                if (!dialoguesByFacility.ContainsKey(facility))
                {
                    dialoguesByFacility[facility] = new List<DialogueData>();
                }
                dialoguesByFacility[facility].Add(dialogueData);
            }

            // 5. Database 업데이트
            UpdateDatabase(dialoguesByFacility);
        }
        catch (Exception e)
        {
            Debug.LogError($"Import 중 오류 발생: {e.Message}\n{e.StackTrace}");
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log("Dialogue Import 완료!");
    }

    /// <summary>
    /// CSV 텍스트를 파싱하여 계층 구조로 변환합니다.
    /// </summary>
    private Dictionary<string, (FacilityType facility, Dictionary<int, List<SentenceSegment>> sentences)> ParseCSV(string csvText)
    {
        // [수정됨] 딕셔너리 값(Value)인 튜플의 요소 이름을 명시적으로 지정했습니다.
        var result = new Dictionary<string, (FacilityType facility, Dictionary<int, List<SentenceSegment>> sentences)>();

        string[] lines = csvText.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i];
            string[] cols = line.Split(',');

            if (cols.Length < 8)
            {
                Debug.LogWarning($"줄 {i + 1}: 형식이 잘못되었습니다. - {line}");
                continue;
            }

            try
            {
                // 데이터 추출
                string dialogueID = cols[0].Trim();
                FacilityType facility = (FacilityType)Enum.Parse(typeof(FacilityType), cols[1].Trim());
                int sentenceIdx = int.Parse(cols[2].Trim());
                // int segmentIdx = int.Parse(cols[3].Trim()); // 사용 안 함
                string text = cols[4].Trim().Trim('"');
                bool isSlot = bool.Parse(cols[5].Trim());
                string furigana = cols[6].Trim().Trim('"');
                string translation = cols[7].Trim().Trim('"');

                // 맵에 DialogueID 항목이 없으면 생성
                if (!result.ContainsKey(dialogueID))
                {
                    result[dialogueID] = (facility, new Dictionary<int, List<SentenceSegment>>());
                }

                // [수정됨] 이제 result 딕셔너리의 튜플 요소 이름(sentences)이 정의되었으므로 접근 가능합니다.
                var sentences = result[dialogueID].sentences;

                // 문장 항목이 없으면 생성
                if (!sentences.ContainsKey(sentenceIdx))
                {
                    sentences[sentenceIdx] = new List<SentenceSegment>();
                }

                // 세그먼트 데이터 생성
                SentenceSegment segment = new SentenceSegment
                {
                    isDropBox = isSlot,
                    text = text,
                    furigana = furigana,
                    translation = translation
                };

                sentences[sentenceIdx].Add(segment);
            }
            catch (Exception ex)
            {
                Debug.LogError($"줄 {i + 1} 파싱 오류: {ex.Message} / {line}");
            }
        }

        return result;
    }

    /// <summary>
    /// 지정된 경로에 애셋을 생성하거나, 이미 존재하면 로드합니다.
    /// </summary>
    private T CreateOrUpdateAsset<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    /// <summary>
    /// PuzzleDatabase ScriptableObject를 갱신합니다.
    /// </summary>
    private void UpdateDatabase(Dictionary<FacilityType, List<DialogueData>> newDialogues)
    {
        if (puzzleDatabase == null) return;

        puzzleDatabase.facilityDialogueSets.Clear();

        foreach (var pair in newDialogues)
        {
            FacilityDialogueSet set = new FacilityDialogueSet
            {
                facilityType = pair.Key,
                dialogues = pair.Value
            };
            puzzleDatabase.facilityDialogueSets.Add(set);
        }

        EditorUtility.SetDirty(puzzleDatabase);
    }
}