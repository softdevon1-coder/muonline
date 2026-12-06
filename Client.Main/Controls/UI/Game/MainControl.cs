using Client.Main.Controllers;
using Client.Main.Controls.UI;
using Client.Main.Controls.UI.Common;
using Client.Main.Controls.UI.Game.Hud;
using Client.Main.Controls.UI.Game.Inventory;
using Client.Main.Core.Client;
using Client.Main.Helpers;
using Client.Main.Models;
using Client.Main.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Client.Main.Controls.UI.Game
{
    public class MainControl : DynamicLayoutControl
    {
        // Resource paths
        protected override string LayoutJsonResource => "Client.Main.Controls.UI.Game.Layouts.MainLayout.json";
        protected override string TextureRectJsonResource => "Client.Main.Controls.UI.Game.Layouts.MainRect.json";
        protected override string DefaultTexturePath => "Interface/GFx/main_IE.ozd";

        // UI components
        private readonly MainHPControl _hp;
        private readonly MainMPControl _mp;
        private int _hoveredHudElements;

        private readonly List<DrawEntry> _drawEntries = new();
        private IReadOnlyList<GameControl> _lastControlsSnapshot = Array.Empty<GameControl>();
        private int _lastControlsRenderOrderHash = 0;

        private bool _mobileCombatMode = false;
        private readonly List<GameControl> _menuModeButtons = new();
        private readonly List<GameControl> _combatModeButtons = new();

        private void AddClassicMobileSideBar()
        {
            ButtonControl MakeClassicBtn(string name, string label, int x, int y, int w, int h, Color bg, Color border, Action onTap)
            {
                var btn = new ButtonControl
                {
                    Name = name,
                    Text = label,
                    FontSize = w >= 80 ? 15f : 13f,
                    TextColor = new Color(245, 215, 130),
                    HoverTextColor = Color.White,
                    BackgroundColor = bg,
                    HoverBackgroundColor = new Color(68, 48, 26, 235),
                    PressedBackgroundColor = new Color(98, 68, 32, 245),
                    BorderColor = border,
                    BorderThickness = 2,
                    X = x,
                    Y = y,
                    ViewSize = new Point(w, h),
                    Interactive = true,
                };
                btn.Click += (_, _) =>
                {
                    Scene?.SetMouseInputConsumed();
                    onTap();
                    SoundController.Instance?.PlayBuffer("Sound/iButtonClick.wav");
                };
                Controls.Add(btn);
                btn.BringToFront();
                return btn;
            }

            void ToggleInventory()
            {
                var inv = (Scene as GameScene)?.InventoryControl;
                if (inv != null) { if (inv.Visible) inv.Hide(); else inv.Show(); }
            }

            void ToggleHelper()
            {
                var gs = Scene as GameScene;
                gs?.SendQuickChatCommand("/attack");
            }

            // Boton Switch arriba a la derecha (alterna entre Modo Menu y Modo Combate como en la captura)
            var switchBtn = MakeClassicBtn(
                "Mobile_Switch",
                "MENU / ATK",
                1156, 28, 110, 36,
                new Color(34, 24, 16, 225),
                new Color(215, 172, 78, 250),
                () =>
                {
                    _mobileCombatMode = !_mobileCombatMode;
                    foreach (var b in _menuModeButtons) b.Visible = !_mobileCombatMode;
                    foreach (var b in _combatModeButtons) b.Visible = _mobileCombatMode;
                });

            // 1) MODO MENU: Grilla clasica piedra y oro al costado derecho
            var menuItems = new (string Label, Action OnTap)[]
            {
                ("INV",    ToggleInventory),
                ("HELPER", ToggleHelper),
                ("PJ",     () => { var ch = (Scene as GameScene)?.CharacterInfoWindow; if (ch != null) ch.Visible = !ch.Visible; }),
                ("SKL",    () => { var gs = Scene as GameScene; var sk = gs?.Controls.FirstOrDefault(x => x.GetType().Name.Contains("SkillSelection", StringComparison.OrdinalIgnoreCase)); if (sk != null) sk.Visible = !sk.Visible; }),
                ("MAP",    () => { var mp = (Scene as GameScene)?.MoveCommandWindow; if (mp != null) mp.Visible = !mp.Visible; }),
                ("OFIC",   () => { (Scene as GameScene)?.SendQuickChatCommand("/skills"); }),
                ("ORO",    () => { (Scene as GameScene)?.SendQuickChatCommand("/invasion"); }),
                ("CHAT",   () => { var ci = (Scene as GameScene)?.ChatInput; if (ci != null) { if (ci.Visible) ci.Hide(); else ci.Show(); } }),
                ("OPC",    () => { var pm = (Scene as GameScene)?.PauseMenu; if (pm != null) pm.Visible = !pm.Visible; }),
            };

            // 3 columnas x 3 filas en el costado derecho (estilo captura 1)
            int gridX = 1044;
            int gridY = 80;
            int cellW = 70;
            int cellH = 48;
            int gap = 6;
            for (int i = 0; i < menuItems.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                var (lbl, act) = menuItems[i];
                var b = MakeClassicBtn(
                    $"MobileMenu_{lbl}",
                    lbl,
                    gridX + col * (cellW + gap),
                    gridY + row * (cellH + gap),
                    cellW, cellH,
                    new Color(26, 20, 15, 220),
                    new Color(195, 152, 68, 240),
                    act);
                _menuModeButtons.Add(b);
            }

            // 2) MODO COMBATE: Inv + Helper arriba, Ataque grande y 3 Skills abajo a la derecha (estilo captura 2)
            _combatModeButtons.Add(MakeClassicBtn("MobileCbt_INV", "INV", 1192, 80, 74, 44, new Color(26, 20, 15, 215), new Color(195, 152, 68, 240), ToggleInventory));
            _combatModeButtons.Add(MakeClassicBtn("MobileCbt_HLP", "HELPER", 1192, 132, 74, 44, new Color(26, 20, 15, 215), new Color(195, 152, 68, 240), ToggleHelper));
            _combatModeButtons.Add(MakeClassicBtn("MobileCbt_ATK", "ATAQUE", 1166, 515, 96, 82, new Color(86, 22, 18, 230), new Color(225, 178, 82, 250), () =>
            {
                var gs = Scene as GameScene;
                gs?.SendQuickChatCommand("/attack");
            }));
            _combatModeButtons.Add(MakeClassicBtn("MobileCbt_S1", "SKL 1", 1094, 540, 64, 54, new Color(28, 22, 18, 220), new Color(195, 152, 68, 240), () =>
            {
                var gs = Scene as GameScene;
                var sk = gs?.Controls.FirstOrDefault(x => x.GetType().Name.Contains("SkillSelection", StringComparison.OrdinalIgnoreCase));
                if (sk != null) sk.Visible = !sk.Visible;
            }));
            _combatModeButtons.Add(MakeClassicBtn("MobileCbt_S2", "MAP", 1106, 474, 64, 54, new Color(28, 22, 18, 220), new Color(195, 152, 68, 240), () =>
            {
                var mp = (Scene as GameScene)?.MoveCommandWindow;
                if (mp != null) mp.Visible = !mp.Visible;
            }));
            _combatModeButtons.Add(MakeClassicBtn("MobileCbt_S3", "CHAT", 1184, 446, 68, 54, new Color(28, 22, 18, 220), new Color(195, 152, 68, 240), () =>
            {
                var ci = (Scene as GameScene)?.ChatInput;
                if (ci != null) { if (ci.Visible) ci.Hide(); else ci.Show(); }
            }));

            foreach (var b in _combatModeButtons) b.Visible = false;
        }
        public MainControl(CharacterState state)
        {
            // Semi-transparent hotkeys
            foreach (var key in new[] { "ActiveSkill_1", "ActiveSkill_2", "0", "1", "2", "3", "4", "5" })
            {
                AlphaOverrides[key] = 0.7f;
            }

            // HP control
            _hp = new MainHPControl { Name = "HP_1" };
            _hp.Tag = new LayoutInfo
            {
                ScreenX = 292,
                ScreenY = 604,
                Width = 100,
                Height = 100,
                Z = -5
            };
            if (_hp is ExtendedUIControl extHp && _hp.Tag is LayoutInfo lhp)
            {
                extHp.RenderOrder = lhp.Z;
            }

            // MP control
            _mp = new MainMPControl { Name = "MP_1" };
            _mp.Tag = new LayoutInfo
            {
                ScreenX = 860,
                ScreenY = 604,
                Width = 100,
                Height = 100,
                Z = -5
            };
            if (_mp is ExtendedUIControl extMp && _mp.Tag is LayoutInfo lmp)
            {
                extMp.RenderOrder = lmp.Z;
            }

            // Initial values from CharacterState (if available)
            _hp.SetValues((int)state.CurrentHp, (int)state.MaxHp);
            _mp.SetValues((int)state.CurrentMana, (int)state.MaxMp);

            // Update when server sends changes
            state.HealthChanged += (cur, max) => _hp.SetValues((int)cur, (int)max);
            state.ManaChanged += (cur, max) => _mp.SetValues((int)cur, (int)max);

            Controls.Clear();
            Controls.Add(_mp);
            Controls.Add(_hp);

            ControlFactories["InventoryButton"] = CreateHudButton;
            ControlFactories["SettingsButton"] = CreateHudButton;

            CreateControls();
            AutoViewSize = false;
            ViewSize = new Point(1280, 720);
            UpdateLayout();
            AddClassicMobileSideBar();

            if (Controls.FirstOrDefault(c => c.Name == "InventoryButton" || c.Name == "InventoryButton") is TextureControl inventoryButton)
            {
                inventoryButton.Interactive = true;
                inventoryButton.BringToFront();
                inventoryButton.Click += (_, _) =>
                {
                    Scene?.SetMouseInputConsumed();
                    var inventory = (Scene as GameScene)?.InventoryControl;
                    if (inventory == null)
                        return;

                    if (inventory.Visible)
                        inventory.Hide();
                    else
                        inventory.Show();

                    SoundController.Instance?.PlayBuffer("Sound/iButtonClick.wav");
                };
            }

            if (Controls.FirstOrDefault(c => c.Name == "SettingsButton") is TextureControl settingsButton)
            {
                settingsButton.Interactive = true;
                settingsButton.BringToFront();
                settingsButton.Click += (_, _) =>
                {
                    Scene?.SetMouseInputConsumed();
                    var pauseMenu = (Scene as GameScene)?.PauseMenu;
                    if (pauseMenu == null)
                        return;

                    bool show = !pauseMenu.Visible;
                    pauseMenu.Visible = show;
                    if (show)
                    {
                        pauseMenu.BringToFront();
                        if (Scene != null)
                            Scene.FocusControl = pauseMenu;
                    }
                    else if (Scene?.FocusControl == pauseMenu)
                    {
                        Scene.FocusControl = null;
                    }

                    SoundController.Instance?.PlayBuffer("Sound/iButtonClick.wav");
                };
            }
        }

        public override void Update(GameTime gameTime)
        {
            _hoveredHudElements = 0;
            base.Update(gameTime);

            if (_hoveredHudElements > 0)
            {
                IsMouseOver = true;
            }
            else if (IsMouseOver)
            {
                IsMouseOver = false;
            }
        }

        private static int GetRenderOrder(GameControl control) => (control as ExtendedUIControl)?.RenderOrder ?? 0;

        private void EnsureDrawEntries(IReadOnlyList<GameControl> snapshot)
        {
            int hash = 17;
            for (int i = 0; i < snapshot.Count; i++)
            {
                var c = snapshot[i];
                if (c == null) continue;
                hash = unchecked(hash * 31 + GetRenderOrder(c));
            }

            if (ReferenceEquals(snapshot, _lastControlsSnapshot) && hash == _lastControlsRenderOrderHash)
                return;

            _drawEntries.Clear();
            if (_drawEntries.Capacity < snapshot.Count)
                _drawEntries.Capacity = snapshot.Count;

            for (int i = 0; i < snapshot.Count; i++)
            {
                var c = snapshot[i];
                if (c == null) continue;
                _drawEntries.Add(new DrawEntry(c, GetRenderOrder(c), i));
            }

            _drawEntries.Sort(DrawEntryComparer.Instance);
            _lastControlsSnapshot = snapshot;
            _lastControlsRenderOrderHash = hash;
        }

        public override void Draw(GameTime gameTime)
        {
            if (Status != GameControlStatus.Ready || !Visible)
                return;

            var sb = GraphicsManager.Instance.Sprite;

            var snapshot = Controls.GetSnapshot();
            EnsureDrawEntries(snapshot);

            SpriteBatchScope? textureScope = null;
            try
            {
                for (int i = 0; i < _drawEntries.Count; i++)
                {
                    var entry = _drawEntries[i];
                    var c = entry.Control;

                    if (entry.IsTexture)
                    {
                        textureScope ??= new SpriteBatchScope(
                            sb,
                            SpriteSortMode.Deferred,
                            BlendState.NonPremultiplied,
                            SamplerState.PointClamp,
                            transform: UiScaler.SpriteTransform);
                        c.Draw(gameTime);
                    }
                    else
                    {
                        textureScope?.Dispose();
                        textureScope = null;
                        c.Draw(gameTime);
                    }
                }
            }
            finally
            {
                textureScope?.Dispose();
            }

            using (new SpriteBatchScope(
                   sb,
                   SpriteSortMode.Deferred,
                   BlendState.AlphaBlend,
                   transform: UiScaler.SpriteTransform))
            {
                _hp.DrawLabel(gameTime);
                _mp.DrawLabel(gameTime);
            }
        }

        private readonly struct DrawEntry
        {
            public GameControl Control { get; }
            public int RenderOrder { get; }
            public int Index { get; }
            public bool IsTexture { get; }

            public DrawEntry(GameControl control, int renderOrder, int index)
            {
                Control = control;
                RenderOrder = renderOrder;
                Index = index;
                IsTexture = control is TextureControl;
            }
        }

        private sealed class DrawEntryComparer : IComparer<DrawEntry>
        {
            public static readonly DrawEntryComparer Instance = new();

            public int Compare(DrawEntry x, DrawEntry y)
            {
                int cmp = x.RenderOrder.CompareTo(y.RenderOrder);
                if (cmp != 0) return cmp;
                return x.Index.CompareTo(y.Index);
            }
        }

        private UIControl CreateHudButton(LayoutInfo info)
        {
            var button = new HudTextureButton
            {
                Name = info.Name,
                AutoViewSize = false,
                TexturePath = DefaultTexturePath,
                BlendState = BlendState.NonPremultiplied
            };

            var texRect = TextureRectDatas.FirstOrDefault(t => t.Name == info.Name);
            button.TextureRectangle = texRect != null
                ? new Rectangle(texRect.X, texRect.Y, texRect.Width, texRect.Height)
                : new Rectangle(0, 0, info.Width, info.Height);

            return button;
        }

        private sealed class HudTextureButton : TextureControl
        {
            public HudTextureButton()
            {
                Interactive = true;
            }

            public override void Update(GameTime gameTime)
            {
                base.Update(gameTime);

                if (!Visible || !Interactive || Scene == null)
                    return;

                if (Parent is MainControl main && main.Scene is BaseScene scene)
                {
                    if (IsMouseOver)
                    {
                        main._hoveredHudElements++;

                        if (scene.MouseHoverControl == null || scene.MouseHoverControl == scene.World)
                        {
                            scene.MouseHoverControl = main;
                        }

                        if (scene.MouseControl == null || scene.MouseControl == scene.World)
                        {
                            scene.MouseControl = main;
                        }
                    }
                }

                var mouse = CurrentMouseState;
                var prevMouse = PreviousMouseState;

                if (IsMouseOver && mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released)
                {
                    Scene.SetMouseInputConsumed();
                }
            }
        }
    }
}
