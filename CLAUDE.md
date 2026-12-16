# Tienda medieval de fantasía: contexto para Claude Code

Responde siempre en español. Romel es nuevo en 3D y en Unity: explica lo justo, en pasos claros, y pregunta antes de instalar programas o borrar cosas.

## El juego

Documento de diseño completo (Claude Doc): https://claude.ai/artifact/34jG8oadMSAq9wkBjfY1j2

- **Pitch:** eres un caballero retirado que abrió una tienda en un pueblo de fantasía. Forjas, compras y vendes armas, armaduras y objetos mágicos a aventureros, y conviertes un puesto humilde en el comercio más famoso del reino.
- **Género:** simulador de tienda acogedor, en primera persona, Unity 3D (URP).
- **Plataforma:** PC Windows, Steam. Build con IL2CPP.
- **Sin derrota y sin final:** si te va mal solo progresas más lento; la meta es crecer la tienda para siempre.
- **Estilo:** low-poly colorido, color por material o una paleta en una sola textura pequeña. Paleta: madera cálida, piedra gris azulada, metal plateado y acentos saturados para lo mágico (rojo fuego, azul arcano, verde duende). Luz dorada de día; velas y forja naranja de noche. Personajes algo cabezones. Interfaz de pergamino y madera, iconos grandes, poco texto.
- **Tono:** acogedor y gracioso. Nada castiga duro. Música de laúd y flauta.

### Ciclo de un día (12 a 15 minutos reales)
1. **Mañana (sin límite):** llegan los pedidos, colocas productos en estantes y vitrinas, cambias precios en las etiquetas.
2. **Día (8 a 10 min):** abres la puerta; los clientes miran, llevan un producto al mostrador y pagan si el precio les parece justo. Entre clientes repones y barres.
3. **Tarde, taller (opcional):** forjar, emplumar flechas, engarzar gemas.
4. **Noche:** resumen (ventas, ganancia, reputación), pedidos a proveedores y mejoras.

Si el jugador no abre la tienda, el día no avanza.

### Mecánicas
- **Clientes:** tipo (guerrero, arquero, jinete, mago, campesino) que decide la categoría que buscan, y un presupuesto. Cada cliente trae su propio límite justo, al azar entre +5% y +35% sobre el valor de mercado: hasta ahí compra; hasta 30 puntos más, duda y a veces se va; por encima, se queja y se va (decidido el 2026-12-16; antes era +20% / +50% fijo). Reacción con iconos en un globo, sin texto.
- **Precios:** el jugador los pone en la etiqueta. Un libro de cuentas muestra costo, valor de mercado y ventas de ayer. El valor de mercado varía un poco con la demanda.
- **Inventario físico:** se toma de cajas del almacén y se coloca en huecos por tamaño (arma larga, objeto pequeño, armadura).
- **Proveedores:** pedido de noche en un tablón, llega en la mañana. Más proveedores (enano herrero, bruja de gemas) se desbloquean con reputación.
- **Taller:** minijuegos simples. Bien hecho da calidad "buena" (vale más); si fallas sale "normal", nunca se pierde.
- **Reputación:** sube con precios justos y clientes contentos; baja con abusos o estantes vacíos. Trae más clientes y desbloqueos.
- **Dinero:** sin monedas puedes vender al proveedor a mitad de precio o hacer trabajos en el taller. Nunca hay pantalla de derrota.
- **Progresión:** ampliar la tienda, contratar ayudantes, abrir secciones. Rangos: Puesto, Tienda, Almacén, Proveedor Real. Pedidos especiales del pueblo.
- **Duende disfrazado (fase 4, NO antes):** clientes ladrones disfrazados con pistas (orejas, manos verdes, monedas falsas, no se reflejan en el espejo mágico, frases raras). Acusar bien da recompensa; acusar a un honesto quita reputación.

### 12 productos (costo / precio sugerido en monedas)
| Categoría | Producto | Origen | Costo | Precio |
|---|---|---|---|---|
| Armas | Espada corta | Forja | 20 | 45 |
| Armas | Hacha de leñador | Comprada | 18 | 35 |
| Armaduras | Casco de hierro | Forja | 25 | 55 |
| Armaduras | Escudo de madera | Comprado | 12 | 25 |
| Flechas | Haz de 10 flechas | Emplumado | 4 | 10 |
| Flechas | Arco simple | Comprado | 15 | 30 |
| Caballo | Silla de montar | Comprada | 30 | 60 |
| Caballo | Herraduras (4) | Forja | 6 | 14 |
| Gemas | Gema de fuego | Comprada | 40 | 90 |
| Gemas | Anillo con gema | Engarzado | 45 | 110 |
| Libros | Libro de luz | Comprado | 35 | 75 |
| Libros | Pergamino de curación | Comprado | 8 | 20 |

