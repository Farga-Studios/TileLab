# Requisitos de producto

| Área y fase | Resultado observable |
|---|---|
| Catálogo · TL1 | Incorporar PNG sueltos, carpetas recursivas, cuadrículas de tiles, hojas de sprites y secuencias ordenadas explícitamente. Admitir tamaños y codificaciones PNG heterogéneos. Los filtros de inclusión y exclusión actúan sobre rutas relativas. Volver a abrir resuelve los mismos IDs. |
| Interoperabilidad · TL1–3 | Leer proyectos y exportaciones de versiones declaradas de SpriteLab en copias de prueba. Importar hojas, cuadros, anclas, direcciones, repeticiones y tiempos. Informar de fuentes ausentes y campos sin equivalencia antes de confirmar. Soltar archivos y usar el diálogo recorren el mismo importador. |
| Packing · TL2 | MaxRects determinista, varias páginas, dimensiones máximas, potencia de dos opcional, padding y agrupación por reglas. Una región imposible produce un diagnóstico con ID y tamaño requerido. |
| Edición · TL3 | Configurar perfiles y grupos, inspeccionar página, marco y pivote, cancelar el trabajo y conservar la última salida válida. |
| Optimización · TL4 | Extruir bordes, recortar transparencia opcionalmente, detectar duplicados y conservar tamaño y pivote de cada original. Albedo, normales, material, máscara y emisión comparten página y rectángulo. Evaluar caché incremental contra reconstrucción completa. |
| Salida · TL5–6 | PNG, manifiesto versionado genérico, perfiles MonoGame Windows y Android independientes. Exportación transaccional verificada, regiones y clips legibles desde escritorio y línea de comandos. |
| Tilesets · TL9/11 | Cuadrículas y colecciones, tamaño, margen, separación, propiedades tipadas, colisiones y animación. Después, terrenos, autotiling, Wang sets y variantes ponderadas. Un mapa sigue abriendo después de reempaquetar. |
| Mapas · TL10/11 | Ortogonales finitos y por fragmentos, varios tilesets. Capas de tiles, objetos, imágenes y grupos con bloqueo, opacidad y visibilidad. Pincel, borrador, relleno, selección, estampado, portapapeles, historial, zoom, desplazamiento, cuadrícula y ajuste. Rectángulos, puntos, polígonos y polilíneas. Propiedades por entidad. TMJ/TSJ con informe de conversión. Evaluar TMX/TSX y otras orientaciones por separado. |
| Validación · transversal | Comprobar archivos ausentes/corruptos, duplicados, IDs, referencias, tiles, dimensiones, solapes, márgenes, límites de textura y memoria y compatibilidad entre mapas, tilesets y atlas. Exportar informe JSON con código estable, gravedad, entidad, ubicación y explicación. |
| Extensiones · TL12 | Reglas explícitas por proyecto. El primer conjunto especializado podrá verificar sockets, puertas, conectividad transitable, colisiones, apariciones y estructura de salas. La generación procedural queda en DungeonLab y la edición de sprites en SpriteLab. |

## Escritorio y datos

Adoptar la barra integrada de 36 DIP con menús clásicos, controles de ventana de 46 DIP e iconos lineales de 18 DIP con tooltip y nombre accesible. Las preferencias agrupan idioma ES/EN y apariencia clara/oscura. Aplicarlas conserva la selección, el historial y el proyecto abierto. Revisar el verde propio sobre ambos fondos y acompañar los estados con texto o forma. Acerca de incluye versión, licencia, identidad del producto y marca oficial del estudio adecuada al tema.

Permitir abrir, guardar, deshacer y rehacer por teclado. El cambio de proyecto con modificaciones ofrece guardar, descartar o cancelar. Probar escalas de 100 a 200 %. Activar cada espacio de trabajo cuando sus comandos estén disponibles. La validación empieza junto al atlas y crece con tilesets y mapas.

Trabajar sobre referencias o derivados, conservar originales y ofrecer recuperación explícita. Limitar dimensiones, bytes decodificados y concurrencia antes de reservar memoria. Separar las preferencias de usuario y rutas recientes de los datos reproducibles compartidos por el proyecto.

TL1.1 requiere un único proyecto portable, migración conservadora, recuperación por UUID y apertura desde el explorador. TL3 queda registrado para nombres reconocibles, miniaturas, dimensiones, búsqueda, filtros rápidos, agrupación, vistas y multiselección; inspector editable por tipo con rutas legibles, hash compacto copiable, regiones y pivotes; menú contextual, paneles redimensionables, navegación, teclado, arrastre, cambios pendientes y errores claros. Se mantienen identidad, temas, ES/EN y DPI del Design System.
