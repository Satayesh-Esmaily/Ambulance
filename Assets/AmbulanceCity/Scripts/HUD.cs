using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

// "Night Dispatch" HUD v2
// Glassmorphism panels, gradient borders, neon glow, vector icons, smooth motion.
//
// FONT: for the best result put any bold TTF/OTF (Montserrat ExtraBold, Poppins Bold,
// Orbitron, Rajdhani Bold ...) into  Assets/Resources/  and name it  "HUDFont".
// If it does not exist, the HUD falls back to the best bold OS font it can find.
public class HUD : MonoBehaviour
{
    // ───────────────────────── PALETTE ─────────────────────────
    static readonly Color
        PanelTop = Hex("1C2552", 0.88f), PanelBottom = Hex("090E22", 0.95f),
        SolidTop = Hex("1A2350"), Solid = Hex("0E1432"),
        Track = Hex("FFFFFF", 0.09f), Line = Hex("FFFFFF", 0.14f),
        Text1 = Hex("F6F8FF"), Muted = Hex("9AA8CC"),
        Cyan = Hex("2EE6FF"), Blue = Hex("3D7BFF"), Violet = Hex("8B5CFF"), Mint = Hex("2BF5B0"),
        Amber = Hex("FFC24B"), Red = Hex("FF3D68");

    static readonly string MutedHex = ColorUtility.ToHtmlStringRGB(Muted);

    const float EcgWidth = 412f;
    const float VitalBarWidth = 264f;

    // ───────────────────────── REFERENCES ─────────────────────────
    Font font;
    Sprite round, outline, shadow, circle, circleLine, ring, glowDisc, glowRing, vignetteTex, fade, chevron;
    Sprite iconPause, iconCheck, iconAlert, iconStar;

    Text score, level, time, saved, vital, vitalState, sirenPercent, sirenState, toast, introText, introHint, distance;
    Image timeRing, timeGlow, sirenRing, sirenRingGlow, sirenGlow, sirenCore;
    Image vitalChip, vitalChipLine, vitalDot, vitalFill, vitalFillGlow;
    Image leftFlash, rightFlash, vignette, ecgHead, ecgHeadGlow, arrowGlow;

    readonly Image[] dots = new Image[6];
    readonly Image[] dotGlows = new Image[6];
    readonly RectTransform[] ecg = new RectTransform[95];
    readonly RectTransform[] ecgGlow = new RectTransform[95];
    readonly Image[] ecgImages = new Image[95];
    readonly Image[] ecgGlowImages = new Image[95];

    RectTransform toastHolder, introHolder, arrow, arrowIcon, overlay, dialog;
    RectTransform vitalFillRect, vitalFillGlowRect, ecgHeadRect;
    CanvasGroup overlayGroup, toastGroup;
    Text title, body;
    readonly Text[] stats = new Text[3];
    UIGradient accentBar, badgeGradient, primaryGradient;
    Image badgeGlow, dialogGlow, badgeIcon, primaryGlow;
    Button primary, secondary;

    readonly List<RectTransform> confetti = new List<RectTransform>();
    readonly List<float> confettiSpeed = new List<float>();

    GameState shown = (GameState)(-1);
    float open, toastAnim, shownScore, vitalShown;
    string lastMessage = "";

