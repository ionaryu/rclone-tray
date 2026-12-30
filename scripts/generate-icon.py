"""Generate the multi-resolution RcloneTray icon from a vector-like master."""

from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
ICON_PATH = ROOT / "src" / "RcloneTray" / "Assets" / "RcloneTray.ico"
PREVIEW_PATH = ROOT / "artifacts" / "RcloneTray-icon-preview.png"
SIZE = 1024


def mix(a: int, b: int, t: float) -> int:
    return round(a + (b - a) * t)


def build_master() -> Image.Image:
    # Diagonal blue-to-teal gradient inside a rounded square.
    gradient = Image.new("RGBA", (SIZE, SIZE))
    pixels = gradient.load()
    start = (19, 61, 111)
    end = (9, 126, 145)
    for y in range(SIZE):
        for x in range(SIZE):
            t = (x * 0.42 + y * 0.58) / (SIZE - 1)
            pixels[x, y] = (
                mix(start[0], end[0], t),
                mix(start[1], end[1], t),
                mix(start[2], end[2], t),
                255,
            )

    mask = Image.new("L", (SIZE, SIZE), 0)
    ImageDraw.Draw(mask).rounded_rectangle((48, 48, 976, 976), radius=232, fill=255)
    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    image.paste(gradient, (0, 0), mask)

    border = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    ImageDraw.Draw(border).rounded_rectangle(
        (54, 54, 970, 970), radius=226, outline=(125, 211, 252, 95), width=10
    )
    image = Image.alpha_composite(image, border)

    # Soft white cloud built from overlapping circles and a rounded base.
    cloud = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cloud)
    white = (246, 251, 255, 255)
    draw.rounded_rectangle((198, 520, 826, 744), radius=112, fill=white)
    draw.ellipse((218, 436, 490, 708), fill=white)
    draw.ellipse((338, 286, 706, 654), fill=white)
    draw.ellipse((566, 398, 822, 654), fill=white)
    image = Image.alpha_composite(image, cloud)

    # Green status badge with a light ring signals an active mount.
    badge = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(badge)
    draw.ellipse((648, 648, 920, 920), fill=(11, 54, 90, 255))
    draw.ellipse((670, 670, 898, 898), fill=(240, 253, 244, 255))
    draw.ellipse((699, 699, 869, 869), fill=(34, 197, 94, 255))
    image = Image.alpha_composite(image, badge)
    return image


def main() -> None:
    master = build_master()
    ICON_PATH.parent.mkdir(parents=True, exist_ok=True)
    PREVIEW_PATH.parent.mkdir(parents=True, exist_ok=True)
    master.resize((512, 512), Image.Resampling.LANCZOS).save(PREVIEW_PATH)
    master.save(
        ICON_PATH,
        format="ICO",
        sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)],
    )
    print(f"Icon: {ICON_PATH}")
    print(f"Preview: {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
