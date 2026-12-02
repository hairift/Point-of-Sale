"""Generator ikon multi-platform NEXORA dan gambar wizard installer Windows."""

from pathlib import Path
from PIL import Image, ImageDraw

AKAR = Path(__file__).resolve().parents[2]


def gambar_ikon_master(ukuran: int = 1536) -> Image.Image:
    """Merender vektor nexora-mark.svg secara presisi ke kanvas RGBA resolusi tinggi."""
    skala = ukuran / 96.0
    kanvas = Image.new("RGBA", (ukuran, ukuran), (0, 0, 0, 0))
    draw = ImageDraw.Draw(kanvas)

    def p(nilai: float) -> float:
        return nilai * skala

    # Latar lencana Deep Slate (#172B3A)
    draw.rounded_rectangle(
        [p(4), p(4), p(92), p(92)],
        radius=p(16),
        fill=(23, 43, 58, 255),
    )
    # Tiang kiri N (#F5F4F0)
    draw.rounded_rectangle(
        [p(22), p(22), p(35), p(74)],
        radius=p(2.5),
        fill=(245, 244, 240, 255),
    )
    # Tiang kanan N (#F5F4F0)
    draw.rounded_rectangle(
        [p(61), p(22), p(74), p(74)],
        radius=p(2.5),
        fill=(245, 244, 240, 255),
    )
    # Diagonal penghubung N (#527C78)
    draw.polygon(
        [(p(22), p(22)), (p(35), p(22)), (p(74), p(74)), (p(61), p(74))],
        fill=(82, 124, 120, 255),
    )
    # Aksen kanan atas (#D8B98A)
    draw.rounded_rectangle(
        [p(61), p(22), p(74), p(35)],
        radius=p(2.5),
        fill=(216, 185, 138, 255),
    )
    return kanvas


def gambar_wizard_bmp(ikon: Image.Image) -> None:
    """Membuat gambar BMP wizard Inno Setup bertema Deep Slate & Soft Ivory."""
    win_dir = AKAR / "installer" / "windows"
    win_dir.mkdir(parents=True, exist_ok=True)

    # WizardImageFile standar: 164x314 (RGB 24-bit BMP)
    besar = Image.new("RGB", (164, 314), (23, 43, 58))
    draw_besar = ImageDraw.Draw(besar)
    # Aksen garis vertikal kiri (#527C78) dan bawah (#D8B98A)
    draw_besar.rectangle([0, 0, 8, 314], fill=(82, 124, 120))
    draw_besar.rectangle([8, 286, 164, 290], fill=(216, 185, 138))

    ikon_96 = ikon.resize((96, 96), Image.Resampling.LANCZOS)
    besar.paste(ikon_96, (38, 64), ikon_96)
    besar.save(win_dir / "wizard-large.bmp", format="BMP")

    # WizardSmallImageFile standar: 55x58 (RGB 24-bit BMP)
    kecil = Image.new("RGB", (55, 58), (245, 244, 240))
    ikon_44 = ikon.resize((44, 44), Image.Resampling.LANCZOS)
    kecil.paste(ikon_44, (5, 7), ikon_44)
    kecil.save(win_dir / "wizard-small.bmp", format="BMP")


def main() -> None:
    ikon_master = gambar_ikon_master(1536)

    assets_desktop = AKAR / "src" / "Nexora.Desktop" / "Assets"
    assets_branding = AKAR / "assets" / "branding"
    assets_desktop.mkdir(parents=True, exist_ok=True)
    assets_branding.mkdir(parents=True, exist_ok=True)

    for ukuran in (16, 32, 48, 64, 128, 256, 512):
        resized = ikon_master.resize((ukuran, ukuran), Image.Resampling.LANCZOS)
        if ukuran in (128, 256, 512):
            resized.save(assets_branding / f"nexora-icon-{ukuran}.png", format="PNG")
        if ukuran == 256:
            resized.save(assets_desktop / "nexora-256.png", format="PNG")

    ikon_256 = ikon_master.resize((256, 256), Image.Resampling.LANCZOS)
    ikon_256.save(
        assets_desktop / "nexora.ico",
        format="ICO",
        sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)],
    )

    try:
        ikon_1024 = ikon_master.resize((1024, 1024), Image.Resampling.LANCZOS)
        ikon_1024.save(assets_branding / "nexora.icns", format="ICNS")
    except Exception as exc:
        print(f"Catatan ICNS (akan dibuat ulang via iconutil pada macOS CI): {exc}")

    gambar_wizard_bmp(ikon_master)
    print("Berhasil membuat seluruh ikon multi-platform dan aset wizard Windows.")


if __name__ == "__main__":
    main()
