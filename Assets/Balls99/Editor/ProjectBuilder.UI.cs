using Balls99.Runtime;
using Balls99.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Balls99.EditorTools
{
    /// <summary>
    /// Neon synthwave canvas, screens and popups. Reference resolution 1080x1920 portrait, matched on width.
    /// Every widget is a dark glass fill, a bright neon outline and a soft glow sprite behind it.
    /// </summary>
    public static partial class ProjectBuilder
    {
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 TopRight = new Vector2(1f, 1f);
        static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);

        static void BuildUI(GameController game, FxService fx, ShopItem shopItemPrefab)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            // aim surface sits behind everything so any UI on top blocks it
            var zone = Stretch(Img("Aim Input", canvasGo.transform, null, new Color(0f, 0f, 0f, 0f), true).rectTransform);
            var input = zone.gameObject.AddComponent<AimInputZone>();
            Wire(input, "aim", Object.FindAnyObjectByType<AimController>());

            var safe = Stretch(new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>(), canvasGo.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var hud = BuildHud(safe);
            var menu = BuildMenu(safe);

            var flash = Img("Screen Flash", canvasGo.transform, null, new Color(1f, 1f, 1f, 0f));
            Stretch(flash.rectTransform);
            Wire(fx, "screenFlash", flash);

            var pause = BuildPause(canvasGo.transform);
            var over = BuildGameOver(canvasGo.transform);
            var shop = BuildShop(canvasGo.transform, shopItemPrefab);
            var settings = BuildSettings(canvasGo.transform);
            var calibration = BuildCalibration(canvasGo.transform);

            var fader = Img("Scene Fader", canvasGo.transform, null, Color.black);
            Stretch(fader.rectTransform);
            fader.gameObject.AddComponent<SceneFader>();

            var ui = canvasGo.AddComponent<UIManager>();
            Wire(ui, "game", game);
            Wire(ui, "menu", menu);
            Wire(ui, "hud", hud);
            Wire(ui, "pause", pause);
            Wire(ui, "gameOver", over);
            Wire(ui, "shop", shop);
            Wire(ui, "settings", settings);
            Wire(ui, "calibration", calibration);
        }

        // ------------------------------------------------------------------ screens

        static MenuScreen BuildMenu(Transform parent)
        {
            var root = ScreenRoot("Menu", parent);
            var stars = StarCounter(root);
            var settings = CircleButton("Settings", root, Violet, TopRight, new Vector2(-105f, -105f), 140f, "gear");

            BrandLogo(root, new Vector2(0.5f, 0.69f));

            // endless play, today's shared board, then the shop
            var play = PillButton("Play", root, Yellow, new Vector2(0.5f, 0.445f), Vector2.zero, new Vector2(460f, 200f), "play", null, 105f, 0.035f);
            var daily = PillButton("Daily", root, Pink, new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(600f, 150f), null, "DAILY", 56f, 0.02f);
            var dailyLabel = daily.transform.Find("Label").GetComponent<TMP_Text>();
            var shop = PillButton("Shop", root, Cyan, new Vector2(0.5f, 0.268f), Vector2.zero, new Vector2(300f, 130f), "cart", null, 80f, 0.0f);

            Glow(root, Yellow, new Vector2(0.5f, 0.135f), new Vector2(0f, 20f), new Vector2(320f, 360f), 0.28f);
            Icon(root, "trophy", Yellow, new Vector2(0.5f, 0.135f), new Vector2(0f, 55f), 120f);
            var best = Text("Best", root, "0", 100f, Yellow, new Vector2(0.5f, 0.135f), new Vector2(0f, -65f), new Vector2(500f, 130f), _glowYellow);

            var screen = root.gameObject.AddComponent<MenuScreen>();
            Wire(screen, "playButton", play);
            Wire(screen, "dailyButton", daily);
            Wire(screen, "dailyLabel", dailyLabel);
            Wire(screen, "shopButton", shop);
            Wire(screen, "settingsButton", settings);
            Wire(screen, "stars", stars);
            Wire(screen, "best", best);
            return screen;
        }

        static HudScreen BuildHud(Transform parent)
        {
            var root = ScreenRoot("Hud", parent);
            var stars = StarCounter(root);
            var score = Text("Score", root, "0", 150f, Color.white, TopCenter, new Vector2(0f, -110f), new Vector2(700f, 180f), _glowPink);
            var row = Text("Row", root, "ROW 1", 44f, new Color(0.7f, 0.9f, 1f), TopCenter, new Vector2(0f, -212f), new Vector2(400f, 60f));
            var pause = CircleButton("Pause", root, Violet, TopRight, new Vector2(-105f, -105f), 140f, "pause");

            // groove meter: four pips that fill with consecutive PERFECT releases
            var groove = Rect("Groove", root, TopCenter, new Vector2(0f, -272f), new Vector2(600f, 60f));
            var grooveLabel = Text("Label", groove, "GROOVE x1", 42f, Yellow, Center, new Vector2(-70f, 0f), new Vector2(330f, 60f), _glowYellow);
            var pips = new Image[4];
            for (int pipIndex = 0; pipIndex < pips.Length; pipIndex++)
            {
                pips[pipIndex] = Img("Pip " + pipIndex, groove, Sprite("circle"), new Color(0.35f, 0.2f, 0.5f, 0.6f));
                Place(pips[pipIndex].rectTransform, Center, new Vector2(130f + pipIndex * 46f, 0f), new Vector2(30f, 30f));
            }

            var dailyTag = Rect("Daily Tag", root, TopLeft, new Vector2(165f, -185f), new Vector2(300f, 56f));
            var tagBg = Slice(Img("Bg", dailyTag, Sprite("pill"), new Color(Pink.r, Pink.g, Pink.b, 0.35f)), 56f);
            Stretch(tagBg.rectTransform);
            var dailyLabel = Text("Label", dailyTag, "DAILY", 34f, Color.white, Center, Vector2.zero, new Vector2(300f, 56f), _glowPink);

            // the aim dots run up the middle of the board, so the hint stays out of their way:
            // the label sits in the gap above the board, the hand slides sideways under the launch ball
            var tutorial = Stretch(new GameObject("Tutorial", typeof(RectTransform)).GetComponent<RectTransform>(), root);
            var label = Text("Label", tutorial, "SLIDE TO AIM  \u2022  RELEASE ON THE BEAT", 46f, new Color(0.85f, 1f, 1f), TopCenter, new Vector2(0f, -345f), new Vector2(1000f, 70f));
            label.gameObject.AddComponent<Pulse>();
            var handRoot = Rect("Hand", tutorial, new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(160f, 160f));
            Glow(handRoot, Cyan, Center, Vector2.zero, new Vector2(240f, 240f), 0.22f);
            var hand = Icon(handRoot, "hand", Color.white, Center, Vector2.zero, 140f);
            var sway = handRoot.gameObject.AddComponent<Pulse>();
            Wire(sway, "scaleAmount", 0f);
            Wire(sway, "swayDistance", 140f);

            var recall = CircleButton("Recall", root, Pink, new Vector2(1f, 0f), new Vector2(-100f, 120f), 130f, "arrow_down");

            var badge = Rect("Speed", root, new Vector2(0f, 0f), new Vector2(120f, 120f), new Vector2(200f, 110f));
            Glow(badge, Lime, Center, Vector2.zero, new Vector2(320f, 200f), 0.3f);
            Icon(badge, "fast", Lime, Center, new Vector2(-45f, 0f), 80f);
            var speedLabel = Text("Label", badge, "x2", 70f, Lime, Center, new Vector2(45f, 0f), new Vector2(120f, 100f), _glowYellow);

            var screen = root.gameObject.AddComponent<HudScreen>();
            Wire(screen, "score", score);
            Wire(screen, "row", row);
            Wire(screen, "grooveLabel", grooveLabel);
            var so = new SerializedObject(screen);
            var pipsProp = so.FindProperty("groovePips");
            pipsProp.arraySize = pips.Length;
            for (int pipIndex = 0; pipIndex < pips.Length; pipIndex++)
            {
                pipsProp.GetArrayElementAtIndex(pipIndex).objectReferenceValue = pips[pipIndex];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            var judgement = Text("Judgement", root, "PERFECT", 96f, Yellow, new Vector2(0.5f, 0f), new Vector2(0f, 520f), new Vector2(1000f, 140f), _glowYellow);
            judgement.fontStyle = FontStyles.Italic;
            Wire(screen, "judgement", judgement);
            Wire(screen, "dailyTag", dailyTag.gameObject);
            Wire(screen, "dailyLabel", dailyLabel);
            Wire(screen, "stars", stars);
            Wire(screen, "pauseButton", pause);
            Wire(screen, "recallButton", recall);
            Wire(screen, "speedBadge", badge.gameObject);
            Wire(screen, "speedLabel", speedLabel);
            Wire(screen, "tutorial", tutorial.gameObject);
            return screen;
        }

        static PausePanel BuildPause(Transform parent)
        {
            var root = Popup("Pause", parent, new Vector2(760f, 920f), Violet, out var card);
            Text("Title", card, "PAUSED", 110f, Color.white, Center, new Vector2(0f, 330f), new Vector2(700f, 150f), _glowPink);
            var resume = PillButton("Resume", card, Yellow, Center, new Vector2(0f, 120f), new Vector2(470f, 170f), "play", null, 90f, 0.025f);
            var restart = PillButton("Restart", card, Cyan, Center, new Vector2(0f, -80f), new Vector2(470f, 170f), "restart", null, 90f);
            var home = PillButton("Home", card, Pink, Center, new Vector2(0f, -280f), new Vector2(470f, 170f), "home", null, 90f);
            var panel = root.gameObject.AddComponent<PausePanel>();
            Wire(panel, "card", card);
            Wire(panel, "resumeButton", resume);
            Wire(panel, "restartButton", restart);
            Wire(panel, "homeButton", home);
            return panel;
        }

        static GameOverPanel BuildGameOver(Transform parent)
        {
            var root = Popup("Game Over", parent, new Vector2(820f, 1120f), Pink, out var card);
            var title = Text("Title", card, "GAME OVER", 96f, Color.white, Center, new Vector2(0f, 430f), new Vector2(780f, 150f), _glowPink);
            var newBest = Text("New Best", card, "NEW BEST!", 64f, Yellow, Center, new Vector2(0f, 330f), new Vector2(600f, 100f), _glowYellow);
            newBest.gameObject.AddComponent<Pulse>();
            var score = Text("Score", card, "0", 240f, Color.white, Center, new Vector2(0f, 180f), new Vector2(700f, 260f), _glowCyan);
            var best = Text("Best", card, "BEST 0", 64f, Yellow, Center, new Vector2(0f, 40f), new Vector2(760f, 100f), _glowYellow);
            var stats = Text("Stats", card, "ROW 0", 44f, new Color(0.7f, 0.9f, 1f), Center, new Vector2(0f, -40f), new Vector2(760f, 70f));

            var revive = PillButton("Revive", card, Green, Center, new Vector2(0f, -150f), new Vector2(560f, 160f), null, "REVIVE", 64f, 0.025f);
            var reviveLabel = revive.transform.Find("Label").GetComponent<TMP_Text>();
            reviveLabel.rectTransform.anchoredPosition = new Vector2(-70f, 0f);
            Icon(revive.transform, "star", Yellow, Center, new Vector2(110f, 4f), 64f);
            var cost = Text("Cost", revive.transform, "20", 64f, Color.white, Center, new Vector2(190f, 0f), new Vector2(140f, 100f));

            var home = CircleButton("Home", card, Pink, Center, new Vector2(-230f, -350f), 160f, "home");
            var restart = PillButton("Restart", card, Yellow, Center, new Vector2(90f, -350f), new Vector2(400f, 170f), "restart", null, 90f, 0.03f);

            var panel = root.gameObject.AddComponent<GameOverPanel>();
            Wire(panel, "card", card);
            Wire(panel, "title", title);
            Wire(panel, "stats", stats);
            Wire(panel, "score", score);
            Wire(panel, "best", best);
            Wire(panel, "newBest", newBest.gameObject);
            Wire(panel, "reviveButton", revive);
            Wire(panel, "reviveCost", cost);
            Wire(panel, "restartButton", restart);
            Wire(panel, "homeButton", home);
            return panel;
        }

        static ShopPanel BuildShop(Transform parent, ShopItem itemPrefab)
        {
            var root = Popup("Shop", parent, new Vector2(920f, 1380f), Cyan, out var card);
            Text("Title", card, "BALLS", 110f, Color.white, Center, new Vector2(0f, 590f), new Vector2(700f, 150f), _glowCyan);
            Icon(card, "star", Yellow, Center, new Vector2(-50f, 490f), 70f);
            var stars = Text("Stars", card, "0", 72f, Yellow, Center, new Vector2(50f, 490f), new Vector2(200f, 100f), _glowYellow);
            stars.alignment = TextAlignmentOptions.Left;
            stars.rectTransform.pivot = new Vector2(0f, 0.5f);
            stars.rectTransform.anchoredPosition = new Vector2(0f, 490f);

            var grid = Rect("Grid", card, Center, new Vector2(0f, -120f), new Vector2(800f, 1060f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(240f, 250f);
            layout.spacing = new Vector2(40f, 30f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.UpperCenter;

            var close = CircleButton("Close", card, Pink, Center, new Vector2(420f, 650f), 110f, "close");
            var panel = root.gameObject.AddComponent<ShopPanel>();
            Wire(panel, "card", card);
            Wire(panel, "grid", grid);
            Wire(panel, "itemPrefab", itemPrefab);
            Wire(panel, "stars", stars);
            Wire(panel, "closeButton", close);
            return panel;
        }

        static SettingsPanel BuildSettings(Transform parent)
        {
            var root = Popup("Settings", parent, new Vector2(780f, 1110f), Violet, out var card);
            Text("Title", card, "SETTINGS", 100f, Color.white, Center, new Vector2(0f, 445f), new Vector2(700f, 150f), _glowPink);
            var sound = SettingsRow(card, "SOUND", 275f);
            var music = SettingsRow(card, "MUSIC", 125f);
            var haptics = SettingsRow(card, "VIBRATION", -25f);
            var view = SettingsRow(card, "3D VIEW", -175f);
            // audio sync: label + current offset, and a pill that opens the tap calibration
            var syncLabel = Text("AUDIO SYNC", card, "AUDIO SYNC", 66f, Color.white, Center, new Vector2(-120f, -320f), new Vector2(420f, 90f));
            syncLabel.alignment = TextAlignmentOptions.Left;
            var offsetValue = Text("Offset", card, "0 MS", 40f, new Color(0.7f, 0.9f, 1f), Center, new Vector2(-120f, -378f), new Vector2(420f, 50f));
            offsetValue.alignment = TextAlignmentOptions.Left;
            var calibrate = PillButton("Calibrate", card, Cyan, Center, new Vector2(205f, -340f), new Vector2(250f, 96f), null, "TUNE", 44f);
            var close = CircleButton("Close", card, Pink, Center, new Vector2(350f, 515f), 110f, "close");
            var panel = root.gameObject.AddComponent<SettingsPanel>();
            Wire(panel, "card", card);
            Wire(panel, "sound", sound);
            Wire(panel, "music", music);
            Wire(panel, "haptics", haptics);
            Wire(panel, "tiltedView", view);
            Wire(panel, "calibrateButton", calibrate);
            Wire(panel, "offsetValue", offsetValue);
            Wire(panel, "closeButton", close);
            return panel;
        }

        static CalibrationPanel BuildCalibration(Transform parent)
        {
            var root = Popup("Calibration", parent, new Vector2(820f, 1060f), Cyan, out var card);
            Text("Title", card, "AUDIO SYNC", 96f, Color.white, Center, new Vector2(0f, 420f), new Vector2(760f, 140f), _glowCyan);
            var hint = Text("Hint", card, "TAP ANYWHERE ON EVERY CLICK", 40f, new Color(0.8f, 0.95f, 1f), Center, new Vector2(0f, 320f), new Vector2(760f, 60f));

            // the ring flashes on the beat; after calibrating it should match the click you hear
            var ringRoot = Rect("Pulse", card, Center, new Vector2(0f, 60f), new Vector2(320f, 320f));
            Glow(ringRoot, Cyan, Center, Vector2.zero, new Vector2(520f, 520f), 0.35f);
            var ring = Img("Ring", ringRoot, Sprite("ring"), Cyan);
            Stretch(ring.rectTransform);
            Icon(ringRoot, "hand", Color.white, Center, new Vector2(10f, -6f), 150f);

            var dotsRoot = Rect("Taps", card, Center, new Vector2(0f, -170f), new Vector2(560f, 50f));
            var dots = new Image[8];
            for (int dotIndex = 0; dotIndex < dots.Length; dotIndex++)
            {
                dots[dotIndex] = Img("Tap " + dotIndex, dotsRoot, Sprite("circle"), new Color(0.35f, 0.2f, 0.5f, 0.6f));
                Place(dots[dotIndex].rectTransform, Center, new Vector2(-245f + dotIndex * 70f, 0f), new Vector2(38f, 38f));
            }
            var offset = Text("Offset", card, "OFFSET  0 MS", 64f, Yellow, Center, new Vector2(0f, -260f), new Vector2(760f, 90f), _glowYellow);

            var reset = PillButton("Reset", card, Violet, Center, new Vector2(-190f, -410f), new Vector2(300f, 130f), null, "RESET", 54f);
            var done = PillButton("Done", card, Green, Center, new Vector2(190f, -410f), new Vector2(300f, 130f), null, "DONE", 54f, 0.02f);

            var panel = root.gameObject.AddComponent<CalibrationPanel>();
            Wire(panel, "card", card);
            Wire(panel, "pulseRing", ringRoot);
            var so = new SerializedObject(panel);
            var dotsProp = so.FindProperty("tapDots");
            dotsProp.arraySize = dots.Length;
            for (int dotIndex = 0; dotIndex < dots.Length; dotIndex++)
            {
                dotsProp.GetArrayElementAtIndex(dotIndex).objectReferenceValue = dots[dotIndex];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            Wire(panel, "offsetLabel", offset);
            Wire(panel, "hint", hint);
            Wire(panel, "resetButton", reset);
            Wire(panel, "doneButton", done);
            return panel;
        }

        static ToggleSwitch SettingsRow(RectTransform card, string label, float yPosition)
        {
            var rowLabel = Text(label, card, label, 66f, Color.white, Center, new Vector2(-120f, yPosition), new Vector2(420f, 100f));
            rowLabel.alignment = TextAlignmentOptions.Left;
            var bg = Slice(Img(label + " Toggle", card, Sprite("pill"), Green, true), 96f);
            Place(bg.rectTransform, Center, new Vector2(220f, yPosition), new Vector2(190f, 96f));
            var knob = Img("Knob", bg.transform, Sprite("circle"), Color.white);
            Place(knob.rectTransform, Center, new Vector2(46f, 0f), new Vector2(80f, 80f));
            bg.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            bg.gameObject.AddComponent<ButtonFeedback>();
            var toggle = bg.gameObject.AddComponent<ToggleSwitch>();
            Wire(toggle, "background", bg);
            Wire(toggle, "knob", knob.rectTransform);
            Wire(toggle, "onColor", Green);
            Wire(toggle, "offColor", new Color(0.25f, 0.15f, 0.4f));
            Wire(toggle, "travel", 46f);
            return toggle;
        }

        static ShopItem BuildShopItemPrefab()
        {
            var root = new GameObject("ShopItem", typeof(RectTransform));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(240f, 250f);
            var bg = root.AddComponent<Image>();
            bg.sprite = Sprite("card");
            Slice(bg, 250f);
            bg.color = new Color(0.08f, 0.02f, 0.18f, 0.95f);
            var outline = Slice(Img("Outline", rt, Sprite("card_outline"), new Color(Violet.r, Violet.g, Violet.b, 0.7f)), 250f);
            Stretch(outline.rectTransform);
            var button = root.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            root.AddComponent<ButtonFeedback>();
            var group = root.AddComponent<CanvasGroup>();

            var selected = Img("Selected", rt, Sprite("ring"), Green);
            Place(selected.rectTransform, Center, new Vector2(0f, 28f), new Vector2(178f, 178f));
            var glow = Img("Glow", rt, Sprite("glow"), new Color(1f, 1f, 1f, 0.45f));
            Place(glow.rectTransform, Center, new Vector2(0f, 28f), new Vector2(220f, 220f));
            var ball = Img("Ball", rt, Sprite("ball"), Color.white);
            Place(ball.rectTransform, Center, new Vector2(0f, 28f), new Vector2(130f, 130f));
            var price = Rect("Price", rt, Center, new Vector2(0f, -88f), new Vector2(220f, 60f));
            Icon(price, "star", Yellow, Center, new Vector2(-40f, 2f), 48f);
            var priceText = Text("Value", price, "0", 52f, Color.white, Center, new Vector2(30f, 0f), new Vector2(140f, 60f));

            var item = root.AddComponent<ShopItem>();
            Wire(item, "button", button);
            Wire(item, "ball", ball);
            Wire(item, "glow", glow);
            Wire(item, "priceGroup", price.gameObject);
            Wire(item, "price", priceText);
            Wire(item, "selected", selected.gameObject);
            Wire(item, "group", group);
            return Save<ShopItem>(root, "ShopItem");
        }

        // ------------------------------------------------------------------ widgets

        static RectTransform ScreenRoot(string name, Transform parent) =>
            Stretch(new GameObject(name, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>(), parent);

        static RectTransform Popup(string name, Transform parent, Vector2 size, Color neon, out RectTransform card)
        {
            var root = ScreenRoot(name, parent);
            Stretch(Img("Dim", root, null, Dim, true).rectTransform);
            var glow = Img("Card Glow", root, Sprite("pill_glow"), new Color(neon.r, neon.g, neon.b, 0.35f));
            glow.type = Image.Type.Sliced;
            glow.pixelsPerUnitMultiplier = 1.5f; // soft 130-unit falloff around a rectangular card
            Place(glow.rectTransform, Center, Vector2.zero, size + new Vector2(260f, 260f));
            // the card itself is an empty rect so the glow can sit behind the fill and still pop with the card
            card = Rect("Card", root, Center, Vector2.zero, size);
            glow.transform.SetParent(card, true);
            var fill = Slice(Img("Fill", card, Sprite("card"), Ink, true), size.y);
            Stretch(fill.rectTransform);
            var border = Slice(Img("Border", card, Sprite("card_outline"), neon), size.y);
            Stretch(border.rectTransform);
            return root;
        }

        static TMP_Text StarCounter(Transform parent)
        {
            Glow(parent, Yellow, TopLeft, new Vector2(80f, -100f), new Vector2(170f, 170f), 0.3f);
            Icon(parent, "star", Yellow, TopLeft, new Vector2(80f, -100f), 76f);
            var label = Text("Stars", parent, "0", 76f, Yellow, TopLeft, new Vector2(135f, -100f), new Vector2(300f, 100f), _glowYellow);
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            return label;
        }

        /// <summary>Neon Drop logo with a soft halo behind it; the image gently breathes.</summary>
        static RectTransform BrandLogo(Transform parent, Vector2 anchor)
        {
            var root = Rect("Logo", parent, anchor, Vector2.zero, new Vector2(1000f, 500f));
            Glow(root, Pink, Center, new Vector2(0f, -20f), new Vector2(760f, 520f), 0.22f);
            var img = Img("Neon Drop", root, LogoSprite(), Color.white);
            img.preserveAspect = true;
            Stretch(img.rectTransform);
            img.gameObject.AddComponent<Pulse>();
            return root;
        }

        static RectTransform LogoRing(RectTransform parent, Color color, Vector2 pos, Material glowMat)
        {
            var root = Rect("Logo Ring", parent, Center, pos, new Vector2(240f, 240f));
            Glow(root, color, Center, Vector2.zero, new Vector2(420f, 420f), 0.45f);
            var fill = Img("Core", root, Sprite("circle"), new Color(color.r * 0.18f, color.g * 0.1f, color.b * 0.25f, 0.95f));
            Place(fill.rectTransform, Center, Vector2.zero, new Vector2(230f, 230f));
            var ring = Img("Ring", root, Sprite("ring"), color);
            Place(ring.rectTransform, Center, Vector2.zero, new Vector2(240f, 240f));
            Text("Nine", ring.transform, "9", 170f, Color.white, Center, new Vector2(0f, 8f), new Vector2(200f, 220f), glowMat);
            return root;
        }

        static Button PillButton(string name, Transform parent, Color neon, Vector2 anchor, Vector2 pos, Vector2 size, string icon, string label, float contentSize, float idle = 0f)
        {
            var root = Slice(Img(name, parent, Sprite("pill"), Ink, true), size.y);
            Place(root.rectTransform, anchor, pos, size);
            var glow = Slice(Img("Glow", root.transform, Sprite("pill_glow"), new Color(neon.r, neon.g, neon.b, 0.3f)), size.y + 36f);
            Place(glow.rectTransform, Center, Vector2.zero, size + new Vector2(70f, 36f));
            glow.transform.SetAsFirstSibling();
            var wash = Slice(Img("Wash", root.transform, Sprite("pill"), new Color(neon.r, neon.g, neon.b, 0.22f)), size.y);
            Stretch(wash.rectTransform);
            var outline = Slice(Img("Outline", root.transform, Sprite("pill_outline"), neon), size.y);
            Stretch(outline.rectTransform);
            var gloss = Img("Gloss", root.transform, Sprite("gloss"), new Color(1f, 1f, 1f, 0.45f));
            Place(gloss.rectTransform, new Vector2(1f, 1f), new Vector2(-size.y * 0.42f, -size.y * 0.42f), Vector2.one * size.y * 0.62f);
            var bright = Color.Lerp(neon, Color.white, 0.45f);
            // the generated play triangle needs an optical nudge; designer art in Art/Custom is already centred
            bool nudgePlay = icon == "play" && !System.IO.File.Exists($"{SpriteFactory.CustomDir}/play.png");
            if (icon != null)
            {
                Icon(root.transform, icon, bright, Center, new Vector2(nudgePlay ? 8f : 0f, 0f), contentSize);
            }

            if (label != null)
            {
                Text("Label", root.transform, label, contentSize, Color.white, Center, Vector2.zero, size);
            }

            return MakeButton(root.gameObject, glow, idle);
        }

        static Button CircleButton(string name, Transform parent, Color neon, Vector2 anchor, Vector2 pos, float size, string icon)
        {
            var root = Img(name, parent, Sprite("circle"), Ink, true);
            Place(root.rectTransform, anchor, pos, Vector2.one * size);
            var glow = Img("Glow", root.transform, Sprite("glow"), new Color(neon.r, neon.g, neon.b, 0.55f));
            Place(glow.rectTransform, Center, Vector2.zero, Vector2.one * size * 1.9f);
            glow.transform.SetAsFirstSibling();
            var wash = Img("Wash", root.transform, Sprite("circle"), new Color(neon.r, neon.g, neon.b, 0.22f));
            Stretch(wash.rectTransform);
            var ring = Img("Ring", root.transform, Sprite("ring"), neon);
            Stretch(ring.rectTransform);
            Icon(root.transform, icon, Color.Lerp(neon, Color.white, 0.45f), Center, Vector2.zero, size * 0.5f);
            return MakeButton(root.gameObject, glow, 0f);
        }

        static void Glow(Transform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size, float alpha)
        {
            var image = Img("Glow", parent, Sprite("glow"), new Color(color.r, color.g, color.b, alpha));
            Place(image.rectTransform, anchor, pos, size);
        }

        static void AddPulse(Transform targetTransform, float amount)
        {
            var pulse = targetTransform.gameObject.AddComponent<Pulse>();
            Wire(pulse, "scaleAmount", amount);
        }

        /// <summary>
        /// 9-slice with caps sized for the rect the image is drawn at. Pills get caps exactly half their height (a perfect
        /// semicircle at any size, no stretching); cards get a fixed corner radius.
        /// </summary>
        static Image Slice(Image img, float rectHeight)
        {
            img.type = Image.Type.Sliced;
            string spriteName = img.sprite.name;
            if (spriteName.StartsWith("card"))
            {
                img.pixelsPerUnitMultiplier = img.sprite.border.x / CardCorner;
            }
            else
            {
                img.pixelsPerUnitMultiplier = img.sprite.rect.height / Mathf.Max(1f, rectHeight);
            }

            return img;
        }

        const float CardCorner = 60f;

        static Button MakeButton(GameObject go, Graphic glow = null, float idle = 0f)
        {
            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var fb = go.AddComponent<ButtonFeedback>();
            if (glow != null)
            {
                Wire(fb, "glow", glow);
            }

            Wire(fb, "idleAmount", idle);
            return button;
        }

        static Image Icon(Transform parent, string sprite, Color color, Vector2 anchor, Vector2 pos, float size)
        {
            var img = Img(sprite, parent, Sprite(sprite), color);
            img.preserveAspect = true;
            Place(img.rectTransform, anchor, pos, Vector2.one * size);
            return img;
        }

        static Image Img(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, Material material = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.font = _font;
            label.fontSharedMaterial = material != null ? material : _glowCyan;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            Place(label.rectTransform, anchor, pos, box);
            return label;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Place(rt, anchor, pos, size);
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static RectTransform Stretch(RectTransform rt, Transform parent = null)
        {
            if (parent != null)
            {
                rt.SetParent(parent, false);
            }

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
    }
}
