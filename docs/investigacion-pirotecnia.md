# Investigación: pirotecnia que se vendía en Argentina

Fecha: 2026-12-24. Fuentes: fichas y listados de comercios argentinos, leídos ese día.
Son catálogos actuales: sirven para nombres, cantidad de tiros, efectos y duraciones.
No se miraron los videos de los productos. Alturas, velocidades y aspecto fino no figuran en las fichas.

## Lo que dicen las fuentes

### Aérea

| Producto | Datos publicados | Fuente |
|---|---|---|
| Cañita silbadora | silbido, cola de plata y tiro final; ~3 s; bolsita x12 | Cienfuegos |
| Mini cañita | silbido y cracker, o silbido y tiro | Megashow, Casa Jujuy |
| Caña voladora grande | "Valkyria": sauce dorado. "Valhalla": rojo que cambia a glitter plateado | Megashow |
| Cañita con paracaídas | también en versión trazante | Casa Jujuy |
| Candela | 5, 8, 10, 20, 25, 30 y 50 tiros; colores surtidos o un solo color; la de 8 es de 0,8" | Flash, Cienfuegos, Casa Jujuy |
| Candelón | 1,25"; también "candelón romano" de 8 bombas | Megashow, Flash |
| Fogueta (tres tiros) | bolsa de 3 unidades que se insertan una dentro de otra; hay de 15 tiros con bomba final | Disp. RENAR 182/2002, Casa Jujuy |
| "Mortero" 70 / 100 luces | perlas de colores surtidas en ráfaga; el de 70 dura ~35 s | Cienfuegos |
| Mortero 2,5" | show de 12, apertura grande, colores surtidos; ~46 s | Cienfuegos |
| Bomba de 3" | figura en la categoría "Audibles" | Cienfuegos |
| Torta 48 / 96 perlas | perlas multicolor, las más baratas | Cienfuegos, Casa Jujuy |
| Torta Mágica, 16 tiros | vasocolor surtido con cracker; ~23 s | Cienfuegos |
| Torta Signos del Zodiaco, 16 tiros | 3/4"; cracker y glittering con bombas de colores; ~17 s | Cienfuegos |
| Torta Porky, 19 tiros | cracker y estruendo; ~14 s | Cienfuegos |
| Torta Galáctica, 19 tiros | cometas de colores con crackling; ~25 s | Cienfuegos |
| Torta Afrodita, 25 tiros | cometas dorados con cracker y bomba de estruendo con titanio | Cienfuegos |
| Torta Espartano, 30 tiros | cometas rosas y verdes con peonías; ~20 s | Cienfuegos |
| Torta Dios Azul, 36 tiros | cometas giratorios plata y oro con bomba azul; ~55 s | Cienfuegos |
| Torta Gran León, 50 tiros | 1,25"; cola de león y cola de caballo, bombas rojas y azules, final cracker; ~45 s | Cienfuegos |
| Torta Traful, 120 tiros | crossette rojo y verde (abre en cruz); ~31 s | Cienfuegos |
| Torta Napoleón, 132 tiros | secuencia en Z abanicada; ~38 s | Cienfuegos |
| Tortas show | palmeras, sauces, crisantemos, estrobo, peonía, glittering, cracker | Flash |

Ojo con "mortero": en los comercios nombra dos cosas distintas, el tubo con bomba y la caja de 70/100 perlas.

### De mano

| Producto | Datos publicados | Fuente |
|---|---|---|
| Estrellita | 16 cm, chispas doradas | Cienfuegos |
| Súper estrellón | alambre de 90 cm cubierto de pasta, chispas doradas | Cienfuegos |
| Varita mágica | cambia 3 veces de color: rojo, verde y azul | Cienfuegos |
| Bengala de humo | muchos colores, versión XL de larga duración | Flash |

### De piso y de ruido

| Producto | Datos publicados | Fuente |
|---|---|---|
| Volcán | simple y doble | Casa Jujuy |
| Fuente Sputnik | color plata | Cienfuegos |
| Carrusel mágico | 6 varillas con chispas doradas en abanico; ~30 s | Cienfuegos |
| Trompo luminoso | sin detalle | Casa Jujuy |
| Florerito estruendoso | tubo de 2 cm; luz verde y después un estruendo; ~10 s | Cienfuegos |
| Huevito cracker / huevo de dragón | chisporroteo de piso; cajita x6 | Cienfuegos, Casa Jujuy |
| Batería de petardos | 16 y 100 tiros; "ametralladora" de 14 | Casa Jujuy |
| Petardos | caramelito, tumba rancho, pilicracker | Cienfuegos, Casa Jujuy |
| Fosforito cohete | cajitas de 40 y 50 | Casa Jujuy |
| Chasquibum | cajitas de 10, 20 y 30; se tira al piso | Cienfuegos, Casa Jujuy |
| Rompeportones | estalla por roce, calor o golpe; prohibido | EnPlenitud |

## Qué se implementa

Decidido por Matías el 2026-12-24:

- **Aérea:** cañita silbadora, candela, mortero y fuegos artificiales (tortas) con distintas formas, colores y efectos.
- **De mano:** estrellita y bengala.
- **De ruido:** volcán, batería y petardos.

El resto queda afuera por ahora. Detalle en `docs/superpowers/specs/2026-12-24-simulador-pirotecnia-design.md`.

## Condiciones técnicas del proyecto

- Unity 6000.3.21f1, URP 17.3, XR Interaction Toolkit 3.5.1, OpenXR con Meta Quest, Android mínimo API 34.
- HDR está apagado en los dos perfiles de URP. MSAA x4.
- El perfil "Performance" tiene apagadas las luces adicionales; "Quality" permite 4 por objeto.
- Meta pide 72 FPS como mínimo en apps interactivas y desaconseja partículas transparentes densas y efectos de pantalla completa como el bloom. Consecuencia: el resplandor conviene resolverlo en el shader de cada partícula.

## Fuentes

- https://cienfuegos.com.ar/categoria-producto/fuegos-artificiales/
- https://pirotecnia.com.ar/productos/
- https://www.casajujuy.com/productos/pirotecnia
- https://www.megashow.ar/pirotecnia/canas-morteros/
- https://www.argentina.gob.ar/normativa/nacional/norma-79452/texto
- https://www.enplenitud.com/el-mal-uso-de-pirotecnia-puede-arruinar-la-fiesta.html
- https://developers.meta.com/horizon/documentation/unity/unity-perf/
