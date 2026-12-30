using Godot;


namespace dot_battle_signal_bus.scripts.UI.story
{

    [GlobalClass]
    public partial class StoryPageData : Resource
    {
        [Export]
        public string Title { get; set; }

        [Export(PropertyHint.MultilineText)]
        public string Text { get; set; }

        [Export]
        public Texture2D Background { get; set; }

        [Export]
        public Texture2D Portrait { get; set; }

        [Export]
        public bool DisplayAlert { get; set; } = false;

        [Export]
        public string AlertText { get; set; } = "";
    }
}
