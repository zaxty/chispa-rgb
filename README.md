# Chispa RGB

Control de luces para Windows, pequeño y sin instalador. Un solo ejecutable de unos 80 KB, hecho en C# con el compilador que ya trae Windows: sin servicios, sin controladores extra y sin cuenta.

![Ventana de Chispa RGB](docs/ventana.png)

## Qué hace

- Color fijo, respiración, ciclo de colores y apagado, con brillo.
- **Música:** las luces respiran con lo que suena en el PC, con más peso en los graves. El audio no se graba ni sale del equipo.
- **Color de Windows:** sigue el color de énfasis y cambia con él.
- Queda junto al reloj, con menú rápido, y puede iniciar con Windows.

## Equipos compatibles

Solo se probó con este hardware. El programa abre únicamente estos identificadores exactos; con cualquier otro no hace nada.

| Equipo | Identificador | Conexión |
|---|---|---|
| Gigabyte B550M AORUS ELITE (ITE 5702) | `048D:5702` | USB HID |
| AMD Wraith Prism | `2516:0051` | USB HID |
| Teclado con controlador EVision | `320F:5063` | USB HID |
| MSI GeForce GTX 1660 Gaming X | `10DE:2184`, `1462:3790` | I²C por NVAPI |

## Compilar

Necesita Windows 10 u 11 de 64 bits. En PowerShell, dentro de la carpeta:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
```

Queda `ChispaRGB.exe` en la misma carpeta. La configuración se guarda al lado, en `config.txt`.

## Archivos

| Archivo | Contenido |
|---|---|
| `Hid.cs` | Acceso a dispositivos HID |
| `Equipos.cs` | Placa, disipador y teclado |
| `Gpu.cs` | Tarjeta gráfica |
| `Musica.cs` | Captura del nivel de sonido y efecto en vivo |
| `Acento.cs` | Color de énfasis de Windows |
| `Ventana.cs`, `Controles.cs` | Interfaz |
| `Chispa.cs` | Ajustes y arranque |
| `diagnostico/` | Pruebas sueltas para revisar cada equipo |

## Advertencia

Estos protocolos no son oficiales. El programa se limita a órdenes de iluminación: no toca firmware, teclas ni macros. Antes de cambiar el teclado o la gráfica guarda sus valores originales en `teclado-original.txt` y `gpu-original.txt`. Aun así, úsalo bajo tu responsabilidad.

Si el aro del Wraith Prism no obedece, revisa que no tenga conectados a la vez el cable USB y el cable RGB.

## Créditos

Los protocolos se conocen gracias a [OpenRGB](https://github.com/CalcProgrammer1/OpenRGB), [liquidctl](https://github.com/liquidctl/liquidctl), [cm-rgb](https://github.com/gfduszynski/cm-rgb) y [evision-rgb](https://github.com/HaritMT25/evision-rgb).

Proyecto independiente, sin relación con los fabricantes. Escrito con ayuda de Claude.

## Licencia

[GPL-3.0](LICENSE)
