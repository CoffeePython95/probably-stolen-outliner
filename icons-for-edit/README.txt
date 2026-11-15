Outliner icon edit pack
=======================

24 folder: the exact 24x24 PNGs currently embedded in Outliner.dll.
32 folder: the original 32x32 source art for reference.

The current 24px files are nearest-neighbour downscales of the 32px art, which
is why their outlines and shapes are deformed. Replace them with icons drawn
natively on a 24x24 grid.

Requirements for replacement files:
  - exactly 24x24 pixels
  - transparent background
  - black (#000000) outline pixels
  - one solid category-colour fill
  - no resizing after drawing

template-24.png is a blank transparent 24x24 canvas.

File names to overwrite:
  power.png
  broken.png
  stolen.png
  contraband.png

The exact runtime folder is assets/icons/24/. After replacing those files,
rebuild Outliner; the build embeds them into the DLL and recolours only the
category-colour pixels at runtime.
