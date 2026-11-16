Outliner warning icon source art
================================

The five source icons are provided at native display size and at 32 px:

  assets/icons/24/   exact 24x24 in-game PNGs, embedded into Outliner.dll
  assets/icons/32/   original 32x32 supplied art

Files:
  power.png       No energy (empty battery)
  broken.png      Broken / empty (cracked gear)
  stolen.png       Stolen (thief bust)
  contraband.png   Contraband (shield with hollow star)
  output_ready.png Machine output ready (double chute)

Each 24 px PNG uses exactly three pixel values:
  - transparent
  - black (#000000)
  - one category colour

At build time the 24 px PNGs are embedded into the DLL. At runtime only the
category-colour pixels are replaced with the colour configured for that warning
category in the mod menu. The black outline and transparent holes are preserved.
