using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using UnityEngine.Events;
using UnityEditor.Events;

public static class LeaderboardUIConfigurator
{
    static readonly Color Cyan = new Color32(101,226,255,255);
    static readonly Color Dark = new Color32(9,12,20,250);
    static readonly Color White = new Color32(235,241,250,255);

    [MenuItem("Tools/UNSTABLE/Create Leaderboard UI")]
    static void Create()
    {
        GameObject parent = Selection.activeGameObject;
        if (!parent || !parent.GetComponent<RectTransform>() || !parent.GetComponentInParent<Canvas>(true))
        { EditorUtility.DisplayDialog("Leaderboard", "Select your GameOverPanel under a Canvas first.", "OK"); return; }
        if (parent.transform.Find("LeaderboardPanel"))
        { EditorUtility.DisplayDialog("Leaderboard", "LeaderboardPanel already exists. Delete it first if you want to regenerate it.", "OK"); return; }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        var panel = Rect("LeaderboardPanel", parent.transform, new Vector2(.55f,.08f), new Vector2(.98f,.92f));
        panel.gameObject.AddComponent<Image>().color = Dark;
        var title = Text("LeaderboardTitle", panel, "TOP SURVIVORS", 32, Cyan, new Vector2(.05f,.89f), new Vector2(.95f,.99f));
        title.fontStyle = FontStyles.Bold;
        var list = Text("LeaderboardText", panel, "No records yet", 24, White, new Vector2(.07f,.31f), new Vector2(.93f,.88f));
        list.alignment = TextAlignmentOptions.TopLeft;
        list.textWrappingMode = TextWrappingModes.NoWrap;
        list.richText = true;
        var rank = Text("RankText", panel, "Enter your name", 24, Cyan, new Vector2(.05f,.23f), new Vector2(.95f,.30f));
        var inputRect = Rect("PlayerNameInput", panel, new Vector2(.07f,.13f), new Vector2(.93f,.22f));
        var inputImage = inputRect.gameObject.AddComponent<Image>();
        inputImage.color = new Color32(30,40,55,255);
        var input = inputRect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = inputImage;
        var viewport = Rect("Text Area", inputRect, new Vector2(.03f,.05f), new Vector2(.97f,.95f));
        viewport.gameObject.AddComponent<RectMask2D>();
        var placeholder = Text("Placeholder", viewport, "Enter your name...", 24, new Color32(145,158,175,255), Vector2.zero, Vector2.one);
        placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        var inputText = Text("Text", viewport, "", 24, White, Vector2.zero, Vector2.one);
        inputText.alignment = TextAlignmentOptions.MidlineLeft;
        inputText.richText = false;
        inputText.textWrappingMode = TextWrappingModes.NoWrap;
        input.textViewport = viewport;
        input.textComponent = inputText;
        input.placeholder = placeholder;
        input.characterLimit = 16;
        input.lineType = TMP_InputField.LineType.SingleLine;
        var buttonRect = Rect("SubmitButton", panel, new Vector2(.07f,.02f), new Vector2(.93f,.11f));
        var image = buttonRect.gameObject.AddComponent<Image>();
        image.color = Cyan;
        var button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Text("Label", buttonRect, "SUBMIT SCORE", 24, Dark, Vector2.zero, Vector2.one).fontStyle = FontStyles.Bold;
        var leaderboard = panel.gameObject.AddComponent<SurvivalLeaderboard>();
        leaderboard.playerNameInput = input;
        leaderboard.leaderboardText = list;
        leaderboard.rankText = rank;
        leaderboard.submitButton = buttonRect.gameObject;
        leaderboard.maxEntries = 10;
        UnityEventTools.AddPersistentListener(button.onClick, new UnityAction(leaderboard.SubmitScore));
        EditorUtility.SetDirty(leaderboard);
        EditorUtility.SetDirty(button);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(parent.scene);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = panel.gameObject;
        Debug.Log("Leaderboard UI created. Adjust its RectTransform if needed and save your scene.");
    }

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create Leaderboard UI");
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return rect;
    }

    static TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color color, Vector2 min, Vector2 max)
    {
        var rect = Rect(name, parent, min, max);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10;
        text.fontSizeMax = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }
}
