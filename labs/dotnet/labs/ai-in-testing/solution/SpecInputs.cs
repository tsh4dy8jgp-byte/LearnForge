public sealed record ShippingRequest(int OrderTotalCents, bool Express, bool Hazardous);

public sealed record ShippingCase(
    int OrderTotalCents,
    bool Express,
    bool Hazardous,
    int ExpectedCents,
    bool ExpectError = false);

/// <summary>Derives boundary and equivalence-class cases directly from spec/ShippingRule.txt.</summary>
public static class SpecInputs
{
    public static ShippingCase[] Derive()
    {
        // lab:begin Step 1: derive inputs from spec/ShippingRule.txt covering invalid negative total, every boundary (0, 4999, 5000, 14999, 15000), express, and hazardous.
        // lab:give return [];
        return
        [
            new(-1, false, false, 0, true),
            new(0, false, false, 900, false),
            new(4_999, false, false, 900, false),
            new(5_000, false, false, 450, false),
            new(14_999, false, false, 450, false),
            new(15_000, false, false, 0, false),
            new(15_000, true, false, 600, false),
            new(15_000, false, true, 1_200, false),
            new(20_000, true, true, 1_800, false)
        ];
        // lab:end
    }
}
