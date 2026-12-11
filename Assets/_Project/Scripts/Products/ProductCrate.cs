using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>Caja del almacén: sacar un producto cuesta su precio de costo; devolverlo lo reembolsa.</summary>
    public class ProductCrate : MonoBehaviour
    {
        public ProductData data;

        public Product Buy(ShopManager shop, Transform holder)
        {
            if (!shop.TrySpend(data.cost))
            {
                shop.Notify("No tienes monedas suficientes");
                return null;
            }
            return Product.Create(data, holder.position, holder.rotation);
        }

        public void ReturnProduct(ShopManager shop, Product product)
        {
            shop.Refund(data.cost);
            Destroy(product.gameObject);
        }
    }
}
