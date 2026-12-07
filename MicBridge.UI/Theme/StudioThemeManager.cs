using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.Utils.Drawing;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraBars.ViewInfo;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Drawing;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using MicBridge.Core.Enums;
using MicBridge.Core.Theme;
using Microsoft.Win32;

namespace MicBridge.UI.Theme;

/// <summary>
/// Centralized DevExpress WXI custom <see cref="SvgPalette"/> + <see cref="StudioPalette"/> theme manager
/// keeping System, Obsidian Koyu Dark, and low-glare matte Yumuşak Krem Light themes edge-to-edge consistent
/// across Titlebar, Ribbon, DockPanels, StatusBar, Editors, and Tiles with zero stark white patches.
/// </summary>
public static class StudioThemeManager
{
    private const string WindowsPersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <summary>
    /// Selected user theme preference (<see cref="StudioThemeMode.System"/>, <see cref="StudioThemeMode.Dark"/>,
    /// or <see cref="StudioThemeMode.WarmCream"/>). Defaults to <see cref="StudioThemeMode.Dark"/> matching Android.
    /// </summary>
    public static StudioThemeMode CurrentMode { get; private set; } = StudioThemeMode.Dark;

    /// <summary>
    /// Resolved concrete theme mode (<see cref="StudioThemeMode.Dark"/> or <see cref="StudioThemeMode.WarmCream"/>)
    /// after evaluating <see cref="StudioThemeMode.System"/> against the Windows OS preference.
    /// </summary>
    public static StudioThemeMode ResolvedMode { get; private set; } = StudioThemeMode.Dark;

    /// <summary>
    /// The raw requested preset or custom accent hex (e.g. <c>#10B981</c>, <c>#2563EB</c>, or custom <c>#RRGGBB</c>),
    /// preserved intact across System / Dark / Yumuşak Krem theme switches without contrast-adjustment drift.
    /// </summary>
    public static string CurrentAccentHex { get; private set; } = StudioPaletteTokens.DefaultAccentHex;

    /// <summary>
    /// Returns <c>true</c> when <see cref="CurrentAccentHex"/> is a custom color outside the 6 everyday presets.
    /// </summary>
    public static bool IsCustomAccent => StudioPaletteTokens.PresetFor(CurrentAccentHex) is null;

    public static StudioPalette CurrentPalette { get; private set; } = StudioPaletteTokens.Dark;

    /// <summary>
    /// Optional override for Windows OS dark-mode detection (used by automated tests).
    /// </summary>
    public static Func<bool>? SystemDarkModeDetector { get; set; }

    public static event Action<StudioPalette>? ThemeChanged;

    public static bool IsSystemDarkMode()
    {
        if (SystemDarkModeDetector is not null)
        {
            return SystemDarkModeDetector();
        }

        return DetectWindowsDarkMode();
    }

