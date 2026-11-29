# Arquitectura propuesta

## Inspección de las copias locales

| Repositorio y revisión | Evidencia | Uso en TileLab |
|---|---|---|
| DevelopmentSuite · 35742bf | `docs/DESIGN-SYSTEM.md`, `docs/DISTRIBUTION.md`, `docs/PACKAGES.md`, `src/Suite.Updater` | Design System 1.0 aporta tokens, geometría, interacción y procedencia de la marca. Cada aplicación implementa sus recursos nativos. El componente binario reutilizable es FargaStudios.Suite.Updater 0.3.0 (MIT). |
| SpriteLab 0.7.0 · 146d68e | `Directory.Build.props`, `global.json`, proyectos App/Core/Infrastructure, `docs/SL6-EXPORT.md` y `docs/MODEL.md` | Referencia para .NET 10, Avalonia 11.3.18, solución .slnx, xUnit y separación del dominio. Integración mediante formatos y muestras de aceptación. El códec interno y el editor pertenecen a SpriteLab. |
| MarkdownLab 1.8.0 · 7533414 | `MarkdownLab/MarkdownLab.csproj`, `MarkdownLab/Updater.cs`, pruebas de actualización | WPF en net8.0-windows confirma que la identidad visual admite frameworks distintos. Referencia para menús, preferencias y Acerca de. AvalonEdit, Markdig y WebView2 responden a necesidades del editor Markdown. |

## Proyectos y dirección de dependencias

- **TL1 · src/TileLab.Core**. Modelos, IDs, geometría entera, clips, perfiles, packing y reglas puras. Tilesets y Maps entrarán como espacios de nombres. Un registro explícito selecciona reglas y algoritmos por ID/version. El resultado de cada regla incluye entidad y diagnóstico estable.
- **TL1 · src/TileLab.Infrastructure** depende de Core. Adaptadores de PNG, descubrimiento, conversión SpriteLab/Tiled, proyectos versionados y publicación en disco. Un servicio compartido coordina importar, validar, planificar, componer y publicar. Las decisiones de orden y geometría pertenecen a Core.
- **TL3 · src/TileLab.App** depende de Infrastructure y Core. Avalonia con recursos Fluent y modelos de vista. Historial de comandos sobre una sesión de escritor único. Exportar captura una revisión inmutable e identifica esa revisión al terminar. Previsualizaciones cancelables descartan resultados de revisiones obsoletas.
- **TL5 · src/TileLab.Contracts** contiene los DTO del atlas, lectura JSON y validación estructural compartidos entre Infrastructure y runtime. Extraerlo al aparecer el segundo consumidor. **src/TileLab.Runtime.MonoGame** depende de Contracts y MonoGame. El anfitrión suministra GraphicsDevice, acceso a páginas y variante de plataforma. Resolver ID, dibujar con SpriteBatch, reproducir clips y liberar texturas por grupo con recuento de propietarios. Liberar recursos parciales si falla una carga. El runtime carece de dependencias del editor y del juego.
- **TL6 · src/TileLab.Cli** invoca los mismos casos de uso que App. Proponer comandos validate y export, cancelación, diagnósticos JSON por salida estándar y código de salida distinto de cero ante error.
- **TL7 · tests/TileLab.PerformanceLab** contiene escenas y captura comunes con lanzadores Windows/Android. **tests/TileLab.Core.Tests** y **tests/TileLab.Infrastructure.Tests** empiezan en TL1. Añadir pruebas de Contracts y runtime al introducirlos. Crear cada proyecto cuando tenga un consumidor o prueba ejecutable.

## Flujo y límites

El importador normaliza entradas a regiones lógicas y superficies RGBA8. El planificador recibe tamaños, grupos y restricciones. Devuelve colocaciones o errores antes de componer PNG. Para MaxRects empezar por Best Short Side Fit con desempate por lado largo, página, Y y X. Orden de entrada por área y lado mayor descendentes e ID ordinal. Grupos se procesan en orden ordinal. Skyline y Guillotine podrán devolver el mismo modelo de colocaciones.

Recortar por la unión de contenido significativo de los canales, definida por perfil. Para mapas de datos opacos usar el valor neutro declarado o conservar toda la región. Reutilizar una colocación solo si todos los canales y sus dimensiones coinciden, verificando bytes tras comparar hashes. Conservar por ID los metadatos lógicos individuales. Decodificar por lotes con presupuesto global, componer y liberar una página cada vez. Usar productos y sumas comprobados en 64 bits, validar antes de convertir a índices y comprobar cancelación entre entradas, iteraciones de packing y filas de composición.

## Distribución

Windows x64 es el escritorio inicial. Adoptar del contrato de la suite el instalador por producto, canal estable firmado, clave pública fijada, recibo de instalación y recuperación con copia compatible y confirmación. Integrar el paquete exacto en Infrastructure cuando se prepare la distribución. TileLab tendrá identidad de instalador, manifiesto y ciclo de cierre propios. Validar guardado antes de entregar al instalador. La clave privada se custodia fuera de Git. El runtime y la CLI funcionan independientemente del actualizador. La integración con Tower.Graphics requerirá una decisión posterior al laboratorio.

TL1.1 introduce NativeProject como sesión de edición y NativeArchive como frontera del contenedor. Core conserva sus modelos lógicos. La activación por tubería y la asociación de archivos pertenecen al escritorio.
TL2 añade IAtlasPacker, MaxRects y AtlasValidator en Core. El laboratorio de consola traduce proyectos a los modelos lógicos y presenta el plan sin dependencias gráficas.
