using System;
using PrimeTween;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OctoHook.Production
{
    public sealed class UIManager : MonoBehaviour, IProductionUI
    {
        [SerializeField] GameManager game;
        [SerializeField] RetentionSystem retention;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Canvas canvas;
        [SerializeField] OctoUiKit kit;
        AudioManager audio;
        Tween wheelSpin, heroFloat, messageTween, walletPunch;
        RectTransform heroArt;
        bool bannerAvailable;
        string currentPanel;
        TMP_Text soundState, hapticsState;
        Button bonusButton, skinTab, ropeTab;
        int lastDistance = -1;
        static readonly Color Ink = new Color32(24, 47, 49, 255);
        static readonly Color Deep = new Color32(18, 40, 40, 255);
        static readonly Color Amber = new Color32(251, 179, 66, 255);
        static readonly Color Coral = new Color32(222, 115, 77, 255);
        static readonly Color Sand = new Color32(211, 171, 110, 255);
        static readonly Color Paper = new Color32(255, 242, 215, 255);
        static readonly Color Mist = new Color32(209, 232, 217, 255);
        static readonly Color Teal = new Color32(39, 95, 89, 255);
        readonly Dictionary<string, GameObject> panels = new Dictionary<string, GameObject>();
        RectTransform safe, shopContent, needle, wheel;
        TMP_Text shopWallet;
        TMP_Text hint, hud, hudCoins, wallet, result, multiplierLabel, dailyLabel, message, spinLabel, freeSpinLabel, mockLabel;
        Image progress;
        Button reviveButton, dailyButton, doubleDailyButton, freeSpinButton, adSpinButton;
        GameObject banner;
        CosmeticKind shopTab;
        int multiplier = 2;
        bool spinning;
        int lastSpinMinutes = -1;
        Sprite circle;
        Sprite solid;
        Texture2D circleTexture;
void Awake() => Build();
        void Start()
        {
            if (game == null) game = GetComponentInParent<GameManager>();
            if (retention == null) retention = GetComponentInParent<RetentionSystem>();
            if (game == null || retention == null) throw new InvalidOperationException("UIManager requires GameManager and RetentionSystem.");
            audio = game.GetComponent<AudioManager>();
            game.StateChanged += ShowState; game.HudChanged += Refresh;
            game.Saves.Changed += Refresh; game.Combos.Popup += ShowMessage;
            game.Shop.Changed += RefreshShop; game.Shop.Message += ShowMessage;
            game.Shop.Acquired += Purchased; game.Shop.Equipped += Equipped;
            retention.RewardClaimed += ShowMessage; retention.SpinFinished += Spin;
            game.Ads.MockDisplay += Mock; game.Ads.MockClosed += CloseMock;
            game.Ads.BannerChanged += ShowBanner; game.Ads.PurchaseStatus += ShowMessage;
            ShowState(game.State); ShowConsent(!game.Saves.Data.ConsentDecisionRecorded); Refresh();
        }
        void Build()
        {
            if (font == null) font = TMP_Settings.defaultFontAsset;
            if (font == null) throw new InvalidOperationException("Assign a TMP font to UIManager.");
            if (canvas == null)
            {
                var root = new GameObject("Production Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                root.transform.SetParent(transform, false); canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(540, 960); scaler.matchWidthOrHeight = .5f;
            }
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var events = new GameObject("Production Event System", typeof(UnityEngine.EventSystems.EventSystem)); events.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
                var module = events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(); module.AssignDefaultActions();
#else
                events.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }
            safe = Rect("Safe Area", canvas.transform); Stretch(safe); safe.gameObject.AddComponent<SafeAreaFitter>();
            BuildHome();
            var playing = Panel("Playing", false);
            var guide = Rect("Swing guide", playing);
            Pin(guide, new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(365, 45));
            Decor(guide, kit?.panel, Paper);
            Icon(guide, kit?.hand, new Vector2(28, 27), new Vector2(21, 0), new Vector2(0, .5f));
            hint = TextAt(guide, "Hold to hook · Release to fly", new Vector2(.5f, .5f),
                new Vector2(16, 0), new Vector2(320, 43), 20);
            var header = Rect("Run HUD", playing);
            Pin(header, new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(461, 67));
            Decor(header, kit?.ink, kit != null ? Color.white : Ink);
            hud = TextAt(header, "", new Vector2(0, .5f), new Vector2(131, 8), new Vector2(232, 43), 23);
            hud.color = Paper;
            hud.alignment = TextAlignmentOptions.MidlineLeft;
            Icon(header, kit?.coin, new Vector2(24, 24), new Vector2(264, 8), new Vector2(0, .5f));
            hudCoins = TextAt(header, "", new Vector2(0, .5f), new Vector2(309, 8), new Vector2(65, 43), 22);
            hudCoins.color = Amber;
            if (kit != null && kit.numbers != null) hud.font = hudCoins.font = kit.numbers;
            foreach (var readout in new[] { hud, hudCoins })
            {
                readout.enableAutoSizing = true;
                readout.fontSizeMin = 13;
                readout.fontSizeMax = 23;
            }
            var pause = Button(header, "Pause", () => game.Pause(), kit?.pause);
            Pin((RectTransform)pause.transform, new Vector2(1, .5f), new Vector2(-55, 6), new Vector2(94, 44));
            var progressRoot = Rect("Progress", header);
            Pin(progressRoot, new Vector2(.5f, 0), new Vector2(0, 9), new Vector2(425, 6));
            Image(progressRoot, new Color32(115, 135, 137, 255)).raycastTarget = false;
            var fill = Rect("Fill", progressRoot);
            Stretch(fill);
            progress = Image(fill, new Color32(134, 224, 195, 255));
            progress.raycastTarget = false;
            progress.type = UnityEngine.UI.Image.Type.Filled;
            progress.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            BuildRunPanels();
            BuildShop();
            BuildDaily();
            BuildWheel();
            banner=Rect("Banner 320x50",safe).gameObject;Pin((RectTransform)banner.transform,new Vector2(.5f,0),new Vector2(0,27),new Vector2(320,50));Image((RectTransform)banner.transform,new Color(.12f,.2f,.2f));TextAt((RectTransform)banner.transform,"DEMO BANNER",new Vector2(.5f,.5f),Vector2.zero,new Vector2(310,40),16).color = Color.white;
            var consent=Panel("Consent",true);Text(consent,"Optional Analytics",32);Text(consent,"Allow anonymous gameplay event tracking?\nDeclining keeps gameplay and rewards available.",22);Button(consent,"Allow analytics",()=>game.Consent(true));Button(consent,"Decline analytics",()=>game.Consent(false));
            var mock=Panel("MockAd",true);Text(mock,"SIMULATED AD",36);mockLabel=Text(mock,"",24);Button(mock,"Cancel simulation",()=>game.Ads.CancelMock());
            message=TextAt(safe,"",new Vector2(.5f,0),new Vector2(0,75),new Vector2(480,45),18);message.color = Color.clear;
            message.outlineColor = Deep;
            message.outlineWidth = .19f;
            banner.SetActive(false);
            foreach(var pair in panels)pair.Value.SetActive(false);
        }
        RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)go.transform;rect.SetParent(parent,false);return rect;}
        void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        void Pin(RectTransform rect,Vector2 anchor,Vector2 position,Vector2 size){rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;}
        void Layout(RectTransform rect, float height)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
            element.flexibleHeight = 0;
        }
        Image Image(RectTransform rect,Color color)
        {
            if(solid==null)solid=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),new Vector2(.5f,.5f),1);
            var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();image.sprite=solid;image.color=color;image.raycastTarget=true;return image;
        }
        RectTransform Panel(string name, bool layout)
        {
            var overlay = Rect(name, safe);
            Stretch(overlay);
            panels[name] = overlay.gameObject;
            if (!layout)
            {
                overlay.offsetMin = new Vector2(22, 48);
                overlay.offsetMax = new Vector2(-22, -35);
                return overlay;
            }

            bool home = name == "MainMenu";
            var scrim = Image(overlay, new Color(Deep.r, Deep.g, Deep.b, home ? .19f : .76f));
            scrim.raycastTarget = true;
            var card = Rect(name + " card", overlay);
            Stretch(card);
            card.offsetMin = new Vector2(30, 48);
            card.offsetMax = new Vector2(-30, -48);
            Decor(card, kit?.panel, Paper);
            card.gameObject.AddComponent<ArcadePanelMotion>();
            var group = card.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(21, 21, 22, 22);
            group.spacing = 9;
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlHeight = group.childControlWidth = true;
            group.childForceExpandHeight = false;
            group.childForceExpandWidth = true;
            return card;
        }
        TMP_Text Text(Transform parent,string value,int size){var rect=Rect("Text",parent);int lines=1;foreach(char c in value)if(c=='\n')lines++;Layout(rect,(size+10)*lines+14);return ConfigureText(rect,value,size);}
        TMP_Text TextAt(Transform parent,string value,Vector2 anchor,Vector2 position,Vector2 size,int fontSize){var rect=Rect("Label",parent);Pin(rect,anchor,position,size);return ConfigureText(rect,value,fontSize);}
