# Medición TL2 · Geometría CPU

Windows x64, Ryzen 5 5600 (6 núcleos / 12 hilos), 31,9 GiB RAM, .NET 10, Release. El laboratorio ejecuta 72 combinaciones: cuatro cantidades, seis distribuciones, tres heurísticas. La variante aleatoria usa semilla 2202. Una muestra por combinación, incluido el validador independiente; la primera incluye calentamiento JIT. El pico residente acumula las pruebas anteriores del proceso. Los tiempos de una máquina no son umbrales de regresión.

| Heurística | Páginas sumadas en 24 casos | Tiempo acumulado ms |
|---|---:|---:|
| Best Short Side Fit | 16675 | 1086,45 |
| Best Long Side Fit | 16589 | 990,26 |
| Best Area Fit | 16589 | 968,35 |

Predeterminada: **Best Area Fit**. En el caso adverso de 10 000 piezas estrechas alternadas, área y lado largo ocuparon 146 páginas frente a 200 con lado corto. Área empató en número total de páginas con lado largo y tuvo menor tiempo acumulado en esta ejecución. La diferencia temporal entre las dos es demasiado pequeña para generalizarla.

| Aleatorio, lado de página 1024 | Páginas | % contenido | % reservado | ms |
|---:|---:|---:|---:|---:|
| 100 | 1 | 77,090 | 84,000 | 2,50 |
| 1000 | 11 | 81,961 | 88,811 | 30,42 |
| 5000 | 49 | 88,656 | 96,271 | 37,36 |
| 10000 | 97 | 90,071 | 97,767 | 110,12 |

El caso de 10 000 piezas diminutas cabe en una página y tardó 437,97 ms. El caso de 10 000 piezas grandes calcula 10 000 páginas; el planificador guarda geometría y estima memoria, sin asignar texturas. [Todas las observaciones, incluida la ocupación por página](mediciones/TL2-sinteticos.csv).

## Recursos reales

Se importaron copias locales de diez regiones de la exportación de SpriteLab y diez recursos de la tienda de SEALSWORN. Cada combinación usó **una página, diez recursos empaquetados y cero rechazados**. Margen de dos píxeles por lado, uno de ellos reservado para extrusión. Memoria de color RGBA8 sin mipmaps, por conjunto.

| Lado | SpriteLab contenido / reserva | ms | SEALSWORN contenido / reserva | ms | MiB |
|---:|---:|---:|---:|---:|---:|
| 512 | 8,789 / 10,315 % | 13,19 | 50,049 / 52,832 % | 0,53 | 1 |
| 1024 | 2,197 / 2,579 % | 0,17 | 12,512 / 13,208 % | 0,10 | 4 |
| 2048 | 0,549 / 0,645 % | 0,07 | 3,128 / 3,302 % | 0,08 | 16 |
| 4096 | 0,137 / 0,161 % | 0,07 | 0,782 / 0,826 % | 0,07 | 64 |

La página de 512 minimizó la memoria entre los cuatro tamaños probados para ambas muestras. El porcentaje de contenido expresa área rectangular sin margen; incluye píxeles transparentes interiores. [CSV real agregado](mediciones/TL2-reales.csv).