    static Color Hex(string h, float a = 1)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + h, out c);
        c.a = a;
        return c;
    }

    static Color Alpha(Color c, float a) { c.a = a; return c; }

    // ───────────────────────── BUILD ─────────────────────────

    void Start()
    {
        font = Resources.Load<Font>("HUDFont");
        if (font == null)
            font = Font.CreateDynamicFontFromOSFont(new[] { "Montserrat", "Poppins", "Bahnschrift", "Segoe UI", "Avenir Next", "Helvetica Neue", "Arial" }, 32);

        round = Shape(64, 22, 1, 0);
        outline = Shape(64, 22, 1, 1.6f);
        shadow = Shape(96, 36, 16, 0);
        circle = Shape(128, 63, 1, 0);
        circleLine = Shape(128, 63, 1, 1.8f);
        ring = Shape(128, 63, 1, 9);
        glowDisc = GlowDisc(128);
        glowRing = GlowRing(128, 0.58f, 0.11f);
        vignetteTex = Vignette();
        fade = Fade();
        chevron = Chevron();
        iconPause = Icon(0);
        iconCheck = Icon(1);
        iconAlert = Icon(2);
        iconStar = Icon(3);

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

#if UNITY_2023_1_OR_NEWER
        bool hasEventSystem = FindFirstObjectByType<EventSystem>() != null;
#else
        bool hasEventSystem = FindObjectOfType<EventSystem>() != null;
#endif
        if (!hasEventSystem)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        BuildSirenFlash();
        BuildScore();
        BuildTimer();
        BuildPatients();
        BuildMonitor();
        BuildSiren();
        BuildKeys();
        BuildCenter();
        BuildMinimapFrame();
        BuildDialog();
    }

    void BuildSirenFlash()
    {
        var mid = Vector2.one * 0.5f;

        // cinematic vignette (turns red when the patient is critical)
        var v = Img(transform, mid, Vector2.zero, Vector2.zero, Hex("000000", 0.4f), vignetteTex);
        Stretch(v);
        vignette = v.GetComponent<Image>();

        leftFlash = Img(transform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(260, 1000), Color.clear, fade).GetComponent<Image>();
        var r = Img(transform, new Vector2(1, 0.5f), Vector2.zero, new Vector2(260, 1000), Color.clear, fade);
        r.pivot = new Vector2(0, 0.5f);
        r.localScale = new Vector3(-1, 1, 1);
        rightFlash = r.GetComponent<Image>();
    }

    void BuildScore()
    {
        var mid = Vector2.one * 0.5f;
        var p = Panel(transform, new Vector2(0, 1), new Vector2(24, -20), new Vector2(330, 96));

        Img(p, new Vector2(0, 0.5f), new Vector2(-10, 0), new Vector2(120, 120), Alpha(Violet, 0.5f), glowDisc);
        var badge = Img(p, new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(68, 68), Color.white, round);
        badge.gameObject.AddComponent<UIGradient>().Set(Violet, Blue, false);
        var be = Img(badge, mid, Vector2.zero, Vector2.zero, Hex("FFFFFF", 0.35f), outline);
        Stretch(be);
        Label(badge, mid, new Vector2(0, 20), 10, Alpha(Color.white, 0.8f)).text = Spaced("LEVEL");
        level = Label(badge, mid, new Vector2(0, -6), 32, Color.white);

        Label(p, new Vector2(0, 0.5f), new Vector2(106, 24), 13, Muted, TextAnchor.MiddleLeft).text = Spaced("SCORE");
        score = Label(p, new Vector2(0, 0.5f), new Vector2(106, -10), 40, Text1, TextAnchor.MiddleLeft);
    }

    void BuildTimer()
    {
        var top = new Vector2(0.5f, 1);
        var mid = Vector2.one * 0.5f;

        Img(transform, top, new Vector2(0, 25), new Vector2(210, 210), Hex("000000", 0.55f), glowDisc);
        var p = Img(transform, top, new Vector2(0, -16), new Vector2(128, 128), Color.white, circle);
        p.gameObject.AddComponent<UIGradient>().Set(PanelTop, PanelBottom, true);
        Img(p, mid, Vector2.zero, new Vector2(128, 128), Hex("FFFFFF", 0.22f), circleLine);
        Img(p, mid, Vector2.zero, new Vector2(112, 112), Track, ring);
        timeGlow = Radial(p, 176, glowRing);
        timeRing = Radial(p, 112, ring);
        time = Label(p, mid, new Vector2(0, 8), 36, Text1);
        Label(p, mid, new Vector2(0, -26), 11, Muted).text = Spaced("TIME");
    }

    void BuildPatients()
    {
        var p = Panel(transform, new Vector2(1, 1), new Vector2(-24, -20), new Vector2(330, 96));
        Label(p, new Vector2(0, 0.5f), new Vector2(24, 18), 13, Muted, TextAnchor.MiddleLeft).text = Spaced("PATIENTS");
        saved = Label(p, new Vector2(1, 0.5f), new Vector2(-24, 18), 26, Text1, TextAnchor.MiddleRight);
        for (int i = 0; i < dots.Length; i++)
        {
            float x = 24 + i * 47;
            dotGlows[i] = Img(p, new Vector2(0, 0.5f), new Vector2(x - 8, -18), new Vector2(57, 28), Color.clear, shadow).GetComponent<Image>();
            dots[i] = Img(p, new Vector2(0, 0.5f), new Vector2(x, -18), new Vector2(41, 12), Track, round).GetComponent<Image>();
        }
    }

    void BuildMonitor()
    {
        var mid = Vector2.one * 0.5f;
        var p = Panel(transform, Vector2.zero, new Vector2(24, 24), new Vector2(460, 192));

        // header
        vitalDot = Img(p, new Vector2(0, 1), new Vector2(24, -24), new Vector2(8, 8), Mint, circle).GetComponent<Image>();
        Label(p, new Vector2(0, 1), new Vector2(40, -28), 13, Muted, TextAnchor.MiddleLeft).text = Spaced("HEART MONITOR");

        var chip = Img(p, new Vector2(1, 1), new Vector2(-20, -14), new Vector2(132, 28), Track, round);
        vitalChip = chip.GetComponent<Image>();
        var cl = Img(chip, mid, Vector2.zero, Vector2.zero, Mint, outline);
        Stretch(cl);
        vitalChipLine = cl.GetComponent<Image>();
        vitalState = Label(chip, mid, Vector2.zero, 13, Mint);

        // faint grid
        for (int k = -1; k <= 2; k++)
            Img(p, mid, new Vector2(0, 6 + k * 24), new Vector2(EcgWidth, 1), Hex("FFFFFF", 0.05f), null);
        for (int k = 0; k <= 8; k++)
            Img(p, mid, new Vector2(-EcgWidth / 2 + k * (EcgWidth / 8f), 18), new Vector2(1, 96), Hex("FFFFFF", 0.035f), null);

        var left = new Vector2(0, 0.5f);
        for (int i = 0; i < ecg.Length; i++)
        {
            ecgGlow[i] = Img(p, mid, Vector2.zero, new Vector2(5, 9), Mint, null, left);
            ecgGlowImages[i] = ecgGlow[i].GetComponent<Image>();
        }
        for (int i = 0; i < ecg.Length; i++)
        {
            ecg[i] = Img(p, mid, Vector2.zero, new Vector2(5, 3), Mint, null, left);
            ecgImages[i] = ecg[i].GetComponent<Image>();
        }

        ecgHeadGlow = Img(p, mid, Vector2.zero, new Vector2(40, 40), Mint, glowDisc).GetComponent<Image>();
        ecgHeadRect = ecgHeadGlow.rectTransform;
        ecgHead = Img(ecgHeadGlow.rectTransform, mid, Vector2.zero, new Vector2(8, 8), Color.white, circle).GetComponent<Image>();

        // big number + vital bar
        vital = Label(p, Vector2.zero, new Vector2(24, 40), 46, Text1, TextAnchor.MiddleLeft);
        Label(p, Vector2.zero, new Vector2(176, 58), 11, Muted, TextAnchor.MiddleLeft).text = Spaced("PATIENT VITAL");
        var left0 = new Vector2(0, 0.5f);
        Img(p, Vector2.zero, new Vector2(176, 38), new Vector2(VitalBarWidth, 10), Track, round, left0);
        vitalFillGlowRect = Img(p, Vector2.zero, new Vector2(168, 38), new Vector2(VitalBarWidth, 26), Alpha(Mint, 0.4f), shadow, left0);
        vitalFillGlow = vitalFillGlowRect.GetComponent<Image>();
        vitalFillRect = Img(p, Vector2.zero, new Vector2(176, 38), new Vector2(VitalBarWidth, 10), Mint, round, left0);
        vitalFill = vitalFillRect.GetComponent<Image>();
    }

    void BuildSiren()
    {
        var br = new Vector2(1, 0);
        var mid = Vector2.one * 0.5f;

        Img(transform, br, new Vector2(40, -40), new Vector2(300, 300), Hex("000000", 0.5f), glowDisc);
        sirenGlow = Img(transform, br, new Vector2(40, -40), new Vector2(300, 300), Color.clear, glowDisc).GetComponent<Image>();

        var p = Img(transform, br, new Vector2(-24, 24), new Vector2(172, 172), Color.white, circle);
        p.gameObject.AddComponent<UIGradient>().Set(PanelTop, PanelBottom, true);
        Img(p, mid, Vector2.zero, new Vector2(172, 172), Hex("FFFFFF", 0.22f), circleLine);
        Img(p, mid, Vector2.zero, new Vector2(156, 156), Track, ring);
        sirenRingGlow = Radial(p, 244, glowRing);
        sirenRing = Radial(p, 156, ring);
        var core = Img(p, mid, Vector2.zero, new Vector2(116, 116), Solid, circle);
        sirenCore = core.GetComponent<Image>();
        Img(core, mid, Vector2.zero, new Vector2(116, 116), Hex("FFFFFF", 0.2f), circleLine);
        sirenState = Label(core, mid, new Vector2(0, 17), 19, Color.white);
        sirenPercent = Label(core, mid, new Vector2(0, -16), 26, Color.white);
    }

    void BuildKeys()
    {
        var mid = Vector2.one * 0.5f;
        var p = Panel(transform, new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(660, 60));
        string[] keys = { "A  D", "W  S", "SPACE", "ESC" }, uses = { "Turn", "Drive", "Siren", "Pause" };
        for (int i = 0; i < 4; i++)
        {
            float x = 18 + i * 158;
            var key = Img(p, new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(72, 36), Color.white, round);
            key.gameObject.AddComponent<UIGradient>().Set(Hex("FFFFFF", 0.24f), Hex("FFFFFF", 0.07f), true);
            var e = Img(key, mid, Vector2.zero, Vector2.zero, Line, outline);
            Stretch(e);
            Label(key, mid, new Vector2(0, 1), 14, Text1).text = keys[i];
            Label(p, new Vector2(0, 0.5f), new Vector2(x + 84, 0), 16, Muted, TextAnchor.MiddleLeft).text = uses[i];
        }
    }

    void BuildCenter()
    {
        var mid = Vector2.one * 0.5f;

        // toast
        var toastPanel = Panel(transform, mid, new Vector2(0, 230), new Vector2(620, 64));
        toastHolder = (RectTransform)toastPanel.parent;
        toastGroup = toastHolder.gameObject.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        Img(toastPanel, new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(26, 60), Alpha(Cyan, 0.55f), shadow);
        Img(toastPanel, new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(5, 34), Cyan, round);
        toast = Label(toastPanel, mid, new Vector2(10, 0), 23, Text1);

        // objective arrow
        arrow = Rect(transform, mid, Vector2.zero, new Vector2(64, 64), "Arrow");
        arrowGlow = Img(arrow, mid, Vector2.zero, new Vector2(130, 130), Alpha(Cyan, 0.35f), glowDisc).GetComponent<Image>();
        arrowIcon = Img(arrow, mid, Vector2.zero, new Vector2(56, 56), Cyan, chevron);
        var tag = Img(arrow, mid, new Vector2(0, -48), new Vector2(84, 28), Hex("0B1128", 0.92f), round);
        Stretch(Img(tag, mid, Vector2.zero, Vector2.zero, Hex("FFFFFF", 0.22f), outline));
        distance = Label(tag, mid, Vector2.zero, 15, Text1);

        // intro card
        var intro = Panel(transform, new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(560, 132));
        introHolder = (RectTransform)intro.parent;
        Img(intro, new Vector2(0.5f, 1), new Vector2(0, -1), new Vector2(200, 3), Cyan, round);
        introText = Label(intro, mid, new Vector2(0, 22), 42, Text1);
        introHint = Label(intro, mid, new Vector2(0, -34), 17, Cyan);
        introHint.text = Spaced("PRESS  ENTER  TO  START");
    }

    // matches the minimap camera rect
    void BuildMinimapFrame()
    {
        var mid = Vector2.one * 0.5f;
        var frame = Img(transform, Vector2.zero, Vector2.zero, Vector2.zero, Color.white, outline);
        frame.anchorMin = new Vector2(0.01f, 0.62f);
        frame.anchorMax = new Vector2(0.18f, 0.85f);
        frame.offsetMin = frame.offsetMax = Vector2.zero;
        var fi = frame.GetComponent<Image>();
        fi.pixelsPerUnitMultiplier = 2;
        frame.gameObject.AddComponent<UIGradient>().Set(Alpha(Cyan, 0.95f), Alpha(Violet, 0.95f), false);

        var tag = Img(frame, new Vector2(0, 1), new Vector2(14, 0), new Vector2(96, 24), Hex("0B1128", 0.96f), round, new Vector2(0, 0.5f));
        Stretch(Img(tag, mid, Vector2.zero, Vector2.zero, Alpha(Cyan, 0.6f), outline));
        Label(tag, mid, Vector2.zero, 11, Cyan).text = Spaced("MINIMAP");
    }

    void BuildDialog()
    {
        var mid = Vector2.one * 0.5f;
        var top = new Vector2(0.5f, 1);

        overlay = Img(transform, mid, Vector2.zero, Vector2.zero, Hex("03050F", 0.86f), null);
        Stretch(overlay);
        overlay.GetComponent<Image>().raycastTarget = true;
        overlayGroup = overlay.gameObject.AddComponent<CanvasGroup>();

        var face = Panel(overlay, mid, Vector2.zero, new Vector2(680, 620), true);
        dialog = (RectTransform)face.parent;

        // colored light spilling behind the card
        dialogGlow = Img(dialog, mid, new Vector2(0, 130), new Vector2(620, 620), Alpha(Violet, 0.22f), glowDisc).GetComponent<Image>();
        dialogGlow.transform.SetSiblingIndex(1);

        var bar = Img(face, top, new Vector2(0, -1), new Vector2(560, 4), Color.white, round);
        accentBar = bar.gameObject.AddComponent<UIGradient>();

        badgeGlow = Img(face, top, new Vector2(0, 8), new Vector2(200, 200), Alpha(Violet, 0.45f), glowDisc).GetComponent<Image>();
        var badge = Img(face, top, new Vector2(0, -44), new Vector2(96, 96), Color.white, circle);
        badgeGradient = badge.gameObject.AddComponent<UIGradient>();
        Img(badge, mid, Vector2.zero, new Vector2(96, 96), Hex("FFFFFF", 0.4f), circleLine);
        var ic = Img(badge, mid, Vector2.zero, new Vector2(46, 46), Color.white, null);
        badgeIcon = ic.GetComponent<Image>();
        badgeIcon.preserveAspect = true;

        title = Label(face, top, new Vector2(0, -190), 44, Text1);
        body = Label(face, top, new Vector2(0, -250), 21, Muted);

        string[] names = { "SCORE", "SAVED", "TIME LEFT" };
        Color[] accents = { Cyan, Mint, Amber };
        for (int i = 0; i < 3; i++)
        {
            var tile = Img(face, top, new Vector2((i - 1) * 200, -308), new Vector2(190, 88), Color.white, round);
            tile.gameObject.AddComponent<UIGradient>().Set(Hex("FFFFFF", 0.12f), Hex("FFFFFF", 0.04f), true);
            Stretch(Img(tile, mid, Vector2.zero, Vector2.zero, Line, outline));
            Img(tile, top, new Vector2(0, -1), new Vector2(60, 3), accents[i], round);
            stats[i] = Label(tile, mid, new Vector2(0, 8), 30, Text1);
            Label(tile, mid, new Vector2(0, -26), 11, Muted).text = Spaced(names[i]);
        }

        primary = Pill(face, new Vector2(0, 126), Color.white);
        primaryGradient = primary.gameObject.AddComponent<UIGradient>();
        primaryGlow = Img(primary.transform, mid, Vector2.zero, new Vector2(400, 100), Alpha(Violet, 0.5f), shadow).GetComponent<Image>();
        primaryGlow.transform.SetAsFirstSibling();

        secondary = Pill(face, new Vector2(0, 38), Track);
        Stretch(Img(secondary.transform, mid, Vector2.zero, Vector2.zero, Hex("FFFFFF", 0.28f), outline));

        overlay.gameObject.SetActive(false);
    }

    // ───────────────────────── UPDATE ─────────────────────────

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;

        float dt = Time.unscaledDeltaTime;
        bool playing = gm.State == GameState.Playing;

        // score counts up smoothly and "pops" while it changes
        shownScore = Mathf.MoveTowards(shownScore, gm.Score, Mathf.Max(200, Mathf.Abs(gm.Score - shownScore) * 6) * dt);
        score.text = Mathf.RoundToInt(shownScore).ToString("N0");
        float pop = Mathf.Abs(gm.Score - shownScore) > 1 ? 1.1f : 1f;
        score.rectTransform.localScale = Vector3.Lerp(score.rectTransform.localScale, Vector3.one * pop, dt * 10);
        level.text = gm.level.ToString();

        int t = Mathf.Max(0, Mathf.CeilToInt(gm.TimeLeft));
        time.text = Clock(t);
        float fill = Mathf.Clamp01(gm.TimeLeft / gm.timeLimit);
        bool hurry = t < 30;
        timeRing.fillAmount = timeGlow.fillAmount = fill;
        timeRing.color = hurry ? Red : Cyan;
        timeGlow.color = Alpha(timeRing.color, 0.6f);
        time.color = hurry ? Color.Lerp(Text1, Red, Mathf.PingPong(Time.time * 3, 1)) : Text1;

        saved.text = gm.Saved + "<size=16><color=#" + MutedHex + "> / " + gm.Total + "</color></size>";
        for (int i = 0; i < dots.Length; i++)
        {
            bool on = i < gm.Total;
            bool done = i < gm.Saved;
            bool carrying = gm.Carried != null && i == gm.Saved;
            dots[i].enabled = on;
            dotGlows[i].enabled = on;
            Color c = done ? Mint
                : carrying ? Color.Lerp(Amber, Alpha(Amber, 0.35f), Mathf.PingPong(Time.time * 2, 1))
                : Track;
            dots[i].color = c;
            dotGlows[i].color = done ? Alpha(Mint, 0.45f) : carrying ? Alpha(c, 0.35f) : Color.clear;
        }

        float v = UpdateMonitor(gm, dt);
        bool critical = playing && gm.Carried != null && v <= 0.25f;
        UpdateSiren(gm, playing, critical);

        // toast slides in when the message changes
        bool hasToast = playing && !string.IsNullOrEmpty(gm.Message);
        if (hasToast && gm.Message != lastMessage) toastAnim = 0;
        lastMessage = hasToast ? gm.Message : "";
        toastHolder.gameObject.SetActive(hasToast);
        if (hasToast)
        {
            toast.text = gm.Message;
            toastAnim = Mathf.MoveTowards(toastAnim, 1, dt * 4);
            toastGroup.alpha = toastAnim;
            toastHolder.anchoredPosition = new Vector2(0, 230 - 24 * (1 - toastAnim) * (1 - toastAnim));
        }

        bool intro = gm.State == GameState.Intro;
        introHolder.gameObject.SetActive(intro);
        if (intro)
        {
            introText.text = "LEVEL " + gm.level;
            introHint.color = Alpha(Cyan, 0.45f + 0.55f * Mathf.PingPong(Time.unscaledTime * 1.2f, 1));
        }

        UpdateArrow(gm);

        if (shown != gm.State) { shown = gm.State; ShowDialog(gm); }
        AnimateDialog(dt);
    }

    float UpdateMonitor(GameManager gm, float dt)
    {
        bool has = gm.Carried != null;
        float v = has ? Mathf.Clamp01(gm.Carried.vital / 100f) : 0;
        Color c = !has ? Muted : v > 0.5f ? Mint : v > 0.25f ? Amber : Red;

        vital.text = has ? Mathf.CeilToInt(v * 100) + "<size=24>%</size>" : "--";
        vitalState.text = !has ? "NO PATIENT" : v > 0.5f ? "STABLE" : v > 0.25f ? "WARNING" : "CRITICAL";
        vitalState.color = c;
        vitalChip.color = Alpha(c, 0.14f);
        vitalChipLine.color = Alpha(c, 0.55f);
        vitalDot.color = Alpha(c, has ? 0.45f + 0.55f * Mathf.PingPong(Time.time * 2.5f, 1) : 0.4f);

        // vital bar
        vitalShown = Mathf.MoveTowards(vitalShown, v, dt * 1.5f);
        float w = has ? Mathf.Max(10, VitalBarWidth * vitalShown) : 0;
        vitalFillRect.sizeDelta = new Vector2(w, 10);
        vitalFillGlowRect.sizeDelta = new Vector2(w > 0 ? w + 16 : 0, 26);
        vitalFill.enabled = has;
        vitalFillGlow.enabled = has;
        vitalFill.color = c;
        vitalFillGlow.color = Alpha(c, 0.4f);

        // continuous ECG line (+ soft glow trail)
        Vector2 prev = Point(0, has, v);
        for (int i = 0; i < ecg.Length; i++)
        {
            Vector2 next = Point(i + 1, has, v), d = next - prev;
            float len = d.magnitude + 1.5f;
            var rot = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float k = (float)i / ecg.Length;

            ecg[i].anchoredPosition = prev;
            ecg[i].sizeDelta = new Vector2(len, 3);
            ecg[i].localRotation = rot;
            ecgImages[i].color = Alpha(c, Mathf.Lerp(0.15f, 1, k));

            ecgGlow[i].anchoredPosition = prev;
            ecgGlow[i].sizeDelta = new Vector2(len, 10);
            ecgGlow[i].localRotation = rot;
            ecgGlowImages[i].color = Alpha(c, Mathf.Lerp(0, 0.16f, k));
            prev = next;
        }
        ecgHeadRect.anchoredPosition = prev;
        ecgHead.color = has ? Color.white : Color.clear;
        ecgHeadGlow.color = has ? Alpha(c, 0.8f) : Color.clear;
        return v;
    }

    Vector2 Point(int i, bool has, float v)
    {
        float y = 0;
        if (has)
        {
            float x = Mathf.Repeat(i / 48f - Time.time * (1.6f - v), 1);
            y = Bump(x, 0.18f, 0.05f) * 7 - Bump(x, 0.30f, 0.025f) * 10 + Bump(x, 0.35f, 0.03f) * 38
                - Bump(x, 0.40f, 0.025f) * 18 + Bump(x, 0.58f, 0.08f) * 11;
        }
        return new Vector2(-EcgWidth / 2 + i * (EcgWidth / ecg.Length), y + 6);
    }

    static float Bump(float x, float center, float width) { return Mathf.Max(0, 1 - Mathf.Abs(x - center) / width); }

    void UpdateSiren(GameManager gm, bool playing, bool critical)
    {
        float energy = Mathf.Clamp01(gm.SirenEnergy / 100f);
        bool blink = Mathf.Repeat(Time.time * 4, 1) < 0.5f;
        Color ringColor = gm.SirenEnergy < 25 ? Amber : Cyan;

        sirenRing.fillAmount = sirenRingGlow.fillAmount = energy;
        sirenRing.color = ringColor;
        sirenRingGlow.color = Alpha(ringColor, 0.6f);
        sirenCore.color = !gm.SirenOn ? Solid : blink ? Red : Blue;
        sirenGlow.color = gm.SirenOn ? Alpha(blink ? Red : Blue, 0.55f) : Alpha(ringColor, 0.10f);
        sirenState.text = gm.SirenOn ? "ON AIR" : "SIREN";
        sirenPercent.text = Mathf.RoundToInt(gm.SirenEnergy) + "%";

        Color l = Color.clear, r = Color.clear;
        if (playing && gm.SirenOn)
        {
            l = Alpha(Red, blink ? 0.4f : 0.05f);
            r = Alpha(Blue, blink ? 0.05f : 0.4f);
        }
        leftFlash.color = l;
        rightFlash.color = r;

        vignette.color = critical
            ? Alpha(Red, 0.25f + 0.4f * Mathf.PingPong(Time.time * 1.5f, 1))
            : Hex("000000", 0.4f);
    }

    void UpdateArrow(GameManager gm)
    {
        Transform goal = null;
        if (gm.Carried != null) goal = gm.Hospital.transform;
        else
        {
            float best = float.MaxValue;
            foreach (var p in gm.Waiting)
                if (p.vital / p.SeverityFactor < best) { best = p.vital / p.SeverityFactor; goal = p.transform; }
        }

        arrow.gameObject.SetActive(goal != null && gm.State == GameState.Playing);
        if (goal == null) return;

        Vector2 delta = goal.position - gm.Player.transform.position;
        Vector2 d = delta.normalized;
        Color c = gm.Carried != null ? Mint : Cyan;
        arrow.anchoredPosition = d * (215 + Mathf.Sin(Time.time * 5) * 6);
        arrowIcon.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90);
        arrowIcon.GetComponent<Image>().color = c;
        arrowGlow.color = Alpha(c, 0.3f + 0.15f * Mathf.Sin(Time.time * 5));
        distance.text = Mathf.RoundToInt(delta.magnitude) + " m";
    }

    // ───────────────────────── DIALOG ─────────────────────────

    void ShowDialog(GameManager gm)
    {
        ClearConfetti();
        bool show = gm.State == GameState.Paused || gm.State == GameState.LevelComplete ||
                    gm.State == GameState.GameOver || gm.State == GameState.Victory;
        overlay.gameObject.SetActive(show);
        if (!show) return;

        open = 0;
        overlayGroup.alpha = 0;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        stats[0].text = gm.Score.ToString("N0");
        stats[1].text = gm.Saved + " / " + gm.Total;
        stats[2].text = Clock(Mathf.Max(0, Mathf.CeilToInt(gm.TimeLeft)));

        if (gm.State == GameState.Paused)
        {
            Theme(Violet, Blue, iconPause, "Paused", "Take a breath. The city can wait a moment.");
            Set(primary, "RESUME", gm.TogglePause);
            Set(secondary, "RESTART LEVEL", gm.Restart);
        }
        else if (gm.State == GameState.LevelComplete)
        {
            Theme(Mint, Blue, iconCheck, "Level " + gm.level + " complete", "Great driving. All patients are safe.");
            Set(primary, "NEXT LEVEL", gm.NextLevel);
            Set(secondary, "REPLAY", gm.Restart);
        }
        else if (gm.State == GameState.GameOver)
        {
            Theme(Red, Amber, iconAlert, "Mission failed", gm.FailReason);
            Set(primary, "TRY AGAIN", gm.Restart);
            Set(secondary, "BACK TO LEVEL 1", gm.PlayAgain);
        }
        else
        {
            Theme(Violet, Red, iconStar, "City hero!", "You finished all three levels.\nThe whole city thanks you.");
            Set(primary, "PLAY AGAIN", gm.PlayAgain);
            Set(secondary, "REPLAY LEVEL 3", gm.Restart);
            SpawnConfetti();
        }
    }

    void Theme(Color a, Color b, Sprite icon, string heading, string message)
    {
        accentBar.Set(a, b, false);
        badgeGradient.Set(a, b, false);
        primaryGradient.Set(a, b, false);
        badgeGlow.color = Alpha(a, 0.5f);
        dialogGlow.color = Alpha(a, 0.2f);
        primaryGlow.color = Alpha(a, 0.5f);
        badgeIcon.sprite = icon;
        title.text = heading;
        body.text = message;
    }

    void AnimateDialog(float dt)
    {
        if (!overlay.gameObject.activeSelf) return;
        open = Mathf.MoveTowards(open, 1, dt * 3.5f);
        float k = open - 1;
        float ease = 1 + 2.7f * k * k * k + 1.7f * k * k; // ease-out-back
        float slide = 1 - Mathf.Pow(1 - open, 3);
        overlayGroup.alpha = Mathf.Clamp01(open * 2);
        dialog.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1, ease);
        dialog.anchoredPosition = new Vector2(0, -32 * (1 - slide));

        for (int i = 0; i < confetti.Count; i++)
        {
            var c = confetti[i];
            var p = c.anchoredPosition;
            p.y -= confettiSpeed[i] * dt;
            p.x += Mathf.Sin(Time.unscaledTime * 2 + i) * 30 * dt;
            if (p.y < -480) p.y = 480;
            c.anchoredPosition = p;
            c.Rotate(0, 0, confettiSpeed[i] * dt);
        }
    }

    void SpawnConfetti()
    {
        Color[] palette = { Cyan, Violet, Mint, Amber, Red, Blue };
        for (int i = 0; i < 100; i++)
        {
            var c = Img(overlay, Vector2.one * 0.5f, new Vector2(Random.Range(-800f, 800f), Random.Range(-450f, 480f)),
                new Vector2(Random.Range(6f, 10f), Random.Range(12f, 22f)), palette[i % palette.Length], round);
            c.SetAsFirstSibling(); // behind the dialog
            confetti.Add(c);
            confettiSpeed.Add(Random.Range(80f, 220f));
        }
    }

    void ClearConfetti()
    {
        foreach (var c in confetti) Destroy(c.gameObject);
        confetti.Clear();
        confettiSpeed.Clear();
    }

    // ───────────────────────── HELPERS ─────────────────────────

    static string Clock(int t) { return (t / 60) + ":" + (t % 60).ToString("00"); }

    static string Spaced(string s) { return string.Join("\u200A\u200A", System.Array.ConvertAll(s.ToCharArray(), c => c.ToString())); }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = Vector2.one * 0.5f;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void Set(Button b, string text, UnityAction action)
    {
        b.GetComponentInChildren<Text>().text = Spaced(text);
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(action);
    }

    Button Pill(Transform parent, Vector2 pos, Color color)
    {
        var mid = Vector2.one * 0.5f;
        var r = Img(parent, new Vector2(0.5f, 0), pos, new Vector2(380, 62), color, round, mid); // scale from the center on hover
        r.anchoredPosition = pos + new Vector2(0, 31);
        var img = r.GetComponent<Image>();
        img.raycastTarget = true;
        var label = Label(r, mid, Vector2.zero, 19, Color.white);
        AddDrop(label);

        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = new Color(0.92f, 0.92f, 0.92f, 1);
        cb.highlightedColor = Color.white;
        cb.selectedColor = cb.normalColor;
        cb.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1);
        b.colors = cb;
        var nav = b.navigation;
        nav.mode = Navigation.Mode.None;
        b.navigation = nav;
        r.gameObject.AddComponent<HoverScale>();
        return b;
    }

    // glass panel: drop shadow, vertical gradient body and a gradient hairline border
    RectTransform Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, bool solid = false)
    {
        var mid = Vector2.one * 0.5f;
        var holder = Rect(parent, anchor, pos, size, "Panel");
        Img(holder, mid, new Vector2(0, -12), size + Vector2.one * 44, Hex("000000", 0.45f), shadow);
        var face = Img(holder, mid, Vector2.zero, size, Color.white, round);
        face.gameObject.AddComponent<UIGradient>().Set(solid ? SolidTop : PanelTop, solid ? Solid : PanelBottom, true);
        var edge = Img(face, mid, Vector2.zero, Vector2.zero, Color.white, outline);
        Stretch(edge);
        edge.gameObject.AddComponent<UIGradient>().Set(Hex("FFFFFF", 0.32f), Hex("FFFFFF", 0.05f), true);
        return face;
    }

    RectTransform Rect(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string name, Vector2? pivot = null)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot ?? anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    RectTransform Img(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Sprite sprite, Vector2? pivot = null)
    {
        var r = Rect(parent, anchor, pos, size, "Image", pivot);
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sprite != null && (sprite == round || sprite == shadow || sprite == outline)) img.type = Image.Type.Sliced;
        return r;
    }

    Image Radial(Transform parent, float size, Sprite sprite)
    {
        var img = Img(parent, Vector2.one * 0.5f, Vector2.zero, new Vector2(size, size), Cyan, sprite).GetComponent<Image>();
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Radial360;
        img.fillOrigin = (int)Image.Origin360.Top;
        return img;
    }

    Text Label(Transform parent, Vector2 anchor, Vector2 pos, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        float px = align == TextAnchor.MiddleLeft ? 0 : align == TextAnchor.MiddleRight ? 1 : 0.5f;
        var r = Rect(parent, anchor, pos, new Vector2(10, 10), "Text", new Vector2(px, 0.5f));
        var t = r.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = FontStyle.Bold;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (size >= 26) AddDrop(t);
        return t;
    }

    static void AddDrop(Text t)
    {
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = Hex("000000", 0.45f);
        s.effectDistance = new Vector2(0, -2);
    }

    // ───────────────────────── PROCEDURAL SPRITES ─────────────────────────

    static Texture2D NewTex(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }

    // anti-aliased rounded shape; soft > 1 gives a blur, thickness > 0 gives a ring/outline
    static Sprite Shape(int s, float radius, float soft, float thickness)
    {
        var tex = NewTex(s, s);
        float half = s / 2f - soft;
        radius = Mathf.Min(radius, half);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - s / 2f) - (half - radius), qy = Mathf.Abs(y + 0.5f - s / 2f) - (half - radius);
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                float a = Mathf.Clamp01(0.5f - d / (soft > 1 ? soft * 2 : 1));
                if (thickness > 0) a *= Mathf.Clamp01(d + thickness + 0.5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        float border = Mathf.Min(radius + soft, s / 2f - 1);
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, s, s), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
    }

    // soft round glow
    static Sprite GlowDisc(int s)
    {
        var tex = NewTex(s, s);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * (s / 2f)) / (s / 2f);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 2.2f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, s, s), Vector2.one * 0.5f);
    }

    // soft glow along a circle (radius / width are fractions of half the texture size)
    static Sprite GlowRing(int s, float radius, float width)
    {
        var tex = NewTex(s, s);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * (s / 2f)) / (s / 2f);
                float a = Mathf.Exp(-Mathf.Pow((d - radius) / width, 2)) * Mathf.Clamp01((1 - d) * 6);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, s, s), Vector2.one * 0.5f);
    }

    // dark screen corners
    static Sprite Vignette()
    {
        const int s = 128;
        var tex = NewTex(s, s);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s - 0.5f, dy = (y + 0.5f) / s - 0.5f;
                float d = new Vector2(dx, dy).magnitude * 2;
                float a = Mathf.Clamp01((d - 0.55f) / 0.9f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, s, s), Vector2.one * 0.5f);
    }

    // horizontal fade for the screen-edge lights
    static Sprite Fade()
    {
        var tex = NewTex(64, 1);
        for (int x = 0; x < 64; x++)
        {
            float k = 1 - x / 63f;
            tex.SetPixel(x, 0, new Color(1, 1, 1, k * k));
        }
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, 64, 1), Vector2.one * 0.5f);
    }

    // navigation arrow shape
    static Sprite Chevron()
    {
        const int s = 96;
        var tex = NewTex(s, s);
        Vector2 tip = new Vector2(48, 72), l = new Vector2(20, 34), r = new Vector2(76, 34);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(Segment(p, l, tip), Segment(p, tip, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(9.5f - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, s, s), Vector2.one * 0.5f);
    }

    // vector icons: 0 pause, 1 check, 2 exclamation, 3 star
    static Sprite Icon(int kind)
    {
        const int s = 96;
        var tex = NewTex(s, s);
        Vector2[] star = null;
        if (kind == 3)
        {
            star = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = (90 + i * 36) * Mathf.Deg2Rad;
                float rad = i % 2 == 0 ? 40 : 17;
                star[i] = new Vector2(48 + Mathf.Cos(ang) * rad, 50 + Mathf.Sin(ang) * rad);
            }
        }

        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d;
                switch (kind)
                {
                    case 0:
                        d = Mathf.Min(Box(p, new Vector2(33, 48), new Vector2(9, 26), 4), Box(p, new Vector2(63, 48), new Vector2(9, 26), 4));
                        break;
                    case 1:
                        d = Mathf.Min(Segment(p, new Vector2(22, 50), new Vector2(41, 31)), Segment(p, new Vector2(41, 31), new Vector2(76, 70))) - 6.5f;
                        break;
                    case 2:
                        d = Mathf.Min(Segment(p, new Vector2(48, 76), new Vector2(48, 44)) - 6f, Vector2.Distance(p, new Vector2(48, 23)) - 7f);
                        break;
                    default:
                        d = PolyDist(star, p);
                        break;
                }
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, s, s), Vector2.one * 0.5f);
    }

    static float Box(Vector2 p, Vector2 c, Vector2 h, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - h + Vector2.one * r;
        return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
    }

    static float PolyDist(Vector2[] v, Vector2 p)
    {
        float d = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            d = Mathf.Min(d, Segment(p, v[i], v[j]));
            if ((v[i].y > p.y) != (v[j].y > p.y) &&
                p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x)
                inside = !inside;
        }
        return inside ? -d : d;
    }

    static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }
}

public class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    float target = 1;

    public void OnPointerEnter(PointerEventData e) { target = 1.05f; }
    public void OnPointerExit(PointerEventData e) { target = 1; }
    void OnDisable() { target = 1; transform.localScale = Vector3.one; }

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target, Time.unscaledDeltaTime * 14);
    }
}

// Two-color gradient on any UI graphic (horizontal, or vertical when top -> bottom).
// Multiplies with the graphic's own color, so alpha / tint still work.
public class UIGradient : BaseMeshEffect
{
    Color a = Color.white, b = Color.white;
    bool vertical;

    public void Set(Color first, Color second, bool isVertical)
    {
        a = first; b = second; vertical = isVertical;
        if (graphic) graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        var r = ((RectTransform)transform).rect;
        var v = new UIVertex();
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            float t = vertical
                ? 1f - Mathf.InverseLerp(r.yMin, r.yMax, v.position.y)
                : Mathf.InverseLerp(r.xMin, r.xMax, v.position.x);
            v.color = Color.Lerp(a, b, t) * (Color)v.color;
            vh.SetUIVertex(v, i);
        }
    }
}