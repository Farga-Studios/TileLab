# Contratos propuestos v1

JSON UTF-8, números finitos, discriminador format y entero schemaVersion. Proyecto y atlas evolucionan por separado. Rechazar versiones desconocidas con diagnóstico conservando el archivo. Una migración escribe una copia, valida sus referencias y permite volver al original. Para extensiones opcionales reservar un objeto extensions con claves cualificadas y preservar valores desconocidos al guardar.

## Proyecto editable · ejemplo mínimo

```json
{
  "format": "tilelab.project",
  "schemaVersion": 1,
  "assets": [{"id":"hero/idle","path":"assets/E259D38BA6029DCC91882D1283E1D10B90073820CA95248B27AED649EE0B019B.png","sha256":"E259D38BA6029DCC91882D1283E1D10B90073820CA95248B27AED649EE0B019B","width":32,"height":32,"importKey":"art/idle.png","group":"actors","pivot":[8,15]}],
  "profiles": {"android":{"maxSize":[1024,1024],"powerOfTwo":true,"padding":2,"extrude":1,"trim":true,"rotate":false}},
  "animations": [{"id":"idle","frames":[{"region":"hero/idle","durationMs":120}]}]
}
```

El contenedor nativo tiene extensión .tlproj; .tilelab.json identifica el proyecto heredado. TL1 añade campos opcionales de recurso category, width, height, sha256, sourceRect, offset e importKey. El último identifica la procedencia lógica al refrescar copias externas. El objeto filters contiene include y exclude como listas de patrones. Las pruebas leen ambos ejemplos directamente de este documento. Los valores de perfil del ejemplo son decisiones del proyecto. Persistir el ID al primer alta, derivado de ruta relativa normalizada con barras / y Unicode NFC o asignado explícitamente. Una revinculación conserva el ID. Rechazar colisiones tras normalizar y rutas incompatibles por diferencias de mayúsculas entre plataformas. Guardar selecciones de subregión como rectángulo fuente y dar a cada celda un ID persistente. Asociados opcionales por asset en channels (nombre → ruta). Los perfiles guardan también versión de algoritmo, grupos, filtros y opciones de conversión cuando se aparten de los valores por defecto de la versión.

Resolver rutas dentro de raíces autorizadas tras normalización, incluida la resolución de enlaces. Una entrada externa se incorpora mediante copia consentida o revinculación explícita. Guardar con temporal hermano, vaciado y reemplazo en el mismo volumen, conservando copia anterior. Distinguir la copia de recuperación del guardado confirmado.

## Atlas exportado · ejemplo de una generación

```json
{
  "format":"tilelab.atlas",
  "schemaVersion":1,
  "profile":"android",
  "alphaMode":"straight",
  "pages":[{"id":"actors-0","size":[32,32],"channels":{"color":"actors-0.png"}}],
  "regions":[{"id":"hero/idle","group":"actors","page":"actors-0","rect":[2,2,10,12],"sourceSize":[16,16],"trimOffset":[3,2],"pivot":[8,15],"rotation":0}],
  "animations":[{"id":"idle","frames":[{"region":"hero/idle","durationMs":120}]}]
}
```

Píxeles con origen arriba a la izquierda, X a la derecha e Y hacia abajo. rect es [x,y,ancho,alto] semiabierto y excluye el borde extruido. padding reserva margen por cada lado, extrude ocupa las primeras capas de ese margen y debe ser menor o igual al padding. sourceSize es el lienzo sin recorte. trimOffset localiza el contenido en ese lienzo y pivot es un punto local en píxeles que admite fracciones y posiciones exteriores. Para dibujar sin rotación en la posición del pivote usar como origen de SpriteBatch pivot menos trimOffset, [5,13] en el ejemplo. Una imagen vacía conserva ID y geometría original con un texel transparente y offset cero. MonoGame v1 exige rotation igual a cero. Un perfil futuro deberá especificar giro de textura y tratamiento de normales antes de habilitarlo.

Una página enumera uno o más PNG relativos del mismo tamaño. Color usa sRGB con alfa recto en disco. Normales, máscaras y materiales son datos lineales y conservan sus componentes. El cargador del perfil MonoGame convierte el color una sola vez al modo alfa del BlendState elegido. Un canal obligatorio ausente es error. Un canal opcional usa el valor neutro declarado por perfil. Cada cuadro de animación tiene duración positiva en milisegundos y admite repeticiones. Para clips direccionales exportar un clip por dirección con IDs estables y conservar nombre de dirección y de clip de origen como metadatos.

## Publicación y lectura

Escribir en un directorio temporal único del volumen de destino. Validar el manifiesto, límites, archivos y SHA-256 de cada payload en un índice de integridad separado. Publicar mediante renombrado a un directorio de generación inmutable. Para consumidores que siguen la salida actual, reemplazar al final un pequeño current.json que referencia la generación. Serializar escritores por destino. Un lector fija la generación durante toda la carga. Tras fallo, sigue vigente el puntero anterior o el nuevo completo. La limpieza distingue temporales propios de generaciones en uso. Serialización ordinal determinista, orden de cuadros preservado y codificador fijado. Excluir fechas y rutas absolutas de los payloads.

## Intercambio y evolución

- SpriteLab sprites.json indica coordenadas ya corregidas. Leer anchor_x/y local y respetar offset_baked para evitar desplazar dos veces un cuadro. Si falta el ancla, proponer [0,0] y registrar la conversión. Leer el proyecto mediante adaptador versionado de solo lectura. Antes de habilitar una versión, verificar con una muestra producida por esa versión.
- El tileset identifica tiles por (tilesetId,tileId) y enlaza cada uno con regionId. El mapa guarda ese par y la transformación de la instancia. El reempaquetado solo cambia el manifiesto físico.
- TMJ/TSJ requiere traducir firstgid, ID local y bits de transformación, tratar el GID cero como celda vacía y conservar propiedades tipadas, capas y coordenadas de chunks negativos. Exportar a un archivo nuevo. Antes de convertir, enumerar datos preservados, omitidos y bloqueantes con su ubicación. Contrastar con la [referencia oficial de Tiled](https://doc.mapeditor.org/en/stable/reference/json-map-format/).

En TL1.1 el primer ejemplo describe project.json dentro de .tlproj. Las rutas nativas de bytes son assets/SHA256.png; al migrar el ejemplo heredado se calculan las huellas y se incorporan los PNG. Véase [contenedor nativo](FORMATO-TLPROJ.md). El contrato de atlas se versiona por separado.
