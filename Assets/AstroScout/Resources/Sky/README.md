# Sky textures

## starmap_2020.jpg

Real all-sky star map used as the night sky on airless worlds (the Moon, Europa).

- Source: NASA Scientific Visualization Studio, *Deep Star Maps 2020* (visualization 4851),
  https://svs.gsfc.nasa.gov/4851 (file `starmap_2020_4k.exr`, 4096 x 2048).
- Data: Hipparcos-2, Tycho-2 and Gaia Data Release 2 star catalogs (1.7 billion stars),
  supplemented by the Yale Bright Star Catalog, UCAC3 and XHIP.
- Credit: NASA/Goddard Space Flight Center Scientific Visualization Studio.
  Gaia DR2: ESA/Gaia/DPAC.
- License: public domain ("All of our content is in the public domain (unless otherwise noted)",
  https://svs.gsfc.nasa.gov/help/). The credit line is kept as a courtesy.
- Conversion: the linear half-float EXR was clipped at 1.0, sRGB-encoded and saved as a
  quality-90 JPG at the original 4096 x 2048. The importer caps it at 2048 on WebGL and Android.
- Layout: equirectangular in celestial (RA/Dec) coordinates, RA 0h at the centre, RA increasing to
  the left, Dec +90 at the top. `AstroSky.shader` samples it; each world's `zenithRA`/`zenithDec`/`skySpin`
  in `Data.cs` sets which part of the sky is overhead.
