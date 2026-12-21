using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MysteryDetective.Engine.Managers;
using MysteryDetective.Engine.Validation;
using MysteryDetective.Core.Models;

namespace MysteryDetective.UI
{
    public enum GameExitChoice
    {
        ReturnToMenu,
        Restart,
        ExitApplication
    }

    // Main investigation screen.
    //   Left : the explorable room (detective, objects, suspects, doors)
    //   Right: mansion map, suspects, route planner
    // Event handlers only call GameSession methods and then redraw.
    // All rules (moving, searching, talking, accusing) live in the Engine.
    public class GameForm : Form
    {
        private GameSession gameSession;
        private bool isNewGame;

        private RoomSceneControl scene;
        private Label roomDescription;
        private Label lastFinding;
        private GoldButton undoButton;

        private MansionMapControl map;
        private List<SuspectChip> suspectChips = new List<SuspectChip>();
        private ComboBox routeTarget;
        private Label routeLabel;
        private GoldProgressBar progressBar;

        private ToastManager toasts;
        private Timer playTimer;
        private bool paused;
        private bool closingConfirmed;

        public GameExitChoice Choice { get; private set; }

        private class RoomItem
        {
            public string Id;
            public string Name;

            public override string ToString()
            {
                return Name;
            }
        }

        public GameForm(GameSession session) : this(session, true)
        {
        }

        public GameForm(GameSession session, bool isNewGame)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            gameSession = session;
            this.isNewGame = isNewGame;
            Choice = GameExitChoice.ReturnToMenu;

            CreateLayout();

            toasts = new ToastManager(this, gameSession.Notifications);

            playTimer = new Timer();
            playTimer.Interval = 1000;
            playTimer.Tick += delegate
            {
                if (!paused && ContainsFocus)
                {
                    gameSession.AddPlayTime(1);
                    Invalidate(new Rectangle(440, 0, 340, 66));
                }
            };

            scene.LoadRoom(gameSession, null);
            RefreshDashboard();
        }

        // ================= LAYOUT =================

