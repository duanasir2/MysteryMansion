using System.Drawing;
using System.Windows.Forms;
using MysteryDetective.Core.Models;

namespace MysteryDetective.UI
{
    // Shown when a clue is examined and collected
    public class ClueDialog : ThemedDialog
    {
        public ClueDialog(ClueData clue, string roomName, bool justCollected)
        {
            DialogTitle = justCollected ? "Evidence Collected" : "Evidence";
            ClientSize = new Size(620, 380);

            PictureBox icon = new PictureBox();
            icon.Image = Assets.Clue(clue.Id);
            icon.SizeMode = PictureBoxSizeMode.Zoom;
            icon.BackColor = Color.Transparent;
            icon.Bounds = new Rectangle(30, 74, 140, 140);
            Controls.Add(icon);

            Label name = new ThemeLabel(clue.Name, Theme.Title(20f), Theme.GoldBright);
            name.Bounds = new Rectangle(194, 70, 400, 36);
            Controls.Add(name);

            Label place = new ThemeLabel("Found in the " + roomName, Theme.BodyBold(8.5f), Theme.Gold);
            place.Bounds = new Rectangle(196, 108, 400, 18);
            Controls.Add(place);

            Label description = new ThemeLabel(clue.Description, Theme.Body(10f), Theme.Text);
            description.Bounds = new Rectangle(196, 132, 396, 44);
            Controls.Add(description);

            Label analysisTitle = new ThemeLabel("DETECTIVE'S ANALYSIS", Theme.BodyBold(8f), Theme.Gold);
            analysisTitle.Bounds = new Rectangle(196, 182, 396, 16);
            Controls.Add(analysisTitle);

            Label analysis = new ThemeLabel(clue.Detail ?? "", Theme.SerifItalic(10f), Theme.Text);
            analysis.Bounds = new Rectangle(196, 202, 396, 100);
            Controls.Add(analysis);

            Label importance = new ThemeLabel("Importance " + clue.Importance + " / 100",
                Theme.Body(8.5f), Theme.TextMuted);
            importance.Bounds = new Rectangle(30, 222, 150, 18);
            importance.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(importance);

            GoldProgressBar bar = new GoldProgressBar();
            bar.Bounds = new Rectangle(40, 244, 130, 8);
            bar.Value = clue.Importance;
            Controls.Add(bar);

            GoldButton ok = new GoldButton(justCollected ? "ADD TO JOURNAL" : "CLOSE", GoldButtonKind.Primary);
            ok.Bounds = new Rectangle(ClientSize.Width - 214, ClientSize.Height - 64, 190, 40);
            ok.Click += delegate { Close(); };
            Controls.Add(ok);
        }
    }
}
