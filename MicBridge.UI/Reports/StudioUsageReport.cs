using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Theme;

namespace MicBridge.UI.Reports;

/// <summary>
/// Programmatically constructed A4 DevExpress XtraReport summarizing MicBridge Studio
/// KPIs, the 12-slot Soundboard map, and the complete Audio Library inventory.
/// </summary>
public sealed class StudioUsageReport : XtraReport
{
    private const float UsableWidth = 737f;

    private static readonly Color BannerBg = StudioPaletteTokens.ParseHex("#09090B");
    private static readonly Color EmeraldAccent = StudioPaletteTokens.ParseHex("#10B981");
    private static readonly Color EmeraldDark = StudioPaletteTokens.ParseHex("#0D9668");
    private static readonly Color CardBg = StudioPaletteTokens.ParseHex("#FAF6EE");
    private static readonly Color CardBorder = StudioPaletteTokens.ParseHex("#D6CBB8");
    private static readonly Color TableHeaderBg = StudioPaletteTokens.ParseHex("#18181C");
    private static readonly Color TableAltRowBg = StudioPaletteTokens.ParseHex("#F5F3EE");
    private static readonly Color TableBorder = StudioPaletteTokens.ParseHex("#D6D3CD");
    private static readonly Color TextPrimary = StudioPaletteTokens.ParseHex("#1C1917");
    private static readonly Color TextSecondary = StudioPaletteTokens.ParseHex("#57534E");
    private static readonly Color TextMuted = StudioPaletteTokens.ParseHex("#78716C");

    public StudioUsageReport(
        StudioStatisticsDto stats,
        IReadOnlyList<AudioTrack> tracks,
        IReadOnlyList<SoundboardSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(stats);
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(slots);

        DisplayName = "MicBridge Studio — Kullanım & Envanter Raporu";
        ReportUnit = ReportUnit.HundredthsOfAnInch;
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(45, 45, 45, 45);
        Landscape = false;
        Font = new DXFont("Segoe UI", 9.5f);

        var reportHeader = BuildReportHeader(stats);
        var detailBand = BuildDetailBand(tracks, slots);
        var pageFooter = BuildPageFooter();

        Bands.AddRange(new Band[] { reportHeader, detailBand, pageFooter });
    }

