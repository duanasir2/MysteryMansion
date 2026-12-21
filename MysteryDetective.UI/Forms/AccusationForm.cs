using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MysteryDetective.Core.Models;
using MysteryDetective.Engine.Managers;
using MysteryDetective.Engine.Validation;

namespace MysteryDetective.UI
{
    // Final accusation: choose a suspect and the supporting evidence.
    // The UI never knows the answer; the Engine's AccusationValidator
    // compares the choice with the case data.
    public class AccusationForm : ThemedDialog
    {
        private GameSession session;
        private List<SuspectCard> suspectCards = new List<SuspectCard>();
        private List<EvidenceItem> evidenceItems = new List<EvidenceItem>();
        private SuspectCard chosen;
        private GoldButton submit;
        private Label summary;

        public AccusationResult Result { get; private set; }

        public AccusationForm(GameSession session)
        {
            this.session = session;

            DialogTitle = "Final Accusation";
            ClientSize = new Size(1000, 660);

            Label step1 = new ThemeLabel("1.  WHO STOLE THE DIAMOND?", Theme.Heading(11f), Theme.Gold);
            step1.Bounds = new Rectangle(28, 64, 600, 22);
            Controls.Add(step1);

            int x = 28;

            foreach (SuspectData suspect in session.CurrentCase.Suspects)
            {
                SuspectCard card = new SuspectCard(suspect);
                card.ShowStatus = false;
                card.Bounds = new Rectangle(x, 94, 150, 196);
                card.Click += SuspectCard_Click;
                Controls.Add(card);
                suspectCards.Add(card);
                x += 162;
            }

            Label crime = new ThemeLabel(BuildReminder(), Theme.SerifItalic(10f), Theme.TextMuted);
            crime.Bounds = new Rectangle(686, 98, 290, 190);
            Controls.Add(crime);

            Label step2 = new ThemeLabel("2.  PRESENT YOUR EVIDENCE  (select every item that proves your case)",
                Theme.Heading(11f), Theme.Gold);
            step2.Bounds = new Rectangle(28, 306, 900, 22);
            Controls.Add(step2);

            FlowLayoutPanel evidence = new FlowLayoutPanel();
            evidence.Bounds = new Rectangle(28, 336, 950, 196);
            evidence.BackColor = Color.Transparent;
            evidence.AutoScroll = true;
            Controls.Add(evidence);

            foreach (ClueData clue in session.Clues.GetCollectedClues())
            {
                EvidenceItem item = new EvidenceItem(clue);
                item.Selectable = true;
                item.Size = new Size(304, 56);
                item.Margin = new Padding(0, 0, 12, 10);
                item.Click += delegate { UpdateSubmit(); };
                evidence.Controls.Add(item);
                evidenceItems.Add(item);
            }

            summary = new ThemeLabel("", Theme.Body(9.5f), Theme.TextMuted);
            summary.Bounds = new Rectangle(28, 556, 640, 40);
            Controls.Add(summary);

            submit = new GoldButton("MAKE ACCUSATION", GoldButtonKind.Primary);
            submit.Icon = Assets.Icon("accuse");
            submit.Bounds = new Rectangle(ClientSize.Width - 268, ClientSize.Height - 74, 240, 46);
            submit.Click += Submit_Click;
            Controls.Add(submit);

            GoldButton cancel = new GoldButton("NOT YET", GoldButtonKind.Secondary);
            cancel.Bounds = new Rectangle(ClientSize.Width - 408, ClientSize.Height - 74, 128, 46);
            cancel.Click += delegate { Close(); };
            Controls.Add(cancel);

            UpdateSubmit();
        }

        private string BuildReminder()
        {
            TimeWindow crime = session.CurrentCase.CrimeWindow;

            string text = "Remember:\n";

            if (crime != null)
            {
                text += "The diamond was taken from the " + session.GetRoomName(crime.RoomId) +
                        " between " + crime.StartTime + " and " + crime.EndTime + ".\n\n";
            }

            text += "Check the Alibi Board and your analysis notes in the Evidence Journal before deciding. " +
                    "Accusing the right person without proof will not close the case.";

            return text;
        }

        private void SuspectCard_Click(object sender, EventArgs e)
        {
            chosen = sender as SuspectCard;

            foreach (SuspectCard card in suspectCards)
            {
                card.Selected = card == chosen;
                card.Invalidate();
            }

            AudioManager.PlaySfx("click");
            UpdateSubmit();
        }

        private List<string> SelectedEvidence()
        {
            List<string> ids = new List<string>();

            foreach (EvidenceItem item in evidenceItems)
            {
                if (item.Selected)
                    ids.Add(item.Clue.Id);
            }

            return ids;
        }

        private void UpdateSubmit()
        {
            int count = SelectedEvidence().Count;

            submit.Enabled = chosen != null && count > 0;

            if (chosen == null)
                summary.Text = "Select the suspect you believe is guilty.";
            else if (count == 0)
                summary.Text = "You accuse " + chosen.Suspect.Name + ". Now present at least one piece of evidence.";
            else
                summary.Text = "You accuse " + chosen.Suspect.Name + ", presenting " + count +
                               (count == 1 ? " piece" : " pieces") + " of evidence. This decision is final.";
        }

        private void Submit_Click(object sender, EventArgs e)
        {
            if (chosen == null)
                return;

            bool sure = ConfirmDialog.YesNo(this, "Final Decision",
                "Accuse " + chosen.Suspect.Name + " of stealing the diamond?\n\nYou cannot change your mind afterwards.",
                "ACCUSE", "WAIT");

            if (!sure)
                return;

            Result = session.SubmitAccusation(chosen.Suspect.Id, SelectedEvidence());

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
