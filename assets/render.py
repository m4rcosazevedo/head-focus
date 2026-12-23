"""Gera os PNG e o .ico a partir dos SVG desta pasta.

Uso no WSL: python3 assets/render.py /caminho/do/chromium
Precisa do Pillow e de um Chromium para Linux (o do Playwright serve).
"""
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image

ASSETS = Path(__file__).resolve().parent
ICON = ASSETS.parent / "src/HeadFocus/HeadFocus.ico"
FONT = Path("/mnt/c/Windows/Fonts/bahnschrift.ttf")


def render(name, width, height):
    with tempfile.TemporaryDirectory() as folder:
        page, shot = Path(folder, "page.html"), Path(folder, "shot.png")
        Path(folder, "font.ttf").write_bytes(FONT.read_bytes())
        page.write_text(
            '<!DOCTYPE html><meta charset="utf-8"><style>'
            "@font-face{font-family:Bahnschrift;src:url(font.ttf);font-weight:300 700}"
            f"*{{margin:0}}svg{{display:block;width:{width}px;height:{height}px}}</style>"
            + (ASSETS / name).read_text("utf-8"), "utf-8")
        subprocess.run(
            [sys.argv[1], "--headless", "--hide-scrollbars", "--default-background-color=00000000",
             f"--window-size={width},{height}", f"--screenshot={shot}", page.as_uri()],
            check=True, capture_output=True, timeout=60)
        with Image.open(shot) as image:
            return image.convert("RGBA")


big, small = render("icon.svg", 1024, 1024), render("icon-small.svg", 1024, 1024)
frames = [(small if n <= 32 else big).resize((n, n), Image.LANCZOS) for n in (16, 20, 24, 32, 40, 48, 64, 128, 256)]
frames[-1].save(ICON, sizes=[f.size for f in frames], append_images=frames[:-1])
frames[-1].save(ASSETS / "icon.png", optimize=True)
render("cover.svg", 1280, 640).convert("RGB").save(ASSETS / "cover.png", optimize=True)
render("installer.svg", 492, 942).convert("RGB").save(ASSETS / "installer.png", optimize=True)