Gemas y libros pueden quedar fuera del primer prototipo.

### Hoja de ruta (sin fechas)
1. **Fase 1, prototipo gris (estamos aquí).** Prueba: ¿poner precios ya entretiene 10 minutos?
2. **Fase 2, vertical slice:** día completo, 12 productos, proveedores, un minijuego de taller, reputación, arte low-poly real. Prueba: un día se juega de principio a fin sin explicaciones.
3. **Fase 3, demo para Steam:** 2 ampliaciones, 1 ayudante, 1 sección nueva, guardar partida, 30 a 60 min. Prueba: 5 personas la juegan y quieren seguir.
4. **Fase 4, el duende disfrazado.**

**Tareas de la fase 1:**
- [x] Proyecto 3D (URP) y una habitación con cubos: mostrador, 2 estantes, puerta
- [x] Controlador en primera persona: caminar, mirar, tomar y soltar objetos
- [x] 3 productos como cubos de colores con costo y precio editable
- [x] Cliente simple (cápsula) que entra, elige, decide según el precio y sale
- [x] Contador de monedas y un día de 5 minutos con resumen al cerrar
- [ ] Prueba de juego de Romel: ¿poner precios entretiene 10 minutos? (anotar qué aburre y qué divierte)
  - Primera prueba (2026-12-14): le gusta gestionar el dinero y organizar estantes; no le gustó esperar sin nada que vender ni las caídas de FPS. Se agregó stock limitado + pedido nocturno + cierre automático al vender todo.

**Cómo está hecho el prototipo (fase 1):**
- Escena: `Assets/_Project/Scenes/Tienda.unity`. Se reconstruye desde cero (escena, prefabs y datos) con `unity command script run --file AgentScripts/BuildPrototype.cs --entry BuildPrototype.All`. Borra los cambios hechos a mano en la escena y los prefabs: para cambios permanentes, edita el constructor.
- Carpetas de `Assets/_Project`: `Art/Materials`, `Data/Products` (ProductData), `Data/Customers` (CustomerTypeData), `Prefabs/Products` (Producto base + una variante por producto), `Prefabs/Characters` (Cliente), `Prefabs/Shop` (Estante, Caja), `Scenes`, `Scripts/{Customers,Player,Products,Shop,UI}`.
- Jerarquía de la escena: `Iluminacion`, `Entorno` (estático), `Tienda` (Puerta con cartel, Muebles, Almacen, PuntosClientes, Productos), `Clientes` (se llenan al jugar), `Jugador`, `Sistemas/GestorTienda`.
- Código (namespace `TiendaMedieval`): `ShopManager` (monedas, precios, inventario, pedido nocturno, día, fila), `Customer` + `CustomerTypeData`, `Product`/`ProductData`/`ProductCrate`, `ShelfSurface` (el frente es su eje Z), `ShopDoor` (puerta + cartel abierto/cerrado), `FirstPersonController`, `PlayerInteractor`, `ShopHUD` (IMGUI de depuración con textos cacheados; se reemplaza en la fase 2).
- Economía: precio por tipo de producto (no por unidad). Las cajas tienen stock limitado; de noche se hace el pedido (se paga al confirmar, llega a las cajas en la mañana). Ganancia = ingresos - costo de lo vendido.
- Con esta regla el mejor precio depende del stock: con poca mercancía conviene cobrar caro, con mucha conviene bajar. La ficha muestra la reacción esperada por color y el resumen dice qué productos se rechazaron por precio y qué tipo de cliente no encontró nada.
- Clientes cada 5 a 10 s (el doble de rápido si la tienda está vacía); al menos el 75% busca algo que está en venta, si lo hay.
- Un producto soltado sobre un estante (o encima de otro) se acomoda solo en el hueco libre más cercano a lo largo del estante y queda en venta; si el estante está lleno o cae fuera del mapa, vuelve a su caja. Lo que quede en el suelo vuelve a sus cajas al empezar el día siguiente.
- El día termina por tiempo, al vender todo (cajas + estantes + mano = 0; el suelo no cuenta) o con E en el cartel junto a la puerta. Si no tienes mercancía ni monedas para 3 unidades del producto más barato, un vecino te regala 3 (nunca hay derrota).
- Rendimiento: en el editor el FPS es menor que en una build (la ventana Game del editor genera basura propia). Medir con `diagnostics profiler_record` o en una build.
- Unity 6.7 exige `[AutoStaticsCleanup]` (con `partial`) o `[NoAutoStaticsCleanup]` en clases con campos `static`.
- Pruebas: `runtime simulate_key` sirve para teclas; los clics simulados no llegan a los botones IMGUI.

