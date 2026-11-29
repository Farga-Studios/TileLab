# Plan de pruebas y aceptación

## Pruebas repetibles

| Nivel | Datos y oráculo |
|---|---|
| Dominio | Con semillas registradas, generar tamaños y órdenes, incluir 1×1, transparentes, sobredimensionados y límites enteros. Verificar cada región dentro de página, padding por lado y ausencia de solapes salvo alias explícitos. Ordenar entradas de otra manera produce el mismo resultado. |
| Imagen | Muestras PNG de paleta, gris, RGBA, alfa parcial, interlazado y datos truncados. Comparar píxeles decodificados con matrices conocidas, bordes extruidos, canales lineales, dimensiones y pivotes tras reconstrucción. |
| Persistencia | Proyecto antiguo, versión futura, ruta fuera de raíz, enlaces, colisión por caja, entradas duplicadas, carga cancelada, disco lleno y dos escritores. Inyectar fallo en cada paso de publicación. Un lector concurrente solo abre una generación íntegra. |
| Adaptadores | Muestras versionadas de proyecto y exportación SpriteLab, celdas rectangulares, anclas exteriores y cuadros repetidos. Verificar duración y ausencia de doble offset. Comparar hashes de las fuentes antes y después. |
| Runtime | Probar regiones ausentes, grupos compartidos, liberación tras error y recarga. Dibujar sobre fondos claro y oscuro con escala entera y fraccional para detectar halos y desplazamientos. |
| Mapas y reglas | Fixtures TMJ/TSJ con dos tilesets, transformaciones, chunks negativos y propiedades desconocidas. Conservar semántica, diagnosticar pérdidas y comprobar undo/redo y recuperación. Verificar ubicación y código de cada regla. |
| Aplicación y distribución | Comandos de sesión y CLI ejercitan el mismo proyecto. Verificar equivalencia de exportaciones, dos temas/idiomas, foco, DPI y cancelación. En Windows limpio ensayar instalar, actualizar y restaurar una copia compatible. |

Desde TL1, ejecutar `dotnet build TileLab.slnx -c Release` y `dotnet test TileLab.slnx -c Release --no-build`. Para el futuro conjunto de packing, usar `dotnet test tests/TileLab.Core.Tests -c Release --filter "FullyQualifiedName~MaxRectsTests"`. En TL0 solo procede verificar los documentos y sus ejemplos.

## Experimento A/B de TL7

1. Congelar una escena con semilla, lista de comandos, posiciones, capas, transparencias, cámara y hashes de recursos. Crear variantes A (texturas individuales) y B (atlas). Comprobar por captura que ambas generan la misma imagen con la tolerancia definida antes de medir. Usar exactamente el mismo orden de dibujo en la comparación principal.
2. Cubrir una escena con sprites agrupados, otra de texturas alternas y otra con alta transparencia y solapamiento. Añadir una variante independiente de reordenación solo donde conserve la imagen. Fijar modo SpriteBatch, sampler, blend, resolución, sincronía vertical, backend, versión, commit y compilación Release.
3. Ejecutar en Windows y en la tablet Android física. Registrar modelo, GPU, SO, estado térmico, frecuencia de pantalla y versión de drivers si está disponible. Alternar orden AB/BA, con cinco pares como punto de partida. Separar arranque en frío de estado caliente, fijar calentamiento y ventana de captura (propuesta 30 s + 120 s). Repetir sesiones afectadas por estrangulamiento térmico según regla registrada antes de medir.
4. Guardar CSV por fotograma y JSON de configuración. Medir FPS como frames/tiempo total y p50/p95/p99 en ms por ejecución, tiempo CPU del tramo de render y GPU con temporizadores cuando existan. Contar draws enviados al backend y cambios efectivos de textura mediante contadores o captura gráfica contrastada. Registrar llamadas a SpriteBatch.Draw por separado. Si falta un contador, marcarlo como no disponible.
5. Medir carga hasta primera escena dibujable, tamaño en disco, memoria RGBA estimada por páginas/canales/mipmaps y pico observado de memoria de proceso. Usar contadores de GPU cuando el dispositivo los exponga. Anotar el método de muestreo, frecuencia y limitaciones.
6. Comparar diferencias pareadas por escena/dispositivo y su dispersión. Propuesta previa para plantear una integración Android: equivalencia visual, caída de p95 de al menos 10 % en la escena objetivo, sin regresión de p99 superior al 5 % y dentro de los presupuestos de memoria/carga acordados antes de la ejecución. Si la mejora cabe dentro de la variabilidad, ampliar repeticiones y declarar incertidumbre. Entregar datos crudos, configuración, capturas y comando de reproducción. Una reducción de draws por sí sola es insuficiente para aprobar cambios en el juego.

TL1.1 añade NativeTests y PendingChangesTests para portabilidad, integridad, migración, guardado concurrente e interrupciones. [Prueba manual](ACEPTACION-TL1-1.md).
TL2 incorpora MaxRectsTests, los corpus sintéticos y el diagnóstico sobre copias de proyectos reales. [Aceptación del motor](ACEPTACION-TL2.md).