    private static ReportHeaderBand BuildReportHeader(StudioStatisticsDto stats)
    {
        var band = new ReportHeaderBand
        {
            HeightF = 205f
        };

        // Dark Obsidian branded banner
        var banner = new XRPanel
        {
            LocationF = new PointF(0f, 0f),
            SizeF = new SizeF(UsableWidth, 92f),
            BackColor = BannerBg,
            Borders = BorderSide.None
        };

        var accentBar = new XRPanel
        {
            LocationF = new PointF(0f, 0f),
            SizeF = new SizeF(7f, 92f),
            BackColor = EmeraldAccent,
            Borders = BorderSide.None
        };

        var titleLabel = new XRLabel
        {
            Text = "MicBridge Studio — Kullanım & Envanter Raporu",
            LocationF = new PointF(22f, 16f),
            SizeF = new SizeF(UsableWidth - 40f, 30f),
            Font = new DXFont("Segoe UI", 16f, DXFontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent
        };

        var subtitleLabel = new XRLabel
        {
            Text = "Akıllı Ses Kartı, 12-Slot Soundboard & Ses Kütüphanesi Özet Raporu",
            LocationF = new PointF(22f, 48f),
            SizeF = new SizeF(470f, 20f),
            Font = new DXFont("Segoe UI", 9.5f),
            ForeColor = StudioPaletteTokens.ParseHex("#A1A1AA"),
            BackColor = Color.Transparent
        };

        var dateLabel = new XRLabel
        {
            Text = $"Oluşturulma: {stats.GeneratedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm}",
            LocationF = new PointF(UsableWidth - 220f, 50f),
            SizeF = new SizeF(204f, 18f),
            Font = new DXFont("Segoe UI", 8.5f, DXFontStyle.Bold),
            ForeColor = EmeraldAccent,
            BackColor = Color.Transparent,
            TextAlignment = TextAlignment.MiddleRight
        };

        banner.Controls.AddRange(new XRControl[] { accentBar, titleLabel, subtitleLabel, dateLabel });
        band.Controls.Add(banner);

        // 4 KPI Summary Cards
        const float cardY = 108f;
        const float cardGap = 11f;
        var cardWidth = (UsableWidth - (cardGap * 3f)) / 4f;
        const float cardHeight = 76f;

        var kpis = new (string Label, string Value, string Hint)[]
        {
            ("TOPLAM SES", stats.TotalTracks.ToString(), $"{stats.TotalLibrarySizeKb / 1024.0:0.0} MB kütüphane"),
            ("DOLU SLOT", $"{stats.AssignedSlots} / {stats.TotalSlots}", "Stream Deck 4×3"),
            ("TOPLAM ÇALMA", stats.TotalPlayCount.ToString("N0"), $"{stats.TotalVoicePresets} ses preseti"),
            ("KATEGORİ SAYISI", stats.TotalCategories.ToString(), $"{stats.AiGeneratedPresets} Gemini AI preset")
        };

        for (var i = 0; i < kpis.Length; i++)
        {
            var card = CreateKpiCard(
                kpis[i].Label,
                kpis[i].Value,
                kpis[i].Hint,
                new PointF(i * (cardWidth + cardGap), cardY),
                new SizeF(cardWidth, cardHeight));
            band.Controls.Add(card);
        }

        return band;
    }

    private static XRPanel CreateKpiCard(string label, string value, string hint, PointF location, SizeF size)
    {
        var panel = new XRPanel
        {
            LocationF = location,
            SizeF = size,
            BackColor = CardBg,
            BorderColor = CardBorder,
            BorderWidth = 1f,
            Borders = BorderSide.All
        };

        var topStripe = new XRPanel
        {
            LocationF = new PointF(0f, 0f),
            SizeF = new SizeF(size.Width, 3f),
            BackColor = EmeraldDark,
            Borders = BorderSide.None
        };

        var lblTitle = new XRLabel
        {
            Text = label,
            LocationF = new PointF(10f, 10f),
            SizeF = new SizeF(size.Width - 20f, 15f),
            Font = new DXFont("Segoe UI", 7.5f, DXFontStyle.Bold),
            ForeColor = TextMuted,
            BackColor = Color.Transparent
        };

        var lblValue = new XRLabel
        {
            Text = value,
            LocationF = new PointF(10f, 26f),
            SizeF = new SizeF(size.Width - 20f, 26f),
            Font = new DXFont("Segoe UI", 15f, DXFontStyle.Bold),
            ForeColor = TextPrimary,
            BackColor = Color.Transparent
        };

        var lblHint = new XRLabel
        {
            Text = hint,
            LocationF = new PointF(10f, 54f),
            SizeF = new SizeF(size.Width - 20f, 14f),
            Font = new DXFont("Segoe UI", 7.5f),
            ForeColor = TextSecondary,
            BackColor = Color.Transparent
        };

        panel.Controls.AddRange(new XRControl[] { topStripe, lblTitle, lblValue, lblHint });
        return panel;
    }

    private static DetailBand BuildDetailBand(
        IReadOnlyList<AudioTrack> tracks,
        IReadOnlyList<SoundboardSlot> slots)
    {
        var band = new DetailBand();
        float cursorY = 4f;

        // Section 1: 12-Slot Soundboard Map
        cursorY = AddSectionHeading(band, "1. 12-Slot Soundboard Haritası", cursorY);

        var orderedSlots = slots.OrderBy(s => s.SlotNumber).ToList();
        var slotTable = BuildSlotsTable(orderedSlots, cursorY);
        band.Controls.Add(slotTable);
        cursorY += slotTable.HeightF + 24f;

        // Section 2: Audio Library Inventory
        cursorY = AddSectionHeading(band, $"2. Ses Kütüphanesi Envanteri ({tracks.Count} Kayıt)", cursorY);

        var orderedTracks = tracks
            .OrderByDescending(t => t.PlayCount)
            .ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var trackTable = BuildTracksTable(orderedTracks, cursorY);
        band.Controls.Add(trackTable);
        cursorY += trackTable.HeightF + 16f;

        band.HeightF = cursorY;
        return band;
    }

    private static float AddSectionHeading(Band band, string title, float y)
    {
        var heading = new XRLabel
        {
            Text = title,
            LocationF = new PointF(0f, y),
            SizeF = new SizeF(UsableWidth, 24f),
            Font = new DXFont("Segoe UI", 11.5f, DXFontStyle.Bold),
            ForeColor = TextPrimary,
            BackColor = Color.Transparent
        };

        var rule = new XRLine
        {
            LocationF = new PointF(0f, y + 25f),
            SizeF = new SizeF(UsableWidth, 2f),
            ForeColor = EmeraldDark,
            LineWidth = 1.5f
        };

        band.Controls.AddRange(new XRControl[] { heading, rule });
        return y + 34f;
    }

    private static XRTable BuildSlotsTable(IReadOnlyList<SoundboardSlot> slots, float y)
    {
        var widths = new[] { 55f, 65f, 92f, 265f, 80f, 80f, 100f };
        var headers = new[] { "Slot #", "Kısayol", "Mobil Favori", "Atanan Ses", "Ducking", "Loop", "Ses %" };
        var alignments = new[]
        {
            TextAlignment.MiddleCenter,
            TextAlignment.MiddleCenter,
            TextAlignment.MiddleCenter,
            TextAlignment.MiddleLeft,
            TextAlignment.MiddleCenter,
            TextAlignment.MiddleCenter,
            TextAlignment.MiddleRight
        };

        var table = CreateTableShell(y, widths);
        table.BeginInit();
        table.Rows.Add(CreateHeaderRow(headers, widths, alignments));

        for (var i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            var favText = slot.MobileFavoriteShape switch
            {
                MobileFavoriteShape.Triangle => "▲ Üçgen",
                MobileFavoriteShape.Square => "■ Kare",
                MobileFavoriteShape.Star => "★ Yıldız",
                _ => "—"
            };

            var cells = new[]
            {
                $"#{slot.SlotNumber}",
                string.IsNullOrWhiteSpace(slot.HotkeyChord) ? "—" : slot.HotkeyChord,
                favText,
                slot.IsAssigned ? slot.DisplayLabel : "(Boş Slot)",
                slot.TriggersDucking ? "Açık" : "Kapalı",
                slot.Loop ? "Açık" : "Kapalı",
                $"{Math.Round(slot.Volume * 100):0}%"
            };

            var row = CreateDataRow(cells, widths, alignments, i % 2 == 1, !slot.IsAssigned);
            table.Rows.Add(row);
        }

        table.HeightF = 26f + (Math.Max(slots.Count, 1) * 23f);
        table.EndInit();
        return table;
    }

    private static XRTable BuildTracksTable(IReadOnlyList<AudioTrack> tracks, float y)
    {
        var widths = new[] { 215f, 115f, 65f, 65f, 75f, 202f };
        var headers = new[] { "Başlık", "Kategori", "Format", "Süre", "Oynatma", "Etiketler" };
        var alignments = new[]
        {
            TextAlignment.MiddleLeft,
            TextAlignment.MiddleLeft,
            TextAlignment.MiddleCenter,
            TextAlignment.MiddleCenter,
            TextAlignment.MiddleRight,
            TextAlignment.MiddleLeft
        };

        var table = CreateTableShell(y, widths);
        table.BeginInit();
        table.Rows.Add(CreateHeaderRow(headers, widths, alignments));

        if (tracks.Count == 0)
        {
            var emptyCells = new[] { "Kütüphanede kayıtlı ses bulunmuyor.", "—", "—", "00:00", "0", "—" };
            table.Rows.Add(CreateDataRow(emptyCells, widths, alignments, false, true));
            table.HeightF = 26f + 23f;
        }
        else
        {
            for (var i = 0; i < tracks.Count; i++)
            {
                var track = tracks[i];
                var duration = TimeSpan.FromSeconds(Math.Max(0, track.DurationSeconds));
                var durationText = duration.TotalHours >= 1
                    ? duration.ToString(@"hh\:mm\:ss")
                    : duration.ToString(@"mm\:ss");

                var tagsText = track.GetTagList().Count > 0
                    ? string.Join(" ", track.GetTagList().Take(5).Select(t => t.StartsWith('#') ? t : $"#{t}"))
                    : "—";

                var cells = new[]
                {
                    track.Title,
                    track.Category?.Name ?? "Genel",
                    track.Format,
                    durationText,
                    track.PlayCount.ToString("N0"),
                    tagsText
                };

                table.Rows.Add(CreateDataRow(cells, widths, alignments, i % 2 == 1, false));
            }

            table.HeightF = 26f + (tracks.Count * 23f);
        }

        table.EndInit();
        return table;
    }

    private static XRTable CreateTableShell(float y, float[] widths)
    {
        return new XRTable
        {
            LocationF = new PointF(0f, y),
            WidthF = widths.Sum(),
            Borders = BorderSide.All,
            BorderColor = TableBorder,
            BorderWidth = 0.75f
        };
    }

    private static XRTableRow CreateHeaderRow(string[] headers, float[] widths, TextAlignment[] alignments)
    {
        var row = new XRTableRow { HeightF = 26f };
        for (var i = 0; i < headers.Length; i++)
        {
            row.Cells.Add(new XRTableCell
            {
                Text = headers[i],
                WidthF = widths[i],
                BackColor = TableHeaderBg,
                ForeColor = Color.White,
                Font = new DXFont("Segoe UI", 8.5f, DXFontStyle.Bold),
                TextAlignment = alignments[i],
                Padding = new PaddingInfo(6, 6, 3, 3, 100f),
                Borders = BorderSide.All,
                BorderColor = TableHeaderBg
            });
        }

        return row;
    }

    private static XRTableRow CreateDataRow(
        string[] values,
        float[] widths,
        TextAlignment[] alignments,
        bool isAlternate,
        bool isMuted)
    {
        var row = new XRTableRow { HeightF = 23f };
        var bg = isAlternate ? TableAltRowBg : Color.White;
        var fg = isMuted ? TextMuted : TextPrimary;
        var style = isMuted ? DXFontStyle.Italic : DXFontStyle.Regular;

        for (var i = 0; i < values.Length; i++)
        {
            row.Cells.Add(new XRTableCell
            {
                Text = values[i],
                WidthF = widths[i],
                BackColor = bg,
                ForeColor = fg,
                Font = new DXFont("Segoe UI", 8.5f, style),
                TextAlignment = alignments[i],
                Padding = new PaddingInfo(6, 6, 2, 2, 100f),
                WordWrap = false
            });
        }

        return row;
    }

    private static PageFooterBand BuildPageFooter()
    {
        var band = new PageFooterBand
        {
            HeightF = 34f
        };

        var line = new XRLine
        {
            LocationF = new PointF(0f, 4f),
            SizeF = new SizeF(UsableWidth, 2f),
            ForeColor = CardBorder
        };

        var footerLeft = new XRLabel
        {
            Text = "MicBridge Studio OOP Dönem Projesi",
            LocationF = new PointF(0f, 12f),
            SizeF = new SizeF(420f, 18f),
            Font = new DXFont("Segoe UI", 8f),
            ForeColor = TextMuted,
            BackColor = Color.Transparent,
            TextAlignment = TextAlignment.MiddleLeft
        };

        var pageInfo = new XRPageInfo
        {
            PageInfo = PageInfo.NumberOfTotal,
            TextFormatString = "Sayfa {0} / {1}",
            LocationF = new PointF(UsableWidth - 160f, 12f),
            SizeF = new SizeF(160f, 18f),
            Font = new DXFont("Segoe UI", 8f, DXFontStyle.Bold),
            ForeColor = TextSecondary,
            BackColor = Color.Transparent,
            TextAlignment = TextAlignment.MiddleRight
        };

        band.Controls.AddRange(new XRControl[] { line, footerLeft, pageInfo });
        return band;
    }
}
