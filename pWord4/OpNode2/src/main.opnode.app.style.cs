namespace OpNode2;

internal static class Style
{
    public static bool Contrast => SystemInformation.HighContrast;
    public static Color Ink => Contrast ? SystemColors.WindowText : Color.FromArgb(28,48,62);
    public static Color Accent => Contrast ? SystemColors.Highlight : Color.FromArgb(0,100,101);
    public static Color Paper => SystemColors.Window;
    public static Color Tint => Contrast ? SystemColors.Control : Color.FromArgb(237,244,246);
    public static Color Outline => Contrast ? SystemColors.WindowText : Color.FromArgb(180,199,206);
    public static Color HighlightText => Contrast ? SystemColors.HighlightText : Color.White;
    public static readonly Font Body = new("Segoe UI", 9.5f);
    public static readonly Font Strong = new("Segoe UI", 9.5f, FontStyle.Bold);

    public static void Button(Button b, bool primary = false)
    {
        b.FlatStyle = Contrast ? FlatStyle.System : FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Outline;
        b.FlatAppearance.BorderSize = primary ? 0 : 1;
        b.BackColor = primary ? Accent : Paper;
        b.ForeColor = primary ? HighlightText : Ink;
        if (primary) b.Font = Strong;
        b.Cursor = Cursors.Hand;
    }

    public static void Strip(ToolStrip strip)
    {
        strip.Font = Body;
        if (!Contrast) strip.Renderer = new ToolStripProfessionalRenderer(new Colors()) { RoundedEdges = false };
        strip.BackColor = Paper;
        strip.ForeColor = Ink;
        strip.Padding = new Padding(7,2,7,2);
        foreach (ToolStripItem item in strip.Items)
        {
            item.Margin = new Padding(1,2,1,2);
            item.Padding = new Padding(4,1,4,1);
        }
    }

    sealed class Colors : ProfessionalColorTable
    {
        public override Color ToolStripGradientBegin => Paper;
        public override Color ToolStripGradientMiddle => Paper;
        public override Color ToolStripGradientEnd => Paper;
        public override Color MenuStripGradientBegin => Paper;
        public override Color MenuStripGradientEnd => Paper;
        public override Color ToolStripBorder => Tint;
        public override Color ButtonSelectedGradientBegin => Tint;
        public override Color ButtonSelectedGradientMiddle => Tint;
        public override Color ButtonSelectedGradientEnd => Tint;
        public override Color ButtonSelectedBorder => Outline;
    }
}
