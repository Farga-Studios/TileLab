# Persistencia TL1.1 · Windows x64

Ryzen 5 5600 (6 núcleos, 12 hilos), 31,9 GiB RAM, SDK 10.0.404, Release. Repetir con dotnet run --project tools/TileLab.Lab -c Release -- persistencia. PNG de píxeles pseudoaleatorios RGBA con semilla 1101. Un proceso, caché del sistema activa, una observación por caso. La generación e importación inicial de PNG queda fuera del cronómetro. El pico residente acumulado sí incluye la generación.

| PNG | Bytes de proyecto | Crear ms | Abrir ms | Cambiar categoría y guardar ms | Pico MiB | ZIP alternativo con Deflate (bytes / ms) | Cancelar ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| 2 × 128² | 132671 | 84,1 | 4,6 | 21,7 | 44 | 139895 / 4,4 | 4,0 |
| 8 × 1024² | 33571342 | 224,8 | 117,2 | 405,7 | 102 | 35412116 / 361,4 | 13,1 |
| 16 × 2048² | 268515770 | 1380,9 | 728,2 | 2366,5 | 316 | 283229203 / 2871,0 | 24,0 |

La alternativa mide únicamente reempaquetar las entradas; las columnas de guardado incluyen validación y, en sobrescritura, copia y control de revisión. Cada cancelación conservó el hash anterior. Elegimos Store para los PNG, Deflate rápido para los JSON y reconstrucción secuencial. La reapertura verifica todos los bytes y materializa una copia de trabajo; difiere la decodificación de miniaturas. El coste de cambiar una categoría crece con el tamaño del proyecto y también lo hace el punto de recuperación de edición. Estas mediciones no cubren almacenamiento en red ni discos lentos.