        private void CreateLayout()
        {
            Text = "Mystery Mansion - " + gameSession.CurrentCase.Title;
            ClientSize = new Size(1240, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;
            KeyPreview = true;
            Font = Theme.Body(9f);

            // ---------- header ----------
            progressBar = new GoldProgressBar();
            progressBar.Location = new Point(470, 34);
            progressBar.Size = new Size(270, 9);
            Controls.Add(progressBar);

            AddHeaderButton("JOURNAL", "journal", 868, GoldButtonKind.Secondary, delegate { OpenJournal(); });
            AddHeaderButton("ACCUSE", "accuse", 994, GoldButtonKind.Primary, delegate { OpenAccusation(); });
            AddHeaderButton("PAUSE", "pause", 1120, GoldButtonKind.Secondary, delegate { OpenPauseMenu(); }).Width = 104;

            // ---------- room scene ----------
            CardPanel sceneCard = new CardPanel();
            sceneCard.Bounds = new Rectangle(16, 78, 800, 610);
            Controls.Add(sceneCard);

            scene = new RoomSceneControl();
            scene.Bounds = new Rectangle(12, 12, 776, 436);
            scene.HotspotReached += Scene_HotspotReached;
            scene.SuspectReached += Scene_SuspectReached;
            scene.ExitReached += delegate (object s, SceneEventArgs e) { RequestMove(e.RoomId); };
            sceneCard.Controls.Add(scene);

            roomDescription = new ThemeLabel("", Theme.SerifItalic(10f), Theme.Text);
            roomDescription.Bounds = new Rectangle(14, 458, 580, 40);
            sceneCard.Controls.Add(roomDescription);

            undoButton = new GoldButton("UNDO MOVE", GoldButtonKind.Secondary);
            undoButton.Icon = Assets.Icon("undo");
            undoButton.Bounds = new Rectangle(612, 458, 176, 38);
            undoButton.Click += delegate { RequestUndo(); };
            sceneCard.Controls.Add(undoButton);

            Label notesTitle = new ThemeLabel("LAST FINDING", Theme.BodyBold(8f), Theme.Gold);
            notesTitle.Bounds = new Rectangle(14, 510, 300, 16);
            sceneCard.Controls.Add(notesTitle);

            lastFinding = new ThemeLabel("Nothing yet. Search the room: click anything that looks interesting.",
                Theme.Notebook(9.5f), Theme.TextMuted);
            lastFinding.Bounds = new Rectangle(14, 530, 772, 66);
            sceneCard.Controls.Add(lastFinding);

            // ---------- map ----------
            CardPanel mapCard = new CardPanel();
            mapCard.Title = "Mansion Map";
            mapCard.TitleIcon = Assets.Icon("door");
            mapCard.Bounds = new Rectangle(828, 78, 396, 318);
            Controls.Add(mapCard);

            map = new MansionMapControl();
            map.Bounds = new Rectangle(10, 44, 376, 264);
            map.RoomClicked += delegate (object s, RoomClickedEventArgs e)
            {
                if (e.RoomId != gameSession.Player.CurrentRoomId)
                    RequestMove(e.RoomId);
            };
            mapCard.Controls.Add(map);

            // ---------- suspects ----------
            CardPanel suspectsCard = new CardPanel();
            suspectsCard.Title = "Suspects";
            suspectsCard.TitleIcon = Assets.Icon("suspect");
            suspectsCard.Bounds = new Rectangle(828, 404, 396, 128);
            Controls.Add(suspectsCard);

            int x = 10;

            foreach (SuspectData suspect in gameSession.CurrentCase.Suspects)
            {
                SuspectChip chip = new SuspectChip(suspect);
                chip.Bounds = new Rectangle(x, 42, 88, 80);
                chip.Click += SuspectChip_Click;
                suspectsCard.Controls.Add(chip);
                suspectChips.Add(chip);
                x += 94;
            }

            // ---------- route planner ----------
            CardPanel routeCard = new CardPanel();
            routeCard.Title = "Route Planner";
            routeCard.TitleIcon = Assets.Icon("route");
            routeCard.Bounds = new Rectangle(828, 540, 396, 148);
            Controls.Add(routeCard);

            Label goTo = new ThemeLabel("Go to:", Theme.Body(9f), Theme.Text);
            goTo.Bounds = new Rectangle(12, 49, 50, 18);
            routeCard.Controls.Add(goTo);

            routeTarget = new ComboBox();
            routeTarget.DropDownStyle = ComboBoxStyle.DropDownList;
            routeTarget.FlatStyle = FlatStyle.Flat;
            routeTarget.BackColor = Theme.SurfaceLight;
            routeTarget.ForeColor = Theme.Text;
            routeTarget.Font = Theme.Body(9f);
            routeTarget.Bounds = new Rectangle(64, 45, 320, 24);

            foreach (RoomData room in gameSession.Rooms)
                routeTarget.Items.Add(new RoomItem { Id = room.Id, Name = room.Name });

            routeTarget.SelectedIndex = routeTarget.Items.Count - 1;
            routeCard.Controls.Add(routeTarget);

            AddRouteButton(routeCard, "FASTEST", 10, 112, delegate { PlanRoute(true); });
            AddRouteButton(routeCard, "FEWEST DOORS", 128, 140, delegate { PlanRoute(false); });
            AddRouteButton(routeCard, "EXPLORE", 274, 112, delegate { ShowExplorationOrder(); }).Icon = Assets.Icon("explore");

            routeLabel = new ThemeLabel("Pick a room, then Fastest (Dijkstra) or Fewest doors (BFS).",
                Theme.Body(8f), Theme.TextMuted);
            routeLabel.Bounds = new Rectangle(12, 110, 374, 34);
            routeCard.Controls.Add(routeLabel);
        }

        private GoldButton AddHeaderButton(string text, string icon, int x, GoldButtonKind kind, EventHandler click)
        {
            GoldButton button = new GoldButton(text, kind);
            button.Icon = Assets.Icon(icon);
            button.Bounds = new Rectangle(x, 13, 118, 40);
            button.Click += click;
            Controls.Add(button);
            return button;
        }

        private GoldButton AddRouteButton(Control parent, string text, int x, int width, EventHandler click)
        {
            GoldButton button = new GoldButton(text, GoldButtonKind.Secondary);
            button.Font = Theme.Heading(8.5f);
            button.Bounds = new Rectangle(x, 76, width, 30);
            button.Click += click;
            parent.Controls.Add(button);
            return button;
        }

        // ================= STARTUP =================

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            playTimer.Start();

            if (isNewGame)
            {
                ShowCaseIntroduction();
            }
            else
            {
                toasts.ShowMessage(NotificationType.Success, "Welcome back",
                    "Your investigation continues in the " + gameSession.GetRoomName(gameSession.Player.CurrentRoomId) + ".");
            }

            scene.Focus();
        }

