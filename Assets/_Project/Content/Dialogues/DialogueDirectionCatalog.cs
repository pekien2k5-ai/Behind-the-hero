namespace BTH.Content.Dialogues
{
    // Phông cảnh xếp hai tầng trong PNG. FocusY tính từ đỉnh của từng tầng.
    public readonly struct DialogueBackdrop
    {
        public readonly string Resource;
        public readonly bool Lower;
        public readonly float FocusY;

        public DialogueBackdrop(string sheet, bool lower, float focusY)
        {
            Resource = "Art/Cinematic/" + sheet;
            Lower = lower;
            FocusY = focusY;
        }
    }

    public static class DialogueDirectionCatalog
    {
        public static DialogueBackdrop Backdrop(DialogueSceneCue scene)
        {
            switch (scene.Atmosphere)
            {
                case DialogueAtmosphere.Ash: return new DialogueBackdrop("ashes", false, .30f);
                case DialogueAtmosphere.Poison: return new DialogueBackdrop("under", false, .42f);
                case DialogueAtmosphere.Void: return new DialogueBackdrop("under", true, .22f);
                case DialogueAtmosphere.Fire: return new DialogueBackdrop("depths", false, .37f);
                case DialogueAtmosphere.Holy: return new DialogueBackdrop("dawn", false, .33f);
                case DialogueAtmosphere.Dawn: return new DialogueBackdrop("dawn", true, .31f);
                default:
                    return scene.BackgroundResource == "Art/Backgrounds/bg_mausoleum"
                        ? new DialogueBackdrop("depths", true, .34f)
                        : new DialogueBackdrop("ashes", true, .38f);
            }
        }
    }
}