TMP_Text ConfigureText(RectTransform rect,string value,int size)
        {
            var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=size;text.text=value;
            if (size >= 30 && kit != null && kit.display != null) text.font = kit.display;
            text.color=Ink;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
#if UNITY_6000_0_OR_NEWER
            text.textWrappingMode=TextWrappingModes.Normal;
#else
            text.enableWordWrapping=true;
#endif
            return text;
        }
        void BuildHome()
        {
            var main = Panel("MainMenu", true);
            Text(main, "OCTO HOOK", 55);
            Text(main, "ENDLESS", 38).color = Coral;
            var hero = Rect("Octo illustration", main);
            Layout(hero, 150);
            heroArt = Icon(hero, kit?.hero, new Vector2(200, 165), new Vector2(0, 1), new Vector2(.5f, .5f));
            wallet = Text(main, "", 26);
            var play = Button(main, "Start Run", () => game.StartGame(), primary: true);
            play.GetComponent<LayoutElement>().minHeight = play.GetComponent<LayoutElement>().preferredHeight = 66;
            var shortcuts = Rect("Quick actions", main);
            Layout(shortcuts, 105);
            var row = shortcuts.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8;
            row.childControlHeight = row.childForceExpandHeight = false;
            row.childControlWidth = row.childForceExpandWidth = true;
            row.childAlignment = TextAnchor.MiddleCenter;
            Button(shortcuts, "Shop", () => Open("Shop"), kit?.shop, tile: true);
            Button(shortcuts, "Daily Rewards", () => Open("Daily"), kit?.calendar, tile: true);
            Button(shortcuts, "Lucky Spin", () => Open("Spin"), kit?.wheel, tile: true);
            Button(main, "Settings", () => Open("Settings"), kit?.settings);
            Button(main, "Back to Campaign", () => game.LeaveToCampaign(), kit?.home);

            var options = Panel("Settings", true);
            Text(options, "Settings", 40);
            soundState = Button(options, "Toggle Sound", () => { game.ToggleSound(); Refresh(); }).GetComponentInChildren<TMP_Text>();
            hapticsState = Button(options, "Toggle Haptics", () => { game.ToggleHaptics(); Refresh(); }).GetComponentInChildren<TMP_Text>();
            Button(options, "Remove Ads", () => game.Ads.PurchaseNoAds(), kit?.ad);
            Button(options, "Restore Purchases", () => game.Ads.RestorePurchases());
            Button(options, "Back", () => ShowState(game.State));
        }

        Button Button(Transform parent, string label, Action action, Sprite sprite = null, bool primary = false, bool tile = false)
        {
            var rect = Rect(label, parent);
            Layout(rect, tile ? 100 : 48);
            if (tile) rect.sizeDelta = new Vector2(rect.sizeDelta.x, 100);
            var hit = Image(rect, Color.clear);
            var face = Rect("Button face", rect);
            Stretch(face);
            var surface = Decor(face, primary ? kit?.primary : kit?.panel,
                primary && kit != null ? Color.white : primary ? Amber : Mist);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            hit.raycastTarget = true;
            button.onClick.AddListener(() =>
            {
                if (audio != null) audio.Play(SoundCue.UiClick);
                OctoHaptics.Play(HapticCue.Selection);
                action();
            });
            var motion = rect.gameObject.AddComponent<ArcadeButtonMotion>();
            motion.face = face;
            motion.pressDepth = 3;
            var text = TextAt(face, label, new Vector2(.5f, .5f), Vector2.zero, new Vector2(420, 44),
                tile ? 17 : primary ? 25 : 20);
            text.color = Ink;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(sprite != null && !tile ? 33 : 5, 0);
            text.rectTransform.offsetMax = new Vector2(-5, tile ? -56 : 0);
            if (sprite != null)
                Icon(face, sprite, tile ? new Vector2(42, 42) : new Vector2(24, 24),
                    tile ? new Vector2(0, 18) : new Vector2(21, 0), tile ? new Vector2(.5f, .5f) : new Vector2(0, .5f));
            return button;
        }

        Image Decor(RectTransform rect, Sprite sprite, Color color)
        {
            var result = Image(rect, color);
            result.raycastTarget = false;
            if (sprite != null)
            {
                result.sprite = sprite;
                result.type = sprite.border.sqrMagnitude > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            }
            return result;
        }

        RectTransform Icon(Transform parent, Sprite sprite, Vector2 size, Vector2 position, Vector2 anchor)
        {
            if (sprite == null) return null;
            var rect = Rect("Icon", parent);
            Pin(rect, anchor, position, size);
            Decor(rect, sprite, Color.white).preserveAspect = true;
            return rect;
        }
        void BuildRunPanels()
        {
            var paused = Panel("Paused", true);
            Text(paused, "Paused", 48);
            Button(paused, "Resume", game.Resume, primary: true);
            Button(paused, "Restart run", game.Retry);
            Button(paused, "Back to Endless", game.Home, kit?.home);

            var over = Panel("GameOver", true);
            Text(over, "Run complete", 47);
            result = Text(over, "", 25);
            result.GetComponent<LayoutElement>().minHeight = result.GetComponent<LayoutElement>().preferredHeight = 115;
            reviveButton = Button(over, "Revive once (Ad)", game.RequestRevive, kit?.ad);
            Button(over, "Run again", game.Retry, primary: true);

            var holder = Rect("Multiplier Holder", over);
            Layout(holder, 46);
            var bar = Rect("Multiplier Bar", holder);
            Pin(bar, new Vector2(.5f, .5f), Vector2.zero, new Vector2(330, 32));
            Color[] colors = { Mist, Amber, Coral };
            string[] values = { "×2", "×3", "×5" };
            for (int index = 0; index < colors.Length; index++)
            {
                var zone = Rect("Zone " + index, bar);
                zone.anchorMin = new Vector2(index / 3f, 0);
                zone.anchorMax = new Vector2((index + 1) / 3f, 1);
                zone.offsetMin = zone.offsetMax = Vector2.zero;
                Decor(zone, null, colors[index]);
                TextAt(zone, values[index], new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 30), 20);
            }
            needle = Rect("Needle", bar);
            Pin(needle, new Vector2(0, .5f), Vector2.zero, new Vector2(6, 44));
            Decor(needle, kit?.panel, Deep);
            bonusButton = Button(over, "Claim bonus (Ad)", () => game.ClaimMultiplier(multiplier), kit?.ad);
            multiplierLabel = bonusButton.GetComponentInChildren<TMP_Text>();
            Button(over, "Back to Endless", game.Home, kit?.home);
        }

        void BuildShop()
        {
            var shop = Panel("Shop", true);
            Text(shop, "Cosmetics", 47);
            shopWallet = Text(shop, "", 23);
            Button(shop, "Daily Spin", () => Open("Spin"), kit?.coin);
            var tabs = Rect("Tabs", shop);
            Layout(tabs, 51);
            var row = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8;
            row.childControlHeight = row.childControlWidth = true;
            row.childForceExpandHeight = row.childForceExpandWidth = true;
            skinTab = Button(tabs, "Octo Skins", () => SelectShopTab(CosmeticKind.Skin));
            ropeTab = Button(tabs, "Trails", () => SelectShopTab(CosmeticKind.Trail));
            shopContent = ScrollContent(shop);
            Button(shop, "Back", () => ShowState(game.State));
        }

        void SelectShopTab(CosmeticKind tab)
        {
            shopTab = tab;
            RefreshShop();
        }

        void BuildDaily()
        {
            var daily = Panel("Daily", true);
            Text(daily, "Daily Rewards", 47);
            var art = Rect("Reward art", daily);
            Layout(art, 98);
            Icon(art, kit?.calendar, new Vector2(84, 84), Vector2.zero, new Vector2(.5f, .5f));
            dailyLabel = Text(daily, "", 24);
            Text(daily, "Days 1–6 · Droplets\nDay 7 · Golden Hour skin", 21);
            dailyButton = Button(daily, "Claim", () => retention.ClaimDaily(false), primary: true);
            doubleDailyButton = Button(daily, "Double reward (Ad)", () => retention.ClaimDaily(true), kit?.ad);
            Button(daily, "Back", () => ShowState(game.State));
        }

        void BuildWheel()
        {
            var spin = Panel("Spin", true);
            Text(spin, "Lucky Spin", 49);
            var holder = Rect("Wheel Holder", spin);
            Layout(holder, 340);
            circle = CircleSprite();
            var rim = Rect("Wheel rim", holder);
            Pin(rim, new Vector2(.5f, .5f), Vector2.zero, new Vector2(296, 296));
            Decor(rim, circle, Deep);
            wheel = Rect("Eight Slice Wheel", holder);
            Pin(wheel, new Vector2(.5f, .5f), Vector2.zero, new Vector2(276, 276));
            Color[] palette = { Mist, Amber, Coral, Teal, Mist, Sand, Coral, Amber };
            string[] prizes = new string[RetentionSystem.SliceCount];
            for (int index = 0; index < prizes.Length; index++) prizes[index] = RetentionSystem.SliceLabel(index);
            for (int index = 0; index < prizes.Length; index++)
            {
                var slice = Rect("Slice " + index, wheel);
                Stretch(slice);
                var image = Decor(slice, circle, palette[index]);
                image.type = UnityEngine.UI.Image.Type.Filled;
                image.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                image.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
                image.fillAmount = .125f;
                slice.localRotation = Quaternion.Euler(0, 0, -index * 45);
                float angle = (index * 45f + 22.5f) * Mathf.Deg2Rad;
                var label = TextAt(wheel, prizes[index], new Vector2(.5f, .5f),
                    new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 93f, new Vector2(68, 36), 16);
                label.color = palette[index] == Teal ? Paper : Deep;
            }
            var centre = Rect("Wheel hub", holder);
            Pin(centre, new Vector2(.5f, .5f), Vector2.zero, new Vector2(62, 62));
            Decor(centre, circle, Paper);
            Icon(centre, kit?.coin, new Vector2(39, 39), Vector2.zero, new Vector2(.5f, .5f));
            TextAt(holder, "▼", new Vector2(.5f, 1), new Vector2(0, -18), new Vector2(56, 44), 35).color = Deep;
            spinLabel = Text(spin, "One free spin every 24 hours", 22);
            freeSpinButton = Button(spin, "Free spin", () => retention.Spin(false), primary: true);
            freeSpinLabel = freeSpinButton.GetComponentInChildren<TMP_Text>();
            adSpinButton = Button(spin, "Extra spin (Ad)", () => retention.Spin(true), kit?.ad);
            Button(spin, "Back", () => ShowState(game.State));
        }

        RectTransform ScrollContent(Transform parent)
        {
            var root = Rect("Shop Scroll", parent);
            Layout(root, 410);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.offsetMax = new Vector2(-16, 0);
            Image(viewport, Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;

            var track = Rect("Catalog scrollbar", root);
            track.anchorMin = Vector2.right;
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(-8, 0);
            track.offsetMax = Vector2.zero;
            Image(track, Sand);
            var handle = Rect("Handle", track);
            Stretch(handle);
            var grip = Image(handle, Teal);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = grip;
            bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }
        Sprite CircleSprite()
        {
            const int size = 256;
            const float center = (size - 1) * .5f;
            circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float coverage = Mathf.Clamp01(center - new Vector2(x - center, y - center).magnitude);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(coverage * 255f));
                }
            circleTexture.SetPixels32(pixels);
            circleTexture.Apply(false, true);
            return Sprite.Create(circleTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }
        void Update()
        {
            if(game==null)return;
            progress.fillAmount=game.Progress;
            if (game.CurrentLevel <= 2 && game.State == GameState.Playing && game.Player != null)
            {
                var activeHook = game.Player.ActiveHook;
                string instruction = activeHook == null ? "Hold to grab the next ring" :
                    game.Player.Body.position.x >= activeHook.position.x + 2.1f ? "Release now" : "Keep holding";
                if (hint.text != instruction) hint.text = instruction;
            }
            else if (hint.text != "Hold to hook · Release to fly") hint.text = "Hold to hook · Release to fly";
            if (lastDistance != game.Distance)
            {
                lastDistance = game.Distance;
                RefreshHud();
            }
            if (game.State == GameState.GameOver)
            {
                float t = Mathf.PingPong(Time.unscaledTime * .8f, 1);
                needle.anchorMin = needle.anchorMax = new Vector2(t, .5f);
                multiplier = t < .333f ? 2 : t < .666f ? 3 : 5;
                multiplierLabel.SetText(game.BonusClaimed ? "Bonus claimed" : "Claim ×{0} (Ad)", multiplier);
                bonusButton.interactable = !game.BonusClaimed && !game.Ads.IsShowing && game.Result.Coins > 0;
            }
            reviveButton.interactable=game.CanRevive&&!game.Ads.IsShowing;dailyButton.interactable=doubleDailyButton.interactable=retention.DailyAvailable&&!game.Ads.IsShowing;
            if (currentPanel == "Spin") RefreshSpin();
        }

        void RefreshSpin()
        {
            int minutes = (int)Math.Ceiling(retention.FreeSpinRemaining.TotalMinutes);
            freeSpinButton.interactable = minutes == 0 && !spinning && !game.Ads.IsShowing;
            adSpinButton.interactable = !spinning && !game.Ads.IsShowing;
            if (minutes == lastSpinMinutes) return;
            lastSpinMinutes = minutes;
            freeSpinLabel.text = minutes == 0 ? "Free spin" : $"Free in {minutes / 60}h {minutes % 60:00}m";
        }
        void Refresh()
        {
            if (game == null) return;
            RefreshHud();
            wallet.SetText("Best {0} m    /    {1} droplets", (float)game.Saves.Data.BestEndlessDistance, (float)game.TotalCoins);
            shopWallet.SetText("{0} droplets", game.TotalCoins);
            soundState.text = game.Saves.Data.SoundEnabled ? "Sound   On" : "Sound   Off";
            hapticsState.text = OctoHaptics.Enabled ? "Haptics   On" : "Haptics   Off";dailyLabel.text="Next reward: Day "+retention.NextDailyDay+(retention.DailyAvailable?" · Ready":" · Claimed today");
        }
        void RefreshHud()
        {
            hud.color = game.Fever ? Amber : Paper;
            if (game.Fever)
                hud.SetText("FEVER {0}   ·   {1} m", (float)game.CurrentLevel, (float)game.Distance);
            else
                hud.SetText("SECTION {0}   ·   {1} m", (float)game.CurrentLevel, (float)game.Distance);
            hudCoins.SetText("{0}", game.RoundCoins);
            hudCoins.color = game.MagnetActive ? Mist : Amber;
        }

        public void ShowState(GameState state)
        {
            Open(state == GameState.Playing || state == GameState.Reviving ? "Playing" : state.ToString());
        }
        void Open(string name)
        {
            currentPanel = name;
            foreach (var pair in panels)
                if (pair.Key != "MockAd" && pair.Key != "Consent") pair.Value.SetActive(pair.Key == name);
            if (heroArt != null)
            {
                if (name == "MainMenu" && !heroFloat.isAlive)
                    heroFloat = Tween.UIAnchoredPositionY(heroArt, 1f, 10f, 1.3f, Ease.InOutSine,
                        cycles: -1, cycleMode: CycleMode.Yoyo, useUnscaledTime: true);
                else if (name != "MainMenu" && heroFloat.isAlive)
                    heroFloat.Stop();
            }
            if (name == "Shop") RefreshShop();
            RefreshBanner();
            Refresh();
        }
        public void ShowResult(LevelReward reward)
        {
            result.text = $"{reward.Distance} m  ·  Section {reward.Level}\n{reward.Coins} droplets  ·  Best chain {reward.BestCombo}\n<size=70%>Seed {game.RunCode}</size>";
        }
        public void ShowMessage(string text)
        {
            if (messageTween.isAlive) messageTween.Stop();
            message.text = text;
            message.color = Paper;
            messageTween = Tween.Alpha(message, 0f, .26f, Ease.OutSine, startDelay: 2.2f, useUnscaledTime: true);
        }
