using System.Collections.Frozen;
using System.Globalization;
using Radzen;

namespace Envanex.Web.Components.DataGrid;

/// <summary>
/// Radzen's own texts in Turkish, whatever the thread's culture is: the ones that the pages can show, or a
/// screen reader can read out. Radzen brings no Turkish, and a text that is not here appears in English.
/// </summary>
public sealed class TurkishRadzenTexts : ILocalizer
{
    private static readonly FrozenDictionary<string, string> Texts = new Dictionary<string, string>
    {
        ["DataGrid_EmptyText"] = "Kayıt yok.",
        ["Pager_NavigationAriaLabel"] = "Sayfalar",
        ["Pager_FirstPageTitle"] = "İlk sayfa",
        ["Pager_FirstPageAriaLabel"] = "İlk sayfaya git",
        ["Pager_PrevPageTitle"] = "Önceki sayfa",
        ["Pager_PrevPageAriaLabel"] = "Önceki sayfaya git",
        ["Pager_NextPageTitle"] = "Sonraki sayfa",
        ["Pager_NextPageAriaLabel"] = "Sonraki sayfaya git",
        ["Pager_LastPageTitle"] = "Son sayfa",
        ["Pager_LastPageAriaLabel"] = "Son sayfaya git",
        ["Pager_PageTitleFormat"] = "Sayfa {0}",
        ["Pager_PageAriaLabelFormat"] = "{0}. sayfaya git",
        ["Pager_PageSizeText"] = "satır, her sayfada",
        ["Pager_PagingSummaryFormat"] = "Sayfa {0} / {1} ({2} kayıt)",
    }.ToFrozenDictionary();

    public string? Get(string key, CultureInfo culture) => Texts.GetValueOrDefault(key);
}
