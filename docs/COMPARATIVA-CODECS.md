# Comparativa TL1 · Windows x64

La importación usa **StbImageSharp 2.30.16** en Infrastructure. Su ensamblado administrado para .NET 8 ocupa 77 312 bytes y no requiere bibliotecas nativas. El núcleo solo ve rutas, dimensiones, hashes e IDs. Elegimos el menor coste de despliegue para el catálogo y la futura CLI. SkiaSharp 3.119.4 resulta más rápido en todas las hojas medidas y queda como candidato si TL4 hace de la composición un cuello de botella. Avalonia incorpora su propia pila de renderizado con Skia. Esta decisión compara el coste del procesamiento de imágenes independiente del escritorio.

## Medición

Windows x64, SDK 10.0.404, Release. Un proceso por códec, una pasada de calentamiento y tres medidas por tamaño. El generador asigna RGB conocidos y alfa 0/85/170/255. Se verifica SHA-256 del RGBA decodificado y equivalencia exacta tras volver a codificar, incluidos los RGB bajo alfa cero. Skia solicita Rgba8888 + Unpremul y copia el resultado a memoria administrada. stb devuelve RGBA recto. Cambiar Skia a un búfer premultiplicado destruiría información de color bajo alfa cero.

| PNG | Biblioteca | Mediana lectura ms | Mediana escritura ms | Asignación administrada aprox. por pasada | Pico acumulado del proceso al acabar ese tamaño |
|---|---|---:|---:|---:|---:|
| 2048² | stb | 41,90 | 373,65 | 17,8 MB | 154 MB |
| 2048² | Skia | 19,75 | 126,94 | 16,8 MB | 217 MB |
| 32² | stb | 0,06 | 0,11 | < 10 KB | 154 MB |
| 32² | Skia | 0,03 | 0,09 | < 21 KB | 217 MB |
| 4096² | stb | 166,25 | 1550,53 | 71,1 MB | 624 MB |
| 4096² | Skia | 71,69 | 508,84 | 67,2 MB | 907 MB |

Los 18 resultados dieron igualdad RGBA. Las cifras de memoria residente incluyen el proceso, el verificador y los tamaños anteriores. La asignación administrada no cuenta las reservas nativas. La DLL nativa de Skia win-x64 sola ocupa 11 628 896 bytes, además del binding. El tamaño final del instalador y el rendimiento en Android requieren mediciones propias. Este corpus sintético comprime bien y no representa todos los gráficos del juego.

## Licencia y mantenimiento

El paquete StbImageSharp declara Unlicense OR MIT. Se elige MIT para la distribución. StbImageWriteSharp 1.16.7 solo se usa en la herramienta de medición. Ambos son puertos de stb y requieren seguir los cambios de su origen y del puerto. SkiaSharp tiene binding MIT y distribución nativa con avisos adicionales por plataforma. ImageSharp 3.2.1 se descartó antes de medir porque sus targets exigieron una clave de compilación al restaurar y compilar el proyecto. No se alteraron los targets. Repetir el corpus y revisar las licencias al cambiar cualquiera de las versiones. [StbImageSharp](https://github.com/StbSharp/StbImageSharp) · [StbImageWriteSharp](https://github.com/StbSharp/StbImageWriteSharp) · [SkiaSharp](https://github.com/mono/SkiaSharp).

## Reproducción en la raíz

```powershell
dotnet build tools/CodecBench -c Release
dotnet run --project tools/CodecBench -c Release --no-build -- preparar tools/CodecBench/obj/corpus
dotnet run --project tools/CodecBench -c Release --no-build -- managed tools/CodecBench/obj/corpus
dotnet run --project tools/CodecBench -c Release --no-build -- skia tools/CodecBench/obj/corpus
```

Columnas CSV: códec, PNG, pasada, milisegundos de lectura, milisegundos de escritura, bytes administrados asignados, máximo residente del proceso y fidelidad. Los resultados corresponden a la máquina de desarrollo.
