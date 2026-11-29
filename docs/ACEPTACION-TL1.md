# TL1 · Informe y aceptación

La solución agrupa cinco proyectos. En TileLab.Core, Project, Asset, Animation, Profile y Filters describen datos lógicos independientes del motor y ProjectJson valida y guarda v1. En Infrastructure, ProjectStore gestiona revisión, archivo temporal, reemplazo y copia anterior. Catalog descubre y ordena recursos, conserva IDs explícitos y obtiene SHA-256. PngReader valida firma, dimensiones, bloques, CRC y decodificación. SpriteImport convierte manifiestos externos y PreviewSource verifica el PNG antes de mostrarlo.

TileLab.App usa Avalonia, una ventana de catálogo y preferencias locales. MainWindow se organiza en construcción de la ventana, comandos del proyecto y recepción de archivos arrastrados. TileLab.Tests prueba los contratos y el trabajo con archivos reales. CodecBench es un ejecutable de desarrollo independiente. La identidad del estudio usa las rasterizaciones oficiales conservadas por SpriteLab. El actualizador pertenece a la fase de distribución.

Los proyectos admiten grupos, categorías, filtros de rutas con *, ** y ?, vínculos a canales, perfiles y marcos recortados de hojas. Las carpetas externas se incorporan mediante copias dirigidas por hash en .tilelab-assets; los originales bajo la raíz se referencian por ruta relativa. El proyecto y esa carpeta son una unidad al trasladarlos. Una importación cancelada puede dejar copias inmutables sin referencias. Los guardados sucesivos conservan el documento anterior con extensión .bak. El guardado con una revisión obsoleta se rechaza. El soporte SpriteLab comprende el manifiesto de proyecto v1/v7 y sprites.json v1. En v7 se interpretan cuadrícula, offsets, pivotes, direcciones y tiempos. Las duraciones fraccionarias de exportación se redondean al milisegundo más cercano.

## Revisión manual Windows

1. Ejecutar `dotnet run --project src/TileLab.App -c Release`. Crear un proyecto en una carpeta nueva. Abrir recursos PNG individuales y soltar una carpeta con subcarpetas y hojas de tamaños distintos. Seleccionar una fila y contrastar miniatura, tamaño, ID y huella. Confirmar que las fuentes mantienen su SHA-256.
2. En Propiedades y filtros, asignar grupo y categoría y excluir una subcarpeta antes de importar una carpeta nueva. Guardar, cerrar y abrir el archivo. Contrastar orden, propiedades y rutas relativas en el JSON. Las exclusiones se aplican a futuras importaciones.
3. Guardar una segunda versión. Con la aplicación cerrada, copiar el .bak a otro nombre terminado en .tilelab.json en la misma carpeta y abrirlo. Debe mostrar el estado anterior.
4. Desde dos instancias abrir el mismo proyecto, modificar en ambas y guardar sucesivamente. La segunda debe indicar conflicto. Probar un PNG truncado y una fuente eliminada. Cancelar la importación de un lote. El catálogo anterior debe permanecer disponible.
5. Cambiar idioma y tema y comprobar la selección. Revisar Acerca de, barra de título, maximización, tooltips, lectura de textos, foco, teclado, cambios pendientes y escalas Windows 100/125/150/200 %. Confirmar con Manu el icono en ventana, ejecutable y README.
6. Importar un proyecto SpriteLab y una exportación de hoja con animaciones representativos. Contrastar con el origen las dimensiones de celda, anclas, repeticiones y duración. Repetir el ensayo de códecs siguiendo [la comparativa](COMPARATIVA-CODECS.md).

## Importaciones con recursos reales

La compilación local para la revisión se prepara en `bin/aceptacion-TL1/win-x64/TileLab.App.exe` (Windows x64 con .NET 10). Mantener juntos los archivos de esa carpeta. Los avisos de las dependencias se incluyen junto al ejecutable en THIRD-PARTY-NOTICES.txt. Las muestras, los resultados y las copias de trabajo se conservan localmente bajo `bin/aceptacion-TL1/Muestras/`, fuera del índice Git.

1. **Proyecto SpriteLab**. Crear un proyecto TileLab vacío fuera de Muestras. En Recursos → Importar SpriteLab, seleccionar `SpriteLab/project.spritelab.json`. La hoja de ensayo real de 240 × 96 del corpus SL3 tiene diez celdas de 48 × 48. Se esperan once entradas (hoja y celdas). Guardar y comprobar en el JSON el pivote [24,40] y el clip front de cuatro apariciones con duraciones 100, 125, 150 y 200 ms.
2. **Exportación SpriteLab**. En otro proyecto vacío importar `Exportacion/sprites.json`. Se esperan diez regiones, el mismo pivote y las mismas cuatro apariciones, con la segunda región repetida. Ambos manifiestos se generaron con el guardado y exportador de SpriteLab, usando 07_animaciones.png.
3. **Carpeta del juego**. En un tercer proyecto importar `Slaver/`, copia local de una tienda con hoja del personaje, elementos de escenario y subcarpeta de jaulas. Se esperan diez entradas, incluidas las de Cages. Reimportar, verificar fuentes, guardar y reabrir. Deben conservarse cantidad, IDs y huellas. Para ensayar errores, trabajar con otra copia del proyecto y sus recursos.
4. **Contraste**. En `Resultados/` hay un proyecto de referencia por ensayo. La ejecución de los servicios de importación, guardado, apertura y diagnóstico dio 11, 10 y 10 entradas respectivamente. Las once huellas SHA-256 originales coincidieron antes y después. La aceptación interactiva de Windows sigue a cargo de Manu.

## Comprobación automática

```powershell
dotnet build TileLab.slnx -c Release -warnaserror
dotnet test TileLab.slnx -c Release --no-build
dotnet test tests/TileLab.Tests -c Release --filter "FullyQualifiedName~CatalogTests"
dotnet test tests/TileLab.Tests -c Release --filter "FullyQualifiedName~ContractTests"
```

Verificación local en Windows con SDK 10.0.404: compilación Release sin errores ni advertencias, 21 pruebas superadas y ninguna omitida. DesktopTests comprueba en Avalonia headless que la ventana abre y contiene el menú y el catálogo. PngTests cubre paleta, escala de grises, 16 bits, entrelazado y tamaño expandido anómalo. La revisión visual de Windows a distintos DPI sigue pendiente. El ejecutable y la ventana usan el ICO oficial. La barra, Acerca de y el README usan los PNG del propietario. Los dos SVG editables y el PNG de GitHub se conservan en docs/brand.

La CI ejecuta restauración, compilación y pruebas en windows-latest. ContractTests lee los ejemplos del documento de formatos directamente. El ejemplo de atlas se verifica mediante un lector de prueba, sin implementar empaquetado ni runtime. La validez de v1 se refiere al catálogo y a esos ejemplos; la compatibilidad gráfica del lector de atlas queda para TL5.

## Cierre confirmado por el propietario

T01 interfaz 12/12, T02 proyectos SpriteLab 3/3, T03 exportaciones SpriteLab 3/3, T04 SEALSWORN 4/4, T05 catálogo 3/3, T06 preferencias 5/5, T07 recuperación 3/3 y T08 errores/cancelación 4/4. Aceptación definitiva de TL1: 37/37 manuales y 21/21 automatizadas. Release y CI verdes, sin incidencias funcionales. El cambio posterior de persistencia requiere aceptación propia.
