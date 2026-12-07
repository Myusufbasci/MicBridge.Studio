using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Dialogs;

/// <summary>
/// Clean CRUD management dialog for <see cref="Category"/> entities with live color swatch picker
/// and icon selection.
/// </summary>
public sealed class CategoryManagerDialog : XtraForm
{
    private static readonly string[] SwatchHexes =
    {
        "#10B981", "#3B82F6", "#F59E0B", "#EF4444", "#8B5CF6", "#EC4899", "#06B6D4", "#84CC16"
    };

    private static readonly string[] IconKeys =
    {
        "music", "gamepad", "broadcast", "sparkle", "soundboard", "mic", "effects", "star", "library"
    };

    private readonly ICategoryService _categoryService;
    private readonly INotificationService _notifications;
    private readonly StudioPalette _palette;

    private GridControl _grid = null!;
    private GridView _gridView = null!;
    private TextEdit _nameEdit = null!;
    private MemoEdit _descriptionEdit = null!;
    private ColorPickEdit _colorPicker = null!;
    private ComboBoxEdit _iconCombo = null!;
    private SimpleButton _btnNew = null!;
    private SimpleButton _btnSave = null!;
    private SimpleButton _btnDelete = null!;

    private List<Category> _categories = new();
    private Category? _editingCategory;

    public bool HasChanges { get; private set; }

    public CategoryManagerDialog(
        ICategoryService categoryService,
        INotificationService notifications,
        StudioPalette palette)
    {
        _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        BuildLayout();
        Shown += async (_, _) => await LoadCategoriesAsync();
    }

    private void BuildLayout()
    {
        Text = "Kategori Yöneticisi";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(760, 480);
        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 1,
            BackColor = _palette.Background
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

        // Left: Category list grid
        var leftCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(8) };
        StudioThemeManager.StylePanelCard(leftCard, _palette);

