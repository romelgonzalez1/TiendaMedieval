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

        /// <summary>Recién soltado: todavía cae o no se sabe dónde quedó.</summary>
        public bool IsSettling => settling;
        /// <summary>Está tirado en el suelo (o cayendo): ni en estante, ni en mano, ni con un cliente.</summary>
        public bool IsLoose => Shelf == null && !IsHeld && !IsTaken;

        Rigidbody body;
        Collider col;
        bool settling;      // soltado y cayendo: al quedar quieto se revisa si cayó sobre un estante
        float restTimer;    // segundos seguidos casi sin moverse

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
            if (FindShelfBelow(halfHeight + 0.1f, out _, out var shelf))
            {
                Shelf = shelf;
                body.isKinematic = true;
            }
        }

        void Update()
        {
            // Cayó fuera del mapa: vuelve a su caja.
            if (!IsHeld && !IsTaken && transform.position.y < -2f)
            {
                var crate = ShopManager.Instance != null ? ShopManager.Instance.CrateFor(data) : null;
                if (crate != null) crate.Return(this);
                else Destroy(gameObject);
                return;
            }

            if (!settling || IsHeld || body.isKinematic) return;

            // Espera a que deje de moverse (o se duerma) antes de revisar si quedó sobre un estante.
            bool still = body.linearVelocity.sqrMagnitude < 0.0025f && body.angularVelocity.sqrMagnitude < 0.0025f;
            restTimer = still ? restTimer + Time.deltaTime : 0f;
            if (restTimer >= 0.3f || body.IsSleeping()) SettleOnShelf();
        }

        /// <summary>Raycast hacia abajo (sin el propio collider) buscando un estante.</summary>
        bool FindShelfBelow(float distance, out RaycastHit hit, out ShelfSurface shelf)
        {
            shelf = null;
            bool wasEnabled = col != null && col.enabled;
            if (wasEnabled) col.enabled = false;
            bool found = Physics.Raycast(transform.position, Vector3.down, out hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out shelf);
            if (wasEnabled) col.enabled = true;
            return found;
        }

        /// <summary>
        /// Al quedar quieto sobre un estante (o sobre otro producto de ese estante) se acomoda en el hueco
        /// libre más cercano y queda en venta. Si el estante está lleno, vuelve a su caja.
        /// </summary>
        void SettleOnShelf()
        {
            settling = false;
            restTimer = 0f;
            if (data == null) return;

            if (!FindShelfBelow(data.size.y * 0.5f + 0.15f, out var hit, out var shelf))
            {
                var below = hit.collider != null ? hit.collider.GetComponentInParent<Product>() : null;
                shelf = below != null ? below.Shelf : null;
                if (shelf == null) return; // queda en el suelo
            }

            if (FindFreeSpot(shelf, out var position))
            {
                transform.SetPositionAndRotation(position, shelf.ProductRotation());
                Shelf = shelf;
                body.isKinematic = true;
                return;
            }

            var shop = ShopManager.Instance;
            var crate = shop != null ? shop.CrateFor(data) : null;
            if (crate == null) return;
            crate.Return(this);
            shop.Notify("El estante está lleno: volvió a su caja");
        }

        /// <summary>Busca a lo largo del estante, desde donde cayó hacia los lados, un sitio donde quepa.</summary>
        bool FindFreeSpot(ShelfSurface shelf, out Vector3 position)
        {
            const float step = 0.1f;
            var rotation = shelf.ProductRotation();
            Vector3 along = rotation * Vector3.right, depth = rotation * Vector3.forward;
            var bounds = shelf.GetComponent<Collider>().bounds;
            var half = data.size * 0.5f;
            float maxAlong = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(bounds.extents, along)) - half.x);
            float maxDepth = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(bounds.extents, depth)) - half.z);
            var offset = transform.position - bounds.center;
            float a0 = Mathf.Clamp(Vector3.Dot(offset, along), -maxAlong, maxAlong);
            float d = Mathf.Clamp(Vector3.Dot(offset, depth), -maxDepth, maxDepth);
            var origin = new Vector3(bounds.center.x, bounds.max.y + half.y + 0.002f, bounds.center.z) + depth * d;

            position = default;
            bool found = false;
            col.enabled = false; // para no chocar consigo mismo
            for (int i = 0; !found && i * step <= maxAlong * 2f; i++)
                for (int sign = 1; !found && sign >= -1; sign -= 2)
                {
                    float a = a0 + sign * i * step;
                    if (Mathf.Abs(a) > maxAlong + 0.001f) continue;
                    position = origin + along * a;
                    found = !Physics.CheckBox(position + Vector3.up * 0.01f, half * 0.95f, rotation,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                }
            col.enabled = true;
            return found;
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
            settling = true;
            restTimer = 0f;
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
            settling = false;
            var shop = ShopManager.Instance;
            transform.SetParent(shop != null ? shop.productsRoot : null, true);
            col.enabled = true;
        }
    }
}
