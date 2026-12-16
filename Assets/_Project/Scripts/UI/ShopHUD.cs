using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>
    /// Interfaz de depuración del prototipo gris (IMGUI, sin assets).
    /// Los textos se guardan y solo se rehacen cuando cambian sus números, para no crear basura cada frame.
    /// En la fase 2 se reemplaza por la interfaz de pergamino y madera.
    /// </summary>
    [NoAutoStaticsCleanup] // Sus campos static son colores fijos.
    public class ShopHUD : MonoBehaviour
    {
        public PlayerInteractor interactor;
        public Camera cam;
        [Tooltip("Distancia máxima para ver las etiquetas de precio.")]
        public float priceTagDistance = 7f;

        const float ReferenceHeight = 1080f;
        const string ControlsText =
            "WASD moverse · Shift correr · E interactuar · Rueda o Z/X precio (Shift = ±5) · Esc soltar el mouse";
        const string MorningText =
            "Mañana: coloca productos y ajusta precios. Abre la puerta (E) cuando estés listo.";

        // Bandas de precio según precio / valor de mercado (ver Customer.MinFairLimit, MaxFairLimit, DoubtMargin).
        const string BandAll = "Todos compran";
        const string BandSome = "Algunos dudan";
        const string BandMany = "Muchos se van";
        const string BandAngry = "Se quejan y se van";
        static readonly string[] BandTexts = { BandAll, BandSome, BandMany, BandAngry };
        static readonly Color[] BandColors =
        {
            new Color(0.5f, 1f, 0.5f),
            new Color(1f, 0.85f, 0.3f),
            new Color(1f, 0.6f, 0.25f),
            new Color(1f, 0.4f, 0.35f),
        };
        static readonly Color Gold = new Color(1f, 0.85f, 0.2f);
        static readonly Color Faded = new Color(1f, 1f, 1f, 0.75f);

        GUIStyle text, small, title, centered, bubble, tagStyle, button;
        float scale;

        // Textos guardados y la "llave" con la que se armaron.
        readonly string[] numbers = new string[1000];
        string topLine, coinsLine;
        int topKey = int.MinValue, coinsKey = int.MinValue;

        // Ficha del producto: cada valor de la llave en su propio campo.
        readonly string[] cardLines = new string[7];
        ProductData cardData;
        int cardPrice = int.MinValue, cardSold, cardShelves, cardCrates, cardYesterday, cardBand;

        // Noche: resumen, filas del pedido, totales y botón.
        readonly StringBuilder sb = new StringBuilder(512);
        string summaryText, summaryTitle;
        DayStats summaryStats;
        int summaryDay = int.MinValue;
        string[] rowLines;
        int[] rowKeys;
        string totalLine, afterLine, confirmLine;
        int totalKey = int.MinValue, totalCoinsKey = int.MinValue, confirmDay = int.MinValue;

        void Awake() => useGUILayout = false; // No usamos GUILayout: se salta el pase de Layout.

        void OnGUI()
        {
            var shop = ShopManager.Instance;
            if (shop == null || cam == null || interactor == null) return;
            bool night = shop.Phase == DayPhase.Summary;
            // Fuera de la noche no hay botones: solo hace falta pintar (OnGUI se llama por cada evento).
            if (!night && Event.current.type != EventType.Repaint) return;
            CreateStyles();

            scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = ReferenceHeight;

            if (night)
            {
                DrawTopBar(shop);
                DrawNight(shop, width, height);
                return;
            }

            DrawPriceTags(shop);
            DrawCustomerBubbles(shop);
            DrawTopBar(shop);

            Shadowed(new Rect(width / 2f - 20f, height / 2f - 22f, 40f, 40f), "+", centered, Color.white);
            DrawProductCard(shop, width);

            if (!string.IsNullOrEmpty(interactor.Hint))
                Shadowed(new Rect(0f, height * 0.58f, width, 40f), interactor.Hint, centered, Color.white);

            if (shop.ToastTime > 0f)
                Shadowed(new Rect(0f, 90f, width, 50f), shop.Toast, centered, new Color(1f, 0.9f, 0.5f));

            if (shop.Phase == DayPhase.Morning)
                Shadowed(new Rect(0f, height - 170f, width, 40f), MorningText, centered, new Color(1f, 0.95f, 0.8f));

            if (Cursor.lockState != CursorLockMode.Locked)
                Shadowed(new Rect(0f, height / 2f + 40f, width, 40f), "Haz clic para controlar", centered, Color.yellow);

            Shadowed(new Rect(20f, height - 50f, width - 40f, 30f), ControlsText, text, Faded);
        }

        // ---------- Partes de la interfaz ----------

        void DrawTopBar(ShopManager shop)
        {
            int seconds = Mathf.CeilToInt(shop.TimeLeft);
            int key = shop.Day * 100000 + (int)shop.Phase * 10000 + seconds;
            if (key != topKey)
            {
                topKey = key;
                string phase = shop.Phase switch
                {
                    DayPhase.Morning => "Mañana",
                    DayPhase.Open => $"Abierto  {seconds / 60}:{seconds % 60:00}",
                    DayPhase.Closing => "Cerrando: atiende a los últimos clientes",
                    _ => "Noche",
                };
                topLine = $"Día {shop.Day} · {phase}";
            }
            if (shop.Coins != coinsKey)
            {
                coinsKey = shop.Coins;
                coinsLine = "Monedas: " + shop.Coins;
            }

            GUI.Box(new Rect(10f, 10f, 560f, 70f), GUIContent.none);
            Shadowed(new Rect(25f, 18f, 540f, 30f), topLine, title, Color.white);
            Shadowed(new Rect(25f, 48f, 540f, 30f), coinsLine, text, Gold);
        }

        void DrawProductCard(ShopManager shop, float width)
        {
            var data = interactor.LookedData;
            if (data == null) return;

            int price = shop.GetPrice(data);
            shop.Stats.soldByProduct.TryGetValue(data, out int soldToday);
            int onShelves = shop.CountOnShelves(data);
            int inCrates = shop.CountInCrates(data);
            int band = Band(price / (float)data.marketValue);
            int yesterday = -1; // -1 = no hay día anterior
            var last = shop.LastDay;
            if (last != null) last.soldByProduct.TryGetValue(data, out yesterday);
            if (data != cardData || price != cardPrice || soldToday != cardSold || onShelves != cardShelves
                || inCrates != cardCrates || yesterday != cardYesterday || band != cardBand)
            {
                cardData = data;
                cardPrice = price;
                cardSold = soldToday;
                cardShelves = onShelves;
                cardCrates = inCrates;
                cardYesterday = yesterday;
                cardBand = band;
                int percent = Mathf.RoundToInt((price / (float)data.marketValue - 1f) * 100f);
                cardLines[0] = $"{data.displayName}  ({data.category})";
                cardLines[1] = $"Costo: {data.cost}    Valor de mercado: {data.marketValue}";
                cardLines[2] = $"Tu precio: {price}   ({(percent >= 0 ? "+" : "")}{percent}% vs mercado)";
                cardLines[3] = $"Ganancia por venta: {price - data.cost}";
                cardLines[4] = $"En estantes: {onShelves}    En cajas: {inCrates}";
                cardLines[5] = BandTexts[band];
                cardLines[6] = $"Vendidos hoy: {soldToday}    Ayer: {(last == null ? "—" : yesterday.ToString())}";
            }

            var rect = new Rect(width - 410f, 10f, 400f, 300f);
            GUI.Box(rect, GUIContent.none);
            float x = rect.x + 15f, y = rect.y + 10f, w = rect.width - 30f;
            Shadowed(new Rect(x, y, w, 32f), cardLines[0], title, Color.white);
            Shadowed(new Rect(x, y + 40f, w, 34f), cardLines[1], text, Color.white);
            Shadowed(new Rect(x, y + 72f, w, 34f), cardLines[2], text, BandColors[band]);
            Shadowed(new Rect(x, y + 104f, w, 34f), cardLines[5], text, BandColors[band]);
            Shadowed(new Rect(x, y + 136f, w, 34f), cardLines[3], text, Color.white);
            Shadowed(new Rect(x, y + 168f, w, 34f), cardLines[4], text, Color.white);
            Shadowed(new Rect(x, y + 200f, w, 34f), cardLines[6], text, Color.white);
            Shadowed(new Rect(x, y + 248f, w, 34f), "Rueda o Z/X: cambiar precio", text, Faded);
        }

        void DrawPriceTags(ShopManager shop)
        {
            var camPos = cam.transform.position;
            float maxSqr = priceTagDistance * priceTagDistance;
            var all = Product.All;
            for (int i = 0; i < all.Count; i++)
            {
                var product = all[i];
                if (product.Shelf == null || product.data == null) continue;
                var worldPos = product.transform.position + Vector3.up * (product.data.size.y * 0.5f + 0.12f);
                if ((worldPos - camPos).sqrMagnitude > maxSqr) continue;
                if (!ToGui(worldPos, out var gui)) continue;

                int price = shop.GetPrice(product.data);
                Shadowed(new Rect(gui.x - 40f, gui.y - 14f, 80f, 28f), Number(price), tagStyle,
                    BandColors[Band(price / (float)product.data.marketValue)]);
            }
        }

        void DrawCustomerBubbles(ShopManager shop)
        {
            var camPos = cam.transform.position;
            var customers = shop.Customers;
            for (int i = 0; i < customers.Count; i++)
            {
                var customer = customers[i];
                if (customer == null || customer.Type == null) continue;
                var head = customer.transform.position + Vector3.up * 1.25f;
                // No mostrar el globo de un cliente que está detrás de una pared.
                if (Physics.Linecast(camPos, head, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (!ToGui(head, out var gui)) continue;
                Shadowed(new Rect(gui.x - 60f, gui.y, 120f, 24f), customer.Type.displayName, tagStyle, Faded);
                if (customer.BubbleTime > 0f)
                    Shadowed(new Rect(gui.x - 60f, gui.y - 50f, 120f, 50f), customer.Bubble, bubble, customer.BubbleColor);
            }
        }

        /// <summary>Resumen del día (izquierda) y pedido para mañana (derecha). Aquí el mouse está libre.</summary>
        void DrawNight(ShopManager shop, float width, float height)
        {
            var stats = shop.LastDay ?? shop.Stats;
            const float boxHeight = 700f;
            float top = height / 2f - boxHeight / 2f;

            // --- Resumen (el texto se rehace solo si cambia el resumen o el día) ---
            var left = new Rect(width / 2f - 620f, top, 580f, boxHeight);
            GUI.Box(left, GUIContent.none);
            GUI.Box(left, GUIContent.none);
            if (summaryText == null || !ReferenceEquals(stats, summaryStats) || shop.Day != summaryDay)
            {
                summaryStats = stats;
                summaryDay = shop.Day;
                BuildSummary(stats);
                summaryText = sb.ToString();
                summaryTitle = "Fin del día " + shop.Day;
            }

            float x = left.x + 25f, w = left.width - 50f;
            Shadowed(new Rect(x, left.y + 20f, w, 40f), summaryTitle, title, new Color(1f, 0.85f, 0.4f));
            Shadowed(new Rect(x, left.y + 70f, w, boxHeight - 80f), summaryText, small, Color.white);

            // --- Pedido ---
            var right = new Rect(width / 2f + 20f, top, 600f, boxHeight);
            GUI.Box(right, GUIContent.none);
            GUI.Box(right, GUIContent.none);
            x = right.x + 25f;
            w = right.width - 50f;
            Shadowed(new Rect(x, right.y + 20f, w, 40f), "Pedido para mañana", title, new Color(1f, 0.85f, 0.4f));
            Shadowed(new Rect(x, right.y + 58f, w, 34f), "Llega en la mañana a las cajas del almacén", text, Faded);

            var catalog = shop.catalog;
            if (rowLines == null || rowLines.Length != catalog.Length)
            {
                rowLines = new string[catalog.Length];
                rowKeys = new int[catalog.Length];
                for (int i = 0; i < rowKeys.Length; i++) rowKeys[i] = int.MinValue;
            }

            float rowY = right.y + 100f;
            for (int i = 0; i < catalog.Length; i++)
            {
                var product = catalog[i];
                int amount = shop.GetOrder(product);
                int have = shop.CountTotal(product);
                if (rowKeys[i] != have)
                {
                    rowKeys[i] = have;
                    rowLines[i] = $"Costo {product.cost} · Tienes {have}";
                }
                Shadowed(new Rect(x, rowY - 4f, 300f, 40f), product.displayName, title, Color.white);
                Shadowed(new Rect(x, rowY + 34f, 300f, 34f), rowLines[i], text, Faded);

                GUI.enabled = amount > 0;
                if (GUI.Button(new Rect(x + 310f, rowY + 8f, 50f, 46f), "-", button)) shop.ChangeOrder(product, -1);
                GUI.enabled = true;
                Shadowed(new Rect(x + 360f, rowY + 8f, 60f, 46f), Number(amount), centered, Color.white);
                GUI.enabled = shop.CanAddToOrder(product);
                if (GUI.Button(new Rect(x + 420f, rowY + 8f, 50f, 46f), "+", button)) shop.ChangeOrder(product, 1);
                GUI.enabled = true;
                Shadowed(new Rect(x + 475f, rowY + 8f, 80f, 46f), Number(amount * product.cost), centered, Gold);
                rowY += 80f;
            }

            int total = shop.OrderTotal();
            if (total != totalKey || shop.Coins != totalCoinsKey)
            {
                totalKey = total;
                totalCoinsKey = shop.Coins;
                totalLine = "Total del pedido: " + Number(total);
                afterLine = "Monedas después del pedido: " + (shop.Coins - total);
            }
            Shadowed(new Rect(x, rowY + 6f, w, 40f), totalLine, title, Gold);
            Shadowed(new Rect(x, rowY + 46f, w, 34f), afterLine, text, Color.white);

            if (shop.Day != confirmDay)
            {
                confirmDay = shop.Day;
                confirmLine = $"Confirmar y empezar el día {shop.Day + 1}  (Enter)";
            }
            if (GUI.Button(new Rect(x, right.yMax - 90f, w, 60f), confirmLine, button))
                shop.ConfirmOrderAndStartNextDay();
        }

        /// <summary>Arma en sb el texto del resumen del día.</summary>
        void BuildSummary(DayStats stats)
        {
            sb.Clear();
            if (stats.soldOut) sb.AppendLine("¡Vendiste todo!");
            sb.Append("Ventas: ").Append(stats.sales).AppendLine();
            sb.Append("Ingresos: +").Append(stats.revenue).AppendLine();
            sb.Append("Costo de lo vendido: -").Append(stats.costOfSold).AppendLine();
            sb.Append("Ganancia: ").Append(stats.Profit).AppendLine();
            if (stats.orderCost > 0) sb.Append("Pagaste anoche por mercancía: ").Append(stats.orderCost).AppendLine();
            sb.AppendLine();
            sb.AppendLine("Clientes:");
            sb.Append("   Contentos ($): ").Append(stats.happy).AppendLine();
            sb.Append("   Dudaron y compraron (?): ").Append(stats.doubtful).AppendLine();
            sb.Append("   Dudaron y se fueron (...): ").Append(stats.walkedAway).AppendLine();
            sb.Append("   Se quejaron del precio (!!): ").Append(stats.angry).AppendLine();
            sb.Append("   No encontraron lo que buscaban (X): ").Append(stats.noStock).AppendLine();

            if (stats.rejectedByProduct.Count > 0)
            {
                sb.AppendLine().Append("No compraron por el precio: ");
                bool first = true;
                foreach (var pair in stats.rejectedByProduct)
                {
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(pair.Key.displayName).Append(" x").Append(pair.Value);
                }
                sb.AppendLine();
            }
            if (stats.noStockByType.Count > 0)
            {
                sb.AppendLine().Append("Buscaron y no había: ");
                bool first = true;
                foreach (var pair in stats.noStockByType)
                {
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(pair.Key.displayName).Append(" x").Append(pair.Value);
                }
                sb.AppendLine();
            }

            sb.AppendLine().Append("Vendidos: ");
            if (stats.soldByProduct.Count == 0) sb.Append("nada");
            bool firstSold = true;
            foreach (var pair in stats.soldByProduct)
            {
                if (!firstSold) sb.Append(", ");
                firstSold = false;
                sb.Append(pair.Key.displayName).Append(" x").Append(pair.Value);
            }
        }

        // ---------- Utilidades ----------

        string Number(int value)
        {
            if (value < 0 || value >= numbers.Length) return value.ToString();
            return numbers[value] ??= value.ToString();
        }

        /// <summary>Banda de precio 0..3 según precio / valor de mercado.</summary>
        static int Band(float ratio)
        {
            if (ratio <= Customer.MinFairLimit) return 0;
            if (ratio <= Customer.MaxFairLimit) return 1;
            if (ratio <= Customer.MaxFairLimit + Customer.DoubtMargin) return 2;
            return 3;
        }

        bool ToGui(Vector3 world, out Vector2 gui)
        {
            var screen = cam.WorldToScreenPoint(world);
            gui = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            return screen.z > 0f;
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
            small = new GUIStyle(text) { fontSize = 20 };
            title = new GUIStyle(text) { fontSize = 28, fontStyle = FontStyle.Bold };
            centered = new GUIStyle(text) { fontSize = 26, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            bubble = new GUIStyle(centered) { fontSize = 40 };
            tagStyle = new GUIStyle(centered) { fontSize = 20 };
            button = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
        }
    }
}
