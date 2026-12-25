# Simulador de pirotecnia: Navidad en Lamarque

Fecha: 2026-12-24 · Estado: aprobado por Matías el 2026-12-24

Marcas: **[Matías]** lo pidió o decidió él. **[Propuesta]** lo decidí yo y se puede corregir.

## Intención

Revivir en VR una Navidad en Lamarque: estar en la calle de noche, agarrar pirotecnia de la que se vendía en Argentina, prenderla con las manos y ver qué pasa. **[Matías]**

## Objetivos

- Realismo y variedad primero. **[Matías]**
- Elegir y activar cada elemento de forma realista. **[Matías]**
- Fuegos artificiales con formas, colores y efectos distintos. **[Matías]**
- Algo de gente alrededor, no mucha. **[Matías]**
- Se puede hacer cualquier desastre. **[Matías]**
- 72 FPS estables en Quest 2; Quest 3 y 3S con más densidad de chispas. **[Propuesta]** No sé qué visor hay, así que tomo el más lento que corre Android 14.

## Fuera de alcance

- Productos fuera de la lista de abajo.
- Reproducir lugares reales de Lamarque. **[Matías]** No hace falta buscar imágenes.
- Puntaje, misiones, multijugador, seguimiento de manos sin controles. **[Propuesta]**

## Qué lo arruinaría

- Menús flotantes para elegir o botones para detonar: rompen la ilusión. (Única excepción, pedida después: el menú de intensidad de los explosivos.)
- Estallidos todos iguales con otro color.
- Sonido simultáneo con la luz en algo que explota lejos.
- Personas heridas. Hay desastre, no sangre: la gente salta, corre, se ríe y putea. **[Propuesta]**

## Catálogo

La lista de nueve tipos es de **[Matías]**. Las variantes y los números son **[Propuesta]**: tiros y duraciones se apoyan en fichas de comercios (ver `docs/investigacion-pirotecnia.md`); alturas y diámetros son estimaciones mías, a ajustar a ojo.

### Aérea

| Elemento | Cómo se activa | Qué hace |
|---|---|---|
| Cañita silbadora | se clava la varilla en una botella vacía, o se sostiene en la mano | silbido que sube, cola plateada, tiro final a 30-40 m; ~3 s |
| Candela | se apoya, se clava en la tierra o se sostiene apuntando | 10 perlas de colores, una cada ~1,5 s, a 15-20 m; retroceso en la mano |
| Mortero | se mete la bomba en el tubo, se prende la mecha que asoma y te alejás | golpe seco, sube a 60-70 m y abre 40-50 m; el tubo se recarga |
| Fuegos artificiales (tortas) | se apoya la caja, se prende la mecha | secuencia de tiros a 25-45 m |

**Bombas de mortero (8):** peonía bicolor, crisantemo con cola, sauce dorado que cae casi hasta los techos, palmera, crossette que abre en cruz, cracker, estrobo blanco, y anillo con centro de otro color.

**Tortas (6):**

| Torta | Tiros / duración | Carácter |
|---|---|---|
| Perlas | 48 / 25 s | perlas multicolor en ráfaga, sin estallido |
| Crackling | 19 / 25 s | cometas de colores que se deshacen en crepitación |
| Cometas dorados | 25 / 30 s | colas doradas y final de estruendo con destello de titanio |
| Giratorios | 36 / 55 s | cometas plata y oro en espiral, bombas azules |
| Cola de caballo | 50 / 45 s | cascadas doradas, bombas rojas y azules, final cracker |
| Abanico | 132 / 38 s | barrido en Z rojo y verde, con crossettes |

### De mano

| Elemento | Cómo se activa | Qué hace |
|---|---|---|
| Estrellita | se arrima la punta a la llama ~1 s; se prende también con otra estrellita | chispas doradas ramificadas que bajan por el alambre; ~40 s; deja estela al dibujar en el aire |
| Bengala | igual | luz de color muy intensa con humo teñido; ~45 s; roja, verde o blanca. Tomo "bengala" como la de luz, no la que sólo hace humo |

### De ruido

| Elemento | Cómo se activa | Qué hace |
|---|---|---|
| Volcán | se apoya y se prende | fuente que crece hasta ~3 m, cambia de dorado a color y termina crepitando; ~30 s |
| Batería | se apoya o se cuelga | 100 petardos en cadena, saltando y tirando papel rojo; ~8 s |
| Petardo | se prende y se tira | mecha de ~3 s, estallido seco, humo y papelitos |

## Interacción

- **Elegir:** una mesa plegable en la vereda con cajas abiertas. Se agarra directamente. Lo que sacás se repone al rato, así nunca se acaba. **[Propuesta]**
- **Prender:** encendedor en la otra mano, con llama al apretar el gatillo. Vuelve solo al cinturón si se suelta. La llama tiene que tocar la punta de la mecha.
- **Mecha:** chispea, hace ruido y se acorta a la vista. No se apaga.
- **El fuego contagia:** cualquier llama, chispa cercana o explosión prende otras mechas. Si caen chispas en la mesa, vuela la mesa entera.
- **Física:** todo se puede tirar, voltear o apuntar. Una torta caída dispara de costado, un mortero volcado tira al ras, una cañita suelta en el piso sale para cualquier lado. Lo que choca rebota o estalla.
- **Si te explota en la mano o al lado:** fogonazo, vibración fuerte, zumbido y sonido tapado unos segundos. Sin muerte ni reinicio.
- **Moverse:** con los sticks, en una cuadra de unos 100 m: caminar y girar (90°/s) continuos, sin teletransporte, sin giro por pasos y sin viñeta que recorte el campo visual.
- **Reordenar:** un botón físico no hace falta; mantener apretado el botón de menú 2 s repone la mesa y limpia la calle.
- **Ayuda del mortero:** un cartel sobre la boca del tubo dice qué hacer en cada momento (poner una bomba, soltarla, prender y alejarse), con un aro en la boca y un brillo en la mecha. El texto no vuelve después del primer tiro.

