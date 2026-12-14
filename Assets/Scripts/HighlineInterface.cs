using UnityEngine;

public sealed partial class HighlineGame
{
    private static readonly Color UiAmber = new Color(1f, .73f, .42f);
    private static readonly Color UiTeal = new Color(.44f, .89f, .79f);
    private static readonly Color UiDanger = new Color(1f, .38f, .32f);
    private static readonly Color UiText = new Color(.94f, .96f, .98f);
    private static readonly Color UiSecondaryText = new Color(.72f, .80f, .87f);
    private static readonly Color UiKeyline = new Color(.52f, .66f, .75f, .30f);
    private static readonly Color UiTrack = new Color(.055f, .085f, .12f, .98f);

    private GUIStyle distanceStyle;
    private GUIStyle captionStyle;
    private GUIStyle rightCaptionStyle;
    private GUIStyle menuButtonStyle;
    private GUIStyle keyHintStyle;
    private GUIStyle menuArrowStyle;
    private Texture2D secondaryButtonTexture;
    private Texture2D secondaryHoverTexture;
    private float interfaceScale;

    // Convert layout units before drawing so the font atlas uses the output glyph size.
    private Rect PixelRect(Rect rect)
    {
        float x = Mathf.Round(rect.xMin * interfaceScale);
        float y = Mathf.Round(rect.yMin * interfaceScale);
        float w = Mathf.Round(rect.xMax * interfaceScale) - x;
        float h = Mathf.Round(rect.yMax * interfaceScale) - y;
        return new Rect(x, y, rect.width > 0f ? Mathf.Max(1f, w) : 0f,
            rect.height > 0f ? Mathf.Max(1f, h) : 0f);
    }

    private void DrawLabel(Rect rect, string text, GUIStyle style)
    {
        GUI.Label(PixelRect(rect), text, style);
    }

    private bool DrawButton(Rect rect, string text, GUIStyle style)
    {
        return GUI.Button(PixelRect(rect), text, style);
    }

    private void SetupInterfaceStyles()
    {
        Font body = Resources.Load<Font>("HighlineUI/Pretendard-SemiBold");
        Font display = Resources.Load<Font>("HighlineUI/BarlowCondensed-ExtraBold");

        titleStyle = MakeLabel(body, 44, UiText, TextAnchor.MiddleCenter);
        subtitleStyle = MakeLabel(body, 17, UiSecondaryText, TextAnchor.MiddleCenter);
        subtitleStyle.wordWrap = true;
        alertStyle = MakeLabel(body, 18, UiAmber, TextAnchor.MiddleCenter);
        largeNumberStyle = MakeLabel(display, 53, UiText, TextAnchor.MiddleCenter);
        wordmarkStyle = MakeLabel(display, 130, UiText, TextAnchor.MiddleLeft);
        titleDetailStyle = MakeLabel(body, 21, UiSecondaryText, TextAnchor.MiddleLeft);
        distanceStyle = MakeLabel(display, 63, UiText, TextAnchor.MiddleLeft);
        captionStyle = MakeLabel(body, 16, UiSecondaryText, TextAnchor.MiddleLeft);
        rightCaptionStyle = MakeLabel(body, 16, UiSecondaryText, TextAnchor.MiddleRight);
        keyHintStyle = MakeLabel(body, 14, UiText, TextAnchor.MiddleCenter);
        menuArrowStyle = MakeLabel(body, 24, new Color(.20f, .12f, .07f), TextAnchor.MiddleCenter);

        buttonStyle = MakeButton(body, secondaryButtonTexture, secondaryHoverTexture, UiText, TextAnchor.MiddleCenter);
        menuButtonStyle = MakeButton(body, secondaryButtonTexture, secondaryHoverTexture, UiText, TextAnchor.MiddleLeft);
        primaryButtonStyle = MakeButton(body, primaryButtonTexture, primaryHoverTexture,
            new Color(.13f, .09f, .07f), TextAnchor.MiddleCenter);
        primaryMenuButtonStyle = MakeButton(body, primaryButtonTexture, primaryHoverTexture,
            new Color(.13f, .09f, .07f), TextAnchor.MiddleLeft);
    }

