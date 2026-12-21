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
    public class RoomClickedEventArgs : EventArgs
    {
        public string RoomId { get; private set; }

        public RoomClickedEventArgs(string roomId)
        {
            RoomId = roomId;
        }
    }

    // Draws the mansion GRAPH: rooms are vertices, doors are edges
    // labelled with their travel time. The map only DISPLAYS the
    // game state; clicking a room asks the GameSession to move.
    public class MansionMapControl : Control
    {
        // Floor-plan position of each room (0..1 of the map area).
        // Rooms not listed here are placed in a circle automatically.
        private static readonly Dictionary<string, PointF> RoomLayout =
            new Dictionary<string, PointF>
            {
                { "R01", new PointF(0.50f, 0.90f) },
                { "R02", new PointF(0.16f, 0.66f) },
                { "R03", new PointF(0.84f, 0.66f) },
                { "R04", new PointF(0.10f, 0.30f) },
                { "R05", new PointF(0.50f, 0.46f) },
                { "R06", new PointF(0.42f, 0.08f) },
                { "R07", new PointF(0.84f, 0.08f) },
                { "R08", new PointF(0.90f, 0.38f) }
            };

        // Smaller boxes and fonts when the map is shown in a narrow panel
        private bool Compact
        {
            get { return Width < 500; }
        }

        private float NodeWidth
        {
            get { return Compact ? 86 : 124; }
        }

        private float NodeHeight
        {
            get { return Compact ? 34 : 46; }
        }

        // Floor-plan position of a room (used by the room scene to decide
        // whether a door is on the left or the right). Null if unknown.
        public static PointF? GetLayoutPoint(string roomId)
        {
            PointF p;

            if (RoomLayout.TryGetValue(roomId, out p))
                return p;

            return null;
        }

        private GameSession session;
        private Dictionary<string, RectangleF> nodes = new Dictionary<string, RectangleF>();
        private string hoverRoom;
        private List<string> route;
        private Timer animation;
        private float pulse;
        private float dashOffset;

        public event EventHandler<RoomClickedEventArgs> RoomClicked;

        public MansionMapControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);

            BackColor = Theme.Surface;

            animation = new Timer();
            animation.Interval = 50;
            animation.Tick += delegate
            {
                if (!AppState.AnimationsOn)
                    return;

                pulse += 0.12f;
                dashOffset -= 0.8f;
                Invalidate();
            };
            animation.Start();
        }

        public void SetSession(GameSession gameSession)
        {
            session = gameSession;
            route = null;
            Invalidate();
        }

        // Route drawn on top of the map (null clears it)
        public void ShowRoute(List<string> rooms)
        {
            route = rooms;
            Invalidate();
        }

        public List<string> CurrentRoute
        {
            get { return route; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                animation.Dispose();

            base.Dispose(disposing);
        }

        // ---------------- layout ----------------

        private void ComputeLayout()
        {
            nodes.Clear();

            if (session == null)
                return;

            List<RoomData> rooms = session.Rooms;
            float padX = NodeWidth / 2 + 10;
            float padTop = NodeHeight / 2 + 12;
            float padBottom = NodeHeight / 2 + (Compact ? 22 : 30);   // space for the legend

            for (int i = 0; i < rooms.Count; i++)
            {
                PointF p;

                if (!RoomLayout.TryGetValue(rooms[i].Id, out p))
                {
                    double angle = 2 * Math.PI * i / rooms.Count;
                    p = new PointF(
                        0.5f + 0.38f * (float)Math.Cos(angle),
                        0.5f + 0.38f * (float)Math.Sin(angle));
                }

                float cx = padX + p.X * (Width - 2 * padX);
                float cy = padTop + p.Y * (Height - padTop - padBottom);

                nodes[rooms[i].Id] = new RectangleF(
                    cx - NodeWidth / 2, cy - NodeHeight / 2, NodeWidth, NodeHeight);
            }
        }

        private static PointF Center(RectangleF r)
        {
            return new PointF(r.X + r.Width / 2, r.Y + r.Height / 2);
        }

        // ---------------- mouse ----------------

        private string RoomAt(Point p)
        {
            foreach (KeyValuePair<string, RectangleF> node in nodes)
            {
                if (node.Value.Contains(p))
                    return node.Key;
            }

            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            string room = RoomAt(e.Location);

            if (room != hoverRoom)
            {
                hoverRoom = room;
                Cursor = room != null ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverRoom = null;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            string room = RoomAt(e.Location);

            if (room != null && RoomClicked != null)
                RoomClicked(this, new RoomClickedEventArgs(room));
        }

        // ---------------- painting ----------------

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            DrawBlueprintBackground(g);

            if (session == null)
                return;

            ComputeLayout();

            string current = session.Player.CurrentRoomId;
            HashSet<string> open = new HashSet<string>(session.GetConnectedRoomIds());

            DrawDoors(g, current, false);
            DrawRoute(g);
            DrawDoors(g, current, true);

            foreach (RoomData room in session.Rooms)
            {
                DrawRoom(g, room, current, open);
            }

            DrawLegend(g);
            DrawTooltip(g, current);
        }

        private void DrawBlueprintBackground(Graphics g)
        {
            using (LinearGradientBrush back = new LinearGradientBrush(
                ClientRectangle, Color.FromArgb(14, 26, 38), Color.FromArgb(9, 14, 22),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(back, ClientRectangle);
            }

            using (Pen grid = new Pen(Color.FromArgb(16, Theme.Teal)))
            {
                for (int x = 0; x < Width; x += 24)
                    g.DrawLine(grid, x, 0, x, Height);

                for (int y = 0; y < Height; y += 24)
                    g.DrawLine(grid, 0, y, Width, y);
            }

            // compass rose
            float cx = Width - (Compact ? 20 : 30), cy = Compact ? 24 : Height - 34;

            using (Pen pen = new Pen(Color.FromArgb(90, Theme.Gold)))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(110, Theme.Gold)))
            {
                g.DrawEllipse(pen, cx - 14, cy - 14, 28, 28);
                g.FillPolygon(brush, new PointF[]
                {
                    new PointF(cx, cy - 18), new PointF(cx + 4, cy), new PointF(cx, cy + 4), new PointF(cx - 4, cy)
                });
                Theme.DrawText(g, "N", Theme.Heading(7), new Point((int)cx - 4, (int)cy - 31),
                    Color.FromArgb(140, Theme.Gold), TextFormatFlags.NoPadding);
            }
        }

        private void DrawDoors(Graphics g, string current, bool badgesOnly)
        {
            HashSet<string> drawn = new HashSet<string>();

            foreach (RoomData room in session.Rooms)
            {
                foreach (Graph.Edge edge in session.MansionGraph.GetNeighbours(room.Id))
                {
                    string key = string.CompareOrdinal(room.Id, edge.Destination) < 0
                        ? room.Id + "|" + edge.Destination
                        : edge.Destination + "|" + room.Id;

                    if (!drawn.Add(key) ||
                        !nodes.ContainsKey(room.Id) ||
                        !nodes.ContainsKey(edge.Destination))
                    {
                        continue;
                    }

                    PointF a = Center(nodes[room.Id]);
                    PointF b = Center(nodes[edge.Destination]);

                    bool fromHere = room.Id == current || edge.Destination == current;

                    if (!badgesOnly)
                    {
                        using (Pen pen = new Pen(
                            fromHere ? Theme.Gold : Color.FromArgb(90, Theme.GoldDim),
                            fromHere ? 2.4f : 1.4f))
                        {
                            if (!fromHere)
                                pen.DashPattern = new float[] { 4, 3 };

                            g.DrawLine(pen, a, b);
                        }

                        continue;
                    }

                    // travel time badge in the middle of the door
                    PointF mid = new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                    RectangleF badge = Compact
                        ? new RectangleF(mid.X - 12, mid.Y - 7, 24, 14)
                        : new RectangleF(mid.X - 15, mid.Y - 9, 30, 18);

                    using (GraphicsPath path = Theme.RoundedRect(badge, 9))
                    using (SolidBrush fill = new SolidBrush(fromHere ? Theme.BurgundyDark : Color.FromArgb(16, 22, 32)))
                    using (Pen border = new Pen(fromHere ? Theme.Gold : Color.FromArgb(110, Theme.GoldDim)))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(border, path);
                    }

                    Theme.DrawText(g, edge.TravelTime + "m", Theme.BodyBold(Compact ? 6.3f : 7.5f),
                        Rectangle.Round(badge), fromHere ? Theme.GoldBright : Theme.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }

        private void DrawRoute(Graphics g)
        {
            if (route == null || route.Count < 2)
                return;

            using (Pen glow = new Pen(Color.FromArgb(60, Theme.Teal), 9f))
            using (Pen pen = new Pen(Theme.Teal, 3f))
            {
                glow.StartCap = glow.EndCap = LineCap.Round;
                pen.DashPattern = new float[] { 3, 2 };
                pen.DashOffset = dashOffset;

                for (int i = 0; i + 1 < route.Count; i++)
                {
                    if (!nodes.ContainsKey(route[i]) || !nodes.ContainsKey(route[i + 1]))
                        continue;

                    PointF a = Center(nodes[route[i]]);
                    PointF b = Center(nodes[route[i + 1]]);

                    g.DrawLine(glow, a, b);
                    g.DrawLine(pen, a, b);
                }
            }
        }

        private void DrawRoom(Graphics g, RoomData room, string current, HashSet<string> open)
        {
            RectangleF r;

            if (!nodes.TryGetValue(room.Id, out r))
                return;

            bool isCurrent = room.Id == current;
            bool isOpen = open.Contains(room.Id);
            bool isVisited = session.IsVisited(room.Id);
            bool isHover = room.Id == hoverRoom;
            bool onRoute = route != null && route.Contains(room.Id);

            // pulsing glow around the player's room
            if (isCurrent)
            {
                float p = AppState.AnimationsOn ? (float)(0.5 + 0.5 * Math.Sin(pulse)) : 0.6f;
                RectangleF glowRect = RectangleF.Inflate(r, 7 + 3 * p, 7 + 3 * p);

                using (GraphicsPath path = Theme.RoundedRect(glowRect, 12))
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Color.FromArgb((int)(120 + 60 * p), Theme.Gold);
                    brush.SurroundColors = new Color[] { Color.FromArgb(0, Theme.Gold) };
                    g.FillPath(brush, path);
                }
            }

            Color top, bottom, border, text;

            if (isCurrent)
            {
                top = Theme.BurgundyLight; bottom = Theme.BurgundyDark;
                border = Theme.GoldBright; text = Color.White;
            }
            else if (isOpen)
            {
                top = isHover ? Theme.SurfaceHover : Theme.SurfaceLight;
                bottom = Theme.Surface;
                border = isHover ? Theme.GoldBright : Theme.Gold;
                text = Theme.Text;
            }
            else if (isVisited)
            {
                top = Color.FromArgb(30, 38, 52); bottom = Color.FromArgb(20, 26, 36);
                border = Color.FromArgb(isHover ? 200 : 130, Theme.GoldDim);
                text = Color.FromArgb(205, 200, 190);
            }
            else
            {
                top = Color.FromArgb(18, 22, 30); bottom = Color.FromArgb(12, 15, 21);
                border = Color.FromArgb(isHover ? 160 : 90, Theme.GoldDim);
                text = Theme.TextMuted;
            }

            using (GraphicsPath path = Theme.RoundedRect(r, 7))
            using (LinearGradientBrush fill = new LinearGradientBrush(r, top, bottom, LinearGradientMode.Vertical))
            using (Pen pen = new Pen(border, isCurrent || isOpen ? 1.8f : 1.1f))
            {
                if (!isVisited && !isCurrent)
                    pen.DashPattern = new float[] { 3, 2 };

                g.FillPath(fill, path);
                g.DrawPath(pen, path);

                if (onRoute && !isCurrent)
                {
                    using (Pen routePen = new Pen(Theme.Teal, 2f))
                    {
                        g.DrawPath(routePen, path);
                    }
                }
            }

            // room name
            Rectangle nameRect = Compact
                ? Rectangle.Round(new RectangleF(r.X + 2, r.Y + 2, r.Width - 4, 17))
                : Rectangle.Round(new RectangleF(r.X + 4, r.Y + 5, r.Width - 8, 20));
            Theme.DrawText(g, room.Name, Theme.Heading(Compact ? 7.5f : 9f), nameRect, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // status line
            string status;
            Color statusColor;

            if (isCurrent)
            {
                status = Compact ? "YOU" : "YOU ARE HERE";
                statusColor = Theme.GoldBright;
            }
            else if (isOpen)
            {
                status = (Compact ? "open \u2022 " : "door open \u2022 ") + session.MansionGraph.GetTravelTime(current, room.Id) + " min";
                statusColor = Theme.Gold;
            }
            else if (isVisited)
            {
                status = "✓ visited";
                statusColor = Theme.TextMuted;
            }
            else
            {
                status = Compact ? "?" : "unexplored";
                statusColor = Color.FromArgb(120, Theme.TextMuted);
            }

            Rectangle statusRect = Compact
                ? Rectangle.Round(new RectangleF(r.X + 2, r.Y + 18, r.Width - 4, 14))
                : Rectangle.Round(new RectangleF(r.X + 4, r.Y + 24, r.Width - 8, 16));
            Theme.DrawText(g, status, Theme.Body(Compact ? 6.3f : 7f), statusRect, statusColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // amber dot: you have seen evidence here that is still not collected
            if (isVisited && session.Clues.GetCluesInRoom(room.Id).Count > 0)
            {
                using (SolidBrush dot = new SolidBrush(Theme.Warning))
                using (Pen ring = new Pen(Theme.Background, 2f))
                {
                    g.FillEllipse(dot, r.Right - 11, r.Y - 4, 12, 12);
                    g.DrawEllipse(ring, r.Right - 11, r.Y - 4, 12, 12);
                }
            }

            // small portrait of each suspect waiting in this room
            float px = r.X - 6;

            foreach (SuspectData suspect in session.GetSuspectsInRoom(room.Id))
            {
                DrawSuspectMarker(g, suspect, px, r.Y - 8);
                px += 16;
            }
        }

        private void DrawSuspectMarker(Graphics g, SuspectData suspect, float x, float y)
        {
            RectangleF circle = new RectangleF(x, y, 18, 18);
            Image portrait = Assets.Suspect(suspect.Id);

            if (portrait != null)
            {
                using (GraphicsPath clip = new GraphicsPath())
                {
                    clip.AddEllipse(circle);
                    g.SetClip(clip);
                    g.DrawImage(portrait, new RectangleF(x - 5, y - 3, 28, 36),
                        new RectangleF(70, 80, 160, 205), GraphicsUnit.Pixel);
                    g.ResetClip();
                }
            }

            bool done = session.Investigation.Suspects.IsInterrogated(suspect.Id);

            using (Pen ring = new Pen(done ? Theme.Success : Theme.GoldBright, 1.5f))
            {
                g.DrawEllipse(ring, circle);
            }
        }

        private void DrawLegend(Graphics g)
        {
            int y = Height - (Compact ? 17 : 20);
            int x = Compact ? 6 : 12;

            x = LegendItem(g, x, y, Theme.BurgundyLight, Theme.GoldBright, Compact ? "You" : "You are here", false);
            x = LegendItem(g, x, y, Theme.SurfaceLight, Theme.Gold, Compact ? "Door" : "Open door", false);
            x = LegendItem(g, x, y, Color.FromArgb(30, 38, 52), Theme.GoldDim, "Visited", false);
            x = LegendItem(g, x, y, Color.FromArgb(14, 18, 26), Theme.GoldDim, Compact ? "New" : "Unexplored", true);

            using (SolidBrush dot = new SolidBrush(Theme.Warning))
            {
                g.FillEllipse(dot, x, y + 2, 9, 9);
            }

            Theme.DrawText(g, Compact ? "Clue left" : "Evidence left", LegendFont, new Point(x + 13, y),
                Theme.TextMuted, TextFormatFlags.NoPadding);
        }

        private int LegendItem(Graphics g, int x, int y, Color fill, Color border, string text, bool dashed)
        {
            RectangleF box = new RectangleF(x, y + 1, 16, 11);

            using (GraphicsPath path = Theme.RoundedRect(box, 3))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border))
            {
                if (dashed)
                    pen.DashPattern = new float[] { 2, 2 };

                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            Theme.DrawText(g, text, LegendFont, new Point(x + 21, y),
                Theme.TextMuted, TextFormatFlags.NoPadding);

            return x + (Compact ? 22 : 28) + TextRenderer.MeasureText(text, LegendFont).Width + (Compact ? 2 : 6);
        }

        private Font LegendFont
        {
            get { return Theme.Body(Compact ? 6.5f : 7.5f); }
        }

        private void DrawTooltip(Graphics g, string current)
        {
            if (hoverRoom == null || hoverRoom == current || !nodes.ContainsKey(hoverRoom))
                return;

            int time = session.MansionGraph.GetTravelTime(current, hoverRoom);

            string tip = time > 0
                ? "Click to walk here (" + time + " min)"
                : "No direct door – use the route planner";

            Size size = TextRenderer.MeasureText(tip, Theme.Body(8f));
            RectangleF r = nodes[hoverRoom];

            float x = Math.Max(4, Math.Min(Width - size.Width - 20, r.X + r.Width / 2 - size.Width / 2 - 8));
            float y = r.Bottom + 6;

            if (y + 26 > Height - 24)
                y = r.Y - 32;

            RectangleF box = new RectangleF(x, y, size.Width + 16, 24);

            using (GraphicsPath path = Theme.RoundedRect(box, 5))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(240, 8, 10, 16)))
            using (Pen pen = new Pen(time > 0 ? Theme.Gold : Theme.Warning))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            Theme.DrawText(g, tip, Theme.Body(8f), Rectangle.Round(box),
                time > 0 ? Theme.Text : Theme.Warning,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