## Herramientas en esta PC (Windows 11)

- **Unity Hub:** `C:\Program Files\Unity Hub`. Romel instala los editores él mismo desde Hub.
- **Editor objetivo:** Unity 6.7 LTS (`6000.7.0f1`), con Windows Build Support (IL2CPP). También existe 6000.5.2f1, pero no sirve para el paquete Pipeline (necesita 6000.5.3f1 o más nuevo).
- **Licencia:** Personal, activada con `unity auth login` y `unity license activate`.
- **Unity CLI oficial:** `unity` (v1.3.0, en `%LOCALAPPDATA%\Unity\bin`). Usa la skill `unity-cli` (o `using-unity`) antes de correr comandos; no adivines la sintaxis. Con terminal, Unity recomienda el CLI antes que su MCP.
- **Blender 5.3 + MCP oficial de Blender Lab** (servidor `blender`, scope de usuario). Blender debe estar abierto con el add-on activo. Archivos en `C:\Users\romel\Documents\ClaudeFiles\Blender\` (por ejemplo `personaje_prueba.blend`, con el caballero y su rig). Exporta a FBX para Unity.
- **Editor de código:** VS Code con la extensión oficial "Claude Code" (Anthropic) y la extensión "Unity" de Microsoft. En Unity, Preferences > External Tools > Visual Studio Code.

## Rutas
- **Esta carpeta es el proyecto Unity del juego:** `C:\Users\romel\Documents\UnityGames\TiendaMedieval` (abre VS Code aquí).
- `C:\Users\romel\Documents\UnityGames` tiene otros juegos viejos de Romel (`BattleTD`, `KitchenChaos`): no los toques.
- Modelos de Blender: `C:\Users\romel\Documents\ClaudeFiles\Blender\`. Los FBX que se usen en el juego se copian a `Assets\` de este proyecto.

## Crear el proyecto (solo la primera vez)
`unity projects create` exige una carpeta vacía, y aquí ya está este CLAUDE.md. Pasos:
1. Mueve este `CLAUDE.md` temporalmente a `C:\Users\romel\Documents\UnityGames\CLAUDE.md.tmp`.
2. Corre el comando de creación de abajo (6.7 LTS, plantilla 3D URP, sin Unity Cloud).
3. Devuelve el `CLAUDE.md` a esta carpeta, inicia git (`git init` + `.gitignore` de Unity) y haz el primer commit.
4. Revisa con `unity status` y la consola que no haya errores.

## Comandos útiles
```powershell
unity editors                                   # editores instalados
unity projects create TiendaMedieval --output-dir C:\Users\romel\Documents\UnityGames --editor-version 6000.7.0f1 --template 3d --no-cloud
unity open <ruta-del-proyecto>                  # abrir con la versión correcta del editor
unity status                                    # ¿hay un editor conectado y listo?
unity command console status                    # errores de consola (guarda el cursor)
unity command script eval --caller plugin --skill unity-cli '<C#>'   # C# en el editor abierto
unity recompile                                 # recompilar scripts
unity test <ruta-del-proyecto>                  # correr tests EditMode/PlayMode
unity build <ruta-del-proyecto>                 # build en modo batch (revisa la skill para flags)
unity commands --grep <palabra>                 # buscar un comando; no filtres --help con grep
```

## Reglas de trabajo
- Pide confirmación antes de instalar editores o módulos, cambiar la licencia, borrar archivos del proyecto o publicar.
- Antes de cambiar un proyecto, asegura un punto de restauración (git commit).
- Con el editor abierto, edita escenas mediante `unity command`, no a mano en los .unity/.prefab.
- Termina cada cambio revisando que la consola no tenga errores.
- Fase 1 es prototipo gris: cubos y cápsulas, nada de arte final todavía.
