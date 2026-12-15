using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>Un producto físico en la tienda: se toma, se suelta y se coloca en estantes.</summary>
    [RequireComponent(typeof(Rigidbody))]
    [AutoStaticsCleanup]
    public partial class Product : MonoBehaviour
    {
        public ProductData data;
        [Tooltip("Malla visible del producto (hijo \"Modelo\"). Las cajas la copian como muestra.")]
        public MeshRenderer model;

        static readonly List<Product> all = new List<Product>();
        public static IReadOnlyList<Product> All => all;

        public ShelfSurface Shelf { get; private set; }
        public bool IsHeld { get; private set; }
        public Customer ReservedBy { get; private set; }
        /// <summary>Un cliente ya lo lleva al mostrador: ya no cuenta como mercancía.</summary>
        public bool IsTaken { get; private set; }

        /// <summary>Está en un estante, nadie lo tiene en la mano y ningún cliente lo apartó.</summary>
        public bool IsForSale => Shelf != null && !IsHeld && ReservedBy == null;

        Rigidbody body;
        Collider col;

        public static Product Create(ProductData data, Vector3 position, Quaternion rotation, Transform parent)
        {
            var product = Instantiate(data.prefab, position, rotation, parent);
            product.name = data.displayName;
            return product;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start()
        {
            // Productos colocados en la escena desde el editor: detectar si están sobre un estante.
            if (IsHeld || Shelf != null || ReservedBy != null) return;
            float halfHeight = data != null ? data.size.y * 0.5f : 0.1f;
            if (Physics.Raycast(transform.position, Vector3.down, out var hit, halfHeight + 0.1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out ShelfSurface shelf))
            {
                Shelf = shelf;
                body.isKinematic = true;
            }
        }

        public void PickUp(Transform holder)
        {
            IsHeld = true;
            Shelf = null;
            body.isKinematic = true;
            col.enabled = false;
            transform.SetParent(holder, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void PlaceOn(ShelfSurface shelf, Vector3 position, Quaternion rotation)
        {
            Release();
            body.isKinematic = true;
            transform.SetPositionAndRotation(position, rotation);
            Shelf = shelf;
        }

        public void Drop(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            Release();
            transform.SetPositionAndRotation(position, rotation);
            body.isKinematic = false;
            body.linearVelocity = velocity;
        }

        public bool TryReserve(Customer customer)
        {
            if (!IsForSale) return false;
            ReservedBy = customer;
            return true;
        }

        public void Unreserve(Customer customer)
        {
            if (ReservedBy == customer) ReservedBy = null;
        }

        /// <summary>El cliente lo toma del estante para llevarlo al mostrador.</summary>
        public void TakeByCustomer()
        {
            IsTaken = true;
            Shelf = null;
            body.isKinematic = true;
            col.enabled = false;
        }

        void Release()
        {
            IsHeld = false;
            var shop = ShopManager.Instance;
            transform.SetParent(shop != null ? shop.productsRoot : null, true);
            col.enabled = true;
        }
    }
}
