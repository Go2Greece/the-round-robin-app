namespace TheRoundRobin.Web.Models;

/// <summary>Everything on the site that is a business decision: price, vendors, contact. Set in appsettings.json.</summary>
public class SiteSettings
{
    public string Publisher { get; set; } = "";
    public string PublisherUrl { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public string GooglePlayUrl { get; set; } = "";
    public string Currency { get; set; } = "\u20ac";
    public decimal StandardMonthly { get; set; }
    public int VendorsIncluded { get; set; }
    public decimal AdditionalVendorMonthly { get; set; }
    public int TrialDays { get; set; }
    public List<string> Vendors { get; set; } = new();

    /// <summary>Monthly price for a number of vendors.</summary>
    public decimal MonthlyFor(int vendors) =>
        StandardMonthly + Math.Max(0, vendors - VendorsIncluded) * AdditionalVendorMonthly;

    public string Money(decimal amount) =>
        Currency + (amount == Math.Floor(amount) ? amount.ToString("0") : amount.ToString("0.00"));
}