## Escena **[Propuesta]**

- Pueblo de casas bajas, calle ancha, veredas con tierra y pasto, álamos al fondo, cielo muy estrellado. Es una evocación, no una réplica.
- Alumbrado naranja espaciado, luces navideñas en algunos frentes, mesa con sidra y pan dulce, un auto estacionado, un perro que se esconde.
- **8 a 10 personas:** en reposera, charlando, chicos con estrellitas. Miran el cielo, señalan, se tapan los oídos y corren si algo les cae cerca.
- **Reloj:** arranca 23:57. A las doce todo el pueblo tira a la vez, sobre los techos; después baja y queda salpicado. Podés tirar desde el principio.

## Cómo se ve y suena real

- **Estrellas con física:** frenado por aire, gravedad, viento, enfriamiento de color y apagado desparejo.
- **La luz pega en el mundo:** cada estallido tiñe calle, frentes y gente.
- **Humo** que queda, deriva con el viento y se ilumina con el tiro siguiente.
- **Sonido con distancia:** la luz llega antes; el estampido viaja a 340 m/s, con eco en las casas y graves que pierden brillo de lejos.
- **Silbidos:** lo que tiran el mortero, las tortas y la candela (y algunos del pueblo) sube chiflando y se calla al abrir.
- **Explosivos fuertes e intensidad:** cinco niveles (Suave, Como antes, Fuerte por defecto, Muy fuerte, Bestial) que cambian volumen, empujón, vibración y fogonazo de lo que explota; un limitador junto al oído evita que sature. Se eligen en un menú con un toque del botón de menú y quedan guardados.
- **Sin voces ni ladridos:** la gente y el perro reaccionan en silencio.
- **Variación:** ningún tiro repite exactamente ángulo, altura, tono ni volumen.

## Enfoques

### Chispas y estallidos

| Opción | A favor | En contra |
|---|---|---|
| A. Sistema de partículas de Unity para todo | conocido, editable a mano, choca con el piso | las colas densas cargan mucho al Quest; obliga a recortar chispas |
| B. VFX Graph | muchísimas partículas | suma un paquete y es riesgoso en el chip del Quest |
| **C. Mixto (elegido, propuesta)** | estallidos aéreos calculados en la placa gráfica con un shader propio, miles de estrellas con cola a costo bajo; partículas de Unity sólo para lo cercano, que tiene que rebotar | hay que escribir y afinar el shader |

Va la C porque el cielo es lo que más importa y ahí se juega el rendimiento. El resplandor sale de cada chispa: el bloom de pantalla completa queda descartado.

### Escena, gente y sonido

| Opción | A favor | En contra |
|---|---|---|
| **A. Generado por código (elegido, propuesta)** | sin descargas ni licencias; liviano; corregible | las personas van a quedar simples |
| B. Packs gratuitos | mejor detalle de cerca | bajar archivos de terceros, estilos mezclados |

De noche las siluetas ayudan mucho. **Riesgo principal: la gente vista de cerca y los sonidos sintetizados.** Si no convencen, se cambian por recursos CC0, pidiendo permiso antes de bajar nada.

## Partes

- **Catálogo:** un archivo de datos por producto; agregar una torta no requiere tocar código.
- **Encendido:** llama, mecha y contagio, común a todos.
- **Artefactos:** el comportamiento de cada tipo (lanzar, secuenciar, fuente, detonar).
- **Efectos de cielo:** recibe "estallido tal, acá, con esta dirección" y lo dibuja.
- **Iluminación:** suma los destellos activos y tiñe la escena.
- **Sonido:** retardo, eco y límite de voces.
- **Mundo:** calle, gente, reloj y fuegos lejanos.

Límites: si se acumula demasiado, se apagan primero humo y fuegos lejanos, nunca lo que tiró el jugador.

## Verificación

- Pruebas automáticas de mecha, contagio, secuencias de tiros, trayectorias, retardo del sonido y límites.
- Capturas desde Unity de cada producto y cada tipo de estallido, revisadas una por una.
- Compilar el APK.
- **En el visor, con Matías:** FPS, escala, vibración, comodidad y si se siente como aquella Navidad. Hoy no hay ningún Quest conectado; hasta esa prueba, el rendimiento queda sin confirmar.

## Condiciones

- Unity 6000.3.21f1, URP, XR Interaction Toolkit; se reusa el personaje VR del template. La escena nueva va aparte; `SampleScene` no se toca.
- El proyecto está abierto en Unity. Para compilar y probar por consola hay que cerrarlo o usar una copia (`Library` pesa 2,5 GB).
- Quedan 9 GB libres en el disco. Alcanza justo para una copia más el build de Android.
- La carpeta no es un repositorio git. Al aprobar: `git init`, rama `develop` y una rama para esta función, sólo local.
- Advertencia de fotosensibilidad al iniciar, porque hay destellos fuertes y estrobo.

## A criterio de quien lo construya

Estructura de clases, formato de los datos, cantidad exacta de chispas por estallido, geometría de casas y objetos, y método de síntesis de los sonidos, siempre dentro de los 72 FPS.
