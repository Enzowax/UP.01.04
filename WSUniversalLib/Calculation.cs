using System;

namespace WSUniversalLib
{
    public class Calculation
    {
        public int GetQuantityForOrder(int categoryId, int supplierId,
            int count, float price, float discount)
        {
            if (count <= 0 || price <= 0 || float.IsNaN(price) ||
                float.IsInfinity(price) || float.IsNaN(discount) ||
                discount < 0 || discount > 100)
                return -1;

            decimal factor;
            switch (categoryId)
            {
                case 1: factor = 1.15m; break;
                case 2: factor = 1.4m; break;
                case 3: factor = 2.05m; break;
                default: return -1;
            }

            decimal loss;
            switch (supplierId)
            {
                case 1: loss = 0.003m; break;
                case 2: loss = 0.0012m; break;
                default: return -1;
            }

            if (discount == 100) return 0;
            try
            {
                decimal net = (decimal)price * (1 - (decimal)discount / 100);
                decimal total = count * net * factor / (1 - loss);
                return Math.Max(1, (int)Math.Ceiling(total));
            }
            catch (OverflowException)
            {
                return -1;
            }
        }
    }
}