public void ShowConsent(bool visible){panels["Consent"].SetActive(visible);if(visible)panels["Consent"].transform.SetAsLastSibling();}
        void Mock(string placement,bool rewarded){mockLabel.text=placement+"\n"+(rewarded?"Reward is granted only after completion":"No reward for this interstitial");panels["MockAd"].SetActive(true);panels["MockAd"].transform.SetAsLastSibling();}
        void CloseMock()=>panels["MockAd"].SetActive(false);
        void ShowBanner(bool visible)
        {
            bannerAvailable = visible;
            RefreshBanner();
        }

        void RefreshBanner() => banner.SetActive(bannerAvailable && game.Ads.MockMode && currentPanel == "Settings");
        void RefreshShop()
        {
            if (game == null) return;
            skinTab.targetGraphic.color = shopTab == CosmeticKind.Skin ? Amber : Mist;
            ropeTab.targetGraphic.color = shopTab == CosmeticKind.Trail ? Amber : Mist;
            for (int i = shopContent.childCount - 1; i >= 0; i--)
            {
                var old = shopContent.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            foreach (var item in game.Shop.Catalog)
            {
                if (item == null || item.Kind != shopTab) continue;
                bool owned = game.Shop.IsOwned(item);
                var row = Rect(item.DisplayName, shopContent);
                Layout(row, owned ? 117 : 167);
                Decor(row, kit?.panel, new Color32(240, 223, 188, 255));
                var layout = row.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(101, 9, 7, 6);
                layout.spacing = 3;
                layout.childControlHeight = layout.childControlWidth = true;
                layout.childForceExpandHeight = false;
                var preview = Icon(row, item.Kind == CosmeticKind.Skin ? kit?.hero : kit?.endless,
                    new Vector2(74, 76), new Vector2(49, 0), new Vector2(0, .5f));
                if (preview != null)
                {
                    preview.GetComponent<Image>().color = item.Color;
                    preview.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                }
                Text(row, item.DisplayName, 20);
                bool equipped = game.Shop.IsEquipped(item);
                string action = owned ? equipped ? "Equipped" : "Equip" : item.Unlock switch
                {
                    CosmeticUnlock.Coins => $"{item.CoinCost} droplets",
                    CosmeticUnlock.LevelMilestone => $"Reach section {item.RequiredLevel}",
                    CosmeticUnlock.DailyReward => "Day 7 or 20 shards",
                    _ => $"Watch ad ({game.Shop.AdProgress(item)}/{item.RequiredAds})"
                };
                Button(row, action, () => game.Shop.Acquire(item), primary: !owned && item.Unlock == CosmeticUnlock.Coins)
                    .interactable = !equipped;
                if (!owned) Button(row, "Try next run (Ad)", () => game.Shop.TryForOneLevel(item));
            }
        }

        void Purchased(CosmeticItemSO item)
        {
            if (audio != null) audio.Play(SoundCue.Win);
            OctoHaptics.Play(HapticCue.Success);
            PunchWallet(.22f);
            ShowMessage(item.DisplayName + " unlocked!");
        }

        void Equipped(CosmeticItemSO item)
        {
            if (audio != null) audio.Play(SoundCue.Latch, 1.15f);
            OctoHaptics.Play(HapticCue.Selection);
            PunchWallet(.1f);
        }

        void PunchWallet(float strength)
        {
            if (shopWallet == null) return;
            if (walletPunch.isAlive) walletPunch.Stop();
            shopWallet.transform.localScale = Vector3.one;
            walletPunch = Tween.PunchScale(shopWallet.transform, Vector3.one * strength, .35f, useUnscaledTime: true);
        }

        void Spin(SpinPrize prize)
        {
            if (spinning) return;
            spinning = true;
            float start = wheel.localEulerAngles.z;
            float finish = start + 1440f + Mathf.Repeat(prize.Slice * 45f + 22.5f - start, 360f);
            wheelSpin = Tween.Custom(wheel, start, finish, 2.7f,
                (target, angle) => target.localRotation = Quaternion.Euler(0, 0, angle), Ease.OutQuart, useUnscaledTime: true)
                .OnComplete(this, target => target.SpinFinished(prize));
        }

        void SpinFinished(SpinPrize prize)
        {
            spinLabel.text = prize.Label;
            OctoHaptics.Play(HapticCue.Success);
            spinning = false;
            Refresh();
        }
        void OnDestroy()
        {
            if (wheelSpin.isAlive) wheelSpin.Stop();
            if (walletPunch.isAlive) walletPunch.Stop();
            if (game != null && game.Shop != null) { game.Shop.Acquired -= Purchased; game.Shop.Equipped -= Equipped; }
            if (messageTween.isAlive) messageTween.Stop();
            if (heroFloat.isAlive) heroFloat.Stop();
            if(game!=null){game.StateChanged-=ShowState;game.HudChanged-=Refresh;game.Saves.Changed-=Refresh;game.Combos.Popup-=ShowMessage;game.Shop.Changed-=RefreshShop;game.Shop.Message-=ShowMessage;game.Ads.MockDisplay-=Mock;game.Ads.MockClosed-=CloseMock;game.Ads.BannerChanged-=ShowBanner;game.Ads.PurchaseStatus-=ShowMessage;}
            if(retention!=null){retention.RewardClaimed-=ShowMessage;retention.SpinFinished-=Spin;}if(circle!=null)Destroy(circle);if(circleTexture!=null)Destroy(circleTexture);if(solid!=null)Destroy(solid);
        }
    }
}