        private void ShowCaseIntroduction()
        {
            CaseData c = gameSession.CurrentCase;
            string crime = "";

            if (c.CrimeWindow != null)
            {
                crime = "\n\nThe diamond vanished from the " + gameSession.GetRoomName(c.CrimeWindow.RoomId) +
                        " between " + c.CrimeWindow.StartTime + " and " + c.CrimeWindow.EndTime + ".";
            }

            ConfirmDialog.Info(this, c.Title,
                c.Description + crime +
                "\n\nWalk through the mansion, search the rooms for evidence and question the four suspects " +
                "where you find them. When you are ready, make your accusation. You only get one chance.");

            scene.Say(true, null,
                "Right. Somewhere in this house is the answer. Let's start by searching this hall.", null);

            toasts.Pump();
        }

        // ================= REFRESH =================

        private void RefreshDashboard()
        {
            RoomData room = gameSession.CurrentRoom;
            roomDescription.Text = room == null ? "" : room.Description;

            foreach (SuspectChip chip in suspectChips)
            {
                chip.Interrogated = gameSession.Investigation.Suspects.IsInterrogated(chip.Suspect.Id);
                string where = gameSession.GetSuspectRoomId(chip.Suspect.Id);
                chip.RoomName = where == null ? "" : gameSession.GetRoomName(where);
                chip.Invalidate();
            }

            progressBar.Value = gameSession.Investigation.GetProgressPercent();

            undoButton.Enabled = gameSession.CanUndo;
            undoButton.Text = "UNDO MOVE";

            map.SetSession(gameSession);

            string here = gameSession.Player.CurrentRoomId;

            if (map.CurrentRoute != null &&
                (map.CurrentRoute.Count == 0 || map.CurrentRoute[0] != here))
            {
                map.ShowRoute(null);
                routeLabel.Text = "Pick a room, then Fastest (Dijkstra) or Fewest doors (BFS).";
            }

            scene.RefreshState();
            Invalidate(new Rectangle(0, 0, ClientSize.Width, 70));
            toasts.Pump();
        }

        // ================= MOVING =================

        // Walks to a connected room with a fade. The Engine decides if the
        // move is allowed; if not, it queues a warning notification.
        private void RequestMove(string targetRoomId)
        {
            // ignore clicks while talking, searching or already moving
            if (scene.IsBusy)
                return;

            string from = gameSession.Player.CurrentRoomId;

            if (!gameSession.MansionGraph.AreConnected(from, targetRoomId))
            {
                gameSession.MovePlayer(targetRoomId);   // queues "No door" warning
                toasts.Pump();
                return;
            }

            bool enterFromLeft = EnterFromLeft(from, targetRoomId);

            scene.FadeThrough(delegate
            {
                if (gameSession.MovePlayer(targetRoomId))
                {
                    scene.LoadRoom(gameSession, enterFromLeft);
                    lastFinding.Text = "You entered the " + gameSession.GetRoomName(targetRoomId) + ".";
                }

                RefreshDashboard();
            });
        }

        private void RequestUndo()
        {
            if (!gameSession.CanUndo || scene.IsBusy)
                return;

            string from = gameSession.Player.CurrentRoomId;
            string to = gameSession.PeekUndoRoom();
            bool enterFromLeft = EnterFromLeft(from, to);

            scene.FadeThrough(delegate
            {
                gameSession.UndoMove();
                scene.LoadRoom(gameSession, enterFromLeft);
                RefreshDashboard();
            });
        }

