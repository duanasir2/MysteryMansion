using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.UI
{
    public class SceneEventArgs : EventArgs
    {
        public HotspotData Hotspot { get; set; }
        public SuspectData Suspect { get; set; }
        public string RoomId { get; set; }
    }

    // The explorable room: the detective walks where you click, searches
    // objects, talks to the suspect waiting here and leaves through doors.
    //
    // This control only shows things and reports what the player clicked.
    // The GameForm asks the Engine (GameSession) what happens.
    public class RoomSceneControl : Control
    {
        // Sprite sheet facts: sprites are 160 x 320 with the feet at (80, 312)
        private const float SpriteFeetX = 80f;
        private const float SpriteFeetY = 312f;
        private const float SpriteWidth = 160f;
        private const float SpriteHeight = 320f;

        // 1 sprite pixel = 0.62 picture pixels (a person is about 185 px tall)
        private const float CharacterScale = 0.62f;
        private const float WalkSpeed = 6f;

        private GameSession session;
        private string roomId;
        private int floorY = 330;
        private List<HotspotData> hotspots = new List<HotspotData>();
        private float referenceWidth = 640;
        private float referenceHeight = 360;
        private Bitmap background;

        // detective
        private float detectiveX = 120;
        private float targetX = 120;
        private bool facingRight = true;
        private bool walking;
        private int walkFrame;
        private int walkTicks;
        private Action onArrive;
        private int searchTicks;
        private Action onSearchDone;

        // mouse
        private object hoverTarget;
        private List<ExitSign> exits = new List<ExitSign>();

        // speech bubble
        private Bubble bubble;
        private MyQueue conversation;
        private SuspectData conversationPartner;
        private Action conversationDone;

        // choice prompt
        private string choicePrompt;
        private string[] choiceOptions;
        private Action<int> choiceCallback;
        private List<RectangleF> choiceRects = new List<RectangleF>();
        private int choiceHover = -1;

        // fade between rooms
        private float fade;
        private int fadeDirection;
        private Action fadeMidpoint;

        private float sparkle;
        private Timer timer;

        public event EventHandler<SceneEventArgs> HotspotReached;
        public event EventHandler<SceneEventArgs> SuspectReached;
        public event EventHandler<SceneEventArgs> ExitReached;

        private class ExitSign
        {
            public string RoomId;
            public string Text;
            public bool LeftSide;
            public RectangleF Bounds;
        }

        private class Bubble
        {
            public bool Detective;
            public SuspectData Speaker;
            public string Text;
            public int Typed;
            public Action Closed;
        }

        public RoomSceneControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable, true);

            BackColor = Color.Black;

            timer = new Timer();
            timer.Interval = 30;
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        // ================= PUBLIC API =================

        // True while walking to a target, talking, choosing or fading
        public bool IsBusy
        {
            get
            {
                return bubble != null || choiceOptions != null || fadeDirection != 0 ||
                       onArrive != null || searchTicks > 0;
            }
        }

        // Shows a room. enterFromLeft: true = walk in from the left edge,
        // false = from the right edge, null = stand near the left side.
        public void LoadRoom(GameSession gameSession, bool? enterFromLeft)
        {
            session = gameSession;
            roomId = session.Player.CurrentRoomId;

            RoomScene scene = session.GetRoomScene(roomId);

            if (session.Scenes != null)
            {
                referenceWidth = session.Scenes.ReferenceWidth;
                referenceHeight = session.Scenes.ReferenceHeight;
            }

            hotspots = new List<HotspotData>();

            if (scene != null)
            {
                floorY = scene.FloorY;
                hotspots.AddRange(scene.Hotspots);
            }
            else
            {
                // No scene data: show each clue as a simple searchable spot
                floorY = 330;
                int x = 200;

                foreach (ClueData clue in session.Clues.GetCluesInRoom(roomId))
                {
                    hotspots.Add(new HotspotData
                    {
                        Id = "clue:" + clue.Id, Name = clue.Name, X = x, Y = 170, Width = 90, Height = 70,
                        StandX = x + 45, Text = clue.Description, ClueId = clue.Id
                    });
                    x += 140;
                }
            }

            if (enterFromLeft == null)
            {
                detectiveX = 110;
                facingRight = true;
                targetX = detectiveX;
            }
            else
            {
                // start just outside the picture and walk in
                detectiveX = enterFromLeft.Value ? -20 : referenceWidth + 20;
                facingRight = enterFromLeft.Value;
                targetX = enterFromLeft.Value ? 90 : referenceWidth - 90;
                walking = true;
                onArrive = null;
            }

            bubble = null;
            choiceOptions = null;
            hoverTarget = null;

            BuildBackground();
            BuildExits();
            Invalidate();
        }

        // Rebuilds door signs and status after something changed
        public void RefreshState()
        {
            BuildExits();
            Invalidate();
        }

        // Fades to black, runs the action (e.g. change room), fades back in
        public void FadeThrough(Action midpoint)
        {
            if (!AppState.AnimationsOn)
            {
                midpoint();
                return;
            }

            fadeMidpoint = midpoint;
            fadeDirection = 1;
        }

        public void Say(bool detective, SuspectData speaker, string text, Action closed)
        {
            bubble = new Bubble
            {
                Detective = detective,
                Speaker = speaker,
                Text = text ?? "",
                Typed = AppState.AnimationsOn ? 0 : int.MaxValue,
                Closed = closed
            };

            Invalidate();
        }

        // QUEUE: plays a conversation one bubble at a time.
        // Each entry is "D|text" (detective) or "S|text" (suspect).
        public void PlayConversation(MyQueue queue, SuspectData suspect, Action done)
        {
            conversation = queue;
            conversationPartner = suspect;
            conversationDone = done;
            NextConversationLine();
        }

        public void AskChoice(string prompt, string[] options, Action<int> callback)
        {
            choicePrompt = prompt;
            choiceOptions = options;
            choiceCallback = callback;
            choiceHover = -1;
            Invalidate();
        }

        // ================= INTERNALS =================

        private float SceneScale
        {
            get { return Width / referenceWidth; }
        }

        private void NextConversationLine()
        {
            if (conversation == null || conversation.IsEmpty())
            {
                conversation = null;
                Action done = conversationDone;
                conversationDone = null;

                if (done != null)
                    done();

                return;
            }

            string entry = conversation.Dequeue();
            bool detective = entry.StartsWith("D|");
            string text = entry.Length > 2 && entry[1] == '|' ? entry.Substring(2) : entry;

            Say(detective, conversationPartner, text, NextConversationLine);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);

            if (session != null)
            {
                BuildBackground();
                BuildExits();
            }
        }

        private void BuildBackground()
        {
            if (background != null)
                background.Dispose();

            background = null;

            if (Width <= 0 || Height <= 0)
                return;

            background = new Bitmap(Width, Height);

            using (Graphics g = Graphics.FromImage(background))
            {
                Theme.PrepareGraphics(g);
                Image picture = Assets.Room(roomId);

                if (picture != null)
                {
                    // picture is drawn from the top-left at the scene scale
                    g.DrawImage(picture, new RectangleF(0, 0, referenceWidth * SceneScale, referenceHeight * SceneScale));
                }
                else
                {
                    Assets.DrawPlaceholder(g, new Rectangle(0, 0, Width, Height), session.GetRoomName(roomId));
                }
            }
        }

        private void BuildExits()
        {
            exits.Clear();

            if (session == null)
                return;

            PointF? here = MansionMapControl.GetLayoutPoint(roomId);
            int leftCount = 0, rightCount = 0;

            foreach (string target in session.GetConnectedRoomIds())
            {
                PointF? there = MansionMapControl.GetLayoutPoint(target);
                bool left = here != null && there != null
                    ? there.Value.X < here.Value.X || (Math.Abs(there.Value.X - here.Value.X) < 0.02f && there.Value.Y < here.Value.Y)
                    : exits.Count % 2 == 0;

                int minutes = session.MansionGraph.GetTravelTime(roomId, target);
                string name = session.GetRoomName(target);

                ExitSign sign = new ExitSign();
                sign.RoomId = target;
                sign.LeftSide = left;
                sign.Text = left ? "◂  " + name + "  • " + minutes + "m"
                                 : name + "  • " + minutes + "m  ▸";

                Size size = TextRenderer.MeasureText(sign.Text, Theme.BodyBold(8.5f));
                float w = size.Width + 18, h = 26;
                int index = left ? leftCount++ : rightCount++;
                float y = Height - 12 - h - index * (h + 6);
                float x = left ? 10 : Width - 10 - w;

                sign.Bounds = new RectangleF(x, y, w, h);
                exits.Add(sign);
            }
        }

        private RectangleF HotspotRect(HotspotData spot)
        {
            float s = SceneScale;
            return new RectangleF(spot.X * s, spot.Y * s, spot.Width * s, spot.Height * s);
        }

        private RectangleF CharacterRect(float xRef)
        {
            float s = SceneScale;
            float height = 300 * CharacterScale;
            return new RectangleF((xRef - 24) * s, (floorY - height) * s, 48 * s, height * s);
        }

        private List<SuspectData> SuspectsHere()
        {
            return session == null ? new List<SuspectData>() : session.GetSuspectsInRoom(roomId);
        }

        private float SuspectX(SuspectData suspect)
        {
            SuspectPlacement placement = session.GetSuspectPlacement(suspect.Id);
            return placement == null ? referenceWidth * 0.75f : placement.X;
        }

        private object HitTest(Point p)
        {
            foreach (ExitSign exit in exits)
            {
                if (exit.Bounds.Contains(p))
                    return exit;
            }

            foreach (SuspectData suspect in SuspectsHere())
            {
                if (CharacterRect(SuspectX(suspect)).Contains(p))
                    return suspect;
            }

            for (int i = hotspots.Count - 1; i >= 0; i--)
            {
                if (HotspotRect(hotspots[i]).Contains(p))
                    return hotspots[i];
            }

            return null;
        }

        // ================= MOUSE =================

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (choiceOptions != null)
            {
                int hover = -1;

                for (int i = 0; i < choiceRects.Count; i++)
                {
                    if (choiceRects[i].Contains(e.Location))
                        hover = i;
                }

                if (hover != choiceHover)
                {
                    choiceHover = hover;
                    Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }

                return;
            }

            if (bubble != null)
            {
                Cursor = Cursors.Hand;
                return;
            }

            object target = HitTest(e.Location);

            if (target != hoverTarget)
            {
                hoverTarget = target;
                Cursor = target != null ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverTarget = null;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Focus();

            if (session == null || fadeDirection != 0)
                return;

            if (choiceOptions != null)
            {
                for (int i = 0; i < choiceRects.Count; i++)
                {
                    if (choiceRects[i].Contains(e.Location))
                    {
                        Action<int> callback = choiceCallback;
                        choiceOptions = null;
                        choiceCallback = null;
                        AudioManager.PlaySfx("click");
                        Invalidate();

                        if (callback != null)
                            callback(i);

                        return;
                    }
                }

                return;
            }

            if (bubble != null)
            {
                AdvanceBubble();
                return;
            }

            if (searchTicks > 0)
                return;

            object target = HitTest(e.Location);
            float clickX = e.X / SceneScale;

            if (target is ExitSign)
            {
                ExitSign exit = (ExitSign)target;
                WalkTo(exit.LeftSide ? 18 : referenceWidth - 18, delegate
                {
                    if (ExitReached != null)
                        ExitReached(this, new SceneEventArgs { RoomId = exit.RoomId });
                });
            }
            else if (target is SuspectData)
            {
                SuspectData suspect = (SuspectData)target;
                float sx = SuspectX(suspect);
                float stand = detectiveX < sx ? sx - 64 : sx + 64;

                WalkTo(stand, delegate
                {
                    facingRight = sx > detectiveX;

                    if (SuspectReached != null)
                        SuspectReached(this, new SceneEventArgs { Suspect = suspect });
                });
            }
            else if (target is HotspotData)
            {
                HotspotData spot = (HotspotData)target;

                WalkTo(spot.StandX, delegate
                {
                    facingRight = spot.X + spot.Width / 2f >= detectiveX;
                    searchTicks = AppState.AnimationsOn ? 20 : 1;
                    AudioManager.PlaySfx("page");

                    onSearchDone = delegate
                    {
                        if (HotspotReached != null)
                            HotspotReached(this, new SceneEventArgs { Hotspot = spot });
                    };
                });
            }
            else
            {
                WalkTo(clickX, null);
            }
        }

        private void AdvanceBubble()
        {
            if (bubble.Typed < bubble.Text.Length)
            {
                bubble.Typed = bubble.Text.Length;
                Invalidate();
                return;
            }

            Action closed = bubble.Closed;
            bubble = null;
            Invalidate();

            if (closed != null)
                closed();
        }

        private void WalkTo(float x, Action arrive)
        {
            x = Math.Max(18, Math.Min(referenceWidth - 18, x));
            targetX = x;
            onArrive = arrive;

            if (Math.Abs(x - detectiveX) < 2)
            {
                walking = false;
                ArriveNow();
            }
            else
            {
                walking = true;
                facingRight = x > detectiveX;
            }
        }

        private void ArriveNow()
        {
            Action arrive = onArrive;
            onArrive = null;

            if (arrive != null)
                arrive();
        }

        // Space / Enter also advance a conversation
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && bubble != null)
            {
                AdvanceBubble();
                e.Handled = true;
            }
        }

        // ================= ANIMATION =================

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!Visible)
                return;

            bool changed = false;

            if (walking)
            {
                float step = AppState.AnimationsOn ? WalkSpeed : 1000;
                float diff = targetX - detectiveX;

                if (Math.Abs(diff) <= step)
                {
                    detectiveX = targetX;
                    walking = false;
                    walkFrame = 0;
                    ArriveNow();
                }
                else
                {
                    detectiveX += Math.Sign(diff) * step;
                    facingRight = diff > 0;

                    if (++walkTicks % 2 == 0)
                        walkFrame = (walkFrame + 1) % 8;

                    if (walkTicks % 8 == 0)
                        AudioManager.PlaySfx("step");
                }

                changed = true;
            }

            if (searchTicks > 0)
            {
                searchTicks--;

                if (searchTicks == 0 && onSearchDone != null)
                {
                    Action done = onSearchDone;
                    onSearchDone = null;
                    done();
                }

                changed = true;
            }

            if (bubble != null && bubble.Typed < bubble.Text.Length)
            {
                bubble.Typed += 2;
                changed = true;
            }

            if (fadeDirection != 0)
            {
                fade += fadeDirection * 0.14f;

                if (fadeDirection > 0 && fade >= 1f)
                {
                    fade = 1f;
                    fadeDirection = -1;

                    Action mid = fadeMidpoint;
                    fadeMidpoint = null;

                    if (mid != null)
                        mid();
                }
                else if (fadeDirection < 0 && fade <= 0f)
                {
                    fade = 0f;
                    fadeDirection = 0;
                }

                changed = true;
            }

            if (AppState.AnimationsOn)
            {
                sparkle += 0.08f;
                changed = true;
            }

            if (changed)
                Invalidate();
        }

        // ================= PAINTING =================

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            if (background != null)
                g.DrawImageUnscaled(background, 0, 0);

            if (session == null)
                return;

            DrawHotspotHints(g);
            DrawHover(g);

            foreach (SuspectData suspect in SuspectsHere())
            {
                DrawCharacter(g, Assets.Character(suspect.Id + "_body"), SuspectX(suspect), FaceLeft(suspect));
            }

            DrawCharacter(g, DetectiveSprite(), detectiveX, !facingRight);

            DrawSuspectTag(g);
            DrawExits(g);
            DrawCaption(g);

            if (bubble != null)
                DrawBubble(g);

            if (choiceOptions != null)
                DrawChoice(g);

            if (fade > 0)
            {
                using (SolidBrush black = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, fade)), 0, 0, 0)))
                {
                    g.FillRectangle(black, ClientRectangle);
                }
            }

            using (Pen border = new Pen(Color.FromArgb(150, Theme.GoldDim)))
            {
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }
        }

        // Suspects turn to face the detective
        private bool FaceLeft(SuspectData suspect)
        {
            return detectiveX < SuspectX(suspect);
        }

        private Image DetectiveSprite()
        {
            if (searchTicks > 0)
                return Assets.Character("detective_search");

            if (walking)
                return Assets.Character("detective_walk_" + walkFrame);

            return Assets.Character("detective_idle");
        }

        private void DrawCharacter(Graphics g, Image sprite, float xRef, bool faceLeft)
        {
            float s = SceneScale;
            float cs = s * CharacterScale;
            float feetX = xRef * s;
            float feetY = floorY * s;

            // soft shadow
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
            {
                g.FillEllipse(shadow, feetX - 34 * cs, feetY - 6 * cs, 68 * cs, 12 * cs);
            }

            if (sprite == null)
            {
                using (SolidBrush body = new SolidBrush(Theme.SurfaceLight))
                {
                    g.FillEllipse(body, feetX - 20 * cs, feetY - 300 * cs, 40 * cs, 300 * cs);
                }

                return;
            }

            GraphicsState state = g.Save();
            g.TranslateTransform(feetX, feetY);

            if (faceLeft)
                g.ScaleTransform(-1, 1);

            g.DrawImage(sprite, new RectangleF(
                -SpriteFeetX * cs, -SpriteFeetY * cs, SpriteWidth * cs, SpriteHeight * cs));

            g.Restore(state);
        }

        // Tiny twinkles on objects that have not been searched yet
        private void DrawHotspotHints(Graphics g)
        {
            if (!AppState.AnimationsOn || bubble != null || choiceOptions != null)
                return;

            for (int i = 0; i < hotspots.Count; i++)
            {
                if (session.IsSearched(hotspots[i].Id))
                    continue;

                float a = (float)Math.Max(0, Math.Sin(sparkle + i * 1.7));
                if (a < 0.05f)
                    continue;

                RectangleF r = HotspotRect(hotspots[i]);
                float cx = r.X + r.Width * 0.5f, cy = r.Y + r.Height * 0.35f;
                float size = 3 + 4 * a;

                using (Pen pen = new Pen(Color.FromArgb((int)(170 * a), Theme.GoldBright), 1.3f))
                {
                    g.DrawLine(pen, cx - size, cy, cx + size, cy);
                    g.DrawLine(pen, cx, cy - size, cx, cy + size);
                }
            }
        }

        private void DrawHover(Graphics g)
        {
            HotspotData spot = hoverTarget as HotspotData;

            if (spot == null || bubble != null || choiceOptions != null)
                return;

            RectangleF r = HotspotRect(spot);
            bool searched = session.IsSearched(spot.Id);

            using (GraphicsPath path = Theme.RoundedRect(r, 6))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(28, Theme.GoldBright)))
            using (Pen pen = new Pen(Theme.GoldBright, 1.5f))
            {
                pen.DashPattern = new float[] { 4, 3 };
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            string label = "⌕  " + spot.Name + (searched ? "   ✓ searched" : "   • click to search");
            DrawChip(g, label, r.X + r.Width / 2, Math.Max(6, r.Y - 28), searched ? Theme.TextMuted : Theme.GoldBright);
        }

        private void DrawSuspectTag(Graphics g)
        {
            SuspectData suspect = hoverTarget as SuspectData;

            if (suspect == null || bubble != null || choiceOptions != null)
                return;

            RectangleF r = CharacterRect(SuspectX(suspect));
            bool done = session.Investigation.Suspects.IsInterrogated(suspect.Id);

            DrawChip(g, suspect.Name + (done ? "   ✓ questioned" : "   • click to talk"),
                r.X + r.Width / 2, Math.Max(6, r.Y - 30), done ? Theme.Success : Theme.GoldBright);
        }

        private void DrawChip(Graphics g, string text, float centerX, float y, Color color)
        {
            Size size = TextRenderer.MeasureText(text, Theme.BodyBold(8.5f));
            float w = size.Width + 18;
            float x = Math.Max(6, Math.Min(Width - w - 6, centerX - w / 2));
            RectangleF chip = new RectangleF(x, y, w, 24);

            using (GraphicsPath path = Theme.RoundedRect(chip, 12))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(225, 8, 11, 18)))
            using (Pen pen = new Pen(Color.FromArgb(200, color)))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            Theme.DrawText(g, text, Theme.BodyBold(8.5f), Rectangle.Round(chip), color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void DrawExits(Graphics g)
        {
            if (choiceOptions != null)
                return;

            foreach (ExitSign exit in exits)
            {
                bool hover = hoverTarget == exit;

                using (GraphicsPath path = Theme.RoundedRect(exit.Bounds, 5))
                using (SolidBrush fill = new SolidBrush(hover ? Color.FromArgb(235, 92, 22, 36) : Color.FromArgb(215, 10, 13, 20)))
                using (Pen pen = new Pen(hover ? Theme.GoldBright : Theme.Gold))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }

                Theme.DrawText(g, exit.Text, Theme.BodyBold(8.5f), Rectangle.Round(exit.Bounds),
                    hover ? Color.White : Theme.GoldBright,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        private void DrawCaption(Graphics g)
        {
            RoomData room = session.GetRoom(roomId);
            string name = room == null ? roomId : room.Name;

            using (LinearGradientBrush shade = new LinearGradientBrush(
                new Rectangle(0, 0, Width, 60), Color.FromArgb(200, 4, 6, 10), Color.FromArgb(0, 4, 6, 10),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(shade, 0, 0, Width, 60);
            }

            Theme.DrawText(g, name, Theme.Title(17f), new Point(14, 9), Theme.GoldBright, TextFormatFlags.NoPadding);

            int total = hotspots.Count;
            int searched = 0;

            foreach (HotspotData spot in hotspots)
            {
                if (session.IsSearched(spot.Id))
                    searched++;
            }

            string sub = "Searched " + searched + " of " + total + " places";
            List<SuspectData> here = SuspectsHere();

            if (here.Count > 0)
                sub += "   •   " + here[0].Name + " is here";

            Theme.DrawText(g, sub, Theme.Body(8.5f), new Point(16, 38), Theme.Text, TextFormatFlags.NoPadding);

            if (bubble == null && choiceOptions == null)
            {
                string hint = "Click to walk  •  click objects to search  •  click people to talk";
                Size size = TextRenderer.MeasureText(hint, Theme.Body(8f));
                Theme.DrawText(g, hint, Theme.Body(8f), new Point(Width - size.Width - 12, 14),
                    Color.FromArgb(190, Theme.TextMuted), TextFormatFlags.NoPadding);
            }
        }

        private void DrawBubble(Graphics g)
        {
            float s = SceneScale;
            float speakerX = bubble.Detective || bubble.Speaker == null
                ? detectiveX
                : SuspectX(bubble.Speaker);

            float headTop = (floorY - 300 * CharacterScale) * s;
            float maxWidth = Math.Min(380, Width - 40);

            string shown = bubble.Text.Substring(0, Math.Min(bubble.Typed, bubble.Text.Length));
            Font font = bubble.Detective ? Theme.Body(10f) : Theme.Serif(10.5f);

            Size textSize = TextRenderer.MeasureText(g, bubble.Text, font,
                new Size((int)maxWidth - 28, 2000), TextFormatFlags.WordBreak);

            float w = Math.Max(160, textSize.Width + 28);
            float h = textSize.Height + 46;

            float x = Math.Max(10, Math.Min(Width - w - 10, speakerX * s - w / 2));
            float y = Math.Max(64, headTop - h - 14);

            RectangleF box = new RectangleF(x, y, w, h);

            Color fill = bubble.Detective ? Color.FromArgb(240, 18, 24, 38) : Color.FromArgb(244, 236, 226, 204);
            Color border = bubble.Detective ? Theme.Gold : Theme.GoldDim;
            Color textColor = bubble.Detective ? Theme.Text : Theme.Ink;
            Color nameColor = bubble.Detective ? Theme.GoldBright : Theme.Burgundy;

            using (GraphicsPath path = Theme.RoundedRect(box, 10))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1.5f))
            {
                // tail pointing at the speaker
                float tailX = Math.Max(x + 20, Math.Min(x + w - 20, speakerX * s));
                PointF[] tail =
                {
                    new PointF(tailX - 9, y + h - 1), new PointF(tailX + 9, y + h - 1),
                    new PointF(tailX, Math.Min(headTop - 2, y + h + 14))
                };

                g.FillPath(brush, path);
                g.FillPolygon(brush, tail);
                g.DrawPath(pen, path);
                g.DrawLine(pen, tail[0], tail[2]);
                g.DrawLine(pen, tail[1], tail[2]);
            }

            string speakerName = bubble.Detective ? "DETECTIVE" :
                (bubble.Speaker == null ? "" : bubble.Speaker.Name.ToUpper());

            Theme.DrawText(g, speakerName, Theme.BodyBold(7.5f), new Point((int)x + 14, (int)y + 9), nameColor,
                TextFormatFlags.NoPadding);

            Theme.DrawText(g, shown, font, new Rectangle((int)x + 14, (int)y + 26, (int)w - 28, textSize.Height + 4),
                textColor, TextFormatFlags.WordBreak);

            if (bubble.Typed >= bubble.Text.Length && (int)(sparkle * 3) % 2 == 0)
            {
                Theme.DrawText(g, "click ▸", Theme.Body(7.5f), new Point((int)(x + w - 52), (int)(y + h - 17)),
                    bubble.Detective ? Theme.TextMuted : Theme.GoldDim, TextFormatFlags.NoPadding);
            }
        }

        private void DrawChoice(Graphics g)
        {
            float w = Math.Min(460, Width - 60);
            Size promptSize = TextRenderer.MeasureText(g, choicePrompt, Theme.Body(10f),
                new Size((int)w - 36, 2000), TextFormatFlags.WordBreak);

            float h = promptSize.Height + 90;
            RectangleF box = new RectangleF((Width - w) / 2, Math.Max(70, Height * 0.2f), w, h);

            using (GraphicsPath path = Theme.RoundedRect(box, 10))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(242, 14, 19, 30)))
            using (Pen pen = new Pen(Theme.Gold, 1.5f))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            Theme.DrawText(g, choicePrompt, Theme.Body(10f),
                new Rectangle((int)box.X + 18, (int)box.Y + 16, (int)w - 36, promptSize.Height + 4),
                Theme.Text, TextFormatFlags.WordBreak);

            choiceRects.Clear();

            float buttonWidth = (w - 36 - (choiceOptions.Length - 1) * 12) / choiceOptions.Length;
            float bx = box.X + 18;
            float by = box.Bottom - 54;

            for (int i = 0; i < choiceOptions.Length; i++)
            {
                RectangleF r = new RectangleF(bx, by, buttonWidth, 38);
                choiceRects.Add(r);

                bool hover = i == choiceHover;
                bool primary = i == 0;

                using (GraphicsPath path = Theme.RoundedRect(r, 5))
                using (SolidBrush brush = new SolidBrush(primary
                    ? (hover ? Theme.BurgundyLight : Theme.Burgundy)
                    : (hover ? Theme.SurfaceHover : Theme.SurfaceLight)))
                using (Pen pen = new Pen(hover ? Theme.GoldBright : Theme.Gold))
                {
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }

                Theme.DrawText(g, choiceOptions[i], Theme.Heading(9.5f), Rectangle.Round(r),
                    hover ? Color.White : Theme.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                bx += buttonWidth + 12;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();

                if (background != null)
                    background.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
