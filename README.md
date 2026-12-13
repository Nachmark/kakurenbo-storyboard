# Kakurenbo — storyboard (storybrew)

Scripts de [storybrew](https://github.com/Damnae/storybrew) para el storyboard de mi mapa de osu! de **かくれんぼ (Kakurenbo) – AliA**.

## Qué hace

- **Fondo** con meneo suave y rotación durante todo el mapa, golpes de zoom cada 4 beats en los kiai, versión en blanco y negro en el break y fondo blanco antes del outro.
- **Lluvia** e **inner flashes** cada 4 beats en los kiai, la intro y el outro.
- **Flashes** en cada cambio de sección.
- **Partículas** subiendo durante el solo de guitarra.
- **Barras de cine** (20:9) y **viñeta**.
- **Letras** leídas de un archivo `.lrc` con tiempos exactos: se parten en dos filas si son largas, y se centran y agrandan en las secciones de fondo negro y blanco.
- **peepoCheer** animado en las esquinas inferiores, rebotando con las notas.

## Estructura

| Archivo | Contenido |
|---|---|
| `Main.cs` | Fondo, lluvia, flashes, partículas, barras, viñeta y peepos |
| `Lyrics.cs` | Lectura del `.lrc` y dibujo de las letras |
| `scriptslibrary/Times.cs` | Tiempos de las secciones, compartidos por los dos scripts |

## Notas

El repositorio solo incluye el código. La letra (`lyrics.lrc`), el fondo, la fuente y los frames del emote no se publican porque no son míos. Para usarlo necesitas:

- `lyrics.lrc` en la carpeta del proyecto, con el formato `[mm:ss.fff] texto`. Una marca sin texto corta la línea anterior.
- En la carpeta `sb/` del mapset: `p.png` (píxel blanco), `particle.png`, `vig.png`, `bg_bw.jpg` y `peepo/peepo0.png` … `peepo59.png`.
- La fuente [Noto Serif JP](https://fonts.google.com/noto/specimen/Noto+Serif+JP) (Light). Cambia `FontPath` en `Lyrics.cs` por tu ruta.
