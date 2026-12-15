using UnityEngine;
using UnityEngine.InputSystem;

namespace TiendaMedieval
{
    /// <summary>
    /// Lo que el jugador mira y hace con la tecla E: tomar, colocar, soltar,
    /// sacar de las cajas, abrir o cerrar la tienda. La rueda del mouse (o Z / X) cambia precios.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera cam;
        public Transform holdPoint;
        public float reach = 3f;

        public Product Held { get; private set; }
        /// <summary>Producto del que se muestra la ficha (el que miras, el que llevas o el de la caja).</summary>
        public ProductData LookedData { get; private set; }
        public string Hint { get; private set; }

        void Update()
        {
            var shop = ShopManager.Instance;
            var keyboard = Keyboard.current;
            if (shop == null || keyboard == null) return;

            Hint = null;
            LookedData = null;

            if (shop.Phase == DayPhase.Summary)
            {
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                    shop.ConfirmOrderAndStartNextDay();
                return;
            }

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool interact = locked && keyboard.eKey.wasPressedThisFrame;
            int priceStep = locked ? ReadPriceStep(keyboard, Mouse.current) : 0;

            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool hasHit = Physics.Raycast(ray, out RaycastHit hit, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            if (Held != null) UpdateHolding(shop, hasHit, hit, interact, priceStep);
            else if (hasHit) UpdateEmptyHanded(shop, hit, interact, priceStep);
        }

        void UpdateHolding(ShopManager shop, bool hasHit, RaycastHit hit, bool interact, int priceStep)
        {
            LookedData = Held.data;
            if (priceStep != 0) shop.ChangePrice(Held.data, priceStep);

            if (hasHit)
            {
                var shelf = hit.collider.GetComponent<ShelfSurface>();
                if (shelf != null && hit.normal.y > 0.7f)
                {
                    Quaternion rotation = shelf.ProductRotation();
                    Vector3 half = Held.data.size * 0.5f;
                    Vector3 position = hit.point + Vector3.up * (half.y + 0.002f);
                    bool blocked = Physics.CheckBox(position + Vector3.up * 0.01f, half * 0.95f, rotation,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    if (blocked)
                    {
                        Hint = "No cabe aquí";
                        return;
                    }
                    Hint = "E: colocar en el estante";
                    if (interact)
                    {
                        Held.PlaceOn(shelf, position, rotation);
                        Held = null;
                    }
                    return;
                }

                var crate = hit.collider.GetComponentInParent<ProductCrate>();
                if (crate != null && crate.data == Held.data)
                {
                    Hint = "E: devolver a la caja";
                    if (interact)
                    {
                        crate.Return(Held);
                        Held = null;
                    }
                    return;
                }
            }

            Hint = "E: soltar";
            if (interact)
            {
                var product = Held;
                Held = null;
                product.Drop(holdPoint.position, holdPoint.rotation, cam.transform.forward * 1.5f);
            }
        }

        void UpdateEmptyHanded(ShopManager shop, RaycastHit hit, bool interact, int priceStep)
        {
            var product = hit.collider.GetComponentInParent<Product>();
            if (product != null)
            {
                LookedData = product.data;
                if (priceStep != 0) shop.ChangePrice(product.data, priceStep);
                if (product.ReservedBy != null)
                {
                    Hint = "Un cliente quiere este producto";
                    return;
                }
                Hint = "E: tomar";
                if (interact) PickUp(product);
                return;
            }

            var crate = hit.collider.GetComponentInParent<ProductCrate>();
            if (crate != null)
            {
                LookedData = crate.data;
                if (priceStep != 0) shop.ChangePrice(crate.data, priceStep);
                if (crate.stock <= 0)
                {
                    Hint = "Caja vacía: haz un pedido por la noche";
                    return;
                }
                Hint = crate.TakeHint;
                if (interact) PickUp(crate.Take(holdPoint, shop.productsRoot));
                return;
            }

            var door = hit.collider.GetComponentInParent<ShopDoor>();
            if (door != null)
            {
                switch (shop.Phase)
                {
                    case DayPhase.Morning:
                        Hint = "E: abrir la tienda";
                        if (interact) shop.OpenShop();
                        break;
                    case DayPhase.Open:
                        Hint = "E: cerrar la tienda antes de tiempo";
                        if (interact) shop.CloseEarly();
                        break;
                    default:
                        Hint = "Cerrando...";
                        break;
                }
            }
        }

        void PickUp(Product product)
        {
            if (product == null) return;
            Held = product;
            product.PickUp(holdPoint);
        }

        static int ReadPriceStep(Keyboard keyboard, Mouse mouse)
        {
            int step = 0;
            float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (scroll > 0.01f || keyboard.xKey.wasPressedThisFrame) step = 1;
            else if (scroll < -0.01f || keyboard.zKey.wasPressedThisFrame) step = -1;
            if (keyboard.leftShiftKey.isPressed) step *= 5;
            return step;
        }
    }
}
