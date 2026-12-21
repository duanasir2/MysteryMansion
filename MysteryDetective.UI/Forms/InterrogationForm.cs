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
    // Interrogation room. The conversation is played from a QUEUE:
    // each "Next" takes the next line out, in the order it was spoken.
    public class InterrogationForm : ThemedDialog
    {
        private GameSession session;
        private SuspectData suspect;

        private MyQueue dialogue;
        private int totalLines;
        private int shownLines;

        private string fullLine = "";
        private int typed;
        private Timer typewriter;

        private DialoguePanel speech;
        private GoldButton actionButton;
        private Label counter;

        public InterrogationForm(GameSession session, SuspectData suspect)
        {
            this.session = session;
            this.suspect = suspect;

            DialogTitle = "Interrogation";
            ClientSize = new Size(860, 500);

            PictureBox portrait = new PictureBox();
            portrait.Image = Assets.Suspect(suspect.Id);
            portrait.SizeMode = PictureBoxSizeMode.Zoom;
            portrait.BackColor = Color.Transparent;
            portrait.Bounds = new Rectangle(26, 68, 300, 380);
            Controls.Add(portrait);

            Label name = new ThemeLabel(suspect.Name, Theme.Title(22f), Theme.GoldBright);
            name.Bounds = new Rectangle(350, 66, 480, 40);
            Controls.Add(name);

            Label role = new ThemeLabel((suspect.Role ?? "").ToUpper(), Theme.BodyBold(8.5f), Theme.Gold);
            role.Bounds = new Rectangle(352, 106, 480, 18);
            Controls.Add(role);

            Label description = new ThemeLabel(suspect.Description, Theme.SerifItalic(10f), Theme.TextMuted);
            description.Bounds = new Rectangle(352, 128, 480, 38);
            Controls.Add(description);

            speech = new DialoguePanel();
            speech.Bounds = new Rectangle(350, 172, 484, 236);
            Controls.Add(speech);

            counter = new ThemeLabel("", Theme.Body(8.5f), Theme.TextMuted);
            counter.Bounds = new Rectangle(352, 430, 200, 18);
            Controls.Add(counter);

            actionButton = new GoldButton("", GoldButtonKind.Primary);
            actionButton.Bounds = new Rectangle(ClientSize.Width - 226, 420, 200, 42);
            actionButton.Click += ActionButton_Click;
            Controls.Add(actionButton);

            typewriter = new Timer();
            typewriter.Interval = 18;
            typewriter.Tick += Typewriter_Tick;

            if (session.Investigation.Suspects.IsInterrogated(suspect.Id))
                ShowTranscript();
            else
                ShowIntro();
        }

        private void ShowIntro()
        {
            speech.Lines = new List<string>
            {
                "You may question " + suspect.Name + " only once.",
                "Suspects react to evidence you are already carrying. " +
                "You hold " + session.Clues.GetCollectedCount() + " of " +
                session.Investigation.GetTotalClues() + " pieces of evidence."
            };
            speech.Narration = true;
            actionButton.Text = "BEGIN";
            counter.Text = "";
        }

        private void ShowTranscript()
        {
            DialogTitle = "Statement on Record";
            speech.Lines = session.GetTranscript(suspect.Id);
            speech.Narration = false;
            speech.Invalidate();
            actionButton.Text = "CLOSE";
            counter.Text = "Already questioned • full statement";
        }

        private void ActionButton_Click(object sender, EventArgs e)
        {
            if (actionButton.Text == "CLOSE")
            {
                Close();
                return;
            }

            if (actionButton.Text == "BEGIN")
            {
                // The Engine runs the interrogation and returns the lines
                InterrogationResult result = session.Interrogate(suspect.Id);

                if (result == null)
                {
                    ShowTranscript();
                    return;
                }

                dialogue = result.CreateDialogueQueue();
                totalLines = dialogue.Count;
                shownLines = 0;

                speech.Lines = new List<string>();
                speech.Narration = false;
                actionButton.Text = "NEXT  ▸";
            }

            if (typewriter.Enabled)
            {
                // Skip the typing animation
                FinishTyping();
                return;
            }

            NextLine();
        }

        private void NextLine()
        {
            if (dialogue == null || dialogue.IsEmpty())
            {
                speech.Lines.Add("— Statement recorded. Check the Alibi Board in your Evidence Journal.");
                speech.Invalidate();
                actionButton.Text = "CLOSE";
                counter.Text = "Interrogation complete";
                return;
            }

            fullLine = dialogue.Dequeue();
            shownLines++;
            counter.Text = "Line " + shownLines + " of " + totalLines;

            speech.Lines.Add("");
            typed = 0;

            if (AppState.AnimationsOn)
                typewriter.Start();
            else
                FinishTyping();
        }

        private void Typewriter_Tick(object sender, EventArgs e)
        {
            typed = Math.Min(fullLine.Length, typed + 2);
            speech.Lines[speech.Lines.Count - 1] = fullLine.Substring(0, typed);
            speech.Invalidate();

            if (typed >= fullLine.Length)
                typewriter.Stop();
        }

        private void FinishTyping()
        {
            typewriter.Stop();
            speech.Lines[speech.Lines.Count - 1] = fullLine;
            speech.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                typewriter.Dispose();

            base.Dispose(disposing);
        }

        // Draws the conversation like a transcript, newest at the bottom
        private class DialoguePanel : Control
        {
            public List<string> Lines = new List<string>();
            public bool Narration;

            public DialoguePanel()
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw, true);

                BackColor = Theme.Background;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.PrepareGraphics(g);

                RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

                using (GraphicsPath path = Theme.RoundedRect(r, 6))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(14, 18, 27)))
                using (Pen pen = new Pen(Color.FromArgb(140, Theme.GoldDim)))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }

                // Measure lines from the bottom up so the newest is visible
                int width = Width - 32;
                int y = Height - 14;

                for (int i = Lines.Count - 1; i >= 0 && y > 10; i--)
                {
                    string line = Lines[i];
                    bool detective = line.StartsWith("[You show");
                    bool system = line.StartsWith("—") || Narration;

                    Font font = system ? Theme.SerifItalic(10f) : Theme.Body(10.5f);
                    Color color = system ? Theme.TextMuted
                        : detective ? Theme.GoldBright
                        : (i == Lines.Count - 1 ? Theme.Text : Color.FromArgb(185, 182, 172));

                    string text = system || detective ? line : "“" + line + "”";

                    Size size = TextRenderer.MeasureText(g, text, font, new Size(width, 1000),
                        TextFormatFlags.WordBreak);

                    y -= size.Height;

                    Theme.DrawText(g, text, font, new Rectangle(16, y, width, size.Height), color,
                        TextFormatFlags.WordBreak);

                    y -= 10;
                }
            }
        }
    }
}
