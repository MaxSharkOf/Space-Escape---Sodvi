# Space Escape (*Roober Goober*)

Endless runner 2D monocromático en Pixel Art desarrollado en **Unity 6 (`6000.6.11f1`)** para **Windows** y **Linux** (Equipo 06).

Ayuda a **Roober Goober** a atravesar las tormentas de arena, rocas y meteoros del planeta B304 usando su mochila propulsora y su escudo de energía.

---

## Arte

El estilo visual es principalmente binario (alto contraste), en algunas partes del juego el estilo es monocromático.
Las referencias visuales son principalmente de juegos 1-bit art como Gato Roboto, monocromáticos como T-Rex Runner y de 16bit como Atomic Robo-Kid.
Se busca transmitir la esencia del arte clásico en la época de grandes equipos de desarrollo, un juego puede ser divertido y visualmente distinto a lo que actualmente estamos acostumbrados. La parte visual y musical van de la mano con características que contrastan

---

## Música

La música de Space Escape tiene una orquestación heterogénea pasando por las épocas de los 60's hasta los 90's, reuniendo instrumentos digitales, electrónicos y analógicos; los cuales contrastan.
La música del intro es una invitación a la temática espacial. La fuerza del timbre del sintetizador y su delay nos invitan a la intriga y a querer conocer que hay más allá.
La música y los efectos de sonidos nivel principal buscan transmitir una sensación de movimiento vertiginoso, el estilo de la música es Space Western con algunos toques de surf y guiños al hardbop.

---


## Controles

| Acción | Teclado | Mando (Gamepad) |
| :--- | :--- | :--- |
| Moverse / Agacharse | `W` `A` `S` `D` o Flechas | Stick izquierdo / D-Pad |
| Saltar / Planear (Propulsor) | `J` o `Space` (mantener en el aire) | Botón Sur (`A` / `✕`) |
| Activar Escudo | `K` | Botón Oeste (`X` / `□`) |
| Pausa | `P` o `Esc` | `Start` |
| Navegar / Confirmar en menús | `W`/`S` o Flechas + `Enter`/`J`/`Space` + Ratón | Stick / D-Pad + Botón Sur |

---

## Cómo jugar (Descarga directa)

Los ejecutables compilados se generan en la carpeta local `Dist/` (ignorada por Git) y están pensados para distribuirse mediante **GitHub Releases**:

### Windows (64-bit)
1. Descarga `SpaceEscape-Windows-x64.zip`.
2. Descomprime el archivo completo en una carpeta (conservando `SpaceEscape.exe`, `UnityPlayer.dll`, `SpaceEscape_Data/` y `MonoBleedingEdge/` juntos).
3. Ejecuta `SpaceEscape.exe`.

### Linux (64-bit)
1. Descarga `SpaceEscape-Linux-x64.zip`.
2. Descomprime el archivo completo en una carpeta (conservando `SpaceEscape.x86_64`, `UnityPlayer.so` y `SpaceEscape_Data/` juntos).
3. Da permisos de ejecución si tu gestor de archivos no los conservó y ejecútalo:
   ```bash
   chmod +x SpaceEscape.x86_64
   ./SpaceEscape.x86_64
   ```

---

## Subir los ejecutables a GitHub Releases

1. Sube tus cambios del proyecto al repositorio (`git add` / `git commit` / `git push`).
2. En GitHub, ve a **Releases → Draft a new release** (o usa GitHub CLI):
   ```bash
   gh release create v1.0.0 \
     Dist/SpaceEscape-Windows-x64.zip \
     Dist/SpaceEscape-Linux-x64.zip \
     --title "Space Escape v1.0.0 (Windows & Linux)" \
     --notes "Builds compilados para Windows x64 (.exe) y Linux x64 (.x86_64)."
   ```
   *(También puedes arrastrar `Dist/SpaceEscape-Windows-x64.zip` y `Dist/SpaceEscape-Linux-x64.zip` directamente desde el navegador en la página de Releases de GitHub.)*

---

## Recompilar los builds localmente

Para regenerar ambos builds y sus `.zip` en `Dist/`, ejecuta desde la raíz del repositorio:

```bash
./build_releases.sh
```
