using System;
using System.Linq;
using System.Windows.Media.Imaging;

namespace ShoeStore.Data;

public partial class customer_order
{
    public string Articles => string.Join(", ", order_item.Select(i => i.sku));
}

public partial class product
{
    [System.Data.Entity.Core.Objects.DataClasses.EdmScalarProperty(IsNullable = false)]
    public int product_id { get; set; }
    public BitmapImage? Photo { get; internal set; }
    public long Quantity => product_stock.Sum(stock => (long)stock.quantity);
    public bool InStock => Quantity > 0;
    public bool HasDiscount => discount_pct > 0;
    public bool HasLargeDiscount => discount_pct > 15;
    public decimal FinalPrice => Math.Round(price * (100 - discount_pct) / 100, 2, MidpointRounding.AwayFromZero);
}