        // Moving to a room further left on the floor plan means entering
        // the new room from its right side, and the other way round.
        private static bool EnterFromLeft(string from, string to)
        {
            PointF? a = MansionMapControl.GetLayoutPoint(from);
            PointF? b = MansionMapControl.GetLayoutPoint(to);

            if (a == null || b == null)
                return true;

            if (Math.Abs(b.Value.X - a.Value.X) < 0.02f)
                return b.Value.Y > a.Value.Y;

            return b.Value.X > a.Value.X;
        }

        // ================= SEARCHING =================

        private void Scene_HotspotReached(object sender, SceneEventArgs e)
        {
            string text;
            ClueData found = null;

            if (e.Hotspot.Id.StartsWith("clue:"))
            {
                // fallback when there is no scenes.json: simple clue spot
                ClueData clue = gameSession.Clues.GetClueById(e.Hotspot.ClueId);
                found = gameSession.CollectClue(clue.Id) ? clue : null;
                text = found != null ? clue.Description : "Nothing new here.";
            }
            else
            {
                HotspotSearchResult result = gameSession.SearchHotspot(e.Hotspot.Id);

                if (result == null)
                    return;

                text = result.Text;
                found = result.FoundClue;
            }

            lastFinding.Text = e.Hotspot.Name + ": " + text;
            lastFinding.ForeColor = found != null ? Theme.GoldBright : Theme.Text;

            ClueData clueToShow = found;

            scene.Say(true, null, text, delegate
            {
                if (clueToShow != null)
                {
                    using (ClueDialog dialog = new ClueDialog(clueToShow,
                        gameSession.GetRoomName(clueToShow.FoundAt), true))
                    {
                        DialogHost.ShowModal(this, dialog);
                    }
                }

                RefreshDashboard();
            });

            RefreshDashboard();
        }

        // ================= TALKING =================

        private void Scene_SuspectReached(object sender, SceneEventArgs e)
        {
            SuspectData suspect = e.Suspect;

            if (gameSession.Investigation.Suspects.IsInterrogated(suspect.Id))
            {
                scene.Say(false, suspect,
                    "We have already spoken, Detective. Everything I said is in your notebook.", null);
                return;
            }

            int held = gameSession.Clues.GetCollectedCount();

            scene.AskChoice(
                "Question " + suspect.Name + " now?\n\nYou can only question each suspect once, and they react to " +
                "evidence you are carrying. You hold " + held + " of " + gameSession.Investigation.GetTotalClues() +
                " pieces of evidence.",
                new[] { "ASK QUESTIONS", "NOT YET" },
                delegate (int choice)
                {
                    if (choice != 0)
                    {
                        scene.Say(true, null, "I'll come back when I know more.", null);
                        return;
                    }

                    InterrogationResult result = gameSession.TalkTo(suspect.Id);

                    if (result == null)
                    {
                        string reason;
                        gameSession.CanTalkTo(suspect.Id, out reason);
                        scene.Say(true, null, reason ?? "Not now.", null);
                        return;
                    }

                    // QUEUE: the conversation plays one bubble at a time
                    scene.PlayConversation(result.CreateConversationQueue(), suspect, delegate
                    {
                        lastFinding.Text = suspect.Name + "'s statement was recorded. " +
                                           "Check the Alibi Board in your Evidence Journal (J).";
                        lastFinding.ForeColor = Theme.Text;

                        scene.Say(true, null, "Thank you. That will be all for now.", RefreshDashboard);
                    });
                });
        }

