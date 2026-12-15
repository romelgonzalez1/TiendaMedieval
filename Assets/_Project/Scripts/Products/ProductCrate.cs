using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>
    /// Caja del almacén con unidades limitadas. Se llena con el pedido de la noche.
    /// Muestra encima una copia del producto mientras le quede stock.
    /// </summary>
    public class ProductCrate : MonoBehaviour
    {
        public ProductData data;
        [Min(0)] public int stock = 3;
        [Tooltip("Hijo con MeshFilter y MeshRenderer que muestra qué hay en la caja.")]
        public Transform sample;

        /// <summary>Texto de ayuda ya armado (se rehace solo cuando cambia el stock).</summary>
        public string TakeHint { get; private set; }

        void Awake() => RefreshSample();

        public Product Take(Transform holder, Transform parent)
        {
            if (stock <= 0) return null;
            stock--;
            RefreshSample();
            return Product.Create(data, holder.position, holder.rotation, parent);
        }

        public void Return(Product product)
        {
            stock++;
            Destroy(product.gameObject);
            RefreshSample();
        }

        public void Deliver(int amount)
        {
            stock += amount;
            RefreshSample();
        }

        /// <summary>Copia la malla del producto en la muestra. También lo usa el constructor de la escena.</summary>
        public void RefreshSample()
        {
            if (data == null) return;
            TakeHint = $"E: sacar {data.displayName} (quedan {stock})";
            if (sample == null || data.prefab == null || data.prefab.model == null) return;

            var model = data.prefab.model;
            sample.GetComponent<MeshFilter>().sharedMesh = model.GetComponent<MeshFilter>().sharedMesh;
            sample.GetComponent<MeshRenderer>().sharedMaterial = model.sharedMaterial;
            sample.localScale = model.transform.localScale;
            sample.localPosition = new Vector3(0f, 0.61f + data.size.y * 0.5f, 0f);
            sample.gameObject.SetActive(stock > 0);
        }
    }
}
