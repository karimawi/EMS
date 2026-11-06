using MudBlazor;

namespace Ems.Web.Theming;

/// <summary>
/// The EFG Events look: EFG Holding's green, a green navigation rail, Inter type and square corners, in light and dark.
/// The neutrals carry a hint of the same green so greys don't look cold next to the brand colour.
/// </summary>
public static class EmsTheme
{
    /// <summary>EFG Holding's primary brand green, as their own site defines it.</summary>
    public const string BrandGreen = "#124734";

    private static readonly string[] FontStack = ["Inter", "Segoe UI", "system-ui", "-apple-system", "sans-serif"];

    public static MudTheme Instance { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = BrandGreen,
            PrimaryContrastText = "#ffffff",
            Secondary = "#9a5b35",
            Tertiary = "#3e6b8a",
            Info = "#0369a1",
            Success = "#15803d",
            Warning = "#b45309",
            Error = "#dc2626",
            Background = "#f4f6f5",
            Surface = "#ffffff",
            AppbarBackground = "#ffffffd9",
            AppbarText = "#17211d",
            DrawerBackground = BrandGreen,
            DrawerText = "#e2f0ea",
            DrawerIcon = "#a8c7ba",
            TextPrimary = "#17211d",
            TextSecondary = "#56635d",
            ActionDefault = "#56635d",
            LinesDefault = "#e2e7e4",
            LinesInputs = "#c5cfca",
            Divider = "#e2e7e4",
            TableLines = "#e9eeeb",
            TableHover = "#f3f6f4",
            Skeleton = "#e9eeeb",
        },

        // The brand green is too dark to read on a dark surface, so dark mode uses a lighter step of the same hue
        // with dark text on top of it.
        PaletteDark = new PaletteDark
        {
            Primary = "#7cc4a3",
            PrimaryContrastText = "#08140f",
            Secondary = "#e5ac8e",
            Tertiary = "#8fb8d6",
            Info = "#38bdf8",
            Success = "#4ade80",
            Warning = "#fbbf24",
            Error = "#f87171",
            Background = "#0d1210",
            Surface = "#141b18",
            AppbarBackground = "#141b18d9",
            AppbarText = "#e3eae7",
            DrawerBackground = "#0e3426",
            DrawerText = "#e2f0ea",
            DrawerIcon = "#8fb3a5",
            TextPrimary = "#e3eae7",
            TextSecondary = "#9db0a8",
            ActionDefault = "#9db0a8",
            LinesDefault = "#24302b",
            LinesInputs = "#3a4a43",
            Divider = "#24302b",
            TableLines = "#1f2925",
            TableHover = "#19221e",
            Skeleton = "#1f2925",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = FontStack, FontSize = "0.875rem", LineHeight = "1.5" },
            H4 = new H4Typography { FontFamily = FontStack, FontSize = "1.75rem", FontWeight = "700", LineHeight = "1.25", LetterSpacing = "-0.02em" },
            H5 = new H5Typography { FontFamily = FontStack, FontSize = "1.35rem", FontWeight = "700", LineHeight = "1.3", LetterSpacing = "-0.01em" },
            H6 = new H6Typography { FontFamily = FontStack, FontSize = "1.05rem", FontWeight = "650", LineHeight = "1.4", LetterSpacing = "0" },
            Subtitle1 = new Subtitle1Typography { FontFamily = FontStack, FontSize = "0.95rem", FontWeight = "600", LineHeight = "1.45" },
            Subtitle2 = new Subtitle2Typography { FontFamily = FontStack, FontSize = "0.85rem", FontWeight = "600", LineHeight = "1.45" },
            Button = new ButtonTypography { FontFamily = FontStack, FontWeight = "600", TextTransform = "none", LetterSpacing = "0" },
            Overline = new OverlineTypography { FontFamily = FontStack, FontSize = "0.7rem", FontWeight = "700", LetterSpacing = "0.08em" },
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "0",
            DrawerWidthLeft = "264px",
            AppbarHeight = "64px",
        },
    };
}
