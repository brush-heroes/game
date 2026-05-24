#!/usr/bin/env python3
"""
Bake a transparent padding around each cell of the mouthv2 sprite sheets.

For each sheet, the grid is computed from the (cols, rows) config below. Every cell
gets a `PADDING`-pixel transparent border applied to its top, bottom, left and right
edges. Adjacent cells each contribute their own padding, so the visible gap between
two neighbouring cells is 2 × PADDING; the outer edges of the sheet only lose the
single padding strip of the edge cell.

The originals are preserved. Output is written to:
    Assets/MiniGames/ARGame/Assets/mouthv2/sprites/recortes/{name}.png

Empty cells in the grid are treated like any other cell — the padding pass doesn't
care whether a cell contains art or not.

Usage:
    python recortar_sprites.py

Dependencies:
    pip install pillow numpy
"""

from pathlib import Path
import sys

try:
    import numpy as np
    from PIL import Image
except ImportError:
    sys.exit("ERROR: missing dependencies — run:  pip install pillow numpy")


PADDING = 6  # pixels stripped per cell edge (both sides between adjacent cells share)

# (cols, rows). Empty cells at the end of a sheet are irrelevant for this pass.
CONFIG = {
    "bottom_exterior_left":  (6, 5),
    "bottom_exterior_right": (6, 6),
    "bottom_interior_left":  (6, 5),
    "bottom_interior_right": (6, 5),
    "surface_bottom":        (6, 5),
    "surface_top":           (7, 6),
    "tongue":                (5, 5),
    "upper_exterior_left":   (6, 5),
    "upper_exterior_right":  (6, 6),
    "upper_interior_left":   (6, 5),
    "upper_interior_right":  (6, 6),
}

SCRIPT_DIR  = Path(__file__).resolve().parent
SPRITES_DIR = SCRIPT_DIR / "Assets" / "MiniGames" / "ARGame" / "Assets" / "mouthv2" / "sprites"
OUTPUT_DIR  = SPRITES_DIR / "recortes"


def grid_edges(extent: int, n: int) -> list[int]:
    """Float-based partition: returns n+1 edges that exactly cover [0, extent]."""
    return [round(i * extent / n) for i in range(n + 1)]


def process(input_path: Path, output_path: Path, cols: int, rows: int) -> None:
    img = Image.open(input_path).convert("RGBA")
    w, h = img.size
    arr = np.array(img)  # shape (h, w, 4), dtype uint8

    col_edges = grid_edges(w, cols)
    row_edges = grid_edges(h, rows)

    for row in range(rows):
        y1, y2 = row_edges[row], row_edges[row + 1]
        for col in range(cols):
            x1, x2 = col_edges[col], col_edges[col + 1]

            top    = (slice(y1, min(y1 + PADDING, y2)), slice(x1, x2))
            bottom = (slice(max(y2 - PADDING, y1), y2), slice(x1, x2))
            left   = (slice(y1, y2), slice(x1, min(x1 + PADDING, x2)))
            right  = (slice(y1, y2), slice(max(x2 - PADDING, x1), x2))

            # Zero out all 4 channels (RGB and alpha) → fully transparent pixel.
            arr[top    + (slice(None),)] = 0
            arr[bottom + (slice(None),)] = 0
            arr[left   + (slice(None),)] = 0
            arr[right  + (slice(None),)] = 0

    Image.fromarray(arr).save(output_path)
    print(f"  -> {output_path.name}  ({w}x{h}, {cols}x{rows} cells)")


def main() -> None:
    if not SPRITES_DIR.exists():
        sys.exit(f"ERROR: sprites folder not found:\n  {SPRITES_DIR}")

    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    print(f"Reading from: {SPRITES_DIR}")
    print(f"Writing to:   {OUTPUT_DIR}\n")

    missing: list[str] = []
    for name, (cols, rows) in CONFIG.items():
        input_path = SPRITES_DIR / f"{name}.png"
        if not input_path.exists():
            missing.append(name)
            continue
        process(input_path, OUTPUT_DIR / f"{name}.png", cols, rows)

    if missing:
        print("\nMissing inputs (skipped):")
        for n in missing:
            print(f"  - {n}.png")

    print(f"\nDone. {len(CONFIG) - len(missing)} / {len(CONFIG)} sheets processed.")


if __name__ == "__main__":
    main()