        private void SuspectChip_Click(object sender, EventArgs e)
        {
            SuspectChip chip = sender as SuspectChip;

            if (chip == null)
                return;

            if (gameSession.Investigation.Suspects.IsInterrogated(chip.Suspect.Id))
            {
                using (InterrogationForm form = new InterrogationForm(gameSession, chip.Suspect))
                {
                    DialogHost.ShowModal(this, form);
                }

                return;
            }

            string where = gameSession.GetSuspectRoomId(chip.Suspect.Id);

            if (where == null)
            {
                // No scene data: question directly
                using (InterrogationForm form = new InterrogationForm(gameSession, chip.Suspect))
                {
                    DialogHost.ShowModal(this, form);
                }

                RefreshDashboard();
                return;
            }

            if (where == gameSession.Player.CurrentRoomId)
            {
                toasts.ShowMessage(NotificationType.Info, chip.Suspect.Name,
                    "is right here. Click them in the room to talk.");
                return;
            }

            // Show the fastest way to the suspect on the map
            for (int i = 0; i < routeTarget.Items.Count; i++)
            {
                if (((RoomItem)routeTarget.Items[i]).Id == where)
                    routeTarget.SelectedIndex = i;
            }

            PlanRoute(true);

            toasts.ShowMessage(NotificationType.Info, chip.Suspect.Name,
                "is waiting in the " + gameSession.GetRoomName(where) + ". The route is shown on the map.");
        }

        // ================= ROUTES =================

        private void PlanRoute(bool fastest)
        {
            RoomItem target = routeTarget.SelectedItem as RoomItem;

            if (target == null)
                return;

            string from = gameSession.Player.CurrentRoomId;

            if (target.Id == from)
            {
                routeLabel.Text = "You are already in the " + target.Name + ".";
                map.ShowRoute(null);
                return;
            }

            RouteInfo route = fastest
                ? gameSession.Routes.GetFastestRoute(from, target.Id)
                : gameSession.Routes.GetFewestDoorsRoute(from, target.Id);

            if (!route.Found)
            {
                routeLabel.Text = "No route exists to the " + target.Name + ".";
                map.ShowRoute(null);
                return;
            }

            routeLabel.Text = DescribeRoute(route.Rooms) + "\n" +
                              route.TotalTravelTime + " min  •  " + route.DoorCount +
                              (route.DoorCount == 1 ? " door" : " doors") + "  •  " + route.Method;

            if (AppState.Settings.ShowRouteOnMap)
                map.ShowRoute(route.Rooms);
        }

        private void ShowExplorationOrder()
        {
            List<string> order = gameSession.Routes.GetExplorationOrder(gameSession.Player.CurrentRoomId);

            routeLabel.Text = "DFS exploration order:\n" + DescribeRoute(order);
            map.ShowRoute(null);
        }

        private string DescribeRoute(List<string> rooms)
        {
            List<string> names = new List<string>();

            foreach (string id in rooms)
                names.Add(gameSession.GetRoomName(id));

            return string.Join(" → ", names.ToArray());
        }

        // ================= SCREENS =================

        private void OpenJournal()
        {
            AudioManager.PlaySfx("page");

            using (EvidenceJournalForm journal = new EvidenceJournalForm(gameSession))
            {
                DialogHost.ShowModal(this, journal);
            }

            toasts.Pump();
        }

        private void OpenAccusation()
        {
            string reason;

            if (!gameSession.CanAccuse(out reason))
            {
                AudioManager.PlaySfx("error");
                ConfirmDialog.Info(this, "Not enough evidence yet", reason);
                return;
            }

            AccusationResult result = null;

            using (AccusationForm form = new AccusationForm(gameSession))
            {
                if (DialogHost.ShowModal(this, form) == DialogResult.OK)
                    result = form.Result;
            }

            if (result != null)
                ShowResult();
        }

        private void ShowResult()
        {
            playTimer.Stop();

            // The case is closed, so the save file is no longer useful
            AppState.SaveService.DeleteSave();

            using (ResultForm form = new ResultForm(gameSession))
            {
                DialogHost.ShowModal(this, form);

                Choice = form.PlayAgain ? GameExitChoice.Restart : GameExitChoice.ReturnToMenu;
            }

            closingConfirmed = true;
            Close();
        }

        private void OpenPauseMenu()
        {
            paused = true;

            PauseChoice choice;

            using (PauseForm pause = new PauseForm(gameSession))
            {
                DialogHost.ShowModal(this, pause);
                choice = pause.Choice;
            }

            paused = false;

            if (choice == PauseChoice.Save)
            {
                SaveGame();
            }
            else if (choice == PauseChoice.Restart)
            {
                if (ConfirmDialog.YesNo(this, "Restart Case",
                    "Restart the investigation from the beginning? Unsaved progress will be lost.",
                    "RESTART", "CANCEL"))
                {
                    Choice = GameExitChoice.Restart;
                    closingConfirmed = true;
                    Close();
                }
            }
            else if (choice == PauseChoice.MainMenu)
            {
                Choice = GameExitChoice.ReturnToMenu;
                Close();
            }
            else if (choice == PauseChoice.ExitGame)
            {
                Choice = GameExitChoice.ExitApplication;
                Close();
            }

            RefreshDashboard();
        }

