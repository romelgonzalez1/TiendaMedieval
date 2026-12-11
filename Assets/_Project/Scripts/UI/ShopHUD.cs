using System.Text;
using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>
    /// Interfaz de depuración del prototipo gris (IMGUI, sin assets).
    /// En la fase 2 se reemplaza por la interfaz de pergamino y madera.
    /// </summary>
    public class ShopHUD : MonoBehaviour
    {
        public PlayerInteractor interactor;
        public Camera cam;
        [Tooltip("Distancia máxima para ver las etiquetas de precio.")]
        public float priceTagDistance = 7f;

        const float ReferenceHeight = 1080f;

        GUIStyle text, title, centered, bubble, tagStyle;
        float scale;

        void OnGUI()
        {
            var shop = ShopManager.Instance;
            if (shop == null || cam == null || interactor == null) return;
            CreateStyles();

            scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = ReferenceHeight;

            DrawPriceTags(shop);
            DrawCustomerBubbles(shop);
            DrawTopBar(shop, width);

            if (shop.Phase == DayPhase.Summary)
            {
                DrawSummary(shop, width, height);
                return;
            }

            Shadowed(new Rect(width / 2f - 20f, height / 2f - 22f, 40f, 40f), "+", centered, Color.white);
            DrawProductCard(shop, width);

            if (!string.IsNullOrEmpty(interactor.Hint))
                Shadowed(new Rect(0f, height * 0.58f, width, 40f), interactor.Hint, centered, Color.white);

            if (shop.ToastTime > 0f)
                Shadowed(new Rect(0f, 90f, width, 50f), shop.Toast, title, new Color(1f, 0.9f, 0.5f));

            if (shop.Phase == DayPhase.Morning)
                Shadowed(new Rect(0f, height - 170f, width, 40f),
                    "Mañana: coloca productos y ajusta precios. Abre la puerta (E) cuando estés listo.",
                    centered, new Color(1f, 0.95f, 0.8f));

            if (Cursor.lockState != CursorLockMode.Locked)
                Shadowed(new Rect(0f, height / 2f + 40f, width, 40f), "Haz clic para controlar", centered, Color.yellow);

            Shadowed(new Rect(20f, height - 50f, width - 40f, 30f),
                "WASD moverse · Shift correr · E interactuar · Rueda o Z/X precio (Shift = ±5) · Esc soltar el mouse",
                text, new Color(1f, 1f, 1f, 0.75f));
        }

        void DrawTopBar(ShopManager shop, float width)
        {
            GUI.Box(new Rect(10f, 10f, 560f, 70f), GUIContent.none);
            string phase = shop.Phase switch
            {
                DayPhase.Morning => "Mañana",
                DayPhase.Open => $"Abierto  {FormatTime(shop.TimeLeft)}",
                DayPhase.Closing => "Cerrando: atiende a los últimos clientes",
                _ => "Noche",
            };
            Shadowed(new Rect(25f, 18f, 540f, 30f), $"Día {shop.Day} · {phase}", title, Color.white);
            Shadowed(new Rect(25f, 48f, 540f, 30f), $"Monedas: {shop.Coins}", text, new Color(1f, 0.85f, 0.2f));
        }

        void DrawProductCard(ShopManager shop, float width)
        {
            var data = interactor.LookedData;
            if (data == null) return;

            int price = shop.GetPrice(data);
            float ratio = price / (float)data.marketValue;
            int percent = Mathf.RoundToInt((ratio - 1f) * 100f);
            shop.Stats.soldByProduct.TryGetValue(data, out int soldToday);

            var rect = new Rect(width - 390f, 10f, 380f, 230f);
            GUI.Box(rect, GUIContent.none);
            float x = rect.x + 15f, y = rect.y + 10f, w = rect.width - 30f;
            Shadowed(new Rect(x, y, w, 32f), $"{data.displayName}  ({data.category})", title, Color.white);
            Shadowed(new Rect(x, y + 40f, w, 28f), $"Costo: {data.cost}    Valor de mercado: {data.marketValue}", text, Color.white);
            Shadowed(new Rect(x, y + 72f, w, 28f), $"Tu precio: {price}   ({(percent >= 0 ? "+" : "")}{percent}% vs mercado)",
                text, RatioColor(ratio));
            Shadowed(new Rect(x, y + 104f, w, 28f), $"Ganancia por venta: {price - data.cost}", text, Color.white);
            Shadowed(new Rect(x, y + 136f, w, 28f), $"Vendidos hoy: {soldToday}", text, Color.white);
            Shadowed(new Rect(x, y + 176f, w, 28f), "Rueda o Z/X: cambiar precio", text, new Color(1f, 1f, 1f, 0.7f));
        }

        void DrawPriceTags(ShopManager shop)
        {
            var camPos = cam.transform.position;
            foreach (var product in Product.All)
            {
                if (product.Shelf == null || product.data == null) continue;
                var worldPos = product.transform.position + Vector3.up * (product.data.size.y * 0.5f + 0.12f);
                if ((worldPos - camPos).sqrMagnitude > priceTagDistance * priceTagDistance) continue;
                if (!ToGui(worldPos, out var gui)) continue;

                int price = shop.GetPrice(product.data);
                var color = RatioColor(price / (float)product.data.marketValue);
                Shadowed(new Rect(gui.x - 40f, gui.y - 14f, 80f, 28f), price.ToString(), tagStyle, color);
            }
        }

        void DrawCustomerBubbles(ShopManager shop)
        {
            foreach (var customer in shop.Customers)
            {
                if (customer == null) continue;
                if (!ToGui(customer.transform.position + Vector3.up * 1.25f, out var gui)) continue;
                Shadowed(new Rect(gui.x - 60f, gui.y, 120f, 24f), customer.Type.name, tagStyle, new Color(1f, 1f, 1f, 0.8f));
                if (customer.BubbleTime > 0f)
                    Shadowed(new Rect(gui.x - 60f, gui.y - 50f, 120f, 50f), customer.Bubble, bubble, customer.BubbleColor);
            }
        }

        void DrawSummary(ShopManager shop, float width, float height)
        {
            var stats = shop.LastDay ?? shop.Stats;
            var rect = new Rect(width / 2f - 330f, height / 2f - 280f, 660f, 560f);
            GUI.Box(rect, GUIContent.none);
            GUI.Box(rect, GUIContent.none);

            var sb = new StringBuilder();
            sb.AppendLine($"Ventas: {stats.sales}");
            sb.AppendLine($"Ingresos: +{stats.revenue}");
            sb.AppendLine($"Gastado en mercancía: {stats.spent}");
            sb.AppendLine($"Ganancia del día: {stats.Profit}");
            sb.AppendLine($"Monedas: {shop.Coins}");
            sb.AppendLine();
            sb.AppendLine("Clientes:");
            sb.AppendLine($"   Contentos ($): {stats.happy}");
            sb.AppendLine($"   Dudaron y compraron (?): {stats.doubtful}");
            sb.AppendLine($"   Dudaron y se fueron (...): {stats.walkedAway}");
            sb.AppendLine($"   Se quejaron del precio (!!): {stats.angry}");
            sb.AppendLine($"   No encontraron lo que buscaban (X): {stats.noStock}");
            sb.AppendLine();
            sb.Append("Vendidos: ");
            if (stats.soldByProduct.Count == 0) sb.Append("nada");
            foreach (var pair in stats.soldByProduct) sb.Append($"{pair.Key.displayName} x{pair.Value}   ");

            float x = rect.x + 30f, w = rect.width - 60f;
            Shadowed(new Rect(x, rect.y + 20f, w, 40f), $"Fin del día {shop.Day}", title, new Color(1f, 0.85f, 0.4f));
            Shadowed(new Rect(x, rect.y + 70f, w, 400f), sb.ToString(), text, Color.white);
            Shadowed(new Rect(x, rect.yMax - 60f, w, 40f), $"Pulsa E o Enter para empezar el día {shop.Day + 1}",
                centered, Color.yellow);
        }

        // ---------- Utilidades ----------

        static Color RatioColor(float ratio)
        {
            if (ratio <= Customer.FairLimit) return new Color(0.5f, 1f, 0.5f);
            if (ratio <= Customer.DoubtLimit) return new Color(1f, 0.85f, 0.3f);
            return new Color(1f, 0.4f, 0.35f);
        }

        bool ToGui(Vector3 world, out Vector2 gui)
        {
            var screen = cam.WorldToScreenPoint(world);
            gui = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            return screen.z > 0f;
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }

        static void Shadowed(Rect rect, string content, GUIStyle style, Color color)
        {
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.8f * color.a);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), content, style);
            style.normal.textColor = color;
            GUI.Label(rect, content, style);
            style.normal.textColor = old;
        }

        void CreateStyles()
        {
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true };
            title = new GUIStyle(text) { fontSize = 28, fontStyle = FontStyle.Bold };
            centered = new GUIStyle(text) { fontSize = 26, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            bubble = new GUIStyle(centered) { fontSize = 40 };
            tagStyle = new GUIStyle(centered) { fontSize = 20 };
        }
    }
}
