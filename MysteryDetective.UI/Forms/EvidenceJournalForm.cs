using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MysteryDetective.Core.Models;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.UI
{
    // Detective's notebook with three tabs:
    //   Evidence          - collected clues ranked by the MAX HEAP
    //   Suspects & Alibis - schedules checked by the INTERVAL CHECKER
    //   Case Analytics    - live view of every data structure
    // The search box uses the TRIE.
    public class EvidenceJournalForm : ThemedDialog
    {
        private enum JournalTab { Evidence, Suspects, Analytics }

        private GameSession session;
        private JournalTab tab;

        private GoldButton evidenceTab;
        private GoldButton suspectsTab;
        private GoldButton analyticsTab;

        private TextBox searchBox;
        private Label searchHint;
        private ListBox searchResults;

        private NotebookControl notebook;
        private ListBox list;

        private List<ClueData> rankedClues = new List<ClueData>();
        private List<ClueData> pendingClues = new List<ClueData>();

        private static readonly Color InkSoft = Color.FromArgb(92, 78, 62);
        private static readonly Color InkRed = Color.FromArgb(140, 30, 40);

        public EvidenceJournalForm(GameSession session)
        {
            this.session = session;

            DialogTitle = "Evidence Journal";
            ClientSize = new Size(1040, 670);

            evidenceTab = AddTab("EVIDENCE", 24, 128, JournalTab.Evidence);
            suspectsTab = AddTab("SUSPECTS & ALIBIS", 160, 178, JournalTab.Suspects);
            analyticsTab = AddTab("CASE ANALYTICS", 346, 160, JournalTab.Analytics);

            // ---------- search (Trie) ----------
            PictureBox searchIcon = new PictureBox();
            searchIcon.Image = Assets.Icon("search");
            searchIcon.SizeMode = PictureBoxSizeMode.Zoom;
            searchIcon.BackColor = Color.Transparent;
            searchIcon.Bounds = new Rectangle(678, 66, 22, 22);
            Controls.Add(searchIcon);

            searchBox = new TextBox();
            searchBox.BorderStyle = BorderStyle.FixedSingle;
            searchBox.BackColor = Theme.SurfaceLight;
            searchBox.ForeColor = Theme.Text;
            searchBox.Font = Theme.Body(10f);
            searchBox.Bounds = new Rectangle(706, 64, 310, 26);
            searchBox.TextChanged += SearchBox_TextChanged;
            searchBox.KeyDown += SearchBox_KeyDown;
            Controls.Add(searchBox);

            searchHint = new ThemeLabel("Search suspects, rooms, evidence…", Theme.Body(9f), Theme.TextMuted);
            searchHint.BackColor = Theme.SurfaceLight;
            searchHint.Bounds = new Rectangle(710, 68, 250, 18);
            searchHint.Click += delegate { searchBox.Focus(); };
            Controls.Add(searchHint);

            searchResults = new ListBox();
            searchResults.BorderStyle = BorderStyle.FixedSingle;
            searchResults.BackColor = Theme.SurfaceLight;
            searchResults.ForeColor = Theme.Text;
            searchResults.Font = Theme.Body(9.5f);
            searchResults.ItemHeight = 24;
            searchResults.DrawMode = DrawMode.OwnerDrawFixed;
            searchResults.DrawItem += SearchResults_DrawItem;
            searchResults.Bounds = new Rectangle(706, 90, 310, 100);
            searchResults.Visible = false;
            searchResults.Click += SearchResults_Click;
            Controls.Add(searchResults);

            // ---------- notebook ----------
            notebook = new NotebookControl();
            notebook.Bounds = new Rectangle(24, 104, 992, 542);
            notebook.PaintRight = PaintRightPage;
            notebook.PaintLeftHeader = PaintLeftHeader;
            Controls.Add(notebook);

            list = new ListBox();
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Theme.Paper;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = 54;
            list.Bounds = new Rectangle(34, 84, 428, 430);
            list.DrawItem += List_DrawItem;
            list.SelectedIndexChanged += delegate
            {
                AudioManager.PlaySfx("page");
                notebook.Invalidate();
            };
            notebook.Controls.Add(list);

            searchResults.BringToFront();
            SelectTab(JournalTab.Evidence);
        }

        private GoldButton AddTab(string text, int x, int width, JournalTab target)
        {
            GoldButton button = new GoldButton(text, GoldButtonKind.Secondary);
            button.Font = Theme.Heading(9f);
            button.Bounds = new Rectangle(x, 60, width, 34);
            button.Click += delegate { SelectTab(target); };
            Controls.Add(button);
            return button;
        }

        private void SelectTab(JournalTab target)
        {
            tab = target;

            evidenceTab.Selected = tab == JournalTab.Evidence;
            suspectsTab.Selected = tab == JournalTab.Suspects;
            analyticsTab.Selected = tab == JournalTab.Analytics;
            evidenceTab.Invalidate();
            suspectsTab.Invalidate();
            analyticsTab.Invalidate();

            list.Items.Clear();

            if (tab == JournalTab.Evidence)
            {
                // MAX HEAP ranking comes from the Engine
                rankedClues = session.Clues.GetCollectedCluesByImportance();
                pendingClues = session.Clues.GetPendingClues();

                foreach (ClueData clue in rankedClues)
                    list.Items.Add(clue);

                foreach (ClueData clue in pendingClues)
                    list.Items.Add(clue);

                list.Visible = true;
            }
            else if (tab == JournalTab.Suspects)
            {
                foreach (SuspectData suspect in session.CurrentCase.Suspects)
                    list.Items.Add(suspect);

                list.Visible = true;
            }
            else
            {
                list.Visible = false;
            }

            if (list.Items.Count > 0)
                list.SelectedIndex = 0;

            notebook.Invalidate();
        }

        // ================= SEARCH (TRIE) =================

        private void SearchBox_TextChanged(object sender, EventArgs e)
        {
            searchHint.Visible = searchBox.Text.Length == 0;
            searchResults.Items.Clear();

            foreach (SearchResult result in session.Search.Search(searchBox.Text))
                searchResults.Items.Add(result);

            if (searchBox.Text.Trim().Length > 0 && searchResults.Items.Count == 0)
                searchResults.Items.Add("No match found");

            searchResults.Height = Math.Min(6, Math.Max(1, searchResults.Items.Count)) * 24 + 4;
            searchResults.Visible = searchResults.Items.Count > 0;
        }

        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && searchResults.Visible)
            {
                searchResults.Focus();
                if (searchResults.Items.Count > 0)
                    searchResults.SelectedIndex = 0;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && searchResults.Items.Count > 0)
            {
                searchResults.SelectedIndex = 0;
                OpenSearchResult();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void SearchResults_Click(object sender, EventArgs e)
        {
            OpenSearchResult();
        }

        private void OpenSearchResult()
        {
            SearchResult result = searchResults.SelectedItem as SearchResult;

            if (result == null)
                return;

            searchResults.Visible = false;
            searchBox.Text = "";

            if (result.Kind == "clue")
            {
                SelectTab(JournalTab.Evidence);
                SelectListItem(result.Id);
            }
            else if (result.Kind == "suspect")
            {
                SelectTab(JournalTab.Suspects);
                SelectListItem(result.Id);
            }
            else
            {
                ShowRoomInfo(result.Id);
            }
        }

        private void SelectListItem(string id)
        {
            for (int i = 0; i < list.Items.Count; i++)
            {
                ClueData clue = list.Items[i] as ClueData;
                SuspectData suspect = list.Items[i] as SuspectData;

                if ((clue != null && clue.Id == id) || (suspect != null && suspect.Id == id))
                {
                    list.SelectedIndex = i;
                    return;
                }
            }
        }

        private void ShowRoomInfo(string roomId)
        {
            RoomData room = session.GetRoom(roomId);
            string status;

            if (roomId == session.Player.CurrentRoomId)
                status = "You are standing in this room.";
            else if (session.IsVisited(roomId))
                status = "You have already explored this room.";
            else
                status = "You have not explored this room yet.";

            if (session.IsVisited(roomId))
            {
                int left = session.Clues.GetCluesInRoom(roomId).Count;
                status += left == 0 ? " Nothing of interest remains here." : " Evidence is still waiting here.";
            }

            int doors = session.Routes.CountDoorsBetween(session.Player.CurrentRoomId, roomId);

            ConfirmDialog.Info(this, room.Name,
                room.Description + "\n\n" + status + "\n" + doors + " door(s) away from your current position.");
        }

        private void SearchResults_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            bool selected = (e.State & DrawItemState.Selected) != 0;

            using (SolidBrush back = new SolidBrush(selected ? Theme.SurfaceHover : Theme.SurfaceLight))
                e.Graphics.FillRectangle(back, e.Bounds);

            SearchResult result = searchResults.Items[e.Index] as SearchResult;

            if (result == null)
            {
                Theme.DrawText(e.Graphics, searchResults.Items[e.Index].ToString(), Theme.Body(9f),
                    new Point(e.Bounds.X + 8, e.Bounds.Y + 4), Theme.TextMuted);
                return;
            }

            string kind = result.Kind == "clue" ? "EVIDENCE" : result.Kind.ToUpper();

            Theme.DrawText(e.Graphics, kind, Theme.BodyBold(7.5f),
                new Point(e.Bounds.X + 8, e.Bounds.Y + 6), Theme.Gold);
            Theme.DrawText(e.Graphics, result.Title, Theme.Body(9.5f),
                new Point(e.Bounds.X + 84, e.Bounds.Y + 3), Theme.Text);
        }

        // ================= LEFT PAGE =================

        private void PaintLeftHeader(Graphics g, Rectangle page)
        {
            string title, sub;

            if (tab == JournalTab.Evidence)
            {
                title = "Evidence";
                sub = "Ranked by importance (Max-Heap)  •  " + rankedClues.Count + " of " +
                      (rankedClues.Count + pendingClues.Count) + " found";
            }
            else if (tab == JournalTab.Suspects)
            {
                title = "Suspects";
                TimeWindow crime = session.Timeline.CrimeWindow;
                sub = crime == null ? "" : "Crime scene: " + session.GetRoomName(crime.RoomId) +
                                           "  •  " + crime.StartTime + " – " + crime.EndTime;
            }
            else
            {
                title = "Investigation Progress";
                sub = "Your case so far";
            }

            Theme.DrawText(g, title, Theme.Title(18f), new Point(page.X + 32, page.Y + 22),
                Theme.Ink, TextFormatFlags.NoPadding);
            Theme.DrawText(g, sub, Theme.Body(8.5f), new Point(page.X + 34, page.Y + 54),
                InkSoft, TextFormatFlags.NoPadding);

            if (tab == JournalTab.Analytics)
                PaintProgressPage(g, page);
        }

        private void List_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            bool selected = (e.State & DrawItemState.Selected) != 0;
            Rectangle r = e.Bounds;

            using (SolidBrush back = new SolidBrush(selected ? Theme.PaperDark : Theme.Paper))
                g.FillRectangle(back, r);

            using (Pen line = new Pen(Color.FromArgb(70, 120, 110, 160)))
                g.DrawLine(line, r.X, r.Bottom - 1, r.Right, r.Bottom - 1);

            if (selected)
            {
                using (SolidBrush mark = new SolidBrush(InkRed))
                    g.FillRectangle(mark, r.X, r.Y + 6, 3, r.Height - 12);
            }

            ClueData clue = list.Items[e.Index] as ClueData;
            SuspectData suspect = list.Items[e.Index] as SuspectData;

            if (clue != null)
            {
                bool found = session.Clues.IsCollected(clue.Id);

                if (found)
                {
                    Image icon = Assets.Clue(clue.Id);
                    if (icon != null)
                        g.DrawImage(icon, new Rectangle(r.X + 10, r.Y + 7, 40, 40));

                    Theme.DrawText(g, clue.Name, Theme.Heading(11f),
                        new Point(r.X + 60, r.Y + 8), Theme.Ink, TextFormatFlags.NoPadding);

                    // importance bar
                    Rectangle bar = new Rectangle(r.X + 61, r.Y + 34, 150, 6);
                    using (SolidBrush empty = new SolidBrush(Color.FromArgb(60, 90, 70, 50)))
                    using (SolidBrush full = new SolidBrush(InkRed))
                    {
                        g.FillRectangle(empty, bar);
                        g.FillRectangle(full, bar.X, bar.Y, bar.Width * clue.Importance / 100, bar.Height);
                    }

                    Theme.DrawText(g, "#" + (e.Index + 1) + "  •  importance " + clue.Importance,
                        Theme.Body(8f), new Point(r.X + 222, r.Y + 30), InkSoft, TextFormatFlags.NoPadding);
                }
                else
                {
                    using (Pen dashed = new Pen(InkSoft))
                    {
                        dashed.DashPattern = new float[] { 3, 3 };
                        g.DrawEllipse(dashed, r.X + 12, r.Y + 9, 36, 36);
                    }

                    Theme.DrawText(g, "?", Theme.Heading(14f), new Rectangle(r.X + 12, r.Y + 9, 36, 36),
                        InkSoft, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                    Theme.DrawText(g, "Undiscovered evidence", Theme.SerifItalic(11f),
                        new Point(r.X + 60, r.Y + 10), InkSoft, TextFormatFlags.NoPadding);

                    Theme.DrawText(g, PendingHint(clue), Theme.Body(8f),
                        new Point(r.X + 61, r.Y + 31), InkSoft, TextFormatFlags.NoPadding);
                }
            }
            else if (suspect != null)
            {
                Image portrait = Assets.Suspect(suspect.Id);

                if (portrait != null)
                {
                    using (GraphicsPath clip = new GraphicsPath())
                    {
                        clip.AddEllipse(r.X + 10, r.Y + 5, 44, 44);
                        g.SetClip(clip);
                        g.DrawImage(portrait, new Rectangle(r.X + 2, r.Y - 2, 60, 76),
                            new Rectangle(60, 70, 180, 228), GraphicsUnit.Pixel);
                        g.ResetClip();
                    }
                }

                Theme.DrawText(g, suspect.Name, Theme.Heading(11f),
                    new Point(r.X + 64, r.Y + 8), Theme.Ink, TextFormatFlags.NoPadding);

                bool done = session.Investigation.Suspects.IsInterrogated(suspect.Id);

                Theme.DrawText(g, (suspect.Role ?? "") + "  •  " + (done ? "questioned" : "not questioned"),
                    Theme.Body(8.5f), new Point(r.X + 65, r.Y + 30), done ? InkSoft : InkRed,
                    TextFormatFlags.NoPadding);
            }
        }

        private string PendingHint(ClueData clue)
        {
            if (session.IsVisited(clue.FoundAt))
                return "Seen in the " + session.GetRoomName(clue.FoundAt) + " but not collected";

            return "Somewhere in an unexplored room";
        }

        // ================= RIGHT PAGE =================

        private void PaintRightPage(Graphics g, Rectangle page)
        {
            if (tab == JournalTab.Evidence)
                PaintClueDetails(g, page);
            else if (tab == JournalTab.Suspects)
                PaintSuspectDetails(g, page);
            else
                PaintAnalytics(g, page);
        }

        private int DrawWrapped(Graphics g, string text, Font font, Color color, int x, int y, int width)
        {
            Size size = TextRenderer.MeasureText(g, text, font, new Size(width, 2000), TextFormatFlags.WordBreak);
            Theme.DrawText(g, text, font, new Rectangle(x, y, width, size.Height), color,
                TextFormatFlags.WordBreak);
            return y + size.Height;
        }

        private void PaintClueDetails(Graphics g, Rectangle page)
        {
            ClueData clue = list.SelectedItem as ClueData;
            int x = page.X + 34;
            int w = page.Width - 64;

            if (clue == null)
            {
                DrawWrapped(g, "No evidence collected yet. Explore the mansion and examine what you find.",
                    Theme.Notebook(11f), InkSoft, x, page.Y + 40, w);
                return;
            }

            if (!session.Clues.IsCollected(clue.Id))
            {
                int py = DrawWrapped(g, "Undiscovered evidence", Theme.Title(17f), Theme.Ink, x, page.Y + 30, w);
                DrawWrapped(g, PendingHint(clue) + ".\n\nKeep exploring. " +
                    (session.Rooms.Count - session.GetVisitedCount()) + " room(s) are still unexplored.",
                    Theme.Notebook(11f), InkSoft, x, py + 14, w);
                return;
            }

            Image icon = Assets.Clue(clue.Id);

            if (icon != null)
                g.DrawImage(icon, new Rectangle(page.Right - 140, page.Y + 22, 104, 104));

            int y = DrawWrapped(g, clue.Name, Theme.Title(19f), Theme.Ink, x, page.Y + 30, w - 120);

            Theme.DrawText(g, "Found in the " + session.GetRoomName(clue.FoundAt), Theme.BodyBold(8.5f),
                new Point(x, y + 4), InkRed, TextFormatFlags.NoPadding);

            y = DrawWrapped(g, clue.Description, Theme.Serif(10.5f), Theme.Ink, x, y + 34, w - 120);
            y = Math.Max(y, page.Y + 140) + 14;

            Theme.DrawText(g, "MY ANALYSIS", Theme.BodyBold(8.5f), new Point(x, y), InkRed,
                TextFormatFlags.NoPadding);

            y = DrawWrapped(g, clue.Detail ?? "", Theme.Notebook(11f), Theme.Ink, x, y + 22, w);

            Theme.DrawText(g, "Importance: " + clue.Importance + " / 100", Theme.Body(9f),
                new Point(x, Math.Min(page.Bottom - 40, y + 18)), InkSoft, TextFormatFlags.NoPadding);
        }

        private void PaintSuspectDetails(Graphics g, Rectangle page)
        {
            SuspectData suspect = list.SelectedItem as SuspectData;

            if (suspect == null)
                return;

            int x = page.X + 34;
            int w = page.Width - 64;

            int y = DrawWrapped(g, suspect.Name, Theme.Title(19f), Theme.Ink, x, page.Y + 26, w);

            Theme.DrawText(g, (suspect.Role ?? "").ToUpper(), Theme.BodyBold(8.5f),
                new Point(x, y + 2), InkRed, TextFormatFlags.NoPadding);

            y = DrawWrapped(g, suspect.Description, Theme.SerifItalic(10f), InkSoft, x, y + 24, w) + 14;

            Theme.DrawText(g, "ALIBI BOARD (INTERVAL CHECKER)", Theme.BodyBold(8.5f), new Point(x, y),
                InkRed, TextFormatFlags.NoPadding);
            y += 22;

            if (!session.Investigation.Suspects.IsInterrogated(suspect.Id))
            {
                DrawWrapped(g, "Not questioned yet. Their account of the evening is unknown.",
                    Theme.Notebook(11f), InkSoft, x, y, w);
                return;
            }

            foreach (TimelineEntry entry in session.Timeline.GetKnownStatements())
            {
                if (entry.SuspectId != suspect.Id)
                    continue;

                Theme.DrawText(g, entry.StartTime + " – " + entry.EndTime + "   " +
                    session.GetRoomName(entry.RoomId), Theme.Heading(10.5f), new Point(x, y),
                    Theme.Ink, TextFormatFlags.NoPadding);
                y += 20;

                string note;
                Color noteColor = InkSoft;

                if (entry.DuringCrime)
                {
                    note = entry.MinutesDuringCrime + " min inside the crime window  •  " +
                           entry.DoorsFromCrimeScene + " door(s) from the crime scene  •  ";

                    if (entry.Witnesses.Count > 0)
                    {
                        note += "confirmed by " + string.Join(", ", entry.Witnesses.ToArray());
                    }
                    else
                    {
                        note += "NO WITNESS";
                        noteColor = InkRed;
                    }
                }
                else
                {
                    note = "Outside the crime window";
                }

                y = DrawWrapped(g, note, Theme.Body(8.5f), noteColor, x + 2, y, w) + 10;
            }

            Theme.DrawText(g, "STATEMENT", Theme.BodyBold(8.5f), new Point(x, y + 4), InkRed,
                TextFormatFlags.NoPadding);
            y += 26;

            foreach (string line in session.GetTranscript(suspect.Id))
            {
                if (y > page.Bottom - 40)
                {
                    Theme.DrawText(g, "…", Theme.Notebook(11f), new Point(x, y), InkSoft);
                    break;
                }

                y = DrawWrapped(g, line, Theme.Notebook(9.5f),
                    line.StartsWith("[You show") ? InkRed : Theme.Ink, x, y, w) + 6;
            }
        }

        private void PaintProgressPage(Graphics g, Rectangle page)
        {
            CaseSummary s = session.GetCaseSummary();
            int x = page.X + 34;
            int y = page.Y + 92;

            y = ProgressRow(g, "Evidence collected", s.CluesCollected, s.TotalClues, x, y);
            y = ProgressRow(g, "Suspects questioned", s.SuspectsInterrogated, s.TotalSuspects, x, y);
            y = ProgressRow(g, "Rooms explored", s.RoomsVisited, s.TotalRooms, x, y);

            y += 10;
            Theme.DrawText(g, "Moves made:  " + s.MoveCount, Theme.Serif(11f), new Point(x, y), Theme.Ink);
            Theme.DrawText(g, "Walking time:  " + s.TotalTravelTime + " min", Theme.Serif(11f),
                new Point(x, y + 26), Theme.Ink);
            Theme.DrawText(g, "Time in the mansion:  " + Theme.FormatTime(s.PlaySeconds), Theme.Serif(11f),
                new Point(x, y + 52), Theme.Ink);

            y += 100;

            string reason;
            bool ready = session.CanAccuse(out reason);

            Theme.DrawText(g, "READY TO ACCUSE?", Theme.BodyBold(8.5f), new Point(x, y), InkRed,
                TextFormatFlags.NoPadding);

            DrawWrapped(g, ready ? "Yes. You have enough to make your accusation. Choose carefully."
                                 : reason,
                Theme.Notebook(11f), ready ? Theme.Ink : InkSoft, x, y + 22, page.Width - 64);
        }

        private int ProgressRow(Graphics g, string label, int value, int total, int x, int y)
        {
            Theme.DrawText(g, label, Theme.Serif(11f), new Point(x, y), Theme.Ink, TextFormatFlags.NoPadding);
            Theme.DrawText(g, value + " / " + total, Theme.Heading(11f), new Point(x + 330, y),
                Theme.Ink, TextFormatFlags.NoPadding);

            Rectangle bar = new Rectangle(x, y + 24, 390, 7);

            using (SolidBrush empty = new SolidBrush(Color.FromArgb(60, 90, 70, 50)))
            using (SolidBrush full = new SolidBrush(InkRed))
            {
                g.FillRectangle(empty, bar);

                if (total > 0)
                    g.FillRectangle(full, bar.X, bar.Y, bar.Width * value / total, bar.Height);
            }

            return y + 50;
        }

        // Live view of every data structure, for the presentation
        private void PaintAnalytics(Graphics g, Rectangle page)
        {
            int x = page.X + 34;
            int w = page.Width - 64;
            string here = session.Player.CurrentRoomId;

            Theme.DrawText(g, "Behind the Scenes", Theme.Title(18f), new Point(x, page.Y + 22),
                Theme.Ink, TextFormatFlags.NoPadding);
            Theme.DrawText(g, "How each data structure is helping right now", Theme.Body(8.5f),
                new Point(x + 2, page.Y + 54), InkSoft, TextFormatFlags.NoPadding);

            int doorCount = 0;
            foreach (string room in session.MansionGraph.GetVertices())
                doorCount += session.MansionGraph.GetNeighbours(room).Count;
            doorCount /= 2;

            List<string> dfs = session.Routes.GetExplorationOrder(here);
            List<string> dfsNames = new List<string>();
            foreach (string id in dfs)
                dfsNames.Add(session.GetRoomName(id).Split(' ')[0]);

            Dictionary<string, int> times = session.Routes.GetTravelTimesFrom(here);
            string farthest = here;
            foreach (KeyValuePair<string, int> t in times)
                if (t.Value != int.MaxValue && t.Value > times[farthest])
                    farthest = t.Key;

            List<ClueData> ranked = session.Clues.GetCollectedCluesByImportance();

            int claims = 0, overlapping = 0;
            foreach (TimelineEntry entry in session.Timeline.GetKnownStatements())
            {
                claims++;
                if (entry.DuringCrime)
                    overlapping++;
            }

            string crimeRoom = session.Timeline.CrimeWindow == null ? here : session.Timeline.CrimeWindow.RoomId;

            string[,] rows =
            {
                { "Graph", session.MansionGraph.GetVertexCount() + " rooms connected by " + doorCount + " doors (adjacency list)." },
                { "BFS", session.Routes.GetReachableRooms(here).Count + " rooms reachable. Fewest doors to the " +
                         session.GetRoomName(crimeRoom) + ": " + Math.Max(0, session.Routes.CountDoorsBetween(here, crimeRoom)) + "." },
                { "DFS", "Exploration order: " + string.Join(" → ", dfsNames.ToArray()) },
                { "Dijkstra", "Farthest room by time: " + session.GetRoomName(farthest) + " (" + times[farthest] + " min)." },
                { "Stack", session.UndoDepth + " move(s) can be undone" +
                           (session.PeekUndoRoom() == null ? "." : "; top: " + session.GetRoomName(session.PeekUndoRoom()) + ".") },
                { "Queue", "Notifications and dialogue are shown first-in, first-out." },
                { "Max-Heap", ranked.Count == 0 ? "No evidence to rank yet."
                                                : "Most important evidence: " + ranked[0].Name + "." },
                { "Trie", "Search box finds suspects, rooms and evidence by prefix." },
                { "Interval", overlapping + " of " + claims + " known alibi claims overlap the crime window." }
            };

            int y = page.Y + 84;

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Theme.DrawText(g, rows[i, 0].ToUpper(), Theme.BodyBold(8f), new Point(x, y + 1), InkRed,
                    TextFormatFlags.NoPadding);
                y = DrawWrapped(g, rows[i, 1], Theme.Body(9f), Theme.Ink, x + 78, y, w - 78) + 9;
            }
        }

        // ================= NOTEBOOK CONTROL =================

        private class NotebookControl : Control
        {
            public Action<Graphics, Rectangle> PaintRight;
            public Action<Graphics, Rectangle> PaintLeftHeader;

            public NotebookControl()
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw, true);

                BackColor = Theme.Surface;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.PrepareGraphics(g);

                int pageWidth = (Width - 16) / 2;
                Rectangle left = new Rectangle(0, 0, pageWidth, Height);
                Rectangle right = new Rectangle(Width - pageWidth, 0, pageWidth, Height);

                PaintPage(g, left);
                PaintPage(g, right);

                // binding in the middle
                using (LinearGradientBrush binding = new LinearGradientBrush(
                    new Rectangle(pageWidth - 20, 0, 56, Height), Color.FromArgb(0, 0, 0, 0),
                    Color.FromArgb(120, 0, 0, 0), LinearGradientMode.Horizontal))
                {
                    ColorBlend blend = new ColorBlend();
                    blend.Colors = new Color[]
                    {
                        Color.FromArgb(0, 0, 0, 0), Color.FromArgb(130, 0, 0, 0), Color.FromArgb(0, 0, 0, 0)
                    };
                    blend.Positions = new float[] { 0f, 0.5f, 1f };
                    binding.InterpolationColors = blend;
                    g.FillRectangle(binding, pageWidth - 20, 0, 56, Height);
                }

                using (SolidBrush ring = new SolidBrush(Theme.GoldDim))
                using (Pen ringPen = new Pen(Theme.Gold, 1.5f))
                {
                    for (int y = 30; y < Height - 20; y += 44)
                    {
                        g.FillEllipse(ring, Width / 2 - 9, y, 18, 10);
                        g.DrawEllipse(ringPen, Width / 2 - 9, y, 18, 10);
                    }
                }

                if (PaintLeftHeader != null)
                    PaintLeftHeader(g, left);

                if (PaintRight != null)
                    PaintRight(g, right);
            }

            private void PaintPage(Graphics g, Rectangle page)
            {
                Image paper = Assets.Paper();

                if (paper != null)
                {
                    Assets.DrawCover(g, paper, page, 0);
                }
                else
                {
                    using (SolidBrush brush = new SolidBrush(Theme.Paper))
                        g.FillRectangle(brush, page);
                }

                using (Pen ruled = new Pen(Color.FromArgb(40, 70, 90, 160)))
                {
                    for (int y = page.Y + 84; y < page.Bottom - 10; y += 27)
                        g.DrawLine(ruled, page.X + 10, y, page.Right - 10, y);
                }

                using (Pen margin = new Pen(Color.FromArgb(90, 170, 50, 60)))
                {
                    g.DrawLine(margin, page.X + 24, page.Y + 8, page.X + 24, page.Bottom - 8);
                }
            }
        }
    }
}
