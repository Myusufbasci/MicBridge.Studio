using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;

namespace MicBridge.UI.Forms;

/// <summary>Kategorileri ses sayılarıyla listeler; ekleme, düzenleme ve silme işlemlerini sunar.</summary>
public class CategoryManagementForm : BaseStudioForm
{
    private sealed record CategoryRow(int Id, string Name, string Description, int TrackCount);

    private readonly AppServices _services;
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();

    /// <summary>Pencere açıkken en az bir kategori değiştiyse true (kütüphane tablosunun yenilenmesi için).</summary>
    public bool Changed { get; private set; }

    public CategoryManagementForm(AppServices services)
    {
        _services = services;
        Text = "Kategoriler";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(640, 420);
        MinimumSize = new Size(560, 320);

        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.ColumnAutoWidth = true;
        _view.Columns.AddVisible(nameof(CategoryRow.Name), "Ad");
        _view.Columns.AddVisible(nameof(CategoryRow.Description), "Açıklama");
        _view.Columns.AddVisible(nameof(CategoryRow.TrackCount), "Ses Sayısı");
        _view.DoubleClick += async (_, _) =>
        {
            var hit = _view.CalcHitInfo(_grid.PointToClient(MousePosition));
            if (hit.InRow) await EditSelectedAsync();
        };

        var add = new SimpleButton { Text = "Ekle", Width = 90 };
        var edit = new SimpleButton { Text = "Düzenle", Width = 90 };
        var delete = new SimpleButton { Text = "Sil", Width = 90 };
        var close = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel, Width = 90, Dock = DockStyle.Right };
        add.Click += async (_, _) => await EditAsync(null);
        edit.Click += async (_, _) => await EditSelectedAsync();
        delete.Click += async (_, _) => await DeleteAsync(SelectedRow);
        CancelButton = close;

        var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(12) };
        add.Location = new Point(12, 12);
        edit.Location = new Point(110, 12);
        delete.Location = new Point(208, 12);
        buttons.Controls.AddRange(new Control[] { close, add, edit, delete });

        Controls.Add(_grid);
        Controls.Add(buttons);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await RunSafeAsync(LoadAsync);
    }

    private CategoryRow? SelectedRow => _view.GetFocusedRow() as CategoryRow;

    private async Task LoadAsync()
    {
        int? selectedId = SelectedRow?.Id;
        await using var scope = _services.CreateScope();
        var categories = await scope.Categories.GetAllAsync();
        var counts = (await scope.Tracks.GetAllAsync()).GroupBy(t => t.CategoryId).ToDictionary(g => g.Key, g => g.Count());

        var rows = categories.OrderBy(c => c.Name)
            .Select(c => new CategoryRow(c.Id, c.Name, c.Description ?? string.Empty, counts.GetValueOrDefault(c.Id)))
            .ToList();
        _grid.DataSource = rows;
        var match = rows.FirstOrDefault(r => r.Id == selectedId);
        if (match != null)
            _view.FocusedRowHandle = _view.FindRow(match);
    }

    private Task EditSelectedAsync()
    {
        if (SelectedRow != null) return EditAsync(SelectedRow);
        ShowInfo("Önce listeden bir kategori seçin.");
        return Task.CompletedTask;
    }

    // The dialog reopens with the user's input when the service refuses it (for example a duplicate name).
    private async Task EditAsync(CategoryRow? existing)
    {
        string name = existing?.Name ?? string.Empty;
        string? description = existing == null || existing.Description.Length == 0 ? null : existing.Description;

        while (true)
        {
            using var dialog = new CategoryEditDialog(existing == null ? "Yeni Kategori" : "Kategori Düzenle", name, description);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            name = dialog.CategoryName;
            description = dialog.Description;

            bool saved = false;
            await RunSafeAsync(async () =>
            {
                await using (var scope = _services.CreateScope())
                {
                    if (existing == null)
                    {
                        await scope.Categories.AddAsync(new Category(name, description));
                    }
                    else
                    {
                        var category = await scope.Categories.GetByIdAsync(existing.Id)
                            ?? throw new EntityNotFoundException(nameof(Category), existing.Id);
                        category.Name = name;
                        category.Description = description;
                        await scope.Categories.UpdateAsync(category);
                    }
                }
                saved = true;
                Changed = true;
                await LoadAsync();
            });
            if (saved) return;
        }
    }

    private async Task DeleteAsync(CategoryRow? row)
    {
        if (row == null)
        {
            ShowInfo("Önce listeden bir kategori seçin.");
            return;
        }

        var answer = XtraMessageBox.Show(this, $"'{row.Name}' kategorisi silinsin mi?", "Kategori Sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        await RunSafeAsync(async () =>
        {
            await using (var scope = _services.CreateScope())
                await scope.Categories.DeleteAsync(row.Id);
            Changed = true;
            await LoadAsync();
        });
    }
}
