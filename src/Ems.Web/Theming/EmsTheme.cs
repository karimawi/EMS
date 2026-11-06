using MudBlazor;

namespace Ems.Web.Theming;

/// <summary>How the app looks: indigo accents, a dark navigation rail, Inter type and soft rounded corners, light and dark.</summary>
public static class EmsTheme
{
    private static readonly string[] FontStack = ["Inter", "Segoe UI", "system-ui", "-apple-system", "sans-serif"];

    public static MudTheme Instance { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#4f46e5",
            Secondary = "#0f766e",
            Tertiary = "#7c3aed",
            Info = "#0369a1",
            Success = "#15803d",
            Warning = "#b45309",
            Error = "#dc2626",
            Background = "#f4f5f9",
            Surface = "#ffffff",
            AppbarBackground = "#ffffffd9",
            AppbarText = "#1f2333",
            DrawerBackground = "#10121b",
            DrawerText = "#c9ccda",
            DrawerIcon = "#8a8fa6",
            TextPrimary = "#1f2333",
            TextSecondary = "#5a6075",
            ActionDefault = "#5a6075",
            LinesDefault = "#e4e6ef",
            LinesInputs = "#c9ccda",
            Divider = "#e4e6ef",
            TableLines = "#eceef4",
            TableHover = "#f6f7fb",
            Skeleton = "#eceef4",
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#8b93ff",
            PrimaryContrastText = "#0d0f16",
            Secondary = "#2dd4bf",
            Tertiary = "#a78bfa",
            Info = "#38bdf8",
            Success = "#4ade80",
            Warning = "#fbbf24",
            Error = "#f87171",
            Background = "#0d0f16",
            Surface = "#161925",
            AppbarBackground = "#161925d9",
            AppbarText = "#e5e7f0",
            DrawerBackground = "#0a0c12",
            DrawerText = "#c9ccda",
            DrawerIcon = "#8a8fa6",
            TextPrimary = "#e5e7f0",
            TextSecondary = "#9aa0b6",
            ActionDefault = "#9aa0b6",
            LinesDefault = "#262a3a",
            LinesInputs = "#3a3f54",
            Divider = "#262a3a",
            TableLines = "#222636",
            TableHover = "#1b1f2d",
            Skeleton = "#222636",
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
            DefaultBorderRadius = "10px",
            DrawerWidthLeft = "264px",
            AppbarHeight = "64px",
        },
    };
}