        _grid = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_grid);
        _grid.MainView = _gridView;
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;

        _gridView.Columns.Add(new GridColumn { FieldName = nameof(Category.ColorHex), Caption = "Renk", Visible = true, VisibleIndex = 0, Width = 68 });
        _gridView.Columns.Add(new GridColumn { FieldName = nameof(Category.Name), Caption = "Kategori Adı", Visible = true, VisibleIndex = 1, Width = 175 });
        _gridView.Columns.Add(new GridColumn { FieldName = nameof(Category.IconKey), Caption = "Simge", Visible = true, VisibleIndex = 2, Width = 80 });

        StudioThemeManager.StyleGridView(_gridView, _palette);
        _gridView.RowCellStyle += OnCategoryRowCellStyle;
        _gridView.FocusedRowChanged += (_, _) => OnCategorySelected();

        leftCard.Controls.Add(_grid);
        split.Controls.Add(leftCard, 0, 0);

        // Right: Editor Card
        var rightCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(16), Margin = new Padding(12, 0, 0, 0) };
        StudioThemeManager.StylePanelCard(rightCard, _palette);

        var editorLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 10,
            BackColor = Color.Transparent
        };
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); // Title
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); // Name label
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); // Name input
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); // Desc label
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76)); // Desc input
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); // Color label
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72)); // Color picker + swatches
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); // Icon label
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); // Icon combo
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Action buttons

        var editorHeading = new LabelControl
        {
            Text = "Kategori Ayrıntıları",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold),
                ForeColor = _palette.Text
            }
        };
        editorLayout.Controls.Add(editorHeading, 0, 0);

        editorLayout.Controls.Add(CreateFieldLabel("Kategori Adı"), 0, 1);
        _nameEdit = new TextEdit { Dock = DockStyle.Top, Height = 30 };
        _nameEdit.Properties.MaxLength = 80;
        _nameEdit.Properties.NullValuePrompt = "Örn: Oyun Efektleri, Tepkiler...";
        StudioThemeManager.StyleEditor(_nameEdit, _palette);
        editorLayout.Controls.Add(_nameEdit, 0, 2);

        editorLayout.Controls.Add(CreateFieldLabel("Açıklama"), 0, 3);
        _descriptionEdit = new MemoEdit { Dock = DockStyle.Fill };
        _descriptionEdit.Properties.MaxLength = 500;
        StudioThemeManager.StyleEditor(_descriptionEdit, _palette);
        editorLayout.Controls.Add(_descriptionEdit, 0, 4);

        editorLayout.Controls.Add(CreateFieldLabel("Tema Rengi (#RRGGBB)"), 0, 5);
        var colorContainer = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        _colorPicker = new ColorPickEdit { Dock = DockStyle.Top, Height = 30, Color = _palette.Accent };
        _colorPicker.Properties.ShowWebColors = false;
        _colorPicker.Properties.ShowSystemColors = false;
        StudioThemeManager.StyleEditor(_colorPicker, _palette);

        var swatchFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 32,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0)
        };
        foreach (var hex in SwatchHexes)
        {
            var swatchColor = StudioThemeManager.Hex(hex);
            var swatch = new SimpleButton
            {
                Text = string.Empty,
                Width = 26,
                Height = 22,
                Margin = new Padding(0, 0, 6, 0),
                ToolTip = hex,
                Cursor = Cursors.Hand
            };
            StudioThemeManager.StyleButton(
                swatch,
                _palette,
                cornerRadiusLogicalPx: StudioShapeTokens.SwatchCornerRadiusPx);
            swatch.Appearance.BackColor = swatchColor;
            swatch.Appearance.BorderColor = _palette.BorderStrong;
            swatch.AppearanceHovered.BackColor = StudioPaletteTokens.Blend(Color.White, swatchColor, 0.14);
            swatch.AppearanceHovered.BorderColor = _palette.Accent;
            swatch.AppearancePressed.BackColor = StudioPaletteTokens.Blend(Color.Black, swatchColor, 0.14);
            swatch.AppearancePressed.BorderColor = _palette.Accent;
            swatch.Click += (_, _) => _colorPicker.Color = swatchColor;
            swatchFlow.Controls.Add(swatch);
        }

        colorContainer.Controls.Add(_colorPicker);
        colorContainer.Controls.Add(swatchFlow);
        editorLayout.Controls.Add(colorContainer, 0, 6);

        editorLayout.Controls.Add(CreateFieldLabel("Simge Anahtarı"), 0, 7);
        _iconCombo = new ComboBoxEdit { Dock = DockStyle.Top, Height = 30 };
        _iconCombo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _iconCombo.Properties.Items.AddRange(IconKeys);
        _iconCombo.SelectedIndex = 0;
        StudioThemeManager.StyleEditor(_iconCombo, _palette);
        editorLayout.Controls.Add(_iconCombo, 0, 8);

        // Action buttons
        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 42,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 6, 0, 0)
        };

        _btnSave = new SimpleButton { Text = "Kaydet", Width = 96, Height = 34 };
        StudioThemeManager.StyleButton(_btnSave, _palette, isPrimary: true);
        _btnSave.Click += async (_, _) => await SaveCategoryAsync();

        _btnDelete = new SimpleButton { Text = "Sil", Width = 78, Height = 34 };
        StudioThemeManager.StyleButton(_btnDelete, _palette, isDanger: true);
        _btnDelete.Click += async (_, _) => await DeleteCategoryAsync();

        _btnNew = new SimpleButton { Text = "Yeni", Width = 78, Height = 34 };
        StudioThemeManager.StyleButton(_btnNew, _palette);
        _btnNew.Click += (_, _) => StartNewCategory();

        var btnClose = new SimpleButton { Text = "Kapat", Width = 80, Height = 34 };
        StudioThemeManager.StyleButton(btnClose, _palette);
        btnClose.Click += (_, _) => Close();

        btnBar.Controls.Add(btnClose);
        btnBar.Controls.Add(_btnSave);
        btnBar.Controls.Add(_btnDelete);
        btnBar.Controls.Add(_btnNew);

        var footerHolder = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        footerHolder.Controls.Add(btnBar);
        editorLayout.Controls.Add(footerHolder, 0, 9);

        rightCard.Controls.Add(editorLayout);
        split.Controls.Add(rightCard, 1, 0);

        Controls.Add(split);
    }

    private async Task LoadCategoriesAsync(int? selectId = null)
    {
        try
        {
            var items = await _categoryService.GetAllAsync();
            _categories = items.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            _grid.DataSource = _categories;
            _gridView.RefreshData();

            if (selectId.HasValue)
            {
                var idx = _categories.FindIndex(c => c.Id == selectId.Value);
                if (idx >= 0)
                {
                    _gridView.FocusedRowHandle = _gridView.GetRowHandle(idx);
                }
            }

            OnCategorySelected();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Kategoriler Yüklenemedi", ex.Message);
        }
    }

    private void OnCategorySelected()
    {
        if (_gridView.GetFocusedRow() is not Category cat)
        {
            StartNewCategory();
            return;
        }

        _editingCategory = cat;
        _nameEdit.Text = cat.Name;
        _descriptionEdit.Text = cat.Description;
        _colorPicker.Color = StudioThemeManager.Hex(cat.ColorHex);
        _iconCombo.Text = IconKeys.Contains(cat.IconKey, StringComparer.OrdinalIgnoreCase)
            ? cat.IconKey
            : "music";
        _btnDelete.Enabled = true;
    }

    private void StartNewCategory()
    {
        _editingCategory = null;
        _nameEdit.Text = string.Empty;
        _descriptionEdit.Text = string.Empty;
        _colorPicker.Color = _palette.Accent;
        _iconCombo.SelectedIndex = 0;
        _btnDelete.Enabled = false;
        _nameEdit.Focus();
    }

    private async Task SaveCategoryAsync()
    {
        try
        {
            var hex = StudioPaletteTokens.ToHex(_colorPicker.Color);
            var icon = string.IsNullOrWhiteSpace(_iconCombo.Text) ? "music" : _iconCombo.Text.Trim();

            if (_editingCategory is null)
            {
                var created = await _categoryService.CreateAsync(new Category
                {
                    Name = _nameEdit.Text,
                    Description = _descriptionEdit.Text ?? string.Empty,
                    ColorHex = hex,
                    IconKey = icon
                });
                HasChanges = true;
                _notifications.ShowSuccess("Kategori Eklendi", $"'{created.Name}' kategorisi oluşturuldu.");
                await LoadCategoriesAsync(created.Id);
            }
            else
            {
                var updatedEntity = new Category
                {
                    Id = _editingCategory.Id,
                    CreatedAt = _editingCategory.CreatedAt,
                    Name = _nameEdit.Text,
                    Description = _descriptionEdit.Text ?? string.Empty,
                    ColorHex = hex,
                    IconKey = icon
                };
                var updated = await _categoryService.UpdateAsync(updatedEntity);
                HasChanges = true;
                _notifications.ShowSuccess("Kategori Güncellendi", $"'{updated.Name}' kaydedildi.");
                await LoadCategoriesAsync(updated.Id);
            }
        }
        catch (MicBridgeException ex)
        {
            _notifications.ShowWarning("Doğrulama Hatası", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Kategori Kaydetme Hatası", ex.Message);
        }
    }

    private async Task DeleteCategoryAsync()
    {
        if (_editingCategory is null)
        {
            return;
        }

        var confirm = StudioThemeManager.ShowMessageBox(
            this,
            $"'{_editingCategory.Name}' kategorisini silmek istediğinize emin misiniz?",
            "Kategori Sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _categoryService.DeleteAsync(_editingCategory.Id);
            HasChanges = true;
            _notifications.ShowInfo("Kategori Silindi", $"'{_editingCategory.Name}' silindi.");
            await LoadCategoriesAsync();
        }
        catch (MicBridgeException ex)
        {
            _notifications.ShowWarning("Silinemedi", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Silme Hatası", ex.Message);
        }
    }

    private void OnCategoryRowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != nameof(Category.ColorHex))
        {
            return;
        }

        if (_gridView.GetRow(e.RowHandle) is Category cat)
        {
            var swatch = StudioThemeManager.Hex(cat.ColorHex);
            e.Appearance.BackColor = swatch;
            e.Appearance.ForeColor = StudioPaletteTokens.RelativeLuminance(swatch) > 0.55
                ? Color.FromArgb(16, 16, 20)
                : Color.White;
            e.Appearance.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            e.Appearance.Options.UseBackColor = true;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
    }

    private LabelControl CreateFieldLabel(string text)
    {
        return new LabelControl
        {
            Text = text,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 8.5f),
                ForeColor = _palette.Secondary,
                TextOptions = { VAlignment = VertAlignment.Bottom }
            }
        };
    }
}
