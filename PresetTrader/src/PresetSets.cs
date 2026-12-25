namespace PresetTrader;

public class PresetSet
{
    public string? RootTpl { get; set; }

    // Overrides the computed price sum whenever set; zero fails the price check.
    public int? PriceOverride { get; set; }

    public List<PresetAttachment>? Attachments { get; set; }
}

public class PresetAttachment
{
    public string? Slot { get; set; }
    public string? Tpl { get; set; }
}