        private bool SaveGame()
        {
            try
            {
                AppState.SaveService.Save(gameSession.CreateSaveData());
                toasts.ShowMessage(NotificationType.Success, "Game saved",
                    "Choose Continue on the main menu to resume this case.");
                return true;
            }
            catch (Exception ex)
            {
                ConfirmDialog.Info(this, "Save failed", "The game could not be saved.\n" + ex.Message);
                return false;
            }
        }

        // ================= KEYBOARD =================

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Escape:
                    OpenPauseMenu();
                    return true;
                case Keys.J:
                    OpenJournal();
                    return true;
                case Keys.Control | Keys.S:
                    SaveGame();
                    return true;
                case Keys.Control | Keys.Z:
                case Keys.Back:
                    RequestUndo();
                    return true;
                case Keys.F1:
                    using (HowToPlayForm help = new HowToPlayForm())
                        DialogHost.ShowModal(this, help);
                    return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ================= CLOSING =================

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!closingConfirmed && !gameSession.IsFinished && e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult answer = ConfirmDialog.YesNoCancel(this, "Leave Investigation",
                    "Do you want to save your progress before leaving?",
                    "SAVE & LEAVE", "LEAVE WITHOUT SAVING", "CANCEL");

                if (answer == DialogResult.Cancel)
                {
                    e.Cancel = true;
                    Choice = GameExitChoice.ReturnToMenu;
                    return;
                }

                if (answer == DialogResult.Yes && !SaveGame())
                {
                    e.Cancel = true;
                    return;
                }
            }

            playTimer.Stop();
            toasts.Stop();
            base.OnFormClosing(e);
        }

        // ================= HEADER PAINT =================

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            Rectangle header = new Rectangle(0, 0, ClientSize.Width, 66);

            using (LinearGradientBrush brush = new LinearGradientBrush(
                header, Color.FromArgb(24, 31, 46), Theme.Background, LinearGradientMode.Vertical))
            {
                g.FillRectangle(brush, header);
            }

            using (Pen line = new Pen(Color.FromArgb(110, Theme.Gold)))
            {
                g.DrawLine(line, 0, 66, ClientSize.Width, 66);
            }

            Image emblem = Assets.Icon("emblem");

            if (emblem != null)
                g.DrawImage(emblem, new Rectangle(16, 12, 42, 42));

            Theme.DrawText(g, Theme.Spaced("Mystery Mansion"), Theme.Heading(8.5f),
                new Point(68, 13), Theme.Gold, TextFormatFlags.NoPadding);

            Theme.DrawText(g, gameSession.CurrentCase.Title, Theme.Title(14f),
                new Point(67, 30), Theme.Text, TextFormatFlags.NoPadding);

            Theme.DrawText(g, "INVESTIGATION  " + gameSession.Investigation.GetProgressPercent() + "%",
                Theme.BodyBold(8f), new Point(470, 14), Theme.Gold, TextFormatFlags.NoPadding);

            string stats =
                "Clues " + gameSession.Clues.GetCollectedCount() + "/" + gameSession.Investigation.GetTotalClues() +
                "   •   Suspects " + gameSession.Investigation.Suspects.GetInterrogatedCount() + "/" +
                gameSession.Investigation.GetTotalSuspects() +
                "   •   Walked " + gameSession.TotalTravelTime + " min" +
                "   •   " + Theme.FormatTime(gameSession.PlaySeconds);

            Theme.DrawText(g, stats, Theme.Body(8f), new Point(470, 47), Theme.TextMuted,
                TextFormatFlags.NoPadding);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && playTimer != null)
                playTimer.Dispose();

            base.Dispose(disposing);
        }
    }
}
