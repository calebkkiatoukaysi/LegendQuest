from pathlib import Path
from PIL import Image, ImageOps

root = Path(__file__).resolve().parents[2]
sources = root / "tools/source/pixel/paintings"
paintings = root / "Content/Paintings"

for source, target in {
    "conservatory-terrace": "conservatory-terrace-view",
    "sunspire-orchard": "sunspire-orchard-view",
    "east-gate-dawn": "east-gate-dawn-road",
    "east-gate-city": "east-gate-city-view",
    "greywatch-vigil": "greywatch-vigil-gate",
    "sunheart-theft": "sunheart-theft-vault",
    "pier-fire": "pier-fire-boards",
    "heart-of-thorns": "heart-of-thorns-crystal",
    "docks-watch": "docks-watch-boardwalk",
    "thornbridge-after": "thornbridge-after-camp",
}.items():
    with Image.open(sources / f"{source}.png") as painting:
        # Preserve the ratio and frame the landmarks above the dialogue panel.
        cut = ImageOps.fit(painting.convert("RGB"), (416, 277),
                           method=Image.Resampling.NEAREST, centering=(0.5, 0.25))
        cut.save(paintings / f"{target}.png")
