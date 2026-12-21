using System.Drawing;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    public class HowToPlayForm : ThemedDialog
    {
        private static readonly string[,] Sections =
        {
            { "Your mission",
              "A priceless diamond has vanished from the Study. Explore the mansion, collect evidence, " +
              "question the four suspects and then accuse the thief. You only get one accusation." },
            { "Moving around",
              "Click anywhere in the room and the detective walks there. To change rooms, click a door sign " +
              "at the bottom of the room or a connected room on the map. Open doors glow gold on the map and " +
              "show their travel time. Undo Move takes you back to the previous room." },
            { "Searching for evidence",
              "Evidence is hidden. Move the mouse over furniture and objects; anything that can be searched " +
              "lights up. Click it and the detective walks over and searches it. Small gold twinkles mark places " +
              "you have not searched yet, and an amber dot on the map means a room still hides something." },
            { "Talking to suspects",
              "Each suspect waits in their own room. Click a suspect to walk over and question them. You can " +
              "question each suspect only once, and they react to evidence you already carry, so search first. " +
              "Their alibis appear on the Alibi Board in the Evidence Journal. Click a portrait on the right to " +
              "see where a suspect is." },
            { "Making an accusation",
              "When you have enough evidence and have questioned everyone, press ACCUSE. Choose the thief and " +
              "present the evidence that proves it. The right person with weak evidence is not enough." },
            { "Keyboard shortcuts",
              "Esc  pause     J  journal     Ctrl+S  save     Ctrl+Z or Backspace  undo     Space  next line     F1  this help" },
            { "Data structures inside the game",
              "Graph: the mansion map.  BFS: route with the fewest doors.  DFS: exploration order.  " +
              "Dijkstra: fastest route.  Stack: undo move.  Queue: notifications and conversation bubbles.  " +
              "Max-Heap: evidence ranked by importance.  Trie: journal search.  Interval Checker: the Alibi Board." }
        };

        public HowToPlayForm()
        {
            DialogTitle = "How to Play";
            ClientSize = new Size(820, 640);

            Panel scroll = new Panel();
            scroll.AutoScroll = true;
            scroll.BackColor = Theme.Surface;
            scroll.Bounds = new Rectangle(24, 64, ClientSize.Width - 48, ClientSize.Height - 140);
            Controls.Add(scroll);

            int y = 6;
            int width = scroll.Width - 40;

            for (int i = 0; i < Sections.GetLength(0); i++)
            {
                Label heading = new ThemeLabel(Sections[i, 0].ToUpper(), Theme.Heading(10.5f), Theme.Gold);
                heading.BackColor = Theme.Surface;
                heading.Bounds = new Rectangle(8, y, width, 22);
                scroll.Controls.Add(heading);
                y += 26;

                Size size = TextRenderer.MeasureText(Sections[i, 1], Theme.Body(10f),
                    new Size(width, 1000), TextFormatFlags.WordBreak);

                Label body = new ThemeLabel(Sections[i, 1], Theme.Body(10f), Theme.Text);
                body.BackColor = Theme.Surface;
                body.Bounds = new Rectangle(8, y, width, size.Height + 6);
                scroll.Controls.Add(body);
                y += size.Height + 22;
            }

            GoldButton close = new GoldButton("GOT IT", GoldButtonKind.Primary);
            close.Bounds = new Rectangle(ClientSize.Width - 204, ClientSize.Height - 62, 180, 40);
            close.Click += delegate { Close(); };
            Controls.Add(close);
        }
    }
}
