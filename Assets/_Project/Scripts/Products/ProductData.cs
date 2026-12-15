using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>Datos fijos de un tipo de producto (lo que dice el libro de cuentas).</summary>
    [CreateAssetMenu(menuName = "Tienda/Producto", fileName = "Producto")]
    public class ProductData : ScriptableObject
    {
        public string displayName = "Producto";
        [Tooltip("Categoría que buscan los clientes: Armas, Armaduras, Flechas...")]
        public string category = "Armas";
        [Min(0)] public int cost = 10;
        [Min(1)] public int marketValue = 20;

        [Tooltip("Tamaño del producto. El eje X es el largo (va a lo largo del estante).")]
        public Vector3 size = new Vector3(0.3f, 0.3f, 0.3f);
        [Tooltip("Prefab que se crea al sacar el producto de una caja.")]
        public Product prefab;
    }
}