    private static bool DetectWindowsDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(WindowsPersonalizeKeyPath, writable: false);
            var raw = key?.GetValue("AppsUseLightTheme");
            if (raw is int intValue)
            {
                return intValue == 0;
            }
        }
        catch
        {
            // Fall back to Obsidian Dark default if registry cannot be read.
        }

        return true;
    }

    public static void ApplyTheme(StudioThemeMode mode, string? customAccentHex = null)
    {
        var selectedMode = Enum.IsDefined(typeof(StudioThemeMode), mode)
            ? mode
            : StudioThemeMode.Dark;
        var resolvedMode = StudioPaletteTokens.ResolveThemeMode(selectedMode, IsSystemDarkMode());
        var basePalette = StudioPaletteTokens.GetPalette(resolvedMode);
        var requestedHex = !string.IsNullOrWhiteSpace(customAccentHex)
            ? customAccentHex.Trim()
            : CurrentAccentHex;

        var normalizedRequestHex = StudioPaletteTokens.NormalizeOpaqueHex(requestedHex);
        var parsed = StudioPaletteTokens.ParseHex(normalizedRequestHex);
        var readable = StudioPaletteTokens.EnsureReadableAccent(parsed, basePalette, 4.5);
        var resolvedAccentHex = StudioPaletteTokens.ToHex(readable);

        CurrentMode = selectedMode;
        ResolvedMode = resolvedMode;
        CurrentAccentHex = normalizedRequestHex;
        CurrentPalette = basePalette with { AccentHex = resolvedAccentHex };

        ApplyDevExpressWxiPalette(resolvedMode, CurrentPalette);
        ThemeChanged?.Invoke(CurrentPalette);
    }

    /// <summary>
    /// Resets theme mode and accent color to the shared Android/Desktop defaults (Obsidian Dark + Green #10B981).
    /// </summary>
    public static void ResetToDefaults() =>
        ApplyTheme(StudioThemeMode.Dark, StudioPaletteTokens.DefaultAccentHex);

    /// <summary>
    /// Re-evaluates the Windows OS theme when <see cref="CurrentMode"/> is <see cref="StudioThemeMode.System"/>.
    /// Returns <c>true</c> if the resolved theme changed and was re-applied.
    /// </summary>
    public static bool RefreshSystemThemeIfNeeded()
    {
        if (CurrentMode != StudioThemeMode.System)
        {
            return false;
        }

        var nextResolved = StudioPaletteTokens.ResolveThemeMode(StudioThemeMode.System, IsSystemDarkMode());
        if (nextResolved == ResolvedMode)
        {
            return false;
        }

        ApplyTheme(StudioThemeMode.System, CurrentAccentHex);
        return true;
    }

    /// <summary>
    /// Clones WXI's native <c>Calmness</c> or <c>Darkness</c> <see cref="SvgPalette"/>, remaps ALL
    /// 45 WXI skin color tokens to our matte Soft Cream / Obsidian palette and active accent,
    /// registers it in <see cref="Skin.CustomSvgPalettes"/>, and activates it edge-to-edge.
    /// </summary>
    private static void ApplyDevExpressWxiPalette(StudioThemeMode mode, StudioPalette p)
    {
        var baseWxiPaletteName = mode == StudioThemeMode.Dark ? "Darkness" : "Calmness";
        try
        {
            if (!string.Equals(UserLookAndFeel.Default.SkinName, SkinStyle.WXI, StringComparison.OrdinalIgnoreCase))
            {
                UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, baseWxiPaletteName);
            }

            var skin = CommonSkins.GetSkin(UserLookAndFeel.Default);
            var sourceEntry = skin.CustomSvgPalettes
                .FirstOrDefault(kv => string.Equals(kv.Key.Name, baseWxiPaletteName, StringComparison.OrdinalIgnoreCase));

            if (sourceEntry.Value is null)
            {
                UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, baseWxiPaletteName);
                return;
            }

            var accentToken = p.AccentHex.TrimStart('#');
            var customName = mode == StudioThemeMode.Dark
                ? $"MicBridgeObsidian_{accentToken}"
                : $"MicBridgeCream_{accentToken}";

            var mappedColors = BuildWxiColorMap(mode, p);
            var customPalette = new SvgPalette();

            foreach (var orig in sourceEntry.Value.Colors)
            {
                var color = mappedColors.TryGetValue(orig.Name, out var replacement)
                    ? replacement
                    : orig.Value;
                customPalette.Colors.Add(new SvgColor(orig.Name, color));
            }

            var existingKey = skin.CustomSvgPalettes.Keys
                .FirstOrDefault(k => string.Equals(k.Name, customName, StringComparison.Ordinal));

            if (existingKey is not null)
            {
                skin.CustomSvgPalettes[existingKey] = customPalette;
            }
            else
            {
                var nextIndex = skin.CustomSvgPalettes.Keys.Count > 0
                    ? skin.CustomSvgPalettes.Keys.Max(k => k.Index) + 1
                    : 100;
                skin.CustomSvgPalettes[new SvgPaletteKey(nextIndex, customName)] = customPalette;
            }

            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, customName);
            LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
        }
        catch
        {
            try
            {
                UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, baseWxiPaletteName);
                LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
            }
            catch
            {
                // Keep current DevExpress skin if environment lacks custom palette metadata.
            }
        }
    }

    private static Dictionary<string, Color> BuildWxiColorMap(StudioThemeMode mode, StudioPalette p)
    {
        var accent = p.Accent;
        var accentLight = StudioPaletteTokens.Blend(Color.White, accent, mode == StudioThemeMode.Dark ? 0.22 : 0.20);
        var accentDark = StudioPaletteTokens.Blend(Color.Black, accent, 0.12);
        var accentDeeper = StudioPaletteTokens.Blend(Color.Black, accent, 0.22);
        var accentFore = StudioPaletteTokens.GetOnAccentColor(accent);

        if (mode == StudioThemeMode.WarmCream)
        {
            // Low-glare matte Soft Cream / Warm Oat: ZERO #FFFFFF anywhere in WXI chrome.
            var bg100 = StudioPaletteTokens.Blend(p.Surface, p.Background, 0.45);
            var editDeep = StudioPaletteTokens.Blend(Color.Black, p.Surface3, 0.06);
            var lineSoft = StudioPaletteTokens.Blend(p.Border, p.Background, 0.45);

            return new Dictionary<string, Color>(StringComparer.Ordinal)
            {
                ["Background 200"] = p.Surface,          // #EAE5DC (ribbon groups, elevated chrome — never white!)
                ["Background 100"] = bg100,              // #E4DFD5 (subtle chrome step)
                ["Background 0"] = p.Background,         // #DFD9CE (window, titlebar, statusbar, tabs)
                ["Background -100"] = p.Surface2,        // #D5CEC1 (hover / recessed chrome)
                ["Background -200"] = p.Surface3,        // #C9C1B2 (pressed / active tab hover)
                ["Foreground 100"] = p.Text,             // #23211D
                ["Foreground 50"] = p.Secondary,         // #555048
                ["Foreground 25"] = p.Muted,             // #736D63

                ["Edit Background 0"] = p.Surface,       // #EAE5DC (text inputs / dropdowns — zero glare)
                ["Edit Background -50"] = p.Background,  // #DFD9CE
                ["Edit Background -100"] = p.Surface2,   // #D5CEC1
                ["Edit Background -200"] = p.Surface3,   // #C9C1B2
                ["Edit Background -300"] = editDeep,     // #BDB5A7
                ["Edit Foreground 100"] = p.Text,        // #23211D
                ["Edit Foreground 50"] = p.Secondary,    // #555048
                ["Edit Foreground 25"] = p.Muted,        // #736D63

                ["Line 100"] = p.BorderStrong,           // #A89F8F
                ["Line 50"] = p.Border,                  // #BFB7A8
                ["Line 25"] = lineSoft,                  // #D0C9BC

                ["Primary Background 100"] = accentLight,
                ["Primary Background 0"] = accent,
                ["Primary Background -100"] = accentDark,
                ["Primary Background -200"] = accentDeeper,
                ["Primary Foreground 100"] = accentFore,
                ["Primary Foreground 25"] = StudioPaletteTokens.Blend(p.Surface, accent, 0.45),

                ["Secondary Background 0"] = p.Background,
                ["Secondary Background -100"] = p.Surface2,
                ["Secondary Background -200"] = p.Surface3,
                ["Secondary Foreground 100"] = p.Text,
                ["Secondary Foreground 25"] = p.Muted,

                ["Red"] = p.Danger,
                ["Green"] = accent,
                ["Blue"] = accent,
                ["Yellow"] = p.Amber,
                ["Purple"] = StudioPaletteTokens.ParseHex("#7C3AED"),
                ["Black"] = p.Text,
                ["Gray"] = p.BorderStrong,
                ["White"] = p.Surface                    // #EAE5DC — eliminates every #FFFFFF fallback
            };
        }

        // Obsidian Koyu Dark WXI skin mapping
        return new Dictionary<string, Color>(StringComparer.Ordinal)
        {
            ["Background 200"] = p.Surface2,             // #18181C
            ["Background 100"] = p.Surface,              // #111114
            ["Background 0"] = p.Background,             // #09090B
            ["Background -100"] = p.Surface3,            // #202026
            ["Background -200"] = p.Border,              // #26262C
            ["Foreground 100"] = p.Text,                 // #F4F4F6
            ["Foreground 50"] = p.Secondary,             // #A1A1AA
            ["Foreground 25"] = p.Muted,                 // #71717A

            ["Edit Background 0"] = p.Surface2,          // #18181C
            ["Edit Background -50"] = p.Surface,         // #111114
            ["Edit Background -100"] = p.Surface3,       // #202026
            ["Edit Background -200"] = p.Border,         // #26262C
            ["Edit Background -300"] = p.BorderStrong,   // #383842
            ["Edit Foreground 100"] = p.Text,
            ["Edit Foreground 50"] = p.Secondary,
            ["Edit Foreground 25"] = p.Muted,

            ["Line 100"] = p.BorderStrong,
            ["Line 50"] = p.Border,
            ["Line 25"] = p.Surface3,

            ["Primary Background 100"] = accentLight,
            ["Primary Background 0"] = accent,
            ["Primary Background -100"] = accentDark,
            ["Primary Background -200"] = accentDeeper,
            ["Primary Foreground 100"] = accentFore,
            ["Primary Foreground 25"] = StudioPaletteTokens.Blend(p.Surface, accent, 0.40),

            ["Secondary Background 0"] = p.Surface,
            ["Secondary Background -100"] = p.Surface2,
            ["Secondary Background -200"] = p.Surface3,
            ["Secondary Foreground 100"] = p.Text,
            ["Secondary Foreground 25"] = p.Muted,

            ["Red"] = p.Danger,
            ["Green"] = accent,
            ["Blue"] = accent,
            ["Yellow"] = p.Amber,
            ["Purple"] = StudioPaletteTokens.ParseHex("#7C3AED"),
            ["Black"] = p.Text,
            ["Gray"] = p.Muted,
            ["White"] = p.Surface2
        };
    }

    public static Color Hex(string hex)
    {
        try
        {
            return StudioPaletteTokens.ParseHex(hex);
        }
        catch
        {
            return CurrentPalette.Accent;
        }
    }

    public static void StyleChrome(RibbonControl ribbon, RibbonStatusBar statusBar, DockManager? dockManager, StudioPalette p)
    {
        ArgumentNullException.ThrowIfNull(ribbon);
        ArgumentNullException.ThrowIfNull(statusBar);
        ArgumentNullException.ThrowIfNull(p);

        ribbon.BackColor = p.Background;
        ribbon.ForeColor = p.Text;
        statusBar.BackColor = p.Background;
        statusBar.ForeColor = p.Text;

        var ribbonState = RoundedRibbons.GetOrCreateValue(ribbon);
        if (!ribbonState.IsAttached)
        {
            ribbonState.IsAttached = true;
            ribbon.CustomDrawItem += (_, e) => OnRoundedRibbonItemCustomDraw(ribbon, e);
        }

        ribbon.Invalidate();

        if (dockManager is null)
        {
            return;
        }

        foreach (DockPanel panel in dockManager.Panels)
        {
            panel.BackColor = p.Background;
            panel.ForeColor = p.Text;
            if (panel.ControlContainer is not null)
            {
                panel.ControlContainer.BackColor = p.Background;
                panel.ControlContainer.ForeColor = p.Text;
            }
        }
    }

    public static void StyleGridView(GridView view, StudioPalette p)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(p);

        view.BorderStyle = BorderStyles.NoBorder;
        view.FocusRectStyle = DrawFocusRectStyle.None;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.EnableAppearanceOddRow = true;
        view.OptionsView.RowAutoHeight = false;
        view.RowHeight = Math.Max(view.RowHeight, 36);
        view.ColumnPanelRowHeight = Math.Max(view.ColumnPanelRowHeight, 34);

        var rowFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        var headerFont = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);

        view.Appearance.Row.BackColor = p.Surface;
        view.Appearance.Row.ForeColor = p.Text;
        view.Appearance.Row.Font = rowFont;
        view.Appearance.Row.Options.UseBackColor = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseFont = true;

        view.Appearance.OddRow.BackColor = p.Surface;
        view.Appearance.OddRow.ForeColor = p.Text;
        view.Appearance.OddRow.Options.UseBackColor = true;
        view.Appearance.OddRow.Options.UseForeColor = true;

        view.Appearance.EvenRow.BackColor = p.Surface2;
        view.Appearance.EvenRow.ForeColor = p.Text;
        view.Appearance.EvenRow.Options.UseBackColor = true;
        view.Appearance.EvenRow.Options.UseForeColor = true;

        view.Appearance.Empty.BackColor = p.Background;
        view.Appearance.Empty.Options.UseBackColor = true;

        view.Appearance.HeaderPanel.BackColor = p.Surface2;
        view.Appearance.HeaderPanel.ForeColor = p.Secondary;
        view.Appearance.HeaderPanel.BorderColor = p.Border;
        view.Appearance.HeaderPanel.Font = headerFont;
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseBorderColor = true;
        view.Appearance.HeaderPanel.Options.UseFont = true;

        view.Appearance.GroupPanel.BackColor = p.Surface;
        view.Appearance.GroupPanel.ForeColor = p.Muted;
        view.Appearance.GroupPanel.Options.UseBackColor = true;
        view.Appearance.GroupPanel.Options.UseForeColor = true;

        view.Appearance.GroupRow.BackColor = p.Surface3;
        view.Appearance.GroupRow.ForeColor = p.Text;
        view.Appearance.GroupRow.Font = headerFont;
        view.Appearance.GroupRow.Options.UseBackColor = true;
        view.Appearance.GroupRow.Options.UseForeColor = true;
        view.Appearance.GroupRow.Options.UseFont = true;

        var focusBg = p.AccentSurfaceTint(0.24);
        view.Appearance.FocusedRow.BackColor = focusBg;
        view.Appearance.FocusedRow.ForeColor = p.Text;
        view.Appearance.FocusedRow.Options.UseBackColor = true;
        view.Appearance.FocusedRow.Options.UseForeColor = true;

        view.Appearance.FocusedCell.BackColor = focusBg;
        view.Appearance.FocusedCell.ForeColor = p.Text;
        view.Appearance.FocusedCell.Options.UseBackColor = true;
        view.Appearance.FocusedCell.Options.UseForeColor = true;

        view.Appearance.SelectedRow.BackColor = p.AccentSurfaceTint(0.18);
        view.Appearance.SelectedRow.ForeColor = p.Text;
        view.Appearance.SelectedRow.Options.UseBackColor = true;
        view.Appearance.SelectedRow.Options.UseForeColor = true;

        view.Appearance.HideSelectionRow.BackColor = p.Surface3;
        view.Appearance.HideSelectionRow.ForeColor = p.Text;
        view.Appearance.HideSelectionRow.Options.UseBackColor = true;
        view.Appearance.HideSelectionRow.Options.UseForeColor = true;

        view.Appearance.HorzLine.BackColor = p.Border;
        view.Appearance.HorzLine.Options.UseBackColor = true;
        view.Appearance.VertLine.BackColor = p.Border;
        view.Appearance.VertLine.Options.UseBackColor = true;

        if (view.GridControl is not null)
        {
            view.GridControl.BackColor = p.Background;
            view.GridControl.ForeColor = p.Text;
        }
    }

    private sealed class RoundedButtonState
    {
        public int LogicalRadiusPx { get; set; } = StudioShapeTokens.ButtonCornerRadiusPx;
        public bool IsAttached { get; set; }
    }

    private sealed class RoundedPanelState
    {
        public int LogicalRadiusPx { get; set; } = StudioShapeTokens.CardCornerRadiusPx;
        public bool IsAttached { get; set; }
    }

    private sealed class RoundedPillState
    {
        public int LogicalRadiusPx { get; set; } = StudioShapeTokens.PillCornerRadiusPx;
        public Color BackColor { get; set; }
        public Color ForeColor { get; set; }
        public Color? BorderColor { get; set; }
        public bool IsAttached { get; set; }
    }

    private sealed class RoundedAttachmentState
    {
        public bool IsAttached { get; set; }
    }

    private sealed class RoundedEditorButtonState
    {
        public int LogicalRadiusPx { get; set; } = StudioShapeTokens.InlineButtonCornerRadiusPx;
        public bool IsAttached { get; set; }
    }

    private const int WmQueryUiState = 0x0129;
    private const int UisfHideFocus = 0x0001;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private static readonly ConditionalWeakTable<SimpleButton, RoundedButtonState> RoundedButtons = new();
    private static readonly ConditionalWeakTable<PanelControl, RoundedPanelState> RoundedPanels = new();
    private static readonly ConditionalWeakTable<LabelControl, RoundedPillState> RoundedPills = new();
    private static readonly ConditionalWeakTable<RibbonControl, RoundedAttachmentState> RoundedRibbons = new();
    private static readonly ConditionalWeakTable<XtraTabControl, RoundedAttachmentState> RoundedTabControls = new();
    private static readonly ConditionalWeakTable<RepositoryItemButtonEdit, RoundedEditorButtonState> RoundedEditorButtons = new();

    public static bool ShouldShowKeyboardFocusRing(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!control.Focused || !control.IsHandleCreated)
        {
            return false;
        }

        try
        {
            var uiState = SendMessage(control.Handle, WmQueryUiState, IntPtr.Zero, IntPtr.Zero).ToInt64();
            return (uiState & UisfHideFocus) == 0;
        }
        catch
        {
            return false;
        }
    }

    public static void StyleButton(
        SimpleButton btn,
        StudioPalette p,
        bool isPrimary = false,
        bool isDanger = false,
        int cornerRadiusLogicalPx = StudioShapeTokens.ButtonCornerRadiusPx)
    {
        ArgumentNullException.ThrowIfNull(btn);
        ArgumentNullException.ThrowIfNull(p);

        btn.LookAndFeel.UseDefaultLookAndFeel = false;
        btn.LookAndFeel.Style = LookAndFeelStyle.Flat;
        btn.ButtonStyle = BorderStyles.Flat;
        btn.AllowFocus = true;
        btn.ShowFocusRectangle = DefaultBoolean.False;
        btn.Cursor = Cursors.Hand;

        Color back;
        Color fore;
        Color border;
        Color hoverBack;
        Color pressBack;

        if (isDanger)
        {
            back = p.Danger;
            fore = Color.FromArgb(250, 248, 244);
            border = p.Danger;
            hoverBack = StudioPaletteTokens.Blend(Color.White, p.Danger, 0.14);
            pressBack = StudioPaletteTokens.Blend(Color.Black, p.Danger, 0.16);
        }
        else if (isPrimary)
        {
            back = p.Accent;
            fore = StudioPaletteTokens.GetOnAccentColor(p.Accent);
            border = p.Accent;
            hoverBack = StudioPaletteTokens.Blend(Color.White, p.Accent, 0.14);
            pressBack = StudioPaletteTokens.Blend(Color.Black, p.Accent, 0.16);
        }
        else
        {
            back = p.Surface2;
            fore = p.Text;
            border = p.BorderStrong;
            hoverBack = p.Surface3;
            pressBack = p.AccentSurfaceTint(0.22);
        }

        btn.Appearance.BackColor = back;
        btn.Appearance.ForeColor = fore;
        btn.Appearance.BorderColor = border;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseBorderColor = true;

        btn.AppearanceHovered.BackColor = hoverBack;
        btn.AppearanceHovered.ForeColor = fore;
        btn.AppearanceHovered.BorderColor = isPrimary || isDanger ? border : p.Accent;
        btn.AppearanceHovered.Options.UseBackColor = true;
        btn.AppearanceHovered.Options.UseForeColor = true;
        btn.AppearanceHovered.Options.UseBorderColor = true;

        btn.AppearancePressed.BackColor = pressBack;
        btn.AppearancePressed.ForeColor = fore;
        btn.AppearancePressed.BorderColor = isPrimary || isDanger ? border : p.Accent;
        btn.AppearancePressed.Options.UseBackColor = true;
        btn.AppearancePressed.Options.UseForeColor = true;
        btn.AppearancePressed.Options.UseBorderColor = true;

        btn.AppearanceDisabled.BackColor = p.Surface;
        btn.AppearanceDisabled.ForeColor = p.Muted;
        btn.AppearanceDisabled.BorderColor = p.Border;
        btn.AppearanceDisabled.Options.UseBackColor = true;
        btn.AppearanceDisabled.Options.UseForeColor = true;
        btn.AppearanceDisabled.Options.UseBorderColor = true;

        var state = RoundedButtons.GetOrCreateValue(btn);
        state.LogicalRadiusPx = cornerRadiusLogicalPx;
        if (!state.IsAttached)
        {
            state.IsAttached = true;
            btn.CustomDraw += OnRoundedButtonCustomDraw;
            btn.GotFocus += OnRoundedControlRepaint;
            btn.LostFocus += OnRoundedControlRepaint;
            btn.ChangeUICues += OnRoundedControlUiCuesChanged;
            btn.SizeChanged += OnRoundedControlRepaint;
            btn.DpiChangedAfterParent += OnRoundedControlRepaint;
        }

        btn.Invalidate();
    }

    public static void StylePanelCard(
        PanelControl panel,
        StudioPalette p,
        bool elevated = false,
        int cornerRadiusLogicalPx = StudioShapeTokens.CardCornerRadiusPx)
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(p);

        // Keep WXI default LookAndFeel so nested ToggleSwitch, LookUpEdit, TrackBar, and MemoEdit
        // never degrade to Flat/classic rendering when switching themes at runtime.
        panel.LookAndFeel.UseDefaultLookAndFeel = true;
        panel.BorderStyle = BorderStyles.NoBorder;
        panel.Appearance.BackColor = elevated ? p.Surface2 : p.Surface;
        panel.Appearance.BorderColor = p.Border;
        panel.Appearance.ForeColor = p.Text;
        panel.Appearance.Options.UseBackColor = true;
        panel.Appearance.Options.UseBorderColor = true;
        panel.Appearance.Options.UseForeColor = true;

        var state = RoundedPanels.GetOrCreateValue(panel);
        state.LogicalRadiusPx = cornerRadiusLogicalPx;
        if (!state.IsAttached)
        {
            state.IsAttached = true;
            panel.PaintEx += OnRoundedPanelPaintEx;
            panel.SizeChanged += OnRoundedControlRepaint;
            panel.DpiChangedAfterParent += OnRoundedControlRepaint;
        }

        panel.Invalidate();
    }

    public static void StylePillLabel(
        LabelControl label,
        Color backColor,
        Color foreColor,
        Color? borderColor = null,
        int cornerRadiusLogicalPx = StudioShapeTokens.PillCornerRadiusPx)
    {
        ArgumentNullException.ThrowIfNull(label);

        label.Appearance.BackColor = backColor;
        label.Appearance.ForeColor = foreColor;
        label.Appearance.BorderColor = borderColor ?? Color.Empty;
        label.Appearance.Options.UseBackColor = true;
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.Options.UseBorderColor = borderColor.HasValue;

        var state = RoundedPills.GetOrCreateValue(label);
        state.LogicalRadiusPx = cornerRadiusLogicalPx;
        state.BackColor = backColor;
        state.ForeColor = foreColor;
        state.BorderColor = borderColor;
        if (!state.IsAttached)
        {
            state.IsAttached = true;
            label.PaintEx += OnRoundedPillPaintEx;
            label.SizeChanged += OnRoundedControlRepaint;
            label.DpiChangedAfterParent += OnRoundedControlRepaint;
        }

        label.Invalidate();
    }

    public static void StyleTabControl(XtraTabControl tabControl, StudioPalette p)
    {
        ArgumentNullException.ThrowIfNull(tabControl);
        ArgumentNullException.ThrowIfNull(p);

        tabControl.BackColor = p.Background;
        tabControl.ForeColor = p.Text;
        tabControl.BorderStyle = BorderStyles.NoBorder;
        tabControl.BorderStylePage = BorderStyles.NoBorder;

        tabControl.AppearancePage.Header.BackColor = p.Surface2;
        tabControl.AppearancePage.Header.ForeColor = p.Secondary;
        tabControl.AppearancePage.Header.Options.UseBackColor = true;
        tabControl.AppearancePage.Header.Options.UseForeColor = true;

        tabControl.AppearancePage.HeaderHotTracked.BackColor = p.Surface3;
        tabControl.AppearancePage.HeaderHotTracked.ForeColor = p.Text;
        tabControl.AppearancePage.HeaderHotTracked.Options.UseBackColor = true;
        tabControl.AppearancePage.HeaderHotTracked.Options.UseForeColor = true;

        tabControl.AppearancePage.HeaderActive.BackColor = p.AccentSurfaceTint(0.18);
        tabControl.AppearancePage.HeaderActive.ForeColor = p.Text;
        tabControl.AppearancePage.HeaderActive.Options.UseBackColor = true;
        tabControl.AppearancePage.HeaderActive.Options.UseForeColor = true;

        foreach (XtraTabPage page in tabControl.TabPages)
        {
            page.Appearance.PageClient.BackColor = p.Background;
            page.Appearance.PageClient.Options.UseBackColor = true;
        }

        var state = RoundedTabControls.GetOrCreateValue(tabControl);
        if (!state.IsAttached)
        {
            state.IsAttached = true;
            tabControl.CustomDrawTabHeader += OnRoundedTabHeaderCustomDraw;
            tabControl.GotFocus += OnRoundedControlRepaint;
            tabControl.LostFocus += OnRoundedControlRepaint;
            tabControl.ChangeUICues += OnRoundedControlUiCuesChanged;
            tabControl.DpiChangedAfterParent += OnRoundedControlRepaint;
        }

        tabControl.Invalidate();
    }

    public static void StyleInlineButtonEdit(
        RepositoryItemButtonEdit repositoryItem,
        StudioPalette p,
        int cornerRadiusLogicalPx = StudioShapeTokens.InlineButtonCornerRadiusPx)
    {
        ArgumentNullException.ThrowIfNull(repositoryItem);
        ArgumentNullException.ThrowIfNull(p);

        var state = RoundedEditorButtons.GetOrCreateValue(repositoryItem);
        state.LogicalRadiusPx = cornerRadiusLogicalPx;
        if (!state.IsAttached)
        {
            state.IsAttached = true;
            repositoryItem.CustomDrawButton += OnRoundedEditorButtonCustomDraw;
        }
    }

    public static DialogResult ShowMessageBox(
        IWin32Window? owner,
        string text,
        string caption,
        MessageBoxButtons buttons = MessageBoxButtons.OK,
        MessageBoxIcon icon = MessageBoxIcon.None)
    {
        var dialogButtons = buttons switch
        {
            MessageBoxButtons.OKCancel => new[] { DialogResult.OK, DialogResult.Cancel },
            MessageBoxButtons.YesNo => new[] { DialogResult.Yes, DialogResult.No },
            MessageBoxButtons.YesNoCancel => new[] { DialogResult.Yes, DialogResult.No, DialogResult.Cancel },
            MessageBoxButtons.RetryCancel => new[] { DialogResult.Retry, DialogResult.Cancel },
            MessageBoxButtons.AbortRetryIgnore => new[] { DialogResult.Abort, DialogResult.Retry, DialogResult.Ignore },
            _ => new[] { DialogResult.OK }
        };

        var systemIcon = icon switch
        {
            MessageBoxIcon.Error => SystemIcons.Error,
            MessageBoxIcon.Warning => SystemIcons.Warning,
            MessageBoxIcon.Question => SystemIcons.Question,
            MessageBoxIcon.Information => SystemIcons.Information,
            _ => null
        };

        var args = new XtraMessageBoxArgs(
            owner,
            text,
            caption,
            dialogButtons,
            systemIcon,
            defaultButtonIndex: 0);

        args.Showing += (_, e) =>
        {
            var palette = CurrentPalette;
            if (e.Form is not null)
            {
                e.Form.BackColor = palette.Background;
                e.Form.ForeColor = palette.Text;
            }

            foreach (var dialogResult in dialogButtons)
            {
                if (e.Buttons[dialogResult] is not SimpleButton btn)
                {
                    continue;
                }

                var isDanger = icon == MessageBoxIcon.Warning &&
                    (dialogResult == DialogResult.Yes || dialogResult == DialogResult.OK);
                var isPrimary = !isDanger &&
                    (dialogResult == DialogResult.OK || dialogResult == DialogResult.Yes);
                StyleButton(
                    btn,
                    palette,
                    isPrimary: isPrimary,
                    isDanger: isDanger,
                    cornerRadiusLogicalPx: StudioShapeTokens.ButtonCornerRadiusPx);
            }
        };

        return XtraMessageBox.Show(args);
    }

    private static void OnRoundedControlRepaint(object? sender, EventArgs e)
    {
        if (sender is Control control && !control.IsDisposed)
        {
            control.Invalidate();
        }
    }

    private static void OnRoundedControlUiCuesChanged(object? sender, UICuesEventArgs e)
    {
        if (e.ChangeFocus && sender is Control control && !control.IsDisposed)
        {
            control.Invalidate();
        }
    }

    private static void OnRoundedButtonCustomDraw(object? sender, ButtonCustomDrawEventArgs e)
    {
        if (sender is not SimpleButton btn ||
            !RoundedButtons.TryGetValue(btn, out var state) ||
            e.Bounds.Width <= 2 ||
            e.Bounds.Height <= 2)
        {
            return;
        }

        var isDisabled = !btn.Enabled || (e.Info.State & ObjectState.Disabled) != 0;
        var isPressed = !isDisabled && (e.Info.State & ObjectState.Pressed) != 0;
        var isHovered = !isDisabled && !isPressed && (e.Info.State & ObjectState.Hot) != 0;
        var isFocused = !isDisabled && ShouldShowKeyboardFocusRing(btn);

        var activeAppearance = isDisabled
            ? btn.AppearanceDisabled
            : isPressed
                ? btn.AppearancePressed
                : isHovered
                    ? btn.AppearanceHovered
                    : btn.Appearance;

        var fillColor = activeAppearance.Options.UseBackColor
            ? activeAppearance.BackColor
            : btn.Appearance.BackColor;
        var borderColor = activeAppearance.Options.UseBorderColor
            ? activeAppearance.BorderColor
            : btn.Appearance.BorderColor;

        var outerBg = ResolveSurroundingBackColor(btn);
        var prevSmoothing = e.Cache.SmoothingMode;
        try
        {
            e.Cache.FillRectangle(outerBg, e.Bounds);
            e.Cache.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new RectangleF(e.Bounds.X + 0.5f, e.Bounds.Y + 0.5f, e.Bounds.Width - 1f, e.Bounds.Height - 1f);
            var scaledRadius = StudioShapeTokens.ScaleLogicalPx(state.LogicalRadiusPx, btn.DeviceDpi);
            var radius = StudioShapeTokens.ClampCornerRadius(scaledRadius, e.Bounds.Width - 1, e.Bounds.Height - 1);

            FillRoundedPath(e.Cache, fillColor, rect, radius);

            if (isFocused)
            {
                var palette = CurrentPalette;
                var focusColor = StudioPaletteTokens.ContrastRatio(palette.Accent, fillColor) >= 2.5
                    ? palette.Accent
                    : StudioPaletteTokens.GetOnAccentColor(fillColor);
                var ringWidth = Math.Max(2, StudioShapeTokens.ScaleLogicalPx(2, btn.DeviceDpi));
                var inset = ringWidth / 2f;
                var ringRect = RectangleF.Inflate(rect, -inset, -inset);
                var ringRadius = Math.Max(1f, radius - inset);
                DrawRoundedPath(e.Cache, focusColor, ringWidth, ringRect, ringRadius);
            }
            else if (borderColor.A > 0 && borderColor != Color.Transparent && borderColor != fillColor)
            {
                var strokeWidth = Math.Max(1, StudioShapeTokens.ScaleLogicalPx(1, btn.DeviceDpi));
                DrawRoundedPath(e.Cache, borderColor, strokeWidth, rect, radius);
            }
        }
        finally
        {
            e.Cache.SmoothingMode = prevSmoothing;
        }

        e.DefaultDrawImage();
        e.DefaultDrawText();
        e.Handled = true;
    }

    private static void OnRoundedPanelPaintEx(object? sender, XtraPaintEventArgs e)
    {
        if (sender is not PanelControl panel ||
            !RoundedPanels.TryGetValue(panel, out var state) ||
            panel.ClientSize.Width <= 4 ||
            panel.ClientSize.Height <= 4)
        {
            return;
        }

        var bounds = panel.ClientRectangle;
        var outerBg = ResolveSurroundingBackColor(panel);
        var fillColor = panel.Appearance.Options.UseBackColor
            ? panel.Appearance.BackColor
            : CurrentPalette.Surface;
        var borderColor = panel.Appearance.Options.UseBorderColor
            ? panel.Appearance.BorderColor
            : CurrentPalette.Border;

        var prevSmoothing = e.Cache.SmoothingMode;
        try
        {
            e.Cache.FillRectangle(outerBg, bounds);
            e.Cache.SmoothingMode = SmoothingMode.AntiAlias;

            var cardRect = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
            var scaledRadius = StudioShapeTokens.ScaleLogicalPx(state.LogicalRadiusPx, panel.DeviceDpi);
            var radius = StudioShapeTokens.ClampCornerRadius(scaledRadius, bounds.Width - 1, bounds.Height - 1);

            FillRoundedPath(e.Cache, fillColor, cardRect, radius);
            if (borderColor.A > 0 && borderColor != Color.Transparent && borderColor != fillColor)
            {
                var strokeWidth = Math.Max(1, StudioShapeTokens.ScaleLogicalPx(1, panel.DeviceDpi));
                DrawRoundedPath(e.Cache, borderColor, strokeWidth, cardRect, radius);
            }
        }
        finally
        {
            e.Cache.SmoothingMode = prevSmoothing;
        }
    }

    private static void OnRoundedPillPaintEx(object? sender, XtraPaintEventArgs e)
    {
        if (sender is not LabelControl label ||
            !RoundedPills.TryGetValue(label, out var state) ||
            label.ClientSize.Width <= 4 ||
            label.ClientSize.Height <= 4)
        {
            return;
        }

        var bounds = label.ClientRectangle;
        var outerBg = ResolveSurroundingBackColor(label);
        var prevSmoothing = e.Cache.SmoothingMode;
        try
        {
            e.Cache.FillRectangle(outerBg, bounds);
            e.Cache.SmoothingMode = SmoothingMode.AntiAlias;

            var pillRect = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
            var scaledRadius = StudioShapeTokens.ScaleLogicalPx(state.LogicalRadiusPx, label.DeviceDpi);
            var radius = StudioShapeTokens.ClampCornerRadius(scaledRadius, bounds.Width - 1, bounds.Height - 1);

            FillRoundedPath(e.Cache, state.BackColor, pillRect, radius);

            if (state.BorderColor.HasValue && state.BorderColor.Value.A > 0 && state.BorderColor.Value != state.BackColor)
            {
                var strokeWidth = Math.Max(1, StudioShapeTokens.ScaleLogicalPx(1, label.DeviceDpi));
                DrawRoundedPath(e.Cache, state.BorderColor.Value, strokeWidth, pillRect, radius);
            }

            var textPad = Math.Max(2, StudioShapeTokens.ScaleLogicalPx(3, label.DeviceDpi));
            var textRect = Rectangle.Inflate(bounds, -textPad, 0);
            var hAlign = label.Appearance.TextOptions.HAlignment switch
            {
                HorzAlignment.Near when label.AutoSizeMode == LabelAutoSizeMode.None => StringAlignment.Near,
                HorzAlignment.Far => StringAlignment.Far,
                _ => StringAlignment.Center
            };

            using var sf = new StringFormat(StringFormatFlags.NoWrap)
            {
                Alignment = hAlign,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            };

            var font = label.Appearance.Options.UseFont && label.Appearance.Font is not null
                ? label.Appearance.Font
                : label.Font;
            e.Cache.DrawString(label.Text, font, state.ForeColor, textRect, sf);
        }
        finally
        {
            e.Cache.SmoothingMode = prevSmoothing;
        }
    }

    private static void OnRoundedRibbonItemCustomDraw(RibbonControl ribbon, BarItemCustomDrawEventArgs e)
    {
        if (ribbon.IsDisposed ||
            e.Bounds.Width <= 4 ||
            e.Bounds.Height <= 4)
        {
            return;
        }

        var barItem = e.LinkInfo?.Link?.Item
            ?? (e.RibbonItemInfo?.Item as BarItemLink)?.Item
            ?? e.RibbonItemInfo?.Item as BarItem;

        if (barItem is null || (barItem is not BarButtonItem && barItem is not BarCheckItem))
        {
            return;
        }

        var isDisabled = !barItem.Enabled || (e.State & BarLinkState.Disabled) != 0;
        if (isDisabled)
        {
            return;
        }

        var isPressed = (e.State & BarLinkState.Pressed) != 0;
        var isHovered = !isPressed && (e.State & BarLinkState.Highlighted) != 0;
        var isSelectedFocus = isHovered && ShouldShowKeyboardFocusRing(ribbon);
        var isChecked = barItem is BarCheckItem check && check.Checked;
        var isDanger = string.Equals(barItem.Tag as string, "panic", StringComparison.OrdinalIgnoreCase);

        if (!isChecked && !isHovered && !isPressed && !isSelectedFocus && !isDanger)
        {
            return;
        }

        var p = CurrentPalette;
        Color fill;
        Color border;
        if (isDanger)
        {
            fill = isPressed
                ? StudioPaletteTokens.Blend(p.Danger, p.Surface, 0.34)
                : isHovered
                    ? StudioPaletteTokens.Blend(p.Danger, p.Surface, 0.24)
                    : StudioPaletteTokens.Blend(p.Danger, p.Surface, 0.14);
            border = isPressed || isHovered || isSelectedFocus
                ? p.Danger
                : StudioPaletteTokens.Blend(p.Danger, p.Border, 0.45);
        }
        else if (isChecked)
        {
            fill = p.AccentSurfaceTint(isPressed ? 0.30 : isHovered ? 0.24 : 0.17);
            border = p.Accent;
        }
        else if (isPressed)
        {
            fill = p.AccentSurfaceTint(0.24);
            border = p.Accent;
        }
        else if (isHovered)
        {
            fill = p.Surface3;
            border = p.BorderStrong;
        }
        else
        {
            fill = p.Surface2;
            border = p.Accent;
        }

        var prevSmoothing = e.Cache.SmoothingMode;
        try
        {
            e.Cache.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(e.Bounds.X + 1.5f, e.Bounds.Y + 1.5f, e.Bounds.Width - 3f, e.Bounds.Height - 3f);
            var scaledRadius = StudioShapeTokens.ScaleLogicalPx(StudioShapeTokens.RibbonItemCornerRadiusPx, ribbon.DeviceDpi);
            var radius = StudioShapeTokens.ClampCornerRadius(scaledRadius, e.Bounds.Width - 3, e.Bounds.Height - 3);

            FillRoundedPath(e.Cache, fill, rect, radius);
            var strokeWidth = isSelectedFocus
                ? Math.Max(2, StudioShapeTokens.ScaleLogicalPx(2, ribbon.DeviceDpi))
                : Math.Max(1, StudioShapeTokens.ScaleLogicalPx(1, ribbon.DeviceDpi));
            DrawRoundedPath(e.Cache, border, strokeWidth, rect, radius);
        }
        finally
        {
            e.Cache.SmoothingMode = prevSmoothing;
        }

        e.DrawGlyph();
        e.DrawText();
        if (e.ShouldDrawDropDown)
        {
            e.DrawArrow();
        }

        e.Handled = true;
    }

    private static void OnRoundedTabHeaderCustomDraw(object? sender, TabHeaderCustomDrawEventArgs e)
    {
        if (sender is not XtraTabControl tabControl ||
            e.TabHeaderInfo is null ||
            e.Bounds.Width <= 6 ||
            e.Bounds.Height <= 6)
        {
            return;
        }

        var p = CurrentPalette;
        var state = e.TabHeaderInfo.PageState;
        var isSelected = e.TabHeaderInfo.IsActiveState ||
            (state & ObjectState.Selected) != 0 ||
            ReferenceEquals(tabControl.SelectedTabPage, e.TabHeaderInfo.Page);
        var isPressed = (state & ObjectState.Pressed) != 0;
        var isHovered = !isPressed && (state & ObjectState.Hot) != 0;
        var isFocused = isSelected && ShouldShowKeyboardFocusRing(tabControl);

        var fill = isSelected
            ? p.AccentSurfaceTint(isPressed ? 0.26 : 0.18)
            : isPressed
                ? p.AccentSurfaceTint(0.22)
                : isHovered
                    ? p.Surface3
                    : p.Surface2;
        var border = isSelected || isPressed
            ? p.Accent
            : isHovered
                ? p.BorderStrong
                : p.Border;

        var prevSmoothing = e.Cache.SmoothingMode;
        try
        {
            e.Cache.FillRectangle(p.Background, e.Bounds);
            e.Cache.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new RectangleF(e.Bounds.X + 2.5f, e.Bounds.Y + 2.5f, e.Bounds.Width - 5f, e.Bounds.Height - 5f);
            var scaledRadius = StudioShapeTokens.ScaleLogicalPx(StudioShapeTokens.TabCornerRadiusPx, tabControl.DeviceDpi);
            var radius = StudioShapeTokens.ClampCornerRadius(scaledRadius, e.Bounds.Width - 5, e.Bounds.Height - 5);

            FillRoundedPath(e.Cache, fill, rect, radius);

            if (isFocused)
            {
                var ringWidth = Math.Max(2, StudioShapeTokens.ScaleLogicalPx(2, tabControl.DeviceDpi));
                var inset = ringWidth / 2f;
                var ringRect = RectangleF.Inflate(rect, -inset, -inset);
                var ringRadius = Math.Max(1f, radius - inset);
                DrawRoundedPath(e.Cache, p.Accent, ringWidth, ringRect, ringRadius);
            }
            else
            {
                var strokeWidth = Math.Max(1, StudioShapeTokens.ScaleLogicalPx(1, tabControl.DeviceDpi));
                DrawRoundedPath(e.Cache, border, strokeWidth, rect, radius);
            }
        }
        finally
        {
            e.Cache.SmoothingMode = prevSmoothing;
        }

        e.DefaultDrawImage();
        e.DefaultDrawText();
        e.Handled = true;
    }

    private static void OnRoundedEditorButtonCustomDraw(object? sender, CustomDrawButtonEventArgs e)
    {
        if (e.Info is not EditorButtonObjectInfoArgs btnInfo ||
            e.Bounds.Width <= 4 ||
            e.Bounds.Height <= 4)
        {
            return;
        }

        var logicalRadius = sender is RepositoryItemButtonEdit repo && RoundedEditorButtons.TryGetValue(repo, out var state)
            ? state.LogicalRadiusPx
            : StudioShapeTokens.InlineButtonCornerRadiusPx;

        var dpi = (sender as RepositoryItemButtonEdit)?.OwnerEdit?.DeviceDpi ?? StudioShapeTokens.BaseDpi;
        var p = CurrentPalette;
        var isDisabled = !btnInfo.Button.Enabled || (btnInfo.State & ObjectState.Disabled) != 0;
        var isPressed = !isDisabled && (btnInfo.State & ObjectState.Pressed) != 0;
        var isHovered = !isDisabled && !isPressed && (btnInfo.State & ObjectState.Hot) != 0;

        var fill = isDisabled
            ? p.Surface
            : isPressed
                ? p.AccentSurfaceTint(0.24)
                : isHovered
                    ? p.Surface3
                    : p.Surface2;
        var border = isDisabled
            ? p.Border
            : isPressed || isHovered
                ? p.Accent
                : p.BorderStrong;

        var prevSmoothing = e.Cache.SmoothingMode;
        try
        {
            e.Cache.SmoothingMode = SmoothingMode.AntiAlias;
            var inset = Math.Max(1, StudioShapeTokens.ScaleLogicalPx(2, dpi));
            var boxW = Math.Max(4, e.Bounds.Width - (inset * 2) - 1);
            var boxH = Math.Max(4, e.Bounds.Height - (inset * 2) - 1);
            var rect = new RectangleF(e.Bounds.X + inset + 0.5f, e.Bounds.Y + inset + 0.5f, boxW, boxH);
            var scaledRadius = StudioShapeTokens.ScaleLogicalPx(logicalRadius, dpi);
            var radius = StudioShapeTokens.ClampCornerRadius(scaledRadius, boxW, boxH);

            FillRoundedPath(e.Cache, fill, rect, radius);
            var strokeWidth = Math.Max(1, StudioShapeTokens.ScaleLogicalPx(1, dpi));
            DrawRoundedPath(e.Cache, border, strokeWidth, rect, radius);

            var contentRect = new Rectangle(e.Bounds.X + inset, e.Bounds.Y + inset, boxW, boxH);
            var svg = btnInfo.Button.ImageOptions.SvgImage;
            if (svg is not null)
            {
                var baseSize = btnInfo.Button.ImageOptions.SvgImageSize;
                var iconW = StudioShapeTokens.ScaleLogicalPx(baseSize.Width > 0 ? baseSize.Width : 14, dpi);
                var iconH = StudioShapeTokens.ScaleLogicalPx(baseSize.Height > 0 ? baseSize.Height : 14, dpi);
                iconW = Math.Min(iconW, Math.Max(8, contentRect.Width - 4));
                iconH = Math.Min(iconH, Math.Max(8, contentRect.Height - 4));
                using var bmp = SvgBitmap.Create(svg).Render(new Size(iconW, iconH), null);
                var iconX = contentRect.X + ((contentRect.Width - iconW) / 2);
                var iconY = contentRect.Y + ((contentRect.Height - iconH) / 2);
                e.Cache.DrawImage(bmp, new Rectangle(iconX, iconY, iconW, iconH));
            }
            else
            {
                var caption = !string.IsNullOrEmpty(btnInfo.Button.Caption)
                    ? btnInfo.Button.Caption
                    : btnInfo.Button.Kind == ButtonPredefines.Ellipsis
                        ? "···"
                        : string.Empty;
                if (!string.IsNullOrEmpty(caption))
                {
                    using var sf = new StringFormat(StringFormatFlags.NoWrap)
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    using var font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
                    var fg = isDisabled ? p.Muted : p.Text;
                    e.Cache.DrawString(caption, font, fg, contentRect, sf);
                }
            }
        }
        finally
        {
            e.Cache.SmoothingMode = prevSmoothing;
        }

        e.Handled = true;
    }

    private static GraphicsPath CreateRoundedRectanglePath(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var maxRadius = Math.Min(bounds.Width, bounds.Height) / 2f;
        var r = Math.Min(radius, maxRadius);
        if (r <= 0.5f)
        {
            path.AddRectangle(bounds);
            return path;
        }

        var d = r * 2f;
        path.AddArc(bounds.X, bounds.Y, d, d, 180f, 90f);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270f, 90f);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0f, 90f);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    private static void FillRoundedPath(GraphicsCache cache, Color color, RectangleF bounds, float radius)
    {
        if (color.A == 0 || bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        using var path = CreateRoundedRectanglePath(bounds, radius);
        using var brush = new SolidBrush(color);
        cache.FillPath(brush, path);
    }

    private static void DrawRoundedPath(GraphicsCache cache, Color color, float strokeWidth, RectangleF bounds, float radius)
    {
        if (color.A == 0 || strokeWidth <= 0f || bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        using var path = CreateRoundedRectanglePath(bounds, radius);
        using var pen = new Pen(color, strokeWidth)
        {
            Alignment = PenAlignment.Center,
            LineJoin = LineJoin.Round
        };
        cache.DrawPath(pen, path);
    }

    private static Color ResolveSurroundingBackColor(Control control)
    {
        var parent = control.Parent;
        while (parent is not null)
        {
            if (parent is PanelControl panel &&
                panel.Appearance.Options.UseBackColor &&
                panel.Appearance.BackColor.A == 255 &&
                panel.Appearance.BackColor != Color.Transparent)
            {
                return panel.Appearance.BackColor;
            }

            if (parent.BackColor.A == 255 && parent.BackColor != Color.Transparent)
            {
                return parent.BackColor;
            }

            parent = parent.Parent;
        }

        return CurrentPalette.Background;
    }

    public static void StyleEditor(BaseEdit edit, StudioPalette p)
    {
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(p);

        // Detach from Flat PanelControl parent LookAndFeel so editors always use WXI vector skinning.
        edit.LookAndFeel.ParentLookAndFeel = UserLookAndFeel.Default;
        edit.LookAndFeel.UseDefaultLookAndFeel = true;

        edit.Properties.Appearance.BackColor = p.Surface2;
        edit.Properties.Appearance.ForeColor = p.Text;
        edit.Properties.Appearance.BorderColor = p.BorderStrong;
        edit.Properties.Appearance.Options.UseBackColor = true;
        edit.Properties.Appearance.Options.UseForeColor = true;
        edit.Properties.Appearance.Options.UseBorderColor = true;

        edit.Properties.AppearanceFocused.BackColor = p.Surface3;
        edit.Properties.AppearanceFocused.ForeColor = p.Text;
        edit.Properties.AppearanceFocused.BorderColor = p.Accent;
        edit.Properties.AppearanceFocused.Options.UseBackColor = true;
        edit.Properties.AppearanceFocused.Options.UseForeColor = true;
        edit.Properties.AppearanceFocused.Options.UseBorderColor = true;

        edit.Properties.AppearanceReadOnly.BackColor = p.Surface;
        edit.Properties.AppearanceReadOnly.ForeColor = p.Secondary;
        edit.Properties.AppearanceReadOnly.Options.UseBackColor = true;
        edit.Properties.AppearanceReadOnly.Options.UseForeColor = true;

        if (edit is LookUpEdit lookup)
        {
            lookup.Properties.AppearanceDropDown.BackColor = p.Surface;
            lookup.Properties.AppearanceDropDown.ForeColor = p.Text;
            lookup.Properties.AppearanceDropDown.Options.UseBackColor = true;
            lookup.Properties.AppearanceDropDown.Options.UseForeColor = true;

            lookup.Properties.AppearanceDropDownHeader.BackColor = p.Surface2;
            lookup.Properties.AppearanceDropDownHeader.ForeColor = p.Secondary;
            lookup.Properties.AppearanceDropDownHeader.Options.UseBackColor = true;
            lookup.Properties.AppearanceDropDownHeader.Options.UseForeColor = true;
        }
    }

    public static void StyleToggleSwitch(ToggleSwitch toggle, StudioPalette p, Color? surfaceBack = null)
    {
        ArgumentNullException.ThrowIfNull(toggle);
        ArgumentNullException.ThrowIfNull(p);

        // Keep WXI rounded vector toggle switch appearance across theme switches.
        toggle.LookAndFeel.ParentLookAndFeel = UserLookAndFeel.Default;
        toggle.LookAndFeel.UseDefaultLookAndFeel = true;

        var bg = surfaceBack ?? p.Surface;
        toggle.BackColor = bg;
        toggle.ForeColor = p.Text;
        toggle.BorderStyle = BorderStyles.NoBorder;
        toggle.Properties.Appearance.BackColor = bg;
        toggle.Properties.Appearance.ForeColor = p.Text;
        toggle.Properties.Appearance.Options.UseBackColor = true;
        toggle.Properties.Appearance.Options.UseForeColor = true;
        toggle.Properties.AppearanceFocused.BackColor = bg;
        toggle.Properties.AppearanceFocused.ForeColor = p.Text;
        toggle.Properties.AppearanceFocused.Options.UseBackColor = true;
        toggle.Properties.AppearanceFocused.Options.UseForeColor = true;
    }

    public static void StyleTrackBar(TrackBarControl slider, StudioPalette p, Color? surfaceBack = null)
    {
        ArgumentNullException.ThrowIfNull(slider);
        ArgumentNullException.ThrowIfNull(p);

        slider.LookAndFeel.ParentLookAndFeel = UserLookAndFeel.Default;
        slider.LookAndFeel.UseDefaultLookAndFeel = true;

        var bg = surfaceBack ?? p.Surface;
        slider.BackColor = bg;
        slider.ForeColor = p.Text;
        slider.Properties.Appearance.BackColor = bg;
        slider.Properties.Appearance.ForeColor = p.Text;
        slider.Properties.Appearance.Options.UseBackColor = true;
        slider.Properties.Appearance.Options.UseForeColor = true;
    }
}
