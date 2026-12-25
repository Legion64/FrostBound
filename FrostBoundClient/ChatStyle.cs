using Il2CppTMPro;
using FrostBound;
using UnityEngine;
using UnityEngine.UI;
using static FrostBoundClient.CanvasUI;

namespace FrostBoundClient;

internal static class ChatStyle
{
    static TextMeshProUGUI hint;
    static Image background;
    static float width;
    static float fadeAt;
    static string previous = "";
    static int selected;

    internal static string Plain(string s) => s.Replace('<','‹').Replace('>','›').Replace('\r',' ').Replace('\n',' ');

    internal static void Setup()
    {
        m_ChatIsOpen = false;
        var chat = m_ChatScrollView.GetComponent<RectTransform>();
        width = Mathf.Clamp(chat.parent.GetComponent<RectTransform>()?.rect.width * .38f ?? 460, 340, 520);
        chat.sizeDelta = new Vector2(width, 206);
        chat.anchoredPosition = new Vector2(32 + width / 2, 214);
        background = chat.GetComponent<Image>();
        var layout = m_ChatContentTransform.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 9, 9);
        layout.spacing = 6;
        var field = s_ChatInputField;
        field.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 40);
        field.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -126);
        field.GetComponent<Image>().color = new Color(.055f,.11f,.15f,.97f);
        field.richText = false;
        field.pointSize = 17;
        field.textComponent.color = Color.white;
        field.caretColor = new Color(.46f,.94f,.92f);
        var placeholder = field.placeholder.GetComponent<TextMeshProUGUI>();
        placeholder.enableAutoSizing = true;
        placeholder.fontSizeMin = 11;
        placeholder.fontSizeMax = 17;
        placeholder.text = ModText.Get("Write a message or type TP to find a player");
        placeholder.color = new Color(.68f,.8f,.85f);
        hint = GameObject.Instantiate(placeholder.gameObject, field.transform).GetComponent<TextMeshProUGUI>();
        hint.gameObject.SetActive(true);
        hint.enabled = true;
        hint.fontStyle = FontStyles.Normal;
        hint.fontSize = 14;
        hint.fontSizeMax = 14;
        hint.richText = false;
        hint.color = new Color(.64f,.95f,.96f);
        hint.raycastTarget = false;
        var rect = hint.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f,0);
        rect.sizeDelta = new Vector2(width - 10, 42);
        rect.anchoredPosition = new Vector2(0,-22);
        m_ChatScrollBar.gameObject.SetActive(false);
        m_ChatScrollView.verticalScrollbar = null;
        fadeAt = 0;
    }

    internal static void Message(TextMeshProUGUI label, string text)
    {
        label.rectTransform.sizeDelta = new Vector2(width - 46, 0);
        label.enableAutoSizing = false;
        label.fontSize = 16;
        label.richText = true;
        label.color = new Color(.94f,.97f,1);
        label.text = $"<size=80%><color=#99B1C2>{DateTime.Now:HH:mm}</color></size>   {text}";
        fadeAt = Time.unscaledTime + 10;
    }

    internal static void Update()
    {
        if (!background || !hint || !s_ChatInputField) return;
        float alpha = m_ChatIsOpen ? .87f : .62f * Mathf.Clamp01(fadeAt - Time.unscaledTime);
        background.color = new Color(.03f,.065f,.09f,alpha);
        if (!m_ChatIsOpen) { previous = ""; selected = 0; return; }
        var field = s_ChatInputField;
        string raw = field.text.TrimStart();
        if (raw != previous) { previous = raw; selected = 0; }
        bool host = RoomMenu.ActiveRoom?.IsHost == true;
        string cmd = raw.Split(' ')[0].ToLowerInvariant();
        if (cmd is not ("tp" or "/tp") && !(host && cmd is "/kick" or "/ban"))
        {
            hint.text = ModText.Get("Enter   Send      Esc   Cancel      TP   Teleport") + (host ? "     /kick   /ban" : "");
            return;
        }
        var names = PlayerPanel.Suggestions(raw.Substring(cmd.Length).Trim());
        if (names.Count == 0) { hint.text = cmd + "   •   " + ModText.Get("No matching players"); return; }
        if (Input.GetKeyDown(KeyCode.DownArrow)) selected++;
        if (Input.GetKeyDown(KeyCode.UpArrow)) selected += names.Count - 1;
        selected %= names.Count;
        hint.text = $"{cmd}   {Plain(names[selected])}     {selected+1}/{names.Count}    " + ModText.Get("↑ ↓ Select    Tab Complete");
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            field.text = cmd + " " + names[selected];
            field.ActivateInputField();
            field.MoveTextEnd(false);
        }
    }
}
