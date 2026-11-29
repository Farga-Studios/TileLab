# Registro de decisiones de TL0

Estado de las propuestas: listas para revisión de Manu. Su aprobación autoriza fijar la base de TL1 cuando Manu dé comienzo a esa fase.

| Decisión | Propuesta y motivo | Alternativa o condición de revisión |
|---|---|---|
| ADR-001 · Plataforma | C#/.NET 10, escritorio Avalonia 11.3.18 (MIT), Fluent y xUnit (Apache-2.0), siguiendo SpriteLab. System.Text.Json y E/S del propio .NET (MIT). Compilar sin interfaz el dominio y la CLI. | WPF encaja con MarkdownLab pero limita el escritorio a Windows. Validar framework objetivo del runtime con un anfitrión Android real en TL5. |
| ADR-002 · Imágenes | Candidato preferente SkiaSharp (binding MIT, Skia y componentes nativos con sus propios avisos). Probar decodificación PNG a RGBA sin premultiplicar y composición por filas detrás de un adaptador. | ImageSharp ofrece procesamiento administrado multiplataforma con licencia Six Labors Split License que contempla Apache-2.0 para consumo en software de código abierto como TileLab. Revisar la versión concreta. Un códec PNG administrado limitado reduciría despliegue nativo pero amplía mantenimiento y riesgo de formatos sin cubrir. |
| ADR-003 · Packing | Implementar MaxRects propio a partir de la descripción del algoritmo. Seleccionar páginas y desempates explícitos. | Comparar Skyline/Guillotine si los tiempos o la ocupación justifican mantener otra estrategia. Evitar importar implementaciones sin revisar licencia. |
| ADR-004 · Intercambio | JSON versionado y PNG, IDs persistentes, publicación inmutable. Leer SpriteLab y Tiled mediante adaptadores. | Un contenedor binario requeriría herramientas y migraciones adicionales. Reconsiderar si se mide un cuello de carga. |
| ADR-005 · Suite y motor | Updater 0.3.0 MIT en el escritorio, identidad visual mediante el contrato 1.0. MonoGame en lector y laboratorio, con implementación de plataforma aportada por el ejecutable. Revisar licencia Ms-PL y avisos de terceros de la versión exacta antes de distribuir. | Mantener las reglas específicas de juego en una extensión. Evaluar un adaptador Tower.Graphics solo tras resultados Android. |

### Selección del códec en TL1

Comparar SkiaSharp y una alternativa administrada admisible con el mismo corpus de iconos, hojas de 2K/4K, alfa parcial, PNG indexado y entradas inválidas. Registrar versión, plataforma/RID, tiempo de decodificar y escribir, pico de memoria nativa y administrada, peso distribuido y fidelidad RGBA. Probar la CLI en una instalación limpia y restaurar con versiones fijas. Exigir reproducción de pixels de datos y salida estable con la misma versión. Revisar licencias de binarios nativos/transitivos y redistribución sin pago obligatorio. Fijar paquete y versión solo al pasar estos controles. El runtime Android lee páginas con el anfitrión MonoGame, de modo que elegir un códec de escritorio no obliga a instalarlo en la tablet. [SkiaSharp](https://github.com/mono/SkiaSharp) · [Licencia de ImageSharp](https://github.com/SixLabors/ImageSharp/blob/main/LICENSE).

### Riesgos y respuestas

| Riesgo | Señal y decisión |
|---|---|
| El atlas empeora memoria, carga o fluidez | Medir por grupo y dispositivo. Comparar páginas menores, carga bajo demanda y grupos según coexistencia. Aplazar integración si el balance falla. |
| Sangrado, pivotes desplazados o normales alteradas | Escena con sprites asimétricos, sampler lineal, pivotes externos y datos de canal conocidos. Bloquear exportación del perfil defectuoso. |
| Caché inestable o cambio de algoritmo | Clave por hash de fuentes y asociados, configuración, versión de códec y algoritmo. Comparar con recomposición completa. Reutilizar solo las etapas demostradas equivalentes. |
| Atlas excesivo o entrada hostil agota memoria | Presupuesto antes de decodificar, límites de dimensión, píxeles, páginas, archivos y bytes totales. Fallo controlado con ID y cancelación entre bloques. |
| Formatos externos o pérdida en conversión | Matriz por versión, fixtures externos y advertencias antes de escribir copias. Posponer variantes no probadas. |
| Distribución o imagen de marca incompatibles | Ensayar instalador y recuperación con identidad exclusiva. Aprobar el logo verde y los avisos de terceros antes de distribuir. |

### Aprobaciones pendientes

Manu debe decidir si adopta la estructura y contratos v1, el orden atlas → medición → tilesets/mapas y el presupuesto de TL1. En TL1 deberá cerrar los límites de recursos y el códec tras la prueba comparativa. Antes de TL7 acordará tablet, escena representativa, presupuestos de memoria/carga y umbrales de aceptación. El logo y verde final requieren revisión visual. La publicación, el NuGet del runtime y la integración con SEALSWORN son decisiones posteriores independientes.
