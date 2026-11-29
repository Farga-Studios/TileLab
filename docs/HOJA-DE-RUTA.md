# Hoja de ruta y esfuerzo

Jornadas efectivas de una persona con familiaridad en C# y MonoGame, incluyendo implementación, revisión, pruebas y documentación. Las cifras son intervalos de planificación. Excluyen espera de dispositivos, aprobaciones y soporte posterior. Revisar después de TL2 y TL7. El índice marca la preparación documental de TL0 y deja su aprobación a Manu.

| Paso | Depende de | Entregable | Prueba automática y criterio de salida | Jornadas |
|---|---|---|---|---:|
| [x] TL0 | Encargo y tres repositorios | Arquitectura, contratos, plan e índice | Comprobar archivos, enlaces y ejemplos JSON. Manu decide el inicio de TL1. | 2–4 |
| [x] TL1 | TL0 aprobado | Catálogo, formatos de proyecto, importadores básicos y SpriteLab, códec | Abrir/guardar/revincular, colisiones, límites, archivos corruptos y recuperación. Los originales conservan sus hashes. | 8–14 |
| [~] TL1.1 | TL1 | Proyecto portable, migración y recuperación | Regresión y medición en Windows. Aceptación manual pendiente. | Medido en el informe |
| [~] TL2 | TL1.1 | MaxRects, grupos y multipágina | Permutar entradas, comprobar márgenes, solapes y límites con semillas fijas. Mismo plan en cada reconstrucción. | 6–10 |
| [?] TL3 | TL2 | Escritorio de atlas, arrastrar y soltar, edición y previsualización | Probar comandos, cancelación y estado pendiente. Revisión manual ES/EN, DPI y teclado. | 10–16 |
| [?] TL4 | TL2–3 | Trim, extrusión, deduplicación, asociados y estudio incremental | Reconstrucción píxel a píxel y sincronía por canal. Mantener caché solo con equivalencia y mejora medida. | 8–14 |
| [?] TL5 | TL4 | Exportador transaccional, Contracts y runtime Windows/Android | Fallos inyectados, lector de muestras, pivote y alfa con render de referencia en ambos destinos. | 10–18 |
| [?] TL6 | TL5 | CLI de validación y exportación | Comparar hashes CLI/App y códigos de salida en ejecución sin interfaz. | 3–6 |
| [?] TL7 | TL5, TL6 para automatizar | Laboratorio y datos crudos Windows/tablet | Reproducir secuencia y resumir métricas automáticamente. Informe de mejora, regresión o resultado inconcluyente. | 7–12 |
| [?] TL8 | TL7 | Candidato instalable, licencia, avisos y manual | Restauración limpia y pruebas de distribución. Aceptación manual del instalador y actualización firmada. Publicar solo con autorización. | 5–9 |
| [?] TL9 | TL8 y revisión del laboratorio | Tilesets, propiedades, colisiones, animación y TSJ básico | Ida y vuelta de fixtures y reempaquetado sin romper mapas de muestra. | 12–20 |
| [?] TL10 | TL9 | Mapas ortogonales, capas, objetos, herramientas, historial y TMJ | Mapas finitos e infinitos con varios tilesets, edición reversible y exportación a copia. | 22–38 |
| [?] TL11 | TL9–10 | Terrenos, Wang, variantes, conversión Tiled ampliada y dictamen sobre XML | Comparar fixtures con Tiled y exigir diagnóstico por pérdida. | 12–22 |
| [?] TL12 | TL10, TL11 para reglas de terrenos | Extensiones de validación y primer conjunto de reglas especializado | Proyectos con y sin extensión, salas válidas e inválidas. Mismo resultado genérico al desactivar extensión. | 8–16 |

TL1–TL8 suman **57–99 jornadas**. TL9–TL12 añaden **54–96**. TL10 concentra la mayor incertidumbre por la interacción entre edición de objetos, chunks, selección e historial. Subdividir TL10 en modelo/serialización, edición de tiles y edición de objetos antes de comprometer fechas. En TL5 verificar primero una página en la tablet. Esto permite detectar problemas del lector antes de invertir en el banco completo.
