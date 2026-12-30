namespace Echo
{
    public sealed partial class EchoInterface
    {
        private string lastPlace, lastPrompt, lastInteract;
        private int lastStrength = -1;
        private (string, bool, bool, bool, int, int, int, int, int, string, string, string, string) lastHud;

        private string Controls()
        {
            var k = game.Settings.keys;
            return $"{k[0]} {k[1]} {k[2]} {k[3]} move  ·  Mouse look  ·  {k[4]} interact  ·  {k[5]} light  ·  {k[6]} receiver  ·  {k[7]} journal  ·  Esc pause";
        }

        internal void Briefing()
        {
            var keys = game.Settings.keys;
            Frame("HOW TO PLAY", "Find three keys and get home", "ESC   Close this guide");
            GuideCard("1    FIND IT", "Press Tab to go straight to your next clue. First, get the radio on the green stand.");
            GuideCard("2    CHECK IT", $"Press [{keys[4]}] to pick up the radio or check a clue. The radio shows you the old clue and the new one.");
            GuideCard("3    PICK AN ANSWER", "Look for DIFFERENT. Click the room that changed. If you miss, you can try again. Then copy the shapes. At the pool, press the drain button and the exit power button to go home.");
            Label(page, Controls(), "echo-muted");
            NextButton();
            Button(page, "Walk on my own", game.Resume);
            FocusFirst();
        }

        private void GuideCard(string heading, string text)
        {
            Label(Card(heading), text, "echo-body").AddToClassList("echo-compact");
        }

        private void NextButton()
        {
            Button(page, "Go to " + game.World.NextStep().task, game.GoToClue, true);
        }

        private string Objective()
        {
            int keys = game.State.fragments switch { 7 => 3, 3 => 2, 1 => 1, _ => 0 };
            return $"Keys {keys}/3    ·    [Tab] Go to {game.World.NextStep().task}    ·    [{game.Settings.keys[4]}] Use";
        }
    }
}
