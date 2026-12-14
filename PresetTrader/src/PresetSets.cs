namespace PresetTrader;

public class PresetSet
{
    public string? RootTpl { get; set; }

    // Overrides the handbook/flea sum, for templates that have no usable price.
    public int? PriceOverride { get; set; }

    public List<PresetAttachment>? Attachments { get; set; }
}

public class PresetAttachment
{
    public string? Slot { get; set; }
    public string? Tpl { get; set; }
}