    private GUIStyle primaryMenuButtonStyle;

    private GUIStyle MakeLabel(Font font, int size, Color color, TextAnchor alignment)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Max(1, Mathf.RoundToInt(size * interfaceScale)),
            alignment = alignment,
            fontStyle = font == null ? FontStyle.Bold : FontStyle.Normal,
            padding = new RectOffset(),
            normal = { textColor = color }
        };
        if (font != null) style.font = font;
        return style;
    }

    private GUIStyle MakeButton(Font font, Texture2D surface, Texture2D hover, Color text, TextAnchor alignment)
    {
        int padding = Mathf.RoundToInt(18f * interfaceScale);
        var style = new GUIStyle(GUI.skin.button)
        {
            alignment = alignment,
            fontSize = Mathf.Max(1, Mathf.RoundToInt(19f * interfaceScale)),
            fontStyle = font == null ? FontStyle.Bold : FontStyle.Normal,
            padding = new RectOffset(padding, padding, 0, 0),
            border = new RectOffset(),
            normal = { background = surface, textColor = text },
            hover = { background = hover, textColor = text },
            focused = { background = hover, textColor = text },
            active = { background = hover, textColor = text }
        };
        if (font != null) style.font = font;
        return style;
    }

    private bool DrawTitleButton(Rect rect, string text, bool primary)
    {
        bool clicked = DrawButton(rect, text, primary ? primaryMenuButtonStyle : menuButtonStyle);
        Color edge = primary ? new Color(.33f, .19f, .08f, .60f) : UiKeyline;
        FillRect(new Rect(rect.x, rect.y, rect.width, 1f), edge);
        FillRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), edge);
        if (primary)
        {
            DrawLabel(new Rect(rect.xMax - 53f, rect.y, 38f, rect.height), "→", menuArrowStyle);
        }
        return clicked;
    }

    private void DrawInstrumentPanel(Rect rect, Color accent)
    {
        FillRect(new Rect(rect.x + 2f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, .26f));
        DrawPanel(rect);
        FillRect(new Rect(rect.x, rect.y, rect.width, 1f), UiKeyline);
        FillRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), UiKeyline);
        FillRect(new Rect(rect.x, rect.y, 1f, rect.height), UiKeyline);
        FillRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), UiKeyline);
        FillRect(new Rect(rect.x + 12f, rect.y, 48f, 2f), accent);
    }

    private void DrawDistanceInstrument()
    {
        var card = new Rect(24f, 22f, 215f, 112f);
        DrawInstrumentPanel(card, UiAmber);
        DrawLabel(new Rect(40f, 30f, 174f, 21f), "도달 거리", captionStyle);
        DrawLabel(new Rect(39f, 47f, 185f, 56f), Mathf.FloorToInt(distanceMeters) + " m", distanceStyle);
        FillRect(new Rect(40f, 105f, 181f, 1f), UiKeyline);
        float remaining = recordTarget - distanceMeters;
        bool approaching = distanceMeters >= 3f && remaining > 0f && remaining <= 12f;
        DrawLabel(new Rect(40f, 108f, 121f, 21f), approaching ? "최고 기록까지" : "최고 기록", captionStyle);
        int value = approaching ? Mathf.CeilToInt(remaining) : Mathf.FloorToInt(bestMeters);
        DrawLabel(new Rect(158f, 108f, 62f, 21f), value + " m", rightCaptionStyle);
    }

    private void DrawBalanceInstrument(float width)
    {
        const float railWidth = 358f;
        float railX = (width - railWidth) * .5f;
        var card = new Rect(railX - 23f, 22f, railWidth + 46f, 112f);
        float signed = Mathf.Clamp(leanAngle / BalanceLimit, -1f, 1f);
        float magnitude = Mathf.Abs(signed);
        bool recovering = recoveryTimer > 0f;
        Color signal = magnitude > .72f ? UiDanger : magnitude > .45f ? UiAmber : UiTeal;
        DrawInstrumentPanel(card, signal);

        DrawLabel(new Rect(railX, 30f, railWidth, 21f), recovering ? "균형 회복" : "균형", subtitleStyle);
        float center = railX + railWidth * .5f;
        float halfRail = railWidth * .5f;
        FillRect(new Rect(railX - 1f, 55f, railWidth + 2f, 30f), UiTrack);
        for (int i = 0; i < 20; i++)
        {
            float position = (i + .5f) / 20f * 2f - 1f;
            float zone = Mathf.Abs(position);
            Color color = zone > .72f ? UiDanger : zone > .45f ? UiAmber : UiTeal;
            bool filled = (signed * position > 0f) && zone <= magnitude;
            color.a = filled ? .92f : .21f;
            float segmentWidth = railWidth / 20f;
            FillRect(new Rect(railX + i * segmentWidth + 1f, 62f, segmentWidth - 2f, 16f), color);
        }

        FillRect(new Rect(center - 1f, 56f, 2f, 28f), new Color(.81f, .90f, .94f, .53f));
        float needleX = center + signed * (halfRail - 3f);
        FillRect(new Rect(needleX - 4f, 56f, 8f, 28f), new Color(0f, 0f, 0f, .54f));
        FillRect(new Rect(needleX - 1f, 55f, 3f, 30f), UiText);
        FillRect(new Rect(needleX - 4f, 54f, 9f, 3f), signal);

        string hint = magnitude > .72f ? (signed < 0f ? "위험 · → 눌러 균형 회복" : "위험 · ← 눌러 균형 회복") :
            leanAngle * leanVelocity < 0f && Mathf.Abs(leanAngle) < Mathf.Abs(leanVelocity) * .18f ? "중심 직전 · 방향키 떼기" :
            Mathf.Abs(leanAngle) < 1.2f ? "중심 · 방향키 떼기" :
            signed < 0f ? "왼쪽 기울기 · → 보정" : "오른쪽 기울기 · ← 보정";
        DrawLabel(new Rect(railX, 89f, railWidth, 26f), hint, recovering ? alertStyle : subtitleStyle);
        if (recovering)
        {
            FillRect(new Rect(railX, 121f, railWidth, 3f), UiTrack);
            FillRect(new Rect(railX, 121f, railWidth * Mathf.Clamp01(1f - recoveryTimer / RecoveryTime), 3f), UiDanger);
        }
    }

    private void DrawWeatherInstrument(float width)
    {
        var card = new Rect(width - 260f, 22f, 236f, 112f);
        float x = card.x + 15f;
        DrawInstrumentPanel(card, gustActive ? UiAmber : UiTeal);
        DrawLabel(new Rect(x, 30f, 206f, 24f), GetDistrictName(districtIndex), captionStyle);
        FillRect(new Rect(x, 60f, 206f, 1f), UiKeyline);
        string status = course == Course.Canyon ? "바람  " + (windDirection < 0 ? "←" : "→") + (gustActive ? "  강풍" : "") :
            InOrbit ? (Mathf.Abs(orbitRoll) > .1f ? "관성 회전  " + (orbitRoll < 0f ? "←" : "→") : "자세 안정") : "고가철도";
        DrawLabel(new Rect(x, 67f, 206f, 24f), status, captionStyle);
        DrawLabel(new Rect(x, 67f, 206f, 24f), InOrbit ? "진공" : course == Course.City ? "운행 중" : raining ? "비" : "맑음", rightCaptionStyle);
        DrawLabel(new Rect(x, 98f, 82f, 22f), timeOfDay, captionStyle);
        var pauseKey = new Rect(card.xMax - 103f, 97f, 35f, 23f);
        FillRect(pauseKey, UiTrack);
        DrawLabel(pauseKey, "ESC", keyHintStyle);
        DrawLabel(new Rect(pauseKey.xMax + 5f, 98f, 56f, 22f), "일시정지", captionStyle);
    }
}
