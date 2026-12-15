using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>Tipo de cliente (guerrero, arquero...): qué categorías busca y de qué color es.</summary>
    [CreateAssetMenu(menuName = "Tienda/Tipo de cliente", fileName = "TipoCliente")]
    public class CustomerTypeData : ScriptableObject
    {
        public string displayName = "Cliente";
        public Material material;
        [Tooltip("Categorías que busca. Vacío = le sirve cualquier producto.")]
        public string[] wantedCategories = new string[0];

        public bool Wants(ProductData product) =>
            wantedCategories == null || wantedCategories.Length == 0
            || System.Array.IndexOf(wantedCategories, product.category) >= 0;
    }
}
