using CommunityToolkit.Mvvm.ComponentModel;
using LimpiezaDisco.Core;

namespace LimpiezaDisco.App.ViewModels;

public partial class CategoryItem : ObservableObject
{
    public CategoryItem(ScanResult scan)
    {
        Id = scan.Category.Id;
        Name = scan.Category.Name;
        Description = scan.Category.HonestDescription;
        Risk = scan.Category.Risk;
        Bytes = scan.Bytes;
        Paths = scan.Paths;
        IsSelected = scan.Category.SelectedByDefault && scan.Bytes > 0;
    }

    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public RiskLevel Risk { get; }
    public IReadOnlyList<CandidatePath> Paths { get; }

    public long Bytes { get; }

    public string SizeText => CleanupEngine.FormatBytes(Bytes);

    public string RiskText => Risk switch
    {
        RiskLevel.Safe => "Seguro",
        RiskLevel.Regenerable => "Se vuelve a bajar",
        RiskLevel.RequiresAdmin => "Pide admin",
        RiskLevel.OptIn => "Tú eliges",
        _ => Risk.ToString()
    };

    public Color RiskColor => Risk switch
    {
        RiskLevel.Safe => Color.FromArgb("#0F766E"),
        RiskLevel.Regenerable => Color.FromArgb("#B45309"),
        RiskLevel.RequiresAdmin => Color.FromArgb("#B91C1C"),
        _ => Color.FromArgb("#6B7280")
    };

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
